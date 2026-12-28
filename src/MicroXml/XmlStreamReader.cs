using System;
using System.IO;
using System.Text;

namespace MicroXml;

/// <summary>
/// Decodes an XML document. The encoding is determined as described in appendix F of the XML specification: from the byte order mark or,
/// if there is none, from the encoding declaration. Invalid bytes cause a <see cref="DecoderFallbackException"/>.
/// </summary>
/// <remarks>
/// This is not based on <see cref="StreamReader"/> because that is larger and would replace invalid bytes silently.
/// </remarks>
internal sealed class XmlStreamReader : TextReader
{
    readonly Stream stream;
    readonly Decoder decoder;
    readonly byte[] bytes = new byte[4096];
    int position;
    int end;
    bool streamEnded;

    public XmlStreamReader(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        this.stream = stream;
        decoder = DetectEncoding().GetDecoder();
    }

    Encoding DetectEncoding()
    {
        // read until the end of the XML declaration
        while (!streamEnded && end < bytes.Length && (end < 4 || bytes.AsSpan(0, end).IndexOf((byte)'>') < 0))
            FillBytes();

        ReadOnlySpan<byte> start = bytes.AsSpan(0, end);

        if (start.StartsWith((ReadOnlySpan<byte>)[0xFE, 0xFF]))
            return GetUtf16(start[2..], bigEndian: true, markLength: 2);

        if (start.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xFE]))
            return GetUtf16(start[2..], bigEndian: false, markLength: 2);

        // UTF-16 without byte order mark
        if (start.StartsWith((ReadOnlySpan<byte>)[0, (byte)'<']))
            return GetUtf16(start, bigEndian: true, markLength: 0);

        if (start.StartsWith((ReadOnlySpan<byte>)[(byte)'<', 0]))
            return GetUtf16(start, bigEndian: false, markLength: 0);

        var hasMark = start.StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF]);

        if (hasMark)
        {
            position = 3;
            start = start[3..];
        }

        var name = GetDeclaredEncoding(start);

        if (name == null || name.Equals("utf-8", StringComparison.OrdinalIgnoreCase))
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        if (hasMark)
            throw Contradiction(name);

        return GetEncoding(name);
    }

    UnicodeEncoding GetUtf16(ReadOnlySpan<byte> start, bool bigEndian, int markLength)
    {
        position = markLength;

        // the declaration only contains ASCII characters, so every other byte is enough to read it
        Span<byte> ascii = stackalloc byte[Math.Min(start.Length / 2, 128)];

        for (int i = 0; i < ascii.Length; i++)
            ascii[i] = start[i * 2 + (bigEndian ? 1 : 0)];

        var name = GetDeclaredEncoding(ascii);

        if (name != null && !name.StartsWith("utf-16", StringComparison.OrdinalIgnoreCase)
            && !name.Equals("iso-10646-ucs-2", StringComparison.OrdinalIgnoreCase))
        {
            throw Contradiction(name);
        }

        return new UnicodeEncoding(bigEndian, byteOrderMark: false, throwOnInvalidBytes: true);
    }

    static XmlException Contradiction(string name) => new("The declared encoding '" + name + "' is not the encoding of the document.");

    static Encoding GetEncoding(string name)
    {
        Encoding encoding;

        try
        {
            encoding = Encoding.GetEncoding(name, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
        }
        catch (ArgumentException)
        {
            throw new XmlException("The encoding '" + name + "' is not supported.");
        }

        // the declaration was readable as ASCII, so it cannot be UTF-16 or UTF-32
        if (encoding is UnicodeEncoding or UTF32Encoding)
            throw Contradiction(name);

        return encoding;
    }

    /// <summary>
    /// Finds the encoding name in the XML declaration. The syntax of the declaration is checked later by <see cref="XmlReader"/>.
    /// </summary>
    static string? GetDeclaredEncoding(ReadOnlySpan<byte> start)
    {
        if (!start.StartsWith("<?xml"u8) || start.Length < 6 || !XmlChar.IsWhitespace((char)start[5]))
            return null;

        var length = start.IndexOf((byte)'>');

        if (length < 0)
            return null;

        var declaration = start[..length];
        var index = declaration.IndexOf("encoding"u8);

        if (index < 0)
            return null;

        declaration = declaration[(index + 8)..];
        index = declaration.IndexOfAny((byte)'"', (byte)'\'');

        if (index < 0)
            return null;

        var quote = declaration[index];
        declaration = declaration[(index + 1)..];
        index = declaration.IndexOf(quote);

        return index < 0 ? null : Encoding.ASCII.GetString(declaration[..index]);
    }

    void FillBytes()
    {
        var count = stream.Read(bytes, end, bytes.Length - end);
        end += count;
        streamEnded = count == 0;
    }

    public override int Read(char[] buffer, int index, int count)
    {
        while (true)
        {
            if (position == end && !streamEnded)
            {
                position = end = 0;
                FillBytes();
            }

            decoder.Convert(bytes, position, end - position, buffer, index, count, flush: streamEnded, out var bytesUsed, out var charsUsed, out _);
            position += bytesUsed;

            if (charsUsed > 0 || streamEnded)
                return charsUsed;
        }
    }
}
