namespace EInvoice.Validation.Tests;

public class CufeCalculatorTests
{
    // Worked example published in the DIAN technical annex.
    private static readonly CufeInput OfficialExample = new(
        "323200000129", "2019-01-16", "10:53:10-05:00", 1500000.00m,
        Iva: 285000.00m, Inc: 0m, Ica: 0m, PayableAmount: 1785000.00m,
        "700085371", "800199436", "693ff6f2a553c3646a063436fd4dd9ded0311471", "1");

    [Fact]
    public void Matches_the_official_example() =>
        Assert.Equal(
            "8bb918b19ba22a694f1da11c643b5e9de39adf60311cf179179e9b33381030bcd4c3c3f156c506ed5908f9276f5bd9b4",
            CufeCalculator.Calculate(OfficialExample));

    [Fact]
    public void Truncates_amounts_instead_of_rounding() =>
        Assert.Equal(
            CufeCalculator.Calculate(OfficialExample),
            CufeCalculator.Calculate(OfficialExample with { PayableAmount = 1785000.009m }));
}
