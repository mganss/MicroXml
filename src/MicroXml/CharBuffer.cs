using System;

namespace MicroXml;

/// <summary>
/// A growing character buffer. This is a mutable struct: use it only as a field and pass it by reference.
/// </summary>
internal struct CharBuffer
{
    char[]? chars;

    public int Length;

    public readonly ReadOnlySpan<char> Span => chars.AsSpan(0, Length);

    public void Append(char c)
    {
        if (chars == null || Length == chars.Length)
            Grow(1);

        chars![Length++] = c;
    }

    public void Append(ReadOnlySpan<char> s)
    {
        if (chars == null || s.Length > chars.Length - Length)
            Grow(s.Length);

        s.CopyTo(chars.AsSpan(Length));
        Length += s.Length;
    }

    /// <summary>Removes the last character and returns it.</summary>
    public char Pop() => chars![--Length];

    /// <summary>Determines whether the last <paramref name="count"/> characters are <paramref name="c"/>.</summary>
    public readonly bool EndsWith(char c, int count)
    {
        if (Length < count)
            return false;

        for (int i = Length - count; i < Length; i++)
        {
            if (chars![i] != c)
                return false;
        }

        return true;
    }

    void Grow(int count)
    {
        var grown = new char[Math.Max(checked(Length + count), (int)Math.Min(Math.Max(Length * 2L, 64), Array.MaxLength))];
        Span.CopyTo(grown);
        chars = grown;
    }

    public override readonly string ToString() => Span.ToString();
}
