namespace SabaWorkPortal.Services;

public sealed record FinanceAssetLocationSegments(
    int Level, string? C1, string? C2, string? C3, string? C4);

public static class FinanceAssetLocationHierarchy
{
    public static FinanceAssetLocationSegments Create(string code, int? parentLevel,
        string? parentC1, string? parentC2, string? parentC3)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("کد مکان الزامی است.", nameof(code));

        if (parentLevel is null)
            return new FinanceAssetLocationSegments(1, code.Trim(), null, null, null);

        if (parentLevel is < 1 or > 3)
            throw new ArgumentOutOfRangeException(nameof(parentLevel), "ساختار مکان حداکثر چهار سطح دارد.");

        return parentLevel.Value switch
        {
            1 when !string.IsNullOrWhiteSpace(parentC1) =>
                new FinanceAssetLocationSegments(2, parentC1, code.Trim(), null, null),
            2 when !string.IsNullOrWhiteSpace(parentC1) && !string.IsNullOrWhiteSpace(parentC2) =>
                new FinanceAssetLocationSegments(3, parentC1, parentC2, code.Trim(), null),
            3 when !string.IsNullOrWhiteSpace(parentC1) && !string.IsNullOrWhiteSpace(parentC2)
                && !string.IsNullOrWhiteSpace(parentC3) =>
                new FinanceAssetLocationSegments(4, parentC1, parentC2, parentC3, code.Trim()),
            _ => throw new ArgumentException("مسیر مکان بالادست کامل نیست.", nameof(parentC1))
        };
    }

    public static bool IsCodeLengthValid(string code, int configuredLength)
    {
        if (configuredLength is < 1 or > 8)
            throw new ArgumentOutOfRangeException(nameof(configuredLength));
        return !string.IsNullOrWhiteSpace(code) && code.Trim().Length <= configuredLength;
    }
}
