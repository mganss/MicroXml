using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace MicroXml;

/// <summary>
/// The type of a node.
/// </summary>
public enum XmlNodeType
{
    /// <summary>No node: nothing has been read yet or the end of the input was reached.</summary>
    None,
    /// <summary>An element (when reading: its start tag or empty-element tag).</summary>
    Element,
    /// <summary>An attribute.</summary>
    Attribute,
    /// <summary>Text.</summary>
    Text,
    /// <summary>A CDATA section.</summary>
    CDATA,
    /// <summary>A reference to an entity that is not part of the input and therefore cannot be expanded.</summary>
    EntityReference,
    /// <summary>A processing instruction.</summary>
    ProcessingInstruction,
    /// <summary>A comment.</summary>
    Comment,
    /// <summary>A document.</summary>
    Document,
    /// <summary>A document type declaration.</summary>
    DocumentType,
    /// <summary>Text that consists only of white space.</summary>
    Whitespace,
    /// <summary>Text that consists only of white space in the scope of <c>xml:space="preserve"</c>.</summary>
    SignificantWhitespace,
    /// <summary>The end tag of an element.</summary>
    EndElement,
    /// <summary>The XML declaration.</summary>
    XmlDeclaration,
}

/// <summary>
/// A forward-only reader over XML that follows XML 1.0 (fifth edition) and Namespaces in XML 1.0 strictly.
/// </summary>
/// <remarks>
/// Call <see cref="Read"/> to advance to the next node until it returns <c>false</c>. The properties of the reader then describe the
/// current node. The attributes of an element are available through <see cref="GetAttribute(string)"/>, or one after the other with
/// <see cref="MoveToNextAttribute"/>. An empty element (<c>&lt;a/&gt;</c>) has <see cref="IsEmptyElement"/> set and is not followed by
/// an <see cref="XmlNodeType.EndElement"/> node.
/// The input is read in chunks, so the whole input does not have to be in memory. It is not validated against a document type definition,
/// and external entities are never loaded.
/// All errors in the input are reported as <see cref="XmlException"/>.
/// </remarks>
public sealed partial class XmlReader
{
    enum State
    {
        Start,
        Prolog,
        AfterDocumentType,
        AfterRoot,
        End,
    }

    struct Element
    {
        public NameEntry Entry;
        public XName Name;
        public int NamespaceCount;
        public bool PreserveSpace;
    }

    struct Attribute
    {
        public NameEntry Entry;
        public XName Name;
        public string Value;
    }

    struct NamespaceDeclaration
    {
        public string Prefix;
        public XNamespace Namespace;
    }

    // an input that is suspended while the replacement text of an entity is being read
    struct Input
    {
        public char[] Buffer;
        public int Position;
        public int End;
        public Entity? Entity;
        public int Depth;
    }

    const int DefaultBufferSize = 4096;

    // The input is read into a fixed-size buffer. buffer[position..end) holds the available characters. The buffer is only refilled when
    // all of them have been consumed, so tokens that continue past its end are collected in name or value.
    // When an entity is referenced, its replacement text becomes the buffer until its end is reached (see PushEntity).
    readonly TextReader source;
    char[] buffer;
    int position;
    int end;
    bool sourceEnded;
    bool lastWasCarriageReturn;

    // suspended inputs; the first one is the document itself
    Input[] inputs = [];
    int inputCount;
    // the entity that is being read, and the number of open elements at its start
    Entity? entity;
    int entityDepth;
    long charactersFromEntities;

    // position of the start of the buffer in the document
    int bufferLine = 1;
    int bufferColumn = 1;

    readonly NameTable names = new();
    CharBuffer name;
    CharBuffer value;
    string? valueString;

    State state;
    bool standalone;
    NameEntry? unresolvedEntity;

    Element[] elements = new Element[8];
    int depth;
    // true after an end tag or an empty element, i.e. the current element is closed by the next call to Read
    bool closeElement;
    int elementNumber;

    Attribute[] attributes = new Attribute[8];
    int attributeCount;
    int attributeIndex = -1;

    NamespaceDeclaration[] namespaces = new NamespaceDeclaration[8];
    int namespaceCount;

    NameEntry? nodeEntry;
    XName? nodeName;

    /// <summary>
    /// Initializes a new instance of the <see cref="XmlReader"/> class.
    /// </summary>
    /// <param name="xml">The XML text to read. An encoding in the XML declaration is ignored.</param>
    public XmlReader(string xml) : this(new StringReader(xml), Math.Clamp(xml.Length, 1, DefaultBufferSize))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="XmlReader"/> class that reads from a <see cref="TextReader"/>.
    /// </summary>
    /// <param name="reader">The reader to read the XML text from. It is not disposed. An encoding in the XML declaration is ignored.</param>
    public XmlReader(TextReader reader) : this(reader, DefaultBufferSize)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="XmlReader"/> class that reads from a <see cref="TextReader"/>.
    /// </summary>
    /// <param name="reader">The reader to read the XML text from. It is not disposed. An encoding in the XML declaration is ignored.</param>
    /// <param name="bufferSize">The number of characters to read at a time. Values (e.g. long text) may be longer than the buffer.</param>
    public XmlReader(TextReader reader, int bufferSize)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentOutOfRangeException.ThrowIfLessThan(bufferSize, 1);
        source = reader;
        buffer = new char[bufferSize];
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="XmlReader"/> class that reads from a <see cref="Stream"/>.
    /// The encoding is determined from the byte order mark or the XML declaration. The default is UTF-8.
    /// </summary>
    /// <param name="stream">The stream to read from. It is not disposed.</param>
    /// <exception cref="XmlException">The encoding is not supported or the XML declaration contradicts the actual encoding.</exception>
    public XmlReader(Stream stream) : this(new XmlStreamReader(stream))
    {
    }

    /// <summary>
    /// Gets a value indicating whether a document type declaration is an error.
    /// The default is <c>false</c>: the internal subset of the document type definition is read to expand the entities and to add the default
    /// attribute values that it declares.
    /// </summary>
    public bool ProhibitDtd { get; init; }

    /// <summary>
    /// Gets the maximum number of characters that may result from expanding entities, or 0 for no limit. The default is 10,000,000.
    /// The limit protects against documents that are small but contain nested entities which expand to a huge document.
    /// </summary>
    public long MaxCharactersFromEntities { get; init; } = 10_000_000;

    /// <summary>
    /// Gets a value indicating whether names are processed according to Namespaces in XML. The default is <c>true</c>.
    /// If <c>false</c>, colons have no special meaning and <see cref="LocalName"/> is the same as <see cref="Name"/>.
    /// </summary>
    public bool Namespaces { get; init; } = true;

    /// <summary>Gets the type of the current node.</summary>
    public XmlNodeType NodeType => attributeIndex >= 0 ? XmlNodeType.Attribute : nodeType;
    XmlNodeType nodeType;

    /// <summary>
    /// Gets the name of the current node including its prefix: the name of an element or attribute, the target of a processing instruction,
    /// the name of an entity, or the name of the root element for a document type declaration. It is empty for other nodes.
    /// </summary>
    public string Name => Entry?.Name ?? "";

    /// <summary>Gets the local name of the current node, i.e. <see cref="Name"/> without the prefix.</summary>
    public string LocalName => ExpandedName?.LocalName ?? Name;

    /// <summary>Gets the namespace prefix of the current element or attribute, or an empty string if it has none.</summary>
    public string Prefix => Namespaces ? Entry?.Prefix ?? "" : "";

    /// <summary>Gets the namespace URI of the current element or attribute, or an empty string if it is not in a namespace.</summary>
    public string NamespaceURI => ExpandedName?.NamespaceName ?? "";

    /// <summary>Gets the expanded name of the current element or attribute, or <c>null</c> for other nodes.</summary>
    public XName? ExpandedName => attributeIndex >= 0 ? attributes[attributeIndex].Name : nodeName;

    NameEntry? Entry => attributeIndex >= 0 ? attributes[attributeIndex].Entry : nodeEntry;

    /// <summary>
    /// Gets the value of the current node: the value of an attribute, the content of a text node, CDATA section, comment, or processing
    /// instruction, or the internal subset of a document type declaration. It is empty for other nodes.
    /// </summary>
    public string Value => attributeIndex >= 0 ? attributes[attributeIndex].Value : valueString ??= value.ToString();

    /// <summary>
    /// Gets the same as <see cref="Value"/> without allocating a string. The span is only valid until the next call to a method of the reader.
    /// </summary>
    public ReadOnlySpan<char> ValueSpan => attributeIndex >= 0 ? attributes[attributeIndex].Value : value.Span;

    /// <summary>Gets the number of elements that contain the current node. Attributes are one level deeper than their element.</summary>
    public int Depth => depth - (nodeType is XmlNodeType.Element or XmlNodeType.EndElement ? 1 : 0) + (attributeIndex >= 0 ? 1 : 0);

    /// <summary>Gets a value indicating whether the current node is an empty element (<c>&lt;a/&gt;</c>).</summary>
    public bool IsEmptyElement => closeElement && NodeType == XmlNodeType.Element;

    /// <summary>Gets a value indicating whether the end of the input was reached.</summary>
    public bool EOF => state == State.End;

    /// <summary>
    /// Gets the line number up to which the input has been read, starting at 1. While an entity is being expanded, this is the position after
    /// the entity reference.
    /// </summary>
    public int LineNumber
    {
        get
        {
            GetPosition(out var line, out _);
            return line;
        }
    }

    /// <summary>Gets the position in the line up to which the input has been read, starting at 1.</summary>
    public int LinePosition
    {
        get
        {
            GetPosition(out _, out var column);
            return column;
        }
    }

    /// <summary>
    /// Gets the number of attributes of the current element, including default values from the document type definition and namespace
    /// declarations. The parts of an XML declaration and the identifiers of a document type declaration (<c>PUBLIC</c>, <c>SYSTEM</c>)
    /// are also available as attributes.
    /// </summary>
    public int AttributeCount => attributeCount;

    /// <summary>Gets the value of an attribute of the current element, or <c>null</c> if there is no such attribute.</summary>
    /// <param name="name">The name of the attribute including its prefix.</param>
    public string? GetAttribute(string name)
    {
        for (int i = 0; i < attributeCount; i++)
        {
            if (attributes[i].Entry.Name == name)
                return attributes[i].Value;
        }

        return null;
    }

    /// <summary>Gets the value of an attribute of the current element, or <c>null</c> if there is no such attribute.</summary>
    /// <param name="localName">The local name of the attribute.</param>
    /// <param name="namespaceURI">The namespace URI of the attribute.</param>
    public string? GetAttribute(string localName, string? namespaceURI)
    {
        for (int i = 0; i < attributeCount; i++)
        {
            var attributeName = attributes[i].Name;

            if (attributeName.LocalName == localName && attributeName.NamespaceName == (namespaceURI ?? ""))
                return attributes[i].Value;
        }

        return null;
    }

    /// <summary>Moves to the first attribute of the current element.</summary>
    /// <returns><c>true</c> if the element has attributes; otherwise, <c>false</c> (the position does not change).</returns>
    public bool MoveToFirstAttribute()
    {
        if (attributeCount == 0)
            return false;

        attributeIndex = 0;

        return true;
    }

    /// <summary>Moves to the next attribute, or to the first one if the current node is an element.</summary>
    /// <returns><c>true</c> if there is another attribute; otherwise, <c>false</c> (the position does not change).</returns>
    public bool MoveToNextAttribute()
    {
        if (attributeIndex + 1 >= attributeCount)
            return false;

        attributeIndex++;

        return true;
    }

    /// <summary>Moves from an attribute back to the element that contains it.</summary>
    /// <returns><c>true</c> if the current node was an attribute; otherwise, <c>false</c>.</returns>
    public bool MoveToElement()
    {
        if (attributeIndex < 0)
            return false;

        attributeIndex = -1;

        return true;
    }

    /// <summary>
    /// Gets the namespace URI for a prefix at the current position, or <c>null</c> if the prefix is not declared.
    /// </summary>
    /// <param name="prefix">The prefix, or an empty string for the default namespace.</param>
    public string? LookupNamespace(string prefix)
    {
        ArgumentNullException.ThrowIfNull(prefix);
        return FindNamespace(prefix)?.NamespaceName;
    }

    /// <summary>
    /// Reads the next node.
    /// </summary>
    /// <returns><c>true</c> if a node was read; <c>false</c> at the end of the input.</returns>
    /// <exception cref="XmlException">The input is not well-formed.</exception>
    public bool Read()
    {
        attributeIndex = -1;
        attributeCount = 0;
        nodeEntry = null;
        nodeName = null;
        value.Length = 0;
        valueString = null;

        if (closeElement)
        {
            closeElement = false;
            namespaceCount = elements[--depth].NamespaceCount;
        }

        if (state == State.End)
        {
            nodeType = XmlNodeType.None;
            return false;
        }

        if (depth > 0)
        {
            ReadContent();
            return true;
        }

        // some editors keep the byte order mark when converting a file to a string
        if (state == State.Start && Peek() == '\uFEFF')
            position++;

        var c = Peek();

        if (c < 0)
        {
            if (state != State.AfterRoot)
                throw Error("The root element is missing.");

            state = State.End;
            nodeType = XmlNodeType.None;

            return false;
        }

        if (c == '<')
        {
            position++;
            ReadMarkup();
        }
        else if (XmlChar.IsWhitespace((char)c))
        {
            do
            {
                value.Append((char)c);
                position++;
                c = Peek();
            }
            while (c >= 0 && XmlChar.IsWhitespace((char)c));

            nodeType = XmlNodeType.Whitespace;
        }
        else
        {
            throw Error("Text is not allowed outside of the root element.");
        }

        if (state == State.Start)
            state = State.Prolog;

        return true;
    }

    /// <summary>
    /// Skips the current element including its content, so that the reader is positioned on the node after it.
    /// For other nodes, this is the same as <see cref="Read"/>.
    /// </summary>
    public void Skip()
    {
        MoveToElement();

        if (nodeType == XmlNodeType.Element && !closeElement)
        {
            var elementDepth = depth;

            do Read();
            while (nodeType != XmlNodeType.EndElement || depth != elementDepth);
        }

        Read();
    }

    /// <summary>
    /// Skips XML declarations, document type declarations, comments, processing instructions, and white space until a node with content
    /// (an element, an end tag, text that is not white space, a CDATA section, or an entity reference) or the end of the input is reached.
    /// If the current node is an attribute, moves to its element.
    /// </summary>
    /// <returns>The type of the node that was found.</returns>
    public XmlNodeType MoveToContent()
    {
        MoveToElement();

        while (state != State.End && nodeType is not (XmlNodeType.Element or XmlNodeType.EndElement or XmlNodeType.Text
            or XmlNodeType.CDATA or XmlNodeType.EntityReference))
        {
            Read();
        }

        return nodeType;
    }

    /// <summary>
    /// Reads until an element with the given name is found.
    /// </summary>
    /// <param name="name">The name of the element.</param>
    /// <returns><c>true</c> if an element was found; <c>false</c> if the end of the input was reached.</returns>
    public bool ReadToFollowing(XName name)
    {
        ArgumentNullException.ThrowIfNull(name);

        while (Read())
        {
            if (nodeType == XmlNodeType.Element && nodeName == name)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Reads until a descendant of the current element with the given name is found.
    /// </summary>
    /// <param name="name">The name of the element.</param>
    /// <returns><c>true</c> if an element was found; <c>false</c> if the end tag of the current element was reached.</returns>
    public bool ReadToDescendant(XName name)
    {
        ArgumentNullException.ThrowIfNull(name);
        MoveToElement();

        if (nodeType != XmlNodeType.Element)
            return nodeType == XmlNodeType.None && ReadToFollowing(name);

        if (closeElement)
            return false;

        var elementDepth = depth;

        while (Read())
        {
            if (nodeType == XmlNodeType.Element && nodeName == name)
                return true;

            if (nodeType == XmlNodeType.EndElement && depth == elementDepth)
                return false;
        }

        return false;
    }

    /// <summary>
    /// Reads until a following sibling of the current node with the given name is found.
    /// </summary>
    /// <param name="name">The name of the element.</param>
    /// <returns><c>true</c> if an element was found; <c>false</c> if the end tag of the parent element or the end of the input was reached.</returns>
    public bool ReadToNextSibling(XName name)
    {
        ArgumentNullException.ThrowIfNull(name);

        for (Skip(); state != State.End && nodeType != XmlNodeType.EndElement; Skip())
        {
            if (nodeType == XmlNodeType.Element && nodeName == name)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Reads the text content of the current element, which must not contain other elements, and moves to the node after its end tag.
    /// </summary>
    /// <exception cref="XmlException">The element contains another element.</exception>
    /// <exception cref="InvalidOperationException">The current node is not an element.</exception>
    public string ReadElementContentAsString()
    {
        MoveToElement();

        if (nodeType != XmlNodeType.Element)
            throw new InvalidOperationException("The current node is not an element.");

        var content = "";
        StringBuilder? builder = null;

        if (!closeElement)
        {
            while (Read() && nodeType != XmlNodeType.EndElement)
            {
                switch (nodeType)
                {
                    case XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace:
                        if (content.Length == 0)
                            content = Value;
                        else
                            (builder ??= new StringBuilder(content)).Append(value.Span);
                        break;
                    case XmlNodeType.Element:
                        throw Error("Expected text but found element '" + Name + "'.");
                }
            }
        }

        Read();

        return builder?.ToString() ?? content;
    }

    // Everything below consumes characters. Methods are called after the characters that identify a construct (e.g. "<!--") were consumed.

    void ReadContent()
    {
        if (unresolvedEntity != null)
        {
            nodeEntry = unresolvedEntity;
            unresolvedEntity = null;
            nodeType = XmlNodeType.EntityReference;
            return;
        }

        var whitespace = true;
        var brackets = 0; // number of ] directly before the current position

        while (true)
        {
            if (position == end && !Fill())
            {
                if (inputCount == 0)
                    throw Error("Unexpected end of input, element '" + elements[depth - 1].Entry.Name + "' is not closed.");

                if (depth != entityDepth)
                    throw Error("Element '" + elements[depth - 1].Entry.Name + "' is not closed in the entity that contains its start tag.");

                PopEntity();
                brackets = 0;
                continue;
            }

            var chars = buffer.AsSpan(position, end - position);
            var i = 0;

            if (whitespace)
            {
                while (i < chars.Length && XmlChar.IsWhitespace(chars[i]))
                    i++;

                whitespace = i == chars.Length || chars[i] is '<' or '&';
            }

            while (i < chars.Length && !XmlChar.IsTextStop(chars[i]))
                i++;

            if (i > 0)
            {
                value.Append(chars[..i]);
                position += i;
                brackets = 0;

                if (i == chars.Length)
                    continue;
            }

            switch (chars[i])
            {
                case '<':
                    if (value.Length > 0)
                    {
                        SetText(whitespace);
                        return;
                    }

                    position++;
                    ReadMarkup();
                    return;

                case '&':
                    position++;
                    brackets = 0;

                    if (Peek() == '#')
                    {
                        position++;
                        var start = value.Length;
                        ReadCharacterReference();
                        whitespace &= XmlChar.IsWhitespace(value.Span[start..]);
                        break;
                    }

                    var entry = ReadEntityName();

                    if (AppendPredefinedEntity(entry.Name))
                    {
                        whitespace = false;
                    }
                    else if (!TryPushEntity(entry))
                    {
                        if (value.Length > 0)
                        {
                            unresolvedEntity = entry;
                            SetText(whitespace);
                        }
                        else
                        {
                            nodeEntry = entry;
                            nodeType = XmlNodeType.EntityReference;
                        }

                        return;
                    }

                    break;

                case ']':
                    position++;
                    brackets++;
                    value.Append(']');
                    break;

                case '>':
                    if (brackets >= 2)
                        throw Error("']]>' is not allowed in text.");

                    position++;
                    brackets = 0;
                    value.Append('>');
                    break;

                default:
                    AppendSurrogatePair();
                    brackets = 0;
                    break;
            }
        }
    }

    void SetText(bool whitespace)
    {
        if (!whitespace)
            nodeType = XmlNodeType.Text;
        else
            nodeType = elements[depth - 1].PreserveSpace ? XmlNodeType.SignificantWhitespace : XmlNodeType.Whitespace;
    }

    void ReadMarkup()
    {
        switch (Peek())
        {
            case '/':
                position++;
                ReadEndTag();
                break;

            case '?':
                position++;
                ReadProcessingInstruction(allowDeclaration: state == State.Start);
                break;

            case '!':
                position++;

                switch (Next())
                {
                    case '-':
                        Expect('-');
                        ReadUntil('-');
                        nodeType = XmlNodeType.Comment;
                        break;

                    case '[' when depth > 0:
                        Expect("CDATA[");
                        ReadUntil(']');
                        nodeType = XmlNodeType.CDATA;
                        break;

                    case 'D' when state < State.AfterDocumentType:
                        Expect("OCTYPE");

                        if (!SupportDtd || ProhibitDtd)
                            throw Error("Document type declarations are not allowed.");

                        ReadDocumentType();
                        break;

                    default:
                        throw Error("Unexpected markup.");
                }

                break;

            default:
                ReadStartTag();
                break;
        }
    }

    void ReadStartTag()
    {
        if (depth == 0)
        {
            if (state == State.AfterRoot)
                throw Error("There is more than one root element.");

            state = State.AfterRoot;
        }

        var entry = ReadName();
        var firstNamespace = namespaceCount;
        var attributeList = entry.AttributeList;

        elementNumber++;

        if (attributeList != null)
        {
            foreach (var definition in attributeList.Definitions)
                definition.Entry.AttributeDefinition = definition;
        }

        while (true)
        {
            var separated = SkipWhitespace();
            var c = Next();

            if (c == '>')
                break;

            if (c == '/')
            {
                Expect('>');
                closeElement = true;
                break;
            }

            if (!separated)
                throw Error("Expected white space, '/>', or '>'.");

            position--;

            var attribute = ReadName();

            if (attribute.Stamp == elementNumber)
                throw DuplicateAttribute(attribute);

            attribute.Stamp = elementNumber;
            SkipWhitespace();
            Expect('=');
            SkipWhitespace();
            AddAttribute(attribute, ReadAttributeValue(attribute.AttributeDefinition is { IsTokenized: true }));
        }

        if (attributeList != null)
        {
            foreach (var definition in attributeList.Definitions)
            {
                definition.Entry.AttributeDefinition = null;

                if (definition.DefaultValue != null && definition.Entry.Stamp != elementNumber)
                    AddAttribute(definition.Entry, definition.DefaultValue);
            }
        }

        if (Namespaces)
            ResolveNames(entry);
        else
            nodeName = new XName(XNamespace.None, entry.Name);

        var preserveSpace = depth > 0 && elements[depth - 1].PreserveSpace;

        if (GetAttribute("xml:space") is { } space)
            preserveSpace = space == "preserve";

        if (depth == elements.Length)
            Array.Resize(ref elements, depth * 2);

        elements[depth++] = new Element { Entry = entry, Name = nodeName!, NamespaceCount = firstNamespace, PreserveSpace = preserveSpace };
        nodeEntry = entry;
        nodeType = XmlNodeType.Element;
    }

    void AddAttribute(NameEntry entry, string value)
    {
        if (attributeCount == attributes.Length)
            Array.Resize(ref attributes, attributeCount * 2);

        // the namespace is set later because it can be declared after the attribute
        attributes[attributeCount++] = new Attribute { Entry = entry, Name = Namespaces ? null! : new XName(XNamespace.None, entry.Name), Value = value };
    }

    void ResolveNames(NameEntry element)
    {
        var prefixed = 0;

        for (int i = 0; i < attributeCount; i++)
        {
            ref var attribute = ref attributes[i];

            if (attribute.Entry.Name == "xmlns")
            {
                DeclareNamespace("", attribute.Value);
                attribute.Name = attribute.Entry.GetExpandedName(XNamespace.None);
            }
            else if (attribute.Entry.Prefix == "xmlns")
            {
                DeclareNamespace(attribute.Entry.LocalName, attribute.Value);
                attribute.Name = GetExpandedName(attribute.Entry, XNamespace.Xmlns);
            }
        }

        for (int i = 0; i < attributeCount; i++)
        {
            ref var attribute = ref attributes[i];

            if (attribute.Name is not null)
                continue;

            if (attribute.Entry.HasColon)
                prefixed++;

            attribute.Name = GetExpandedName(attribute.Entry, attribute.Entry.HasColon ? ResolvePrefix(attribute.Entry) : XNamespace.None);
        }

        // attributes with different prefixes can have the same expanded name
        if (prefixed > 1)
            CheckDuplicateNames();

        if (element.Prefix == "xmlns")
            throw Error("The prefix 'xmlns' is not allowed for elements.");

        nodeName = GetExpandedName(element, ResolvePrefix(element));
    }

    void CheckDuplicateNames()
    {
        var seen = new Dictionary<XName, XName>();

        for (int i = 0; i < attributeCount; i++)
        {
            if (attributes[i].Entry.HasColon && !seen.TryAdd(attributes[i].Name, attributes[i].Name))
                throw DuplicateAttribute(attributes[i].Entry);
        }
    }

    XmlException DuplicateAttribute(NameEntry attribute) => Error("Duplicate attribute '" + attribute.Name + "'.");

    XName GetExpandedName(NameEntry entry, XNamespace ns)
    {
        if (!entry.IsQName)
            throw Error("'" + entry.Name + "' is not a valid qualified name.");

        return entry.GetExpandedName(ns);
    }

    XNamespace ResolvePrefix(NameEntry entry) =>
        FindNamespace(entry.Prefix) ?? throw Error("The prefix '" + entry.Prefix + "' is not declared.");

    XNamespace? FindNamespace(string prefix)
    {
        for (int i = namespaceCount - 1; i >= 0; i--)
        {
            if (namespaces[i].Prefix == prefix)
                return namespaces[i].Namespace;
        }

        return prefix switch
        {
            "" => XNamespace.None,
            "xml" => XNamespace.Xml,
            "xmlns" => XNamespace.Xmlns,
            _ => null,
        };
    }

    void DeclareNamespace(string prefix, string uri)
    {
        if (prefix == "xmlns" || uri == XNamespace.XmlnsUri || (prefix == "xml") != (uri == XNamespace.XmlUri)
            || (prefix.Length > 0 && uri.Length == 0))
        {
            throw Error("The namespace '" + uri + "' cannot be declared for the prefix '" + prefix + "'.");
        }

        if (namespaceCount == namespaces.Length)
            Array.Resize(ref namespaces, namespaceCount * 2);

        namespaces[namespaceCount++] = new NamespaceDeclaration { Prefix = prefix, Namespace = XNamespace.Get(uri) };
    }

    void ReadEndTag()
    {
        if (depth == 0 || (inputCount > 0 && depth == entityDepth))
            throw Error("Unexpected end tag.");

        var entry = ReadName();
        ref var element = ref elements[depth - 1];

        if (entry != element.Entry)
            throw Error("The end tag '" + entry.Name + "' does not match the start tag '" + element.Entry.Name + "'.");

        SkipWhitespace();
        Expect('>');
        nodeEntry = entry;
        nodeName = element.Name;
        nodeType = XmlNodeType.EndElement;
        closeElement = true;
    }

    void ReadProcessingInstruction(bool allowDeclaration)
    {
        var target = ReadName();

        if (target.Name.Equals("xml", StringComparison.OrdinalIgnoreCase))
        {
            if (!allowDeclaration || target.Name != "xml")
                throw Error("The XML declaration is only allowed at the start of the document.");

            nodeEntry = target;
            ReadXmlDeclaration();
            return;
        }

        CheckNoColon(target);

        if (SkipWhitespace())
            ReadUntil('?');
        else
            Expect("?>");

        nodeEntry = target;
        nodeType = XmlNodeType.ProcessingInstruction;
    }

    void ReadXmlDeclaration()
    {
        RequireWhitespace();

        var version = ReadDeclarationPart("version");

        if (!IsSupportedVersion(version))
            throw Error("Unsupported XML version.");

        var separated = SkipWhitespace();

        if (separated && Peek() == 'e')
        {
            if (!IsEncodingName(ReadDeclarationPart("encoding")))
                throw Error("Invalid encoding name.");

            separated = SkipWhitespace();
        }

        if (separated && Peek() == 's')
        {
            var s = ReadDeclarationPart("standalone");

            if (s is not ("yes" or "no"))
                throw Error("Expected 'yes' or 'no'.");

            standalone = s == "yes";
            SkipWhitespace();
        }

        Expect("?>");
        nodeType = XmlNodeType.XmlDeclaration;
    }

    // The fifth edition of XML 1.0 requires that all versions 1.x are accepted.
    static bool IsSupportedVersion(string s)
    {
        for (int i = 2; i < s.Length; i++)
        {
            if (!char.IsAsciiDigit(s[i]))
                return false;
        }

        return s.Length > 2 && s[0] == '1' && s[1] == '.';
    }

    static bool IsEncodingName(string s)
    {
        foreach (var c in s)
        {
            if (!char.IsAsciiLetterOrDigit(c) && c is not ('.' or '_' or '-'))
                return false;
        }

        return s.Length > 0 && char.IsAsciiLetter(s[0]);
    }

    string ReadDeclarationPart(string partName)
    {
        Expect(partName);
        SkipWhitespace();
        Expect('=');
        SkipWhitespace();

        var part = ReadLiteral();
        AddAttribute(names.Get(partName)!, part);
        attributes[attributeCount - 1].Name = new XName(XNamespace.None, partName);

        return part;
    }

    /// <summary>
    /// Reads a quoted string without references.
    /// </summary>
    string ReadLiteral()
    {
        var quote = ReadQuote();
        value.Length = 0;

        while (true)
        {
            var c = Next();

            if (c == quote)
                break;

            AppendCharacter(c);
        }

        var literal = value.ToString();
        value.Length = 0;

        return literal;
    }

    char ReadQuote()
    {
        var quote = Next();

        if (quote is not ('"' or '\''))
            throw Error("Expected a quoted string.");

        return quote;
    }

    /// <summary>
    /// Reads an attribute value including the quotes, expands references and normalizes white space.
    /// </summary>
    /// <param name="tokenized">Whether the attribute is declared with a type other than CDATA.</param>
    string ReadAttributeValue(bool tokenized)
    {
        var quote = ReadQuote();
        var firstInput = inputCount;
        value.Length = 0;

        while (true)
        {
            if (position == end && !Fill())
            {
                if (inputCount == firstInput)
                    throw UnexpectedEnd();

                PopEntity();
                continue;
            }

            var chars = buffer.AsSpan(position, end - position);
            var i = 0;

            while (i < chars.Length && !XmlChar.IsAttributeStop(chars[i]))
                i++;

            position += i;

            // fast path: the whole value is in the buffer and nothing has to be replaced
            if (i < chars.Length && chars[i] == quote && value.Length == 0 && inputCount == firstInput)
            {
                position++;
                return Normalize(chars[..i], tokenized);
            }

            value.Append(chars[..i]);

            if (i == chars.Length)
                continue;

            var c = chars[i];

            switch (c)
            {
                case '"' or '\'':
                    position++;

                    // quotes in the replacement text of an entity do not end the value
                    if (c == quote && inputCount == firstInput)
                    {
                        var result = Normalize(value.Span, tokenized);
                        value.Length = 0;
                        return result;
                    }

                    value.Append(c);
                    break;

                case '\t' or '\n' or '\r':
                    position++;
                    value.Append(' ');
                    break;

                case '<':
                    throw Error("'<' is not allowed in attribute values.");

                case '&':
                    position++;

                    if (Peek() == '#')
                    {
                        position++;
                        ReadCharacterReference();
                        break;
                    }

                    var entry = ReadEntityName();

                    if (!AppendPredefinedEntity(entry.Name) && !TryPushEntity(entry))
                        throw Error("The entity '" + entry.Name + "' cannot be used in an attribute value because it is external or not declared.");

                    break;

                default:
                    AppendSurrogatePair();
                    break;
            }
        }
    }

    /// <summary>
    /// For tokenized attributes, removes leading and trailing spaces and replaces sequences of spaces by a single one.
    /// </summary>
    static string Normalize(ReadOnlySpan<char> s, bool tokenized)
    {
        if (!tokenized)
            return s.ToString();

        var normalized = new StringBuilder(s.Length);

        foreach (var c in s)
        {
            if (c != ' ' || (normalized.Length > 0 && normalized[^1] != ' '))
                normalized.Append(c);
        }

        if (normalized.Length > 0 && normalized[^1] == ' ')
            normalized.Length--;

        return normalized.ToString();
    }

    /// <summary>
    /// Reads the content of a comment, processing instruction, or CDATA section including the end delimiter into <see cref="value"/>.
    /// </summary>
    /// <param name="delimiter">The first character of the end delimiter: <c>-</c>, <c>?</c>, or <c>]</c>.</param>
    void ReadUntil(char delimiter)
    {
        value.Length = 0;

        while (true)
        {
            if (position == end && !Fill())
                throw UnexpectedEnd();

            var chars = buffer.AsSpan(position, end - position);
            var i = 0;

            while (i < chars.Length && chars[i] != '>' && chars[i] != delimiter && !XmlChar.IsStop(chars[i]))
                i++;

            value.Append(chars[..i]);
            position += i;

            if (i == chars.Length)
                continue;

            var c = Next();

            if (c == '>' && delimiter != '-')
            {
                var length = delimiter == ']' ? 2 : 1;

                if (value.EndsWith(delimiter, length))
                {
                    value.Length -= length;
                    return;
                }
            }

            AppendCharacter(c);

            if (c == '-' && delimiter == '-' && value.EndsWith('-', 2))
            {
                if (Next() != '>')
                    throw Error("'--' is not allowed in comments.");

                value.Length -= 2;
                return;
            }
        }
    }

    /// <summary>
    /// Reads a character reference after <c>&amp;#</c> and appends the character to <see cref="value"/>.
    /// </summary>
    void ReadCharacterReference()
    {
        var c = Next();
        var numberBase = 10;
        var code = 0;

        if (c == 'x')
        {
            numberBase = 16;
            c = Next();
        }

        if (c == ';')
            throw Error("Invalid character reference.");

        for (; c != ';'; c = Next())
        {
            var digit = 16; // not a digit in any base

            if (char.IsAsciiDigit(c))
                digit = c - '0';
            else if (char.IsAsciiHexDigit(c))
                digit = (c | 0x20) - 'a' + 10;

            code = code * numberBase + digit;

            if (digit >= numberBase || code > 0x10FFFF)
                throw Error("Invalid character reference.");
        }

        if (code >= 0x10000)
        {
            code -= 0x10000;
            value.Append((char)(0xD800 + (code >> 10)));
            value.Append((char)(0xDC00 + (code & 0x3FF)));
        }
        else if (XmlChar.IsStop((char)code))
        {
            throw Error("Invalid character reference.");
        }
        else
        {
            value.Append((char)code);
        }
    }

    NameEntry ReadEntityName()
    {
        var entry = ReadName();
        Expect(';');
        CheckNoColon(entry);

        return entry;
    }

    bool AppendPredefinedEntity(string entityName)
    {
        var c = entityName switch
        {
            "lt" => '<',
            "gt" => '>',
            "amp" => '&',
            "quot" => '"',
            "apos" => '\'',
            _ => '\0',
        };

        if (c == '\0')
            return false;

        value.Append(c);

        return true;
    }

    void CheckNoColon(NameEntry entry)
    {
        if (Namespaces && entry.HasColon)
            throw Error("The name '" + entry.Name + "' must not contain a colon.");
    }

    /// <summary>
    /// Reads a name.
    /// </summary>
    /// <param name="token">Whether to read a name token, which can start with any name character.</param>
    NameEntry ReadName(bool token = false)
    {
        var c = Peek();

        if (c < 0)
            throw UnexpectedEnd();

        if (!(token ? XmlChar.IsName((char)c) : XmlChar.IsNameStart((char)c)))
            throw Error("Expected a name.");

        name.Length = 0;

        while (true)
        {
            var chars = buffer.AsSpan(position, end - position);
            var i = 0;

            while (i < chars.Length && XmlChar.IsName(chars[i]))
                i++;

            position += i;

            if (i < chars.Length && name.Length == 0)
                return GetName(chars[..i]);

            // the name continues past the end of the buffer
            name.Append(chars[..i]);

            if (i < chars.Length || !Fill())
                return GetName(name.Span);
        }
    }

    NameEntry GetName(ReadOnlySpan<char> s) => names.Get(s) ?? throw Error("Invalid surrogate pair.");

    bool SkipWhitespace()
    {
        var skipped = false;

        while (position < end || Fill())
        {
            if (!XmlChar.IsWhitespace(buffer[position]))
                break;

            position++;
            skipped = true;
        }

        return skipped;
    }

    void RequireWhitespace()
    {
        if (!SkipWhitespace())
            throw Error("Expected white space.");
    }

    void Expect(char c)
    {
        if (Next() != c)
            throw Error("Expected '" + c.ToString() + "'.");
    }

    void Expect(string s)
    {
        foreach (var c in s)
        {
            if (Next() != c)
                throw Error("Expected '" + s + "'.");
        }
    }

    /// <summary>Appends a character that was already consumed to <see cref="value"/>, together with its second half if it is a surrogate.</summary>
    void AppendCharacter(char c)
    {
        if (XmlChar.IsStop(c))
        {
            position--;
            AppendSurrogatePair();
        }
        else
        {
            value.Append(c);
        }
    }

    /// <summary>
    /// Consumes a surrogate pair and appends it to <see cref="value"/>. Any other character at the current position is invalid.
    /// </summary>
    void AppendSurrogatePair()
    {
        var c = Next();

        if (!char.IsHighSurrogate(c))
            throw Error("Invalid character 0x" + ((int)c).ToString("X4") + ".");

        value.Append(c);
        c = Next();

        if (!char.IsLowSurrogate(c))
            throw Error("Invalid surrogate pair.");

        value.Append(c);
    }

    /// <summary>Returns the next character without consuming it, or -1 at the end of the current input.</summary>
    int Peek() => position < end || Fill() ? buffer[position] : -1;

    /// <summary>Consumes the next character. The previous position is always still in the buffer afterwards.</summary>
    char Next() => position < end || Fill() ? buffer[position++] : throw UnexpectedEnd();

    XmlException UnexpectedEnd() => Error("Unexpected end of " + (inputCount > 0 ? "entity." : "input."));

    /// <summary>
    /// Reads the next chunk into the buffer. All characters in the buffer must have been consumed.
    /// </summary>
    /// <returns><c>false</c> at the end of the current input, i.e. of the document or of the current entity.</returns>
    bool Fill()
    {
        if (inputCount > 0 || sourceEnded)
            return false;

        AdvancePosition(buffer.AsSpan(0, end), ref bufferLine, ref bufferColumn);
        CaptureSubset();
        position = end = 0;

        while (end == 0)
        {
            int count;

            try
            {
                count = source.Read(buffer, 0, buffer.Length);
            }
            catch (DecoderFallbackException)
            {
                throw Error("The input is not valid in its encoding.");
            }

            if (count == 0)
            {
                sourceEnded = true;
                return false;
            }

            NormalizeLineEnds(count);
        }

        return true;
    }

    /// <summary>
    /// Replaces \r\n and \r by \n and sets <see cref="end"/>, which is 0 if the buffer only contained the \n of an \r\n.
    /// </summary>
    void NormalizeLineEnds(int count)
    {
        var read = lastWasCarriageReturn && buffer[0] == '\n' ? 1 : 0;
        lastWasCarriageReturn = buffer[count - 1] == '\r';

        if (read == 0 && buffer.AsSpan(0, count).IndexOf('\r') < 0)
        {
            end = count;
            return;
        }

        for (; read < count; read++)
        {
            var c = buffer[read];

            if (c == '\r')
            {
                c = '\n';

                if (read + 1 < count && buffer[read + 1] == '\n')
                    read++;
            }

            buffer[end++] = c;
        }
    }

    static void AdvancePosition(ReadOnlySpan<char> s, ref int line, ref int column)
    {
        for (int i; (i = s.IndexOf('\n')) >= 0; s = s[(i + 1)..])
        {
            line++;
            column = 1;
        }

        column += s.Length;
    }

    void GetPosition(out int line, out int column)
    {
        line = bufferLine;
        column = bufferColumn;
        // in an entity, use the position in the document
        AdvancePosition(inputCount > 0 ? inputs[0].Buffer.AsSpan(0, inputs[0].Position) : buffer.AsSpan(0, position), ref line, ref column);
    }

    /// <summary>
    /// For an <see cref="XmlNodeType.EntityReference"/>, throws an exception if the entity is not declared in the part of the document type
    /// definition that was read. Leaving out its replacement text would silently change the content.
    /// </summary>
    internal void CheckEntityIsDeclared()
    {
        if (nodeEntry!.Entity == null)
            throw Error("The entity '" + nodeEntry.Name + "' is not declared in the document (external declarations are not read).");
    }

    /// <summary>
    /// Creates an exception for the current position. The reader cannot be used after an error.
    /// </summary>
    internal XmlException Error(string message)
    {
        GetPosition(out var line, out var column);
        state = State.End;
        depth = 0;
        closeElement = false;

        return new XmlException(message, line, column);
    }

    /// <summary>
    /// Starts reading the replacement text of a general entity.
    /// </summary>
    /// <returns><c>false</c> if the entity is not part of the input.</returns>
    bool TryPushEntity(NameEntry entry)
    {
        if (SupportDtd && entry.Entity is { } e)
        {
            if (e.IsUnparsed)
                throw Error("The entity '" + entry.Name + "' is unparsed and cannot be referenced here.");

            if (e.Text == null)
                return false;

            PushEntity(e, entry.Name);

            return true;
        }

        // Without having read all declarations, it is not an error if the entity was not declared.
        if (SupportDtd && hasUnreadDeclarations && !standalone)
            return false;

        throw Error("The entity '" + entry.Name + "' is not declared.");
    }

    void PushEntity(Entity e, string entityName)
    {
        if (e.IsOpen)
            throw Error("The entity '" + entityName + "' references itself.");

        charactersFromEntities += e.Text!.Length;

        if (MaxCharactersFromEntities > 0 && charactersFromEntities > MaxCharactersFromEntities)
            throw Error("The entities in the document expand to too many characters.");

        if (inputCount == inputs.Length)
            Array.Resize(ref inputs, Math.Max(4, inputCount * 2));

        inputs[inputCount++] = new Input { Buffer = buffer, Position = position, End = end, Entity = entity, Depth = entityDepth };
        buffer = e.Text;
        position = 0;
        end = buffer.Length;
        entity = e;
        entityDepth = depth;
        e.IsOpen = true;
    }

    void PopEntity()
    {
        entity!.IsOpen = false;

        ref var input = ref inputs[--inputCount];
        buffer = input.Buffer;
        position = input.Position;
        end = input.End;
        entity = input.Entity;
        entityDepth = input.Depth;
    }
}
