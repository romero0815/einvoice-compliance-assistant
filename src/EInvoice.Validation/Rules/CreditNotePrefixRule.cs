namespace EInvoice.Validation.Rules;

/// <summary>CAJ50: the prefix declared in the control data does not match the credit note number.</summary>
public sealed class CreditNotePrefixRule : IValidationRule
{
    public string Code => "CAJ50";

    public bool AppliesTo(DocumentKind kind) => kind == DocumentKind.CreditNote;

    public RuleResult Evaluate(ElectronicDocument document, ValidationContext context)
    {
        if (document.AuthorizedPrefix is not { } declared)
        {
            return new(Code, RuleStatus.NotEvaluated, "sts:AuthorizedInvoices/sts:Prefix is missing.");
        }

        // Only digits may follow the prefix, so "NC" does not match "NCX100".
        var matches = document.Number.StartsWith(declared, StringComparison.Ordinal)
            && document.Number.Length > declared.Length
            && document.Number.AsSpan(declared.Length).IndexOfAnyExceptInRange('0', '9') < 0;

        return matches
            ? new(Code, RuleStatus.Passed, $"Prefix '{declared}' matches '{document.Number}'.")
            : new(Code, RuleStatus.Failed, $"Declared prefix is '{declared}' but the credit note number is '{document.Number}'.",
                "A common cause is copying the control block from the invoice. Use the credit note prefix.");
    }
}
