namespace EInvoice.Validation.Rules;

/// <summary>FAD06: the CUFE in cbc:UUID is not the one calculated from the document.</summary>
public sealed class CufeRule : IValidationRule
{
    public string Code => "FAD06";

    public bool AppliesTo(DocumentKind kind) => kind == DocumentKind.Invoice;

    public RuleResult Evaluate(ElectronicDocument document, ValidationContext context)
    {
        if (document is not
            {
                IssueDate: { } date, IssueTime: { } time, LineExtensionAmount: { } net, PayableAmount: { } total,
                SupplierId: { } supplier, CustomerId: { } customer, Environment: { } environment
            })
        {
            return new(Code, RuleStatus.NotEvaluated, "The document lacks fields that are part of the CUFE.");
        }

        if (document.AuthorizationNumber is not { } authorization
            || !context.TechnicalKeys.TryGetValue(authorization, out var technicalKey))
        {
            return new(Code, RuleStatus.NotEvaluated, "No technical key is configured for this numbering authorization.");
        }

        var input = new CufeInput(document.Number, date, time, net,
            document.Taxes.GetValueOrDefault("01"),
            document.Taxes.GetValueOrDefault("04"),
            document.Taxes.GetValueOrDefault("03"),
            total, supplier, customer, technicalKey, environment);

        if (Matches(document, input))
        {
            return new(Code, RuleStatus.Passed, "The CUFE matches the document.");
        }

        return new(Code, RuleStatus.Failed,
            document.Uuid is null ? "cbc:UUID is missing." : "The CUFE does not match the document.",
            Diagnose(document, input));
    }

    /// <summary>Recalculates with well-known mistakes to name the cause instead of guessing it.</summary>
    private static string Diagnose(ElectronicDocument document, CufeInput input)
    {
        if (document.AuthorizedPrefix is { } prefix
            && input.Number.StartsWith(prefix, StringComparison.Ordinal)
            && Matches(document, input with { Number = input.Number[prefix.Length..] }))
        {
            return "The CUFE was calculated without the prefix. Use prefix + consecutive number.";
        }

        if (Matches(document, input with { LineExtensionAmount = input.PayableAmount }))
        {
            return "The CUFE used the payable total as the amount before taxes. Use LineExtensionAmount.";
        }

        return "Check that the hash uses the same values as the final XML, including date, time and totals.";
    }

    private static bool Matches(ElectronicDocument document, CufeInput input) =>
        string.Equals(document.Uuid, CufeCalculator.Calculate(input), StringComparison.OrdinalIgnoreCase);
}
