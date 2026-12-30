namespace EInvoice.Validation;

public enum RuleStatus
{
    Passed,
    Failed,

    /// <summary>The rule applies, but data it needs is missing. This is never reported as a pass.</summary>
    NotEvaluated
}

public sealed record RuleResult(string Code, RuleStatus Status, string Message, string? Hint = null);

public sealed record ValidationReport(string DocumentNumber, DocumentKind Kind, IReadOnlyList<RuleResult> Results)
{
    public bool HasFailures => Results.Any(r => r.Status == RuleStatus.Failed);
}

/// <param name="TechnicalKeys">Technical key (ClTec) by numbering authorization number.</param>
public sealed record ValidationContext(IReadOnlyDictionary<string, string> TechnicalKeys);

public interface IValidationRule
{
    string Code { get; }
    bool AppliesTo(DocumentKind kind);
    RuleResult Evaluate(ElectronicDocument document, ValidationContext context);
}
