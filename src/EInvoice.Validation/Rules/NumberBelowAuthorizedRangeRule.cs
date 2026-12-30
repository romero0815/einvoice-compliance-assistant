using System.Globalization;

namespace EInvoice.Validation.Rules;

/// <summary>FAD05b: the invoice number is lower than the start of the authorized range.</summary>
public sealed class NumberBelowAuthorizedRangeRule : IValidationRule
{
    public string Code => "FAD05b";

    public bool AppliesTo(DocumentKind kind) => kind == DocumentKind.Invoice;

    public RuleResult Evaluate(ElectronicDocument document, ValidationContext context)
    {
        if (document.AuthorizedFrom is not { } from)
        {
            return new(Code, RuleStatus.NotEvaluated, "sts:AuthorizedInvoices/sts:From is missing.");
        }

        var prefix = document.AuthorizedPrefix ?? "";
        if (!document.Number.StartsWith(prefix, StringComparison.Ordinal)
            || !long.TryParse(document.Number.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var number))
        {
            return new(Code, RuleStatus.NotEvaluated,
                $"Cannot read a consecutive number from '{document.Number}' using prefix '{prefix}'.");
        }

        return number >= from
            ? new(Code, RuleStatus.Passed, $"{number} is not below the range start {from}.")
            : new(Code, RuleStatus.Failed, $"{number} is below the range start {from}.",
                "Use a number inside the authorized range, then recalculate the CUFE: the number is part of the hash.");
    }
}
