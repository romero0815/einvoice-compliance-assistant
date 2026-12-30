namespace EInvoice.Validation;

public sealed class DocumentValidator(IEnumerable<IValidationRule> rules)
{
    private readonly IValidationRule[] _rules = [.. rules];

    public ValidationReport Validate(ElectronicDocument document, ValidationContext context) =>
        new(document.Number, document.Kind,
            [.. _rules.Where(r => r.AppliesTo(document.Kind)).Select(r => r.Evaluate(document, context))]);
}
