using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace MicroXml;

/// <summary>
/// An element.
/// </summary>
/// <remarks>
/// The text content can be converted to common types with a cast, e.g. <c>(int)element</c>, or <c>(int?)element</c> if the element can be
/// missing.
/// </remarks>
public partial class XElement : XContainer
{
    XName name;
    XAttribute? firstAttribute;
    XAttribute? lastAttribute;
    // whether to write an empty element as <a /> instead of <a></a>
    bool isEmpty = true;

    /// <summary>Initializes a new instance of the <see cref="XElement"/> class.</summary>
    /// <param name="name">The name.</param>
    public XElement(XName name)
    {
        ArgumentNullException.ThrowIfNull(name);
        this.name = name;
    }

    /// <summary>Initializes a new instance of the <see cref="XElement"/> class.</summary>
    /// <param name="name">The name.</param>
    /// <param name="content">The content, see <see cref="XContainer.Add(object?)"/>.</param>
    public XElement(XName name, object? content) : this(name) => Add(content);

    /// <summary>Initializes a new instance of the <see cref="XElement"/> class.</summary>
    /// <param name="name">The name.</param>
    /// <param name="content">The content, see <see cref="XContainer.Add(object?)"/>.</param>
    public XElement(XName name, params object?[] content) : this(name) => Add((object?)content);

    /// <summary>Initializes a new instance of the <see cref="XElement"/> class as a copy.</summary>
    /// <param name="other">The element to copy.</param>
    public XElement(XElement other)
    {
        ArgumentNullException.ThrowIfNull(other);
        name = other.name;
        CopyAttributes(other);
        CopyContent(other);
    }

    // the order of the parameters avoids confusion with an element with boolean content
    internal XElement(bool isEmpty, XName name)
    {
        this.name = name;
        this.isEmpty = isEmpty;
    }

    internal XElement CloneWithoutContent()
    {
        var clone = new XElement(isEmpty, name);
        clone.CopyAttributes(this);

        return clone;
    }

    void CopyAttributes(XElement other)
    {
        isEmpty = other.isEmpty;

        for (var attribute = other.firstAttribute; attribute != null; attribute = attribute.next)
            AppendAttribute(new XAttribute(attribute));
    }

    internal override XNode Clone() => new XElement(this);

    /// <inheritdoc/>
    public override XmlNodeType NodeType => XmlNodeType.Element;

    /// <summary>Gets or sets the name.</summary>
    public XName Name
    {
        get => name;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            name = value;
        }
    }

    /// <summary>Gets the first attribute, or <c>null</c> if there is none.</summary>
    public XAttribute? FirstAttribute => firstAttribute;

    /// <summary>Gets the last attribute, or <c>null</c> if there is none.</summary>
    public XAttribute? LastAttribute => lastAttribute;

    /// <summary>Gets a value indicating whether the element has attributes.</summary>
    public bool HasAttributes => firstAttribute != null;

    /// <summary>Gets a value indicating whether the element contains other elements.</summary>
    public bool HasElements
    {
        get
        {
            for (var node = FirstNode; node != null; node = node.next)
            {
                if (node is XElement)
                    return true;
            }

            return false;
        }
    }

    /// <summary>
    /// Gets a value indicating whether the element has no content. This is <c>false</c> for elements with an end tag (<c>&lt;a&gt;&lt;/a&gt;</c>).
    /// </summary>
    public bool IsEmpty => isEmpty && FirstNode == null;

    /// <summary>
    /// Gets or sets the text content, including the text of all contained elements. Setting it replaces all child nodes.
    /// </summary>
    public string Value
    {
        get
        {
            var text = "";
            StringBuilder? builder = null;

            for (var node = Following(this, this); node != null; node = Following(node, this))
            {
                if (node is not XText t)
                    continue;

                // usually there is only one text node
                if (text.Length == 0)
                    text = t.Value;
                else
                    (builder ??= new StringBuilder(text)).Append(t.Value);
            }

            return builder?.ToString() ?? text;
        }
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            RemoveNodes();
            InsertText(value, null);
        }
    }

    internal override void InsertText(string text, XNode? before)
    {
        isEmpty = false;
        base.InsertText(text, before);
    }

    /// <summary>Returns the attribute with a given name, or <c>null</c> if there is none.</summary>
    /// <param name="name">The name.</param>
    public XAttribute? Attribute(XName name)
    {
        for (var attribute = firstAttribute; attribute != null; attribute = attribute.next)
        {
            if (attribute.Name == name)
                return attribute;
        }

        return null;
    }

    /// <summary>Returns the attributes.</summary>
    public IEnumerable<XAttribute> Attributes()
    {
        for (var attribute = firstAttribute; attribute != null; attribute = attribute.next)
            yield return attribute;
    }

    /// <summary>Returns the attribute with a given name as a sequence, which is empty if there is no such attribute.</summary>
    /// <param name="name">The name.</param>
    public IEnumerable<XAttribute> Attributes(XName? name) =>
        name is not null && Attribute(name) is { } attribute ? [attribute] : [];

    private protected override void AddAttribute(XAttribute attribute)
    {
        if (Attribute(attribute.Name) != null)
            throw new InvalidOperationException("Duplicate attribute '" + attribute.Name.LocalName + "'.");

        AppendAttribute(attribute.parent == null ? attribute : new XAttribute(attribute));
    }

    /// <summary>Adds an attribute that has no parent. The caller ensures that it is not a duplicate.</summary>
    internal void AppendAttribute(XAttribute attribute)
    {
        attribute.parent = this;

        if (lastAttribute == null)
            firstAttribute = attribute;
        else
            lastAttribute.next = attribute;

        lastAttribute = attribute;
    }

    internal void RemoveAttribute(XAttribute attribute)
    {
        var previous = attribute.PreviousAttribute;

        if (previous == null)
            firstAttribute = attribute.next;
        else
            previous.next = attribute.next;

        if (lastAttribute == attribute)
            lastAttribute = previous;

        attribute.parent = null;
        attribute.next = null;
    }

    /// <summary>Removes all attributes.</summary>
    public void RemoveAttributes()
    {
        while (firstAttribute != null)
            RemoveAttribute(firstAttribute);
    }

    /// <summary>Removes all child nodes and attributes.</summary>
    public void RemoveAll()
    {
        RemoveAttributes();
        RemoveNodes();
    }

    /// <summary>Replaces all child nodes and attributes.</summary>
    /// <param name="content">The new content, see <see cref="XContainer.Add(object?)"/>.</param>
    public void ReplaceAll(object? content)
    {
        content = Snapshot(content);
        RemoveAll();
        Add(content);
    }

    /// <summary>Replaces all child nodes and attributes.</summary>
    /// <param name="content">The new content, see <see cref="XContainer.Add(object?)"/>.</param>
    public void ReplaceAll(params object?[] content) => ReplaceAll((object?)content);

    /// <summary>Replaces all attributes.</summary>
    /// <param name="content">The new attributes, see <see cref="XContainer.Add(object?)"/>.</param>
    public void ReplaceAttributes(object? content)
    {
        content = Snapshot(content);
        RemoveAttributes();
        Add(content);
    }

    /// <summary>Replaces all attributes.</summary>
    /// <param name="content">The new attributes, see <see cref="XContainer.Add(object?)"/>.</param>
    public void ReplaceAttributes(params object?[] content) => ReplaceAttributes((object?)content);

    /// <summary>Sets the text content. Setting it replaces all child nodes.</summary>
    /// <param name="value">The value. Objects other than strings are converted to text.</param>
    public void SetValue(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Value = value as string ?? XmlValue.ToString(value);
    }

    /// <summary>Sets the value of an attribute, adds it if it does not exist, or removes it if the value is <c>null</c>.</summary>
    /// <param name="name">The name of the attribute.</param>
    /// <param name="value">The value. Objects other than strings are converted to text.</param>
    public void SetAttributeValue(XName name, object? value)
    {
        var attribute = Attribute(name);

        if (value == null)
        {
            if (attribute != null)
                RemoveAttribute(attribute);
        }
        else if (attribute != null)
        {
            attribute.SetValue(value);
        }
        else
        {
            AppendAttribute(new XAttribute(name, value));
        }
    }

    /// <summary>Sets the text content of a child element, adds it if it does not exist, or removes it if the value is <c>null</c>.</summary>
    /// <param name="name">The name of the child element.</param>
    /// <param name="value">The value. Objects other than strings are converted to text.</param>
    public void SetElementValue(XName name, object? value)
    {
        var element = Element(name);

        if (value == null)
        {
            if (element != null)
                RemoveNode(element);
        }
        else if (element != null)
        {
            element.SetValue(value);
        }
        else
        {
            element = new XElement(name);
            element.SetValue(value);
            InsertNode(element, null);
        }
    }

    /// <summary>Returns this element and the elements that contain it.</summary>
    public IEnumerable<XElement> AncestorsAndSelf() => GetAncestors(this, null);

    /// <summary>Returns this element and the elements that contain it, if they have the given name.</summary>
    /// <param name="name">The name.</param>
    public IEnumerable<XElement> AncestorsAndSelf(XName? name) => name is null ? [] : GetAncestors(this, name);

    /// <summary>Returns this element and all elements contained in it in document order.</summary>
    public IEnumerable<XElement> DescendantsAndSelf() => GetDescendants(null, true);

    /// <summary>Returns this element and all elements contained in it in document order, if they have the given name.</summary>
    /// <param name="name">The name.</param>
    public IEnumerable<XElement> DescendantsAndSelf(XName? name) => name is null ? [] : GetDescendants(name, true);

    /// <summary>Returns this element and all nodes contained in it in document order.</summary>
    public IEnumerable<XNode> DescendantNodesAndSelf() => GetDescendantNodes(true);

    /// <summary>Gets the default namespace at this element.</summary>
    public XNamespace GetDefaultNamespace() => FindNamespace("") ?? XNamespace.None;

    /// <summary>Gets the namespace for a prefix at this element, or <c>null</c> if the prefix is not declared.</summary>
    /// <param name="prefix">The prefix.</param>
    public XNamespace? GetNamespaceOfPrefix(string prefix)
    {
        ArgumentException.ThrowIfNullOrEmpty(prefix);

        return prefix switch
        {
            "xml" => XNamespace.Xml,
            "xmlns" => XNamespace.Xmlns,
            _ => FindNamespace(prefix),
        };
    }

    XNamespace? FindNamespace(string prefix)
    {
        XName declaration = prefix.Length == 0 ? new(XNamespace.None, "xmlns") : new(XNamespace.Xmlns, prefix);

        for (var element = this; element != null; element = element.Parent)
        {
            if (element.Attribute(declaration) is { } attribute)
                return XNamespace.Get(attribute.Value);
        }

        return null;
    }

    /// <summary>Gets a prefix for a namespace at this element, or <c>null</c> if no prefix is declared for it.</summary>
    /// <param name="ns">The namespace.</param>
    public string? GetPrefixOfNamespace(XNamespace ns)
    {
        ArgumentNullException.ThrowIfNull(ns);

        if (ns == XNamespace.Xml)
            return "xml";

        if (ns == XNamespace.Xmlns)
            return "xmlns";

        for (var element = this; element != null; element = element.Parent)
        {
            for (var attribute = element.firstAttribute; attribute != null; attribute = attribute.next)
            {
                // the prefix might have been redeclared for another namespace by an inner element
                if (attribute.Name.Namespace == XNamespace.Xmlns && attribute.Value == ns.NamespaceName
                    && FindNamespace(attribute.Name.LocalName) == ns)
                {
                    return attribute.Name.LocalName;
                }
            }
        }

        return null;
    }

    /// <summary>Parses XML and returns the root element.</summary>
    /// <param name="text">The XML text.</param>
    /// <exception cref="XmlException">The text is not well-formed.</exception>
    public static XElement Parse(string text) => Parse(text, LoadOptions.None);

    /// <summary>Parses XML and returns the root element.</summary>
    /// <param name="text">The XML text.</param>
    /// <param name="options">Whether to keep white space.</param>
    /// <exception cref="XmlException">The text is not well-formed.</exception>
    public static XElement Parse(string text, LoadOptions options) => DetachRoot(XDocument.Parse(text, options));

    /// <summary>Loads XML from a file and returns the root element.</summary>
    /// <param name="path">The path of the file.</param>
    /// <param name="options">Whether to keep white space.</param>
    /// <exception cref="XmlException">The file is not well-formed.</exception>
    public static XElement Load(string path, LoadOptions options = LoadOptions.None) => DetachRoot(XDocument.Load(path, options));

    /// <summary>Loads XML from a stream and returns the root element.</summary>
    /// <param name="stream">The stream. The encoding is determined from the byte order mark or the XML declaration.</param>
    /// <param name="options">Whether to keep white space.</param>
    /// <exception cref="XmlException">The input is not well-formed.</exception>
    public static XElement Load(Stream stream, LoadOptions options = LoadOptions.None) => DetachRoot(XDocument.Load(stream, options));

    /// <summary>Loads XML from a <see cref="TextReader"/> and returns the root element.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="options">Whether to keep white space.</param>
    /// <exception cref="XmlException">The input is not well-formed.</exception>
    public static XElement Load(TextReader reader, LoadOptions options = LoadOptions.None) => DetachRoot(XDocument.Load(reader, options));

    /// <summary>Loads XML from an <see cref="XmlReader"/> and returns the root element.</summary>
    /// <param name="reader">The reader. It is read to its end.</param>
    /// <param name="options">Whether to keep white space.</param>
    /// <exception cref="XmlException">The input is not well-formed.</exception>
    public static XElement Load(XmlReader reader, LoadOptions options = LoadOptions.None) => DetachRoot(XDocument.Load(reader, options));

    static XElement DetachRoot(XDocument document)
    {
        var root = document.Root!;
        root.Remove();

        return root;
    }

    /// <summary>Writes the element to a file in UTF-8.</summary>
    /// <param name="path">The path of the file. An existing file is overwritten.</param>
    /// <param name="options">Whether to indent the XML.</param>
    public void Save(string path, SaveOptions options = SaveOptions.None) => XDocument.Save(this, null, path, options);

    /// <summary>Writes the element to a stream in UTF-8.</summary>
    /// <param name="stream">The stream. It is not disposed.</param>
    /// <param name="options">Whether to indent the XML.</param>
    public void Save(Stream stream, SaveOptions options = SaveOptions.None) => XDocument.Save(this, null, stream, options);

    /// <summary>Writes the element to a <see cref="TextWriter"/>.</summary>
    /// <param name="writer">The writer. It is not disposed.</param>
    /// <param name="options">Whether to indent the XML.</param>
    public void Save(TextWriter writer, SaveOptions options = SaveOptions.None) => XDocument.Save(this, null, writer, options);

    internal override void WriteStart(XmlWriter writer)
    {
        writer.WriteStartElement(name);

        for (var attribute = firstAttribute; attribute != null; attribute = attribute.next)
            writer.AddAttribute(attribute.Name, attribute.Value);
    }

    internal override void WriteEnd(XmlWriter writer)
    {
        if (isEmpty)
            writer.WriteEndElement();
        else
            writer.WriteFullEndElement();
    }

    internal override bool ShallowEquals(XNode other)
    {
        if (other is not XElement element || name != element.name)
            return false;

        var a = firstAttribute;
        var b = element.firstAttribute;

        for (; a != null && b != null; a = a.next, b = b.next)
        {
            if (a.Name != b.Name || a.Value != b.Value)
                return false;
        }

        return a == null && b == null;
    }
}
