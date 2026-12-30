using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace EInvoice.Validation;

public sealed record CufeInput(
    string Number,
    string IssueDate,
    string IssueTime,
    decimal LineExtensionAmount,
    decimal Iva,
    decimal Inc,
    decimal Ica,
    decimal PayableAmount,
    string SupplierId,
    string CustomerId,
    string TechnicalKey,
    string Environment);

/// <summary>
/// CUFE = SHA-384 over the concatenated invoice fields. The tax order is fixed: 01 (IVA), 04 (INC), 03 (ICA).
/// </summary>
public static class CufeCalculator
{
    public static string Calculate(CufeInput input)
    {
        var source = string.Concat(
            input.Number,
            input.IssueDate,
            input.IssueTime,
            Format(input.LineExtensionAmount),
            "01" + Format(input.Iva),
            "04" + Format(input.Inc),
            "03" + Format(input.Ica),
            Format(input.PayableAmount),
            input.SupplierId,
            input.CustomerId,
            input.TechnicalKey,
            input.Environment);

        return Convert.ToHexStringLower(SHA384.HashData(Encoding.UTF8.GetBytes(source)));
    }

    /// <summary>Two decimals, truncated rather than rounded, with a dot and no thousands separator.</summary>
    internal static string Format(decimal value) =>
        (decimal.Truncate(value * 100m) / 100m).ToString("0.00", CultureInfo.InvariantCulture);
}
