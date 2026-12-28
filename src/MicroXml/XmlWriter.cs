using System;
using System.IO;
using System.Text;

namespace MicroXml;

/// <summary>
/// Writes XML.
/// </summary>
/// <remarks>
/// Namespaces are declared automatically where necessary. To choose a prefix, write a namespace declaration as an attribute of the element:
/// <c>writer.WriteAttributeString(XNamespace.Xmlns + "atom", "http://www.w3.org/2005/Atom")</c>, or
/// <c>writer.WriteAttributeString("xmlns", "http://www.w3.org/2005/Atom")</c> for the default namespace.
/// Call <see cref="ToString"/> to get the XML text, or <see cref="Flush"/> if the writer was created for a <see cref="TextWriter"/>.
/// </remarks>
public sealed class XmlWriter
{
    struct Attribute
    {
        public XName Name;
        public string Value;
    }

    struct Element
    {
        public XName Name;
        public string Prefix;
        public int NamespaceCount;
        // whether the element contains text, so that its content must not be indented
        public bool IsMixed;
        public bool HasContent;
    }

    struct NamespaceDeclaration
    {
        public string Prefix;
        public string Uri;
    }

    const int FlushSize = 4096;

    readonly StringBuilder sb = new();
    readonly TextWriter? output;

    Element[] elements = new Element[8];
    int depth;
    bool hasContent;

    // The start tag is written when it is complete, because its attributes can declare namespaces.
    bool startTagOpen;
    Attribute[] attributes = new Attribute[8];
    int attributeCount;

    NamespaceDeclaration[] namespaces = new NamespaceDeclaration[8];
    int namespaceCount;

    /// <summary>
    /// Initializes a new instance of the <see cref="XmlWriter"/> class. Call <see cref="ToString"/> to get the XML text.
    /// </summary>
    public XmlWriter()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="XmlWriter"/> class that writes to a <see cref="TextWriter"/>.
    /// </summary>
    /// <param name="output">The writer to write to. It is not disposed. Call <see cref="Flush"/> after writing the document.</param>
    public XmlWriter(TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(output);
        this.output = output;
    }

    /// <summary>
    /// Gets a value indicating whether to write each element on a new line and to indent it by two spaces per level.
    /// The content of elements that contain text is not indented. The default is <c>false</c>.
    /// </summary>
    public bool Indent { get; init; }

    /// <summary>
    /// Writes an XML declaration.
    /// </summary>
    /// <param name="declaration">The declaration.</param>
    public void WriteDeclaration(XDeclaration declaration)
    {
        ArgumentNullException.ThrowIfNull(declaration);
        BeginNode();
        sb.Append(declaration.ToString());
    }

    /// <summary>
    /// Writes a document type declaration.
    /// </summary>
    /// <param name="name">The name of the root element.</param>
    /// <param name="publicId">The public identifier or <c>null</c>.</param>
    /// <param name="systemId">The system identifier or <c>null</c>.</param>
    /// <param name="internalSubset">The internal subset or <c>null</c>. It is written unchanged.</param>
    public void WriteDocType(string name, string? publicId, string? systemId, string? internalSubset)
    {
        ArgumentNullException.ThrowIfNull(name);
        BeginNode();
        sb.Append("<!DOCTYPE ").Append(name);

        if (publicId != null)
        {
            sb.Append(" PUBLIC \"").Append(publicId).Append('"');
            WriteIdentifier(systemId ?? "");
        }
        else if (systemId != null)
        {
            sb.Append(" SYSTEM");
            WriteIdentifier(systemId);
        }

        if (!string.IsNullOrEmpty(internalSubset))
            sb.Append(publicId == null && systemId == null ? " [" : "[").Append(internalSubset).Append(']');

        sb.Append('>');
    }

    void WriteIdentifier(string systemId)
    {
        var quote = systemId.Contains('"') ? '\'' : '"';
        sb.Append(' ').Append(quote).Append(systemId).Append(quote);
    }

    /// <summary>
    /// Writes the start of an element. Its attributes must be written next.
    /// </summary>
    /// <param name="name">The name of the element.</param>
    public void WriteStartElement(XName name)
    {
        ArgumentNullException.ThrowIfNull(name);
        BeginNode();

        if (depth == elements.Length)
            Array.Resize(ref elements, depth * 2);

        var isMixed = depth > 0 && elements[depth - 1].IsMixed;
        elements[depth++] = new Element { Name = name, Prefix = "", NamespaceCount = namespaceCount, IsMixed = isMixed };
        startTagOpen = true;
    }

    /// <summary>
    /// Writes an attribute of the current element.
    /// </summary>
    /// <param name="name">The name of the attribute.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="InvalidOperationException">The writer is not positioned directly after the start of an element or its attributes.</exception>
    public void WriteAttributeString(XName name, string? value)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (!startTagOpen)
            throw new InvalidOperationException("Attributes must be written directly after the start of an element.");

        for (int i = 0; i < attributeCount; i++)
        {
            if (attributes[i].Name == name)
                throw new InvalidOperationException("Duplicate attribute '" + name.LocalName + "'.");
        }

        AddAttribute(name, value ?? "");
    }

    internal void AddAttribute(XName name, string value)
    {
        if (attributeCount == attributes.Length)
            Array.Resize(ref attributes, attributeCount * 2);

        attributes[attributeCount++] = new Attribute { Name = name, Value = value };
    }

    /// <summary>
    /// Writes the end of the current element. An element without content is written as an empty element (<c>&lt;a /&gt;</c>).
    /// </summary>
    public void WriteEndElement()
    {
        if (startTagOpen)
        {
            CloseStartTag(" />");
            namespaceCount = elements[--depth].NamespaceCount;
            FlushIfLongerThan(FlushSize);
        }
        else
        {
            WriteFullEndElement();
        }
    }

    /// <summary>
    /// Writes the end tag of the current element, also if the element has no content (<c>&lt;a&gt;&lt;/a&gt;</c>).
    /// </summary>
    public void WriteFullEndElement()
    {
        if (depth == 0)
            throw new InvalidOperationException("There is no open element.");

        CloseStartTag(">");

        ref var element = ref elements[--depth];

        if (element.HasContent && !element.IsMixed)
            WriteNewLine();

        sb.Append("</");
        WriteName(element.Prefix, element.Name);
        sb.Append('>');
        namespaceCount = element.NamespaceCount;
        FlushIfLongerThan(FlushSize);
    }

    /// <summary>
    /// Writes an element that contains only text.
    /// </summary>
    /// <param name="name">The name of the element.</param>
    /// <param name="value">The text. If it is <c>null</c> or empty, an empty element is written.</param>
    public void WriteElementString(XName name, string? value)
    {
        WriteStartElement(name);

        if (!string.IsNullOrEmpty(value))
            WriteString(value);

        WriteEndElement();
    }

    /// <summary>
    /// Writes text. Special characters are escaped.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <exception cref="ArgumentException">The text contains characters that are not allowed in XML.</exception>
    public void WriteString(string? text)
    {
        BeginText();
        WriteEscaped(text, isAttribute: false);
    }

    /// <summary>
    /// Writes a CDATA section. If the text contains <c>]]&gt;</c>, it is split into several CDATA sections.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <exception cref="ArgumentException">The text contains characters that are not allowed in XML.</exception>
    public void WriteCData(string? text)
    {
        text ??= "";
        CheckCharacters(text);
        BeginText();
        sb.Append("<![CDATA[");
        WriteSeparated(text, "]]", '>', "]]><![CDATA[");
        sb.Append("]]>");
    }

    /// <summary>
    /// Writes a comment. Because comments cannot contain <c>--</c>, a space is inserted after a hyphen where necessary.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <exception cref="ArgumentException">The text contains characters that are not allowed in XML.</exception>
    public void WriteComment(string? text)
    {
        text ??= "";
        CheckCharacters(text);
        BeginNode();
        sb.Append("<!--");
        WriteSeparated(text, "-", '-', " ");
        sb.Append(text.EndsWith('-') ? " -->" : "-->");
    }

    /// <summary>
    /// Writes a processing instruction. If the data contains <c>?&gt;</c>, a space is inserted after the question mark.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="data">The data.</param>
    /// <exception cref="ArgumentException">The data contains characters that are not allowed in XML.</exception>
    public void WriteProcessingInstruction(string target, string? data)
    {
        ArgumentNullException.ThrowIfNull(target);
        data ??= "";
        CheckCharacters(data);
        BeginNode();
        sb.Append("<?").Append(target);

        if (data.Length > 0)
        {
            sb.Append(' ');
            WriteSeparated(data, "?", '>', " ");
        }

        sb.Append("?>");
    }

    /// <summary>
    /// Writes markup unchanged.
    /// </summary>
    /// <param name="xml">The markup.</param>
    public void WriteRaw(string? xml)
    {
        BeginText();
        sb.Append(xml);
    }

    /// <summary>
    /// Writes a node including its content.
    /// </summary>
    /// <param name="node">The node.</param>
    public void WriteNode(XNode node)
    {
        ArgumentNullException.ThrowIfNull(node);

        var current = node;

        while (true)
        {
            // XDocument and XElement
            if (current is XContainer container)
            {
                container.WriteStart(this);

                if (container.FirstNode is { } first)
                {
                    current = first;
                    continue;
                }

                container.WriteEnd(this);
            }
            else
            {
                current.WriteTo(this);
            }

            while (current != node && current.NextNode == null)
            {
                container = current.Parent ?? (XContainer)current.Document!;
                container.WriteEnd(this);
                current = container;
            }

            if (current == node)
                return;

            current = current.NextNode!;
        }
    }

    /// <summary>
    /// Writes all buffered text to the <see cref="TextWriter"/>. The <see cref="TextWriter"/> itself is not flushed.
    /// </summary>
    public void Flush()
    {
        CloseStartTag(">");
        FlushIfLongerThan(0);
    }

    void FlushIfLongerThan(int minimum)
    {
        if (output != null && sb.Length > minimum)
        {
            output.Write(sb.ToString());
            sb.Clear();
        }
    }

    /// <summary>
    /// Returns the XML text written so far (if the writer was created for a <see cref="TextWriter"/>, only the text that is still buffered).
    /// </summary>
    public override string ToString() => sb.ToString();

    /// <summary>Starts a node other than text.</summary>
    void BeginNode()
    {
        CloseStartTag(">");

        if (depth == 0)
        {
            if (hasContent && Indent)
                WriteNewLine();

            hasContent = true;
        }
        else
        {
            ref var parent = ref elements[depth - 1];

            if (!parent.IsMixed)
                WriteNewLine();

            parent.HasContent = true;
        }
    }

    void BeginText()
    {
        CloseStartTag(">");

        if (depth > 0)
            elements[depth - 1].IsMixed = true;
        else
            hasContent = false; // no line break directly after white space
    }

    void WriteNewLine()
    {
        if (Indent)
            sb.Append(Environment.NewLine).Append(' ', depth * 2);
    }

    void CloseStartTag(string end)
    {
        if (!startTagOpen)
            return;

        startTagOpen = false;

        ref var element = ref elements[depth - 1];

        for (int i = 0; i < attributeCount; i++)
        {
            ref var attribute = ref attributes[i];

            if (attribute.Name.Namespace == XNamespace.Xmlns)
                DeclareNamespace(attribute.Name.LocalName, attribute.Value);
            else if (IsDefaultNamespaceDeclaration(attribute.Name))
                DeclareNamespace("", attribute.Value);
        }

        var uri = element.Name.NamespaceName;
        var prefix = FindPrefix(uri, allowDefault: true);
        var declareDefault = prefix == null;

        if (declareDefault)
        {
            for (int i = element.NamespaceCount; i < namespaceCount; i++)
            {
                if (namespaces[i].Prefix.Length == 0)
                    throw new InvalidOperationException("The default namespace declared by the element '" + element.Name.LocalName + "' is not the namespace of the element.");
            }

            DeclareNamespace("", uri);
        }

        element.Prefix = prefix ?? "";
        sb.Append('<');
        WriteName(element.Prefix, element.Name);

        for (int i = 0; i < attributeCount; i++)
            WriteAttribute(attributes[i].Name, attributes[i].Value);

        if (declareDefault)
            WriteNamespaceDeclaration("", uri);

        sb.Append(end);
        attributeCount = 0;
    }

    static bool IsDefaultNamespaceDeclaration(XName name) => name.LocalName == "xmlns" && name.NamespaceName.Length == 0;

    void WriteAttribute(XName name, string value)
    {
        var uri = name.NamespaceName;
        string? prefix;

        if (uri.Length == 0)
            prefix = "";
        else if (uri == XNamespace.XmlnsUri)
            prefix = "xmlns";
        else
            prefix = FindPrefix(uri, allowDefault: false);

        var declarePrefix = prefix == null;

        if (prefix == null)
        {
            var number = 1;

            do prefix = "p" + (number++).ToString();
            while (FindNamespace(prefix) != null);

            DeclareNamespace(prefix, uri);
        }

        sb.Append(' ');
        WriteName(prefix, name);
        sb.Append("=\"");
        WriteEscaped(value, isAttribute: true);
        sb.Append('"');

        if (declarePrefix)
            WriteNamespaceDeclaration(prefix, uri);
    }

    void WriteNamespaceDeclaration(string prefix, string uri)
    {
        sb.Append(" xmlns");

        if (prefix.Length > 0)
            sb.Append(':').Append(prefix);

        sb.Append("=\"");
        WriteEscaped(uri, isAttribute: true);
        sb.Append('"');
    }

    void WriteName(string prefix, XName name)
    {
        if (prefix.Length > 0)
            sb.Append(prefix).Append(':');

        sb.Append(name.LocalName);
    }

    void DeclareNamespace(string prefix, string uri)
    {
        if (namespaceCount == namespaces.Length)
            Array.Resize(ref namespaces, namespaceCount * 2);

        namespaces[namespaceCount++] = new NamespaceDeclaration { Prefix = prefix, Uri = uri };
    }

    string? FindNamespace(string prefix)
    {
        for (int i = namespaceCount - 1; i >= 0; i--)
        {
            if (namespaces[i].Prefix == prefix)
                return namespaces[i].Uri;
        }

        return null;
    }

    string? FindPrefix(string uri, bool allowDefault)
    {
        if (uri.Length == 0)
            return string.IsNullOrEmpty(FindNamespace("")) ? "" : null;

        if (uri == XNamespace.XmlUri)
            return "xml";

        for (int i = namespaceCount - 1; i >= 0; i--)
        {
            // the prefix might have been redeclared for another namespace by an inner element
            var prefix = namespaces[i].Prefix;

            if (namespaces[i].Uri == uri && (allowDefault || prefix.Length > 0) && FindNamespace(prefix) == uri)
                return prefix;
        }

        return null;
    }

    /// <summary>
    /// Writes text and inserts <paramref name="separator"/> wherever <paramref name="start"/> is followed by <paramref name="end"/>.
    /// </summary>
    /// <remarks><see cref="string.Replace(string, string)"/> would add about 4 KB to the binary.</remarks>
    void WriteSeparated(string text, string start, char end, string separator)
    {
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == end && text.AsSpan(0, i).EndsWith(start))
                sb.Append(separator);

            sb.Append(text[i]);
        }
    }

    void WriteEscaped(string? text, bool isAttribute)
    {
        if (text == null)
            return;

        CheckCharacters(text);

        var start = 0;

        for (int i = 0; i < text.Length; i++)
        {
            var escaped = text[i] switch
            {
                '<' => "&lt;",
                '>' => "&gt;",
                '&' => "&amp;",
                '\r' => "&#xD;",
                '"' when isAttribute => "&quot;",
                '\n' when isAttribute => "&#xA;",
                '\t' when isAttribute => "&#x9;",
                _ => null,
            };

            if (escaped != null)
            {
                sb.Append(text, start, i - start).Append(escaped);
                start = i + 1;
            }
        }

        sb.Append(text, start, text.Length - start);
    }

    static void CheckCharacters(string text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            if (!XmlChar.IsStop(text[i]))
                continue;

            if (!char.IsHighSurrogate(text[i]) || i + 1 == text.Length || !char.IsLowSurrogate(text[i + 1]))
                throw new ArgumentException("The character 0x" + ((int)text[i]).ToString("X4") + " is not allowed in XML.");

            i++;
        }
    }
}
