using System;
using System.IO;
using System.Text;

namespace MicroXml;

/// <summary>
/// An XML document.
/// </summary>
public class XDocument : XContainer
{
    /// <summary>Initializes a new instance of the <see cref="XDocument"/> class.</summary>
    public XDocument()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XDocument"/> class.</summary>
    /// <param name="content">The content, see <see cref="XContainer.Add(object?)"/>.</param>
    public XDocument(params object?[] content)
    {
        ArgumentNullException.ThrowIfNull(content);

        foreach (var item in content)
        {
            if (item is XDeclaration declaration)
                Declaration = declaration;
            else
                Add(item);
        }
    }

    /// <summary>Initializes a new instance of the <see cref="XDocument"/> class.</summary>
    /// <param name="declaration">The XML declaration.</param>
    /// <param name="content">The content, see <see cref="XContainer.Add(object?)"/>.</param>
    public XDocument(XDeclaration? declaration, params object?[] content) : this(content) => Declaration = declaration;

    /// <summary>Initializes a new instance of the <see cref="XDocument"/> class as a copy.</summary>
    /// <param name="other">The document to copy.</param>
    public XDocument(XDocument other)
    {
        ArgumentNullException.ThrowIfNull(other);
        Declaration = other.Declaration == null ? null : new XDeclaration(other.Declaration);
        CopyContent(other);
    }

    internal override XNode Clone() => new XDocument(this);

    /// <inheritdoc/>
    public override XmlNodeType NodeType => XmlNodeType.Document;

    /// <summary>Gets or sets the XML declaration.</summary>
    public XDeclaration? Declaration { get; set; }

    /// <summary>Gets the document type declaration, or <c>null</c> if there is none.</summary>
    public XDocumentType? DocumentType
    {
        get
        {
            for (var node = FirstNode; node != null; node = node.next)
            {
                if (node is XDocumentType documentType)
                    return documentType;
            }

            return null;
        }
    }

    /// <summary>Gets the root element, or <c>null</c> if there is none.</summary>
    public XElement? Root
    {
        get
        {
            for (var node = FirstNode; node != null; node = node.next)
            {
                if (node is XElement element)
                    return element;
            }

            return null;
        }
    }

    private protected override void CheckNode(XNode node, XNode? before)
    {
        switch (node)
        {
            case XDocument or XCData:
                throw new ArgumentException("A document or CDATA section cannot be added to a document.");

            case XText text:
                CheckText(text.Value);
                break;

            case XElement when Root != null:
                throw new InvalidOperationException("The document already has a root element.");

            case XDocumentType when DocumentType != null || (Root != null && !IsBeforeRoot(before)):
                throw new InvalidOperationException("The document already has a document type declaration or it would follow the root element.");
        }
    }

    static bool IsBeforeRoot(XNode? before)
    {
        for (var node = before; node != null; node = node.next)
        {
            if (node is XElement)
                return true;
        }

        return false;
    }

    static void CheckText(string text)
    {
        if (!XmlChar.IsWhitespace(text))
            throw new ArgumentException("Text cannot be added to a document.");
    }

    internal override void InsertText(string text, XNode? before)
    {
        CheckText(text);
        base.InsertText(text, before);
    }

    /// <summary>Parses XML.</summary>
    /// <param name="text">The XML text.</param>
    /// <exception cref="XmlException">The text is not well-formed.</exception>
    public static XDocument Parse(string text) => Parse(text, LoadOptions.None);

    /// <summary>Parses XML.</summary>
    /// <param name="text">The XML text.</param>
    /// <param name="options">Whether to keep white space.</param>
    /// <exception cref="XmlException">The text is not well-formed.</exception>
    public static XDocument Parse(string text, LoadOptions options)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Load(new XmlReader(text), options);
    }

    /// <summary>Loads XML from a file.</summary>
    /// <param name="path">The path of the file.</param>
    /// <param name="options">Whether to keep white space.</param>
    /// <exception cref="XmlException">The file is not well-formed.</exception>
    public static XDocument Load(string path, LoadOptions options = LoadOptions.None)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Load(stream, options);
    }

    /// <summary>Loads XML from a stream.</summary>
    /// <param name="stream">The stream. The encoding is determined from the byte order mark or the XML declaration.</param>
    /// <param name="options">Whether to keep white space.</param>
    /// <exception cref="XmlException">The input is not well-formed.</exception>
    public static XDocument Load(Stream stream, LoadOptions options = LoadOptions.None) => Load(new XmlReader(stream), options);

    /// <summary>Loads XML from a <see cref="TextReader"/>.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="options">Whether to keep white space.</param>
    /// <exception cref="XmlException">The input is not well-formed.</exception>
    public static XDocument Load(TextReader reader, LoadOptions options = LoadOptions.None) => Load(new XmlReader(reader), options);

    /// <summary>Loads XML from an <see cref="XmlReader"/>.</summary>
    /// <param name="reader">The reader. It is read to its end.</param>
    /// <param name="options">Whether to keep white space.</param>
    /// <exception cref="XmlException">The input is not well-formed.</exception>
    public static XDocument Load(XmlReader reader, LoadOptions options = LoadOptions.None)
    {
        ArgumentNullException.ThrowIfNull(reader);

        var document = new XDocument();

        if (reader.NodeType == XmlNodeType.None)
            reader.Read();

        document.ReadContent(reader, options);

        return document;
    }

    /// <summary>Writes the document to a file in UTF-8.</summary>
    /// <param name="path">The path of the file. An existing file is overwritten.</param>
    /// <param name="options">Whether to indent the XML.</param>
    public void Save(string path, SaveOptions options = SaveOptions.None) => Save(this, Declaration, path, options);

    /// <summary>Writes the document to a stream in UTF-8.</summary>
    /// <param name="stream">The stream. It is not disposed.</param>
    /// <param name="options">Whether to indent the XML.</param>
    public void Save(Stream stream, SaveOptions options = SaveOptions.None) => Save(this, Declaration, stream, options);

    /// <summary>
    /// Writes the document to a <see cref="TextWriter"/>. The XML declaration contains the encoding of the writer.
    /// </summary>
    /// <param name="writer">The writer. It is not disposed.</param>
    /// <param name="options">Whether to indent the XML.</param>
    public void Save(TextWriter writer, SaveOptions options = SaveOptions.None) => Save(this, Declaration, writer, options);

    internal static void Save(XNode node, XDeclaration? declaration, string path, SaveOptions options)
    {
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
        Save(node, declaration, stream, options);
    }

    internal static void Save(XNode node, XDeclaration? declaration, Stream stream, SaveOptions options)
    {
        using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), leaveOpen: true);
        Save(node, declaration, writer, options);
    }

    internal static void Save(XNode node, XDeclaration? declaration, TextWriter output, SaveOptions options)
    {
        ArgumentNullException.ThrowIfNull(output);

        var writer = new XmlWriter(output) { Indent = (options & SaveOptions.DisableFormatting) == 0 };
        writer.WriteDeclaration(new XDeclaration(declaration?.Version, output.Encoding.WebName, declaration?.Standalone));
        writer.WriteNode(node);
        writer.Flush();
    }

    internal override void WriteStart(XmlWriter writer)
    {
    }

    internal override void WriteEnd(XmlWriter writer)
    {
    }
}
