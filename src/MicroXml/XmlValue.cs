using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace MicroXml;

/// <summary>
/// Converts values from and to the text formats of XML Schema.
/// </summary>
internal static class XmlValue
{
    /// <summary>
    /// Converts an object to text.
    /// </summary>
    /// <remarks>
    /// This must not call the formatting methods of specific types directly, because that would add them to every binary, including e.g.
    /// about 230 KB for DateTime. Type checks alone don't, and the interface call only refers to types that the app uses as objects.
    /// </remarks>
    public static string ToString(object value)
    {
        switch (value)
        {
            case bool b:
                return b ? "true" : "false";

            case TimeSpan time:
                return ToString(time);

            case IFormattable formattable:
                var format = value switch
                {
                    DateTime => "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK",
                    DateTimeOffset offset => offset.Offset == TimeSpan.Zero ? "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'" : "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz",
                    DateOnly => "yyyy-MM-dd",
                    TimeOnly => "HH:mm:ss.FFFFFFF",
                    _ => null,
                };

                // no check for float and double here because that would add their formatting code
                return formattable.ToString(format, CultureInfo.InvariantCulture) switch
                {
                    "Infinity" => "INF",
                    "-Infinity" => "-INF",
                    var text => text,
                };

            default:
                return value.ToString() ?? "";
        }
    }

    /// <summary>
    /// Formats a duration, e.g. <c>P1DT2H30M</c>.
    /// </summary>
    static string ToString(TimeSpan time)
    {
        var ticks = time.Ticks < 0 ? 0 - (ulong)time.Ticks : (ulong)time.Ticks;
        var text = time.Ticks < 0 ? "-P" : "P";
        var days = ticks / TimeSpan.TicksPerDay;

        if (days > 0 || ticks == 0)
        {
            if (ticks == 0)
                return "PT0S";

            text += days.ToString() + "D";
        }

        ticks %= TimeSpan.TicksPerDay;

        if (ticks == 0)
            return text;

        text += "T";

        if (ticks / TimeSpan.TicksPerHour is > 0 and var hours)
            text += hours.ToString() + "H";

        ticks %= TimeSpan.TicksPerHour;

        if (ticks / TimeSpan.TicksPerMinute is > 0 and var minutes)
            text += minutes.ToString() + "M";

        ticks %= TimeSpan.TicksPerMinute;

        if (ticks > 0)
        {
            text += (ticks / TimeSpan.TicksPerSecond).ToString();

            if (ticks % TimeSpan.TicksPerSecond is > 0 and var fraction)
                text += "." + fraction.ToString("D7").TrimEnd('0');

            text += "S";
        }

        return text;
    }

    public static bool ToBoolean(string s) => s.Trim().ToLowerInvariant() switch
    {
        "true" or "1" => true,
        "false" or "0" => false,
        _ => throw Invalid(s, "Boolean"),
    };

    const NumberStyles UnsignedStyles = NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;
    const NumberStyles IntegerStyles = UnsignedStyles | NumberStyles.AllowLeadingSign;
    const NumberStyles DecimalStyles = IntegerStyles | NumberStyles.AllowDecimalPoint;

    public static int ToInt32(string s) => int.Parse(s, IntegerStyles, CultureInfo.InvariantCulture);

    public static uint ToUInt32(string s) => uint.Parse(s, UnsignedStyles, CultureInfo.InvariantCulture);

    public static long ToInt64(string s) => long.Parse(s, IntegerStyles, CultureInfo.InvariantCulture);

    public static ulong ToUInt64(string s) => ulong.Parse(s, UnsignedStyles, CultureInfo.InvariantCulture);

    public static decimal ToDecimal(string s) => decimal.Parse(s, DecimalStyles, CultureInfo.InvariantCulture);

    public static double ToDouble(string s) => s.Trim() switch
    {
        "INF" => double.PositiveInfinity,
        "-INF" => double.NegativeInfinity,
        var number => double.Parse(number, DecimalStyles | NumberStyles.AllowExponent, CultureInfo.InvariantCulture),
    };

    public static float ToSingle(string s) => s.Trim() switch
    {
        "INF" => float.PositiveInfinity,
        "-INF" => float.NegativeInfinity,
        var number => float.Parse(number, DecimalStyles | NumberStyles.AllowExponent, CultureInfo.InvariantCulture),
    };

    public static Guid ToGuid(string s) => Guid.Parse(s.Trim());

    static FormatException Invalid(string s, string type) => new("'" + s + "' is not a valid " + type + " value.");

    // The date and time formats are parsed here because the parser for them is small, while the parser in .NET adds more than 200 KB.

    const string UseLocalTimeSwitch = "MicroXml.UseLocalTime";

    /// <summary>
    /// Gets a value indicating whether dates and times are converted to or interpreted in the local time zone, as in System.Xml.Linq.
    /// If <c>false</c>, UTC is used instead.
    /// </summary>
    /// <remarks>
    /// Set through the <c>MicroXml.UseLocalTime</c> runtime configuration switch (default <c>true</c>). When the switch is set to
    /// <c>false</c> in the project file with <c>Trim="true"</c>, the trimmer and the Native AOT compiler remove the reference to the time
    /// zone code of .NET, which is about 200 KB.
    /// </remarks>
    [FeatureSwitchDefinition(UseLocalTimeSwitch)]
    internal static bool UseLocalTime => !AppContext.TryGetSwitch(UseLocalTimeSwitch, out var enabled) || enabled;

    /// <summary>
    /// Parses a date with an optional time and time zone. As with <see cref="DateTimeKind"/>'s round-trip conversion, the result is UTC for
    /// <c>Z</c>, local time for other time zones, and unspecified without a time zone.
    /// </summary>
    public static DateTime ToDateTime(string s)
    {
        var ticks = ParseDateTime(s, "DateTime", out var offset);

        if (offset == null)
            return new DateTime(ticks, DateTimeKind.Unspecified);

        var utc = new DateTime(ToUtc(s, "DateTime", ticks, offset.Value), DateTimeKind.Utc);

        if (UseLocalTime && !s.AsSpan().TrimEnd().EndsWith("Z", StringComparison.Ordinal))
            return utc.ToLocalTime();

        return utc;
    }

    /// <summary>
    /// Parses a date with an optional time and time zone. Without a time zone, the local time zone is used.
    /// </summary>
    public static DateTimeOffset ToDateTimeOffset(string s)
    {
        var ticks = ParseDateTime(s, "DateTimeOffset", out var offset);

        if (UseLocalTime && offset == null)
            return new DateTimeOffset(new DateTime(ticks, DateTimeKind.Unspecified));

        ToUtc(s, "DateTimeOffset", ticks, offset ?? 0);

        return new DateTimeOffset(ticks, new TimeSpan(0, offset ?? 0, 0));
    }

    static long ToUtc(string s, string type, long ticks, int offset)
    {
        ticks -= offset * TimeSpan.TicksPerMinute;

        if (ticks < 0 || ticks > DateTime.MaxValue.Ticks)
            throw Invalid(s, type);

        return ticks;
    }

    /// <summary>
    /// Parses <c>yyyy-MM-dd[THH:mm[:ss[.fffffff]]][Z|(+|-)HH:mm]</c>. As in RFC 3339, a space is accepted instead of the T.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="type">The name of the type for error messages.</param>
    /// <param name="offset">The offset from UTC in minutes, or <c>null</c> if there is no time zone.</param>
    static long ParseDateTime(string text, string type, out int? offset)
    {
        var s = text.AsSpan().Trim();
        offset = null;

        if (!TryReadNumber(ref s, 4, out var year) || !TrySkip(ref s, '-') || !TryReadNumber(ref s, 2, out var month)
            || !TrySkip(ref s, '-') || !TryReadNumber(ref s, 2, out var day)
            || year < 1 || month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(year, month))
        {
            throw Invalid(text, type);
        }

        var ticks = new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Unspecified).Ticks;

        if (TrySkip(ref s, 'T') || TrySkip(ref s, ' '))
        {
            var second = 0;

            if (!TryReadNumber(ref s, 2, out var hour) || !TrySkip(ref s, ':') || !TryReadNumber(ref s, 2, out var minute)
                || (TrySkip(ref s, ':') && !TryReadNumber(ref s, 2, out second))
                || hour > 24 || minute > 59 || second > 59)
            {
                throw Invalid(text, type);
            }

            var fraction = 0L;

            if (TrySkip(ref s, '.') && !TryReadFraction(ref s, round: true, out fraction))
                throw Invalid(text, type);

            // 24:00:00 is the end of the day
            if (hour == 24 && (minute > 0 || second > 0 || fraction > 0))
                throw Invalid(text, type);

            ticks += hour * TimeSpan.TicksPerHour + minute * TimeSpan.TicksPerMinute + second * TimeSpan.TicksPerSecond + fraction;

            if (ticks > DateTime.MaxValue.Ticks)
                throw Invalid(text, type);
        }

        if (TrySkip(ref s, 'Z'))
        {
            offset = 0;
        }
        else if (!s.IsEmpty)
        {
            var sign = s[0] == '-' ? -1 : 1;

            if ((!TrySkip(ref s, '+') && !TrySkip(ref s, '-')) || !TryReadNumber(ref s, 2, out var hours)
                || (TrySkip(ref s, ':') && s.IsEmpty) || !TryReadNumber(ref s, 2, out var minutes) || minutes > 59 || hours * 60 + minutes > 14 * 60)
            {
                throw Invalid(text, type);
            }

            offset = sign * (hours * 60 + minutes);
        }

        return s.IsEmpty ? ticks : throw Invalid(text, type);
    }

    /// <summary>
    /// Parses a duration, e.g. <c>P1DT2H30M1.5S</c>. Years count as 365 days and months as 30 days.
    /// </summary>
    public static TimeSpan ToTimeSpan(string text)
    {
        var s = text.AsSpan().Trim();
        var negative = TrySkip(ref s, '-');
        var ticks = (Int128)0;

        if (!TrySkip(ref s, 'P') || s.IsEmpty)
            throw Invalid(text, "TimeSpan");

        // the units that are still allowed; they must be in this order
        var units = "YMDTHMS".AsSpan();

        while (!s.IsEmpty)
        {
            if (units.Contains('T') && TrySkip(ref s, 'T'))
            {
                units = "HMS";

                if (s.IsEmpty)
                    throw Invalid(text, "TimeSpan");
            }

            var number = 0L;
            var digits = 0;

            for (; digits < s.Length && digits < 18 && char.IsAsciiDigit(s[digits]); digits++)
                number = number * 10 + (s[digits] - '0');

            s = s[digits..];

            var fraction = 0L;
            var hasFraction = TrySkip(ref s, '.');

            if (digits == 0 || s.IsEmpty || (hasFraction && !TryReadFraction(ref s, round: false, out fraction)) || s.IsEmpty)
                throw Invalid(text, "TimeSpan");

            var isTime = !units.Contains('T');
            var unit = s[0];
            var index = unit == 'T' ? -1 : units.IndexOf(unit);

            // before the T, M is months
            if (index < 0 || (!isTime && index > units.IndexOf('T')) || (hasFraction && unit != 'S'))
                throw Invalid(text, "TimeSpan");

            ticks += fraction + number * (Int128)(unit switch
            {
                'Y' => 365 * TimeSpan.TicksPerDay,
                'M' when !isTime => 30 * TimeSpan.TicksPerDay,
                'D' => TimeSpan.TicksPerDay,
                'H' => TimeSpan.TicksPerHour,
                'M' => TimeSpan.TicksPerMinute,
                _ => TimeSpan.TicksPerSecond,
            });

            units = units[(index + 1)..];
            s = s[1..];

            if (units.IsEmpty && !s.IsEmpty)
                throw Invalid(text, "TimeSpan");
        }

        if (negative)
            ticks = -ticks;

        if (ticks < long.MinValue || ticks > long.MaxValue)
            throw new OverflowException("'" + text + "' is out of range for TimeSpan.");

        return new TimeSpan((long)ticks);
    }

    static bool TrySkip(ref ReadOnlySpan<char> s, char c)
    {
        if (s.IsEmpty || s[0] != c)
            return false;

        s = s[1..];

        return true;
    }

    static bool TryReadNumber(ref ReadOnlySpan<char> s, int length, out int number)
    {
        number = 0;

        if (s.Length < length)
            return false;

        foreach (var c in s[..length])
        {
            if (!char.IsAsciiDigit(c))
                return false;

            number = number * 10 + (c - '0');
        }

        s = s[length..];

        return true;
    }

    /// <summary>
    /// Reads the digits after a decimal point as ticks.
    /// </summary>
    static bool TryReadFraction(ref ReadOnlySpan<char> s, bool round, out long ticks)
    {
        ticks = 0;

        var i = 0;

        for (; i < s.Length && char.IsAsciiDigit(s[i]); i++)
        {
            if (i < 7)
                ticks = ticks * 10 + (s[i] - '0');
            else if (round && i == 7 && s[i] >= '5')
                ticks++;
        }

        for (var digits = i; digits < 7; digits++)
            ticks *= 10;

        s = s[i..];

        return i > 0;
    }
}
