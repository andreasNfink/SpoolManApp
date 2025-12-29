using System;
using System.Globalization;

namespace SpoolManApp.Services;

public static class NumberParsing
{
    public static double? ParseNullableDouble(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            return value;

        if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value))
            return value;

        return null;
    }

    public static int? ParseNullableInt(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            return value;

        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out value))
            return value;

        return null;
    }

    public static string FormatNullableDouble(double? value)
        => value.HasValue ? value.Value.ToString("0.###", CultureInfo.InvariantCulture) : string.Empty;

    public static string FormatNullableInt(int? value)
        => value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : string.Empty;
}
