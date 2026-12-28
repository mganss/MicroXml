using System;

namespace MicroXml;

/// <summary>
/// Character classes of XML 1.0 (fifth edition).
/// </summary>
internal static class XmlChar
{
    const byte NameStart = 1;
    const byte Name = 2;
    const byte TextStop = 4;
    const byte AttributeStop = 8;
    const byte Invalid = 16;

    // flags of the ASCII characters; the compiler stores this as static data, so there is no initialization code
    static ReadOnlySpan<byte> Ascii =>
    [
        28, 28, 28, 28, 28, 28, 28, 28, 28,  8,  8, 28, 28,  8, 28, 28,
        28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28,
         0,  0,  8,  0,  0,  0, 12,  8,  0,  0,  0,  0,  0,  2,  2,  0,
         2,  2,  2,  2,  2,  2,  2,  2,  2,  2,  3,  0, 12,  0,  4,  0,
         0,  3,  3,  3,  3,  3,  3,  3,  3,  3,  3,  3,  3,  3,  3,  3,
         3,  3,  3,  3,  3,  3,  3,  3,  3,  3,  3,  0,  0,  4,  0,  3,
         0,  3,  3,  3,  3,  3,  3,  3,  3,  3,  3,  3,  3,  3,  3,  3,
         3,  3,  3,  3,  3,  3,  3,  3,  3,  3,  3,  0,  0,  0,  0,  0,
    ];

    /// <summary>
    /// Determines whether a character can start a name. High surrogates of the allowed planes are accepted here,
    /// <see cref="HasValidSurrogates"/> checks that they are part of a pair.
    /// </summary>
    public static bool IsNameStart(char c)
    {
        if (c < 128)
            return (Ascii[c] & NameStart) != 0;

        return c switch
        {
            < '\u0300' => c >= '\u00C0' && c != '\u00D7' && c != '\u00F7',
            < '\u2000' => c >= '\u0370' && c != '\u037E',
            < '\u3001' => c is '\u200C' or '\u200D' or (>= '\u2070' and <= '\u218F') or (>= '\u2C00' and <= '\u2FEF'),
            _ => c is <= '\uDB7F' or (>= '\uF900' and <= '\uFDCF') or (>= '\uFDF0' and <= '\uFFFD'),
        };
    }

    /// <summary>
    /// Determines whether a character can be part of a name (except at its start).
    /// </summary>
    public static bool IsName(char c)
    {
        if (c < 128)
            return (Ascii[c] & Name) != 0;

        return IsNameStart(c)
            || c is '\u00B7' or (>= '\u0300' and <= '\u036F') or '\u203F' or '\u2040' or (>= '\uDC00' and <= '\uDFFF');
    }

    /// <summary>
    /// Determines whether a character needs special handling in character data: markup, <c>]</c> and <c>&gt;</c>
    /// (because of <c>]]&gt;</c>), surrogates, and invalid characters.
    /// </summary>
    public static bool IsTextStop(char c) => c < 128 ? (Ascii[c] & TextStop) != 0 : IsSurrogateOrInvalid(c);

    /// <summary>
    /// Determines whether a character needs special handling in attribute values.
    /// </summary>
    public static bool IsAttributeStop(char c) => c < 128 ? (Ascii[c] & AttributeStop) != 0 : IsSurrogateOrInvalid(c);

    /// <summary>
    /// Determines whether a character is a surrogate or not allowed in XML.
    /// </summary>
    public static bool IsStop(char c) => c < 128 ? (Ascii[c] & Invalid) != 0 : IsSurrogateOrInvalid(c);

    static bool IsSurrogateOrInvalid(char c) => c >= '\uD800' && c is <= '\uDFFF' or >= '\uFFFE';

    public static bool IsWhitespace(char c) => c is ' ' or '\t' or '\n' or '\r';

    public static bool IsWhitespace(ReadOnlySpan<char> s)
    {
        foreach (var c in s)
        {
            if (!IsWhitespace(c))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Determines whether each surrogate is part of a pair.
    /// </summary>
    public static bool HasValidSurrogates(ReadOnlySpan<char> s)
    {
        for (int i = 0; i < s.Length; i++)
        {
            if (char.IsSurrogate(s[i]) && (!char.IsHighSurrogate(s[i]) || ++i == s.Length || !char.IsLowSurrogate(s[i])))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Determines whether a string is a name without colons.
    /// </summary>
    public static bool IsNCName(ReadOnlySpan<char> s)
    {
        if (s.IsEmpty || !IsNameStart(s[0]))
            return false;

        foreach (var c in s)
        {
            if (c == ':' || !IsName(c))
                return false;
        }

        return HasValidSurrogates(s);
    }
}
