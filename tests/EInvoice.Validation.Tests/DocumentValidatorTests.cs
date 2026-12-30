using System.Text;
using EInvoice.Validation.Rules;

namespace EInvoice.Validation.Tests;

public class DocumentValidatorTests
{
    private static readonly ValidationContext Context = new(new Dictionary<string, string>
    {
        ["00000000000001"] = "synthetic-technical-key-for-samples-only"
    });

    private static readonly DocumentValidator Validator =
        new([new NumberBelowAuthorizedRangeRule(), new CreditNotePrefixRule(), new CufeRule()]);

    [Theory]
    [InlineData("invoice-valid", "FAD05b,FAD06")]
    [InlineData("credit-note-valid", "CAJ50")]
    public void Valid_samples_pass_every_applicable_rule(string sample, string expectedCodes)
    {
        var report = Validator.Validate(Load(sample), Context);

        Assert.All(report.Results, r => Assert.Equal(RuleStatus.Passed, r.Status));
        Assert.Equal(expectedCodes, string.Join(",", report.Results.Select(r => r.Code)));
    }

    [Theory]
    [InlineData("invoice-fad05b", "FAD05b")]
    [InlineData("invoice-fad06", "FAD06")]
    [InlineData("credit-note-caj50", "CAJ50")]
    public void Broken_samples_fail_only_the_expected_rule(string sample, string expectedCode)
    {
        var report = Validator.Validate(Load(sample), Context);

        var failure = Assert.Single(report.Results, r => r.Status == RuleStatus.Failed);
        Assert.Equal(expectedCode, failure.Code);
        Assert.DoesNotContain(report.Results, r => r.Status == RuleStatus.NotEvaluated);
    }

    [Fact]
    public void Names_the_missing_prefix_as_the_cause_of_a_wrong_cufe()
    {
        var result = new CufeRule().Evaluate(Load("invoice-fad06"), Context);

        Assert.Contains("without the prefix", result.Hint);
    }

    [Fact]
    public void Cufe_is_not_evaluated_without_a_technical_key()
    {
        var result = new CufeRule().Evaluate(Load("invoice-valid"), new ValidationContext(new Dictionary<string, string>()));

        Assert.Equal(RuleStatus.NotEvaluated, result.Status);
    }

    [Theory]
    [InlineData("DEMO1000", RuleStatus.Passed)]
    [InlineData("DEMO999", RuleStatus.Failed)]
    [InlineData("OTHER1000", RuleStatus.NotEvaluated)]
    public void Range_start_is_inclusive(string number, RuleStatus expected)
    {
        var document = Load("invoice-valid") with { Number = number };

        Assert.Equal(expected, new NumberBelowAuthorizedRangeRule().Evaluate(document, Context).Status);
    }

    [Theory]
    [InlineData("NC", "NCX100", RuleStatus.Failed)]
    [InlineData("NC1", "NC1100", RuleStatus.Passed)]
    [InlineData("NC", "NC", RuleStatus.Failed)]
    public void Credit_note_prefix_must_match_completely(string prefix, string number, RuleStatus expected)
    {
        var document = Load("credit-note-valid") with { AuthorizedPrefix = prefix, Number = number };

        Assert.Equal(expected, new CreditNotePrefixRule().Evaluate(document, Context).Status);
    }

    [Theory]
    [InlineData("<Invoice>")]
    [InlineData("<Other/>")]
    [InlineData("<!DOCTYPE x [<!ENTITY e SYSTEM \"file:///etc/passwd\">]><x>&e;</x>")]
    public void Rejects_malformed_unsupported_and_dtd_documents(string xml) =>
        Assert.Throws<InvalidDocumentException>(() =>
            ElectronicDocument.Parse(new MemoryStream(Encoding.UTF8.GetBytes(xml))));

    private static ElectronicDocument Load(string sample)
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "samples", $"{sample}.xml"));
        return ElectronicDocument.Parse(stream);
    }
}
