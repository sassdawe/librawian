namespace Librawian;

public static class Isbn
{
    /// <summary>Accepts only checksum-valid 978/979 Bookland EAN-13 barcodes (not 9790 music).</summary>
    public static string? Parse13(string? value)
    {
        if (value is null || value.Length != 13 || !value.All(char.IsAsciiDigit))
            return null;
        if (!(value.StartsWith("978", StringComparison.Ordinal) || value.StartsWith("979", StringComparison.Ordinal))
            || value.StartsWith("9790", StringComparison.Ordinal))
            return null;
        var total = 0;
        for (var i = 0; i < 13; i++)
            total += (value[i] - '0') * (i % 2 == 0 ? 1 : 3);
        return total % 10 == 0 ? value : null;
    }
}
