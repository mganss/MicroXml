using System;
using System.Collections;
using System.Collections.Generic;

namespace MicroXml;

/// <summary>
/// A node that contains other nodes: an element or a document.
/// </summary>
public abstract class XContainer : XNode
{
    XNode? first;
    XNode? last;

    private protected XContainer()
    {
    }

    /// <summary>Gets the first child node, or <c>null</c> if there is none.</summary>
    public XNode? FirstNode => first;

    /// <summary>Gets the last child node, or <c>null</c> if there is none.</summary>
    public XNode? LastNode => last;

    internal abstract void WriteStart(XmlWriter writer);

    internal abstract void WriteEnd(XmlWriter writer);

    /// <summary>
    /// Adds content at the end of this node.
    /// </summary>
    /// <param name="content">
    /// The content: a node, an attribute, a string, or a collection of these. Other objects are converted to text.
    /// Nodes and attributes that already have a parent are copied. <c>null</c> is ignored.
    /// </param>
    public void Add(object? content) => Insert(content, null);

    /// <summary>Adds content at the end of this node.</summary>
    /// <param name="content">The content, see <see cref="Add(object?)"/>.</param>
    public void Add(params object?[] content) => Add((object?)content);

    /// <summary>Adds content at the start of this node.</summary>
    /// <param name="content">The content, see <see cref="Add(object?)"/>.</param>
    public void AddFirst(object? content) => Insert(content, first);

    /// <summary>Adds content at the start of this node.</summary>
    /// <param name="content">The content, see <see cref="Add(object?)"/>.</param>
    public void AddFirst(params object?[] content) => AddFirst((object?)content);

    /// <summary>
    /// Adds content before a child node, or at the end if <paramref name="before"/> is <c>null</c>.
    /// </summary>
    internal void Insert(object? content, XNode? before)
    {
        switch (content)
        {
            case null:
                break;

            case string text:
                InsertText(text, before);
                break;

            case XNode node:
                if (node.parent != null || node == GetRoot())
                    node = node.Clone();

                CheckNode(node, before);
                InsertNode(node, before);
                break;

            case XAttribute attribute:
                AddAttribute(attribute);
                break;

            case IEnumerable items:
                foreach (var item in items)
                    Insert(item, before);
                break;

            default:
                InsertText(XmlValue.ToString(content), before);
                break;
        }
    }

    XObject GetRoot()
    {
        XObject root = this;

        while (root.parent != null)
            root = root.parent;

        return root;
    }

    /// <summary>Checks whether a node may be added to this container.</summary>
    private protected virtual void CheckNode(XNode node, XNode? before)
    {
        if (node is XDocument or XDocumentType)
            throw new ArgumentException("A document or document type declaration cannot be added to an element.");
    }

    private protected virtual void AddAttribute(XAttribute attribute) =>
        throw new ArgumentException("Attributes can only be added to elements.");

    /// <summary>Adds text. Text that directly follows other text is appended to that.</summary>
    internal virtual void InsertText(string text, XNode? before)
    {
        if (text.Length == 0)
            return;

        if ((before == null ? last : before.previous) is XText previous and not XCData)
            previous.Value += text;
        else
            InsertNode(new XText(text), before);
    }

    /// <summary>Adds a node that has no parent.</summary>
    internal void InsertNode(XNode node, XNode? before)
    {
        node.parent = this;
        node.next = before;
        node.previous = before == null ? last : before.previous;

        if (node.previous == null)
            first = node;
        else
            node.previous.next = node;

        if (before == null)
            last = node;
        else
            before.previous = node;
    }

    internal void RemoveNode(XNode node)
    {
        if (node.previous == null)
            first = node.next;
        else
            node.previous.next = node.next;

        if (node.next == null)
            last = node.previous;
        else
            node.next.previous = node.previous;

        node.parent = null;
        node.previous = null;
        node.next = null;
    }

    /// <summary>Removes all child nodes.</summary>
    public void RemoveNodes()
    {
        while (first != null)
            RemoveNode(first);
    }

    /// <summary>Replaces all child nodes.</summary>
    /// <param name="content">The new content, see <see cref="Add(object?)"/>.</param>
    public void ReplaceNodes(object? content)
    {
        // the content might be a query over the current nodes
        content = Snapshot(content);
        RemoveNodes();
        Add(content);
    }

    /// <summary>Replaces all child nodes.</summary>
    /// <param name="content">The new content, see <see cref="Add(object?)"/>.</param>
    public void ReplaceNodes(params object?[] content) => ReplaceNodes((object?)content);

    internal static object? Snapshot(object? content)
    {
        if (content is string or XObject or not IEnumerable)
            return content;

        var items = new List<object?>();

        foreach (var item in (IEnumerable)content)
            items.Add(Snapshot(item));

        return items;
    }

    /// <summary>Returns the child nodes.</summary>
    public IEnumerable<XNode> Nodes()
    {
        for (var node = first; node != null; node = node.next)
            yield return node;
    }

    /// <summary>Returns the child elements.</summary>
    public IEnumerable<XElement> Elements() => GetElements(null);

    /// <summary>Returns the child elements with a given name.</summary>
    /// <param name="name">The name.</param>
    public IEnumerable<XElement> Elements(XName? name) => name is null ? [] : GetElements(name);

    IEnumerable<XElement> GetElements(XName? name)
    {
        for (var node = first; node != null; node = node.next)
        {
            if (node is XElement element && (name is null || element.Name == name))
                yield return element;
        }
    }

    /// <summary>Returns the first child element with a given name, or <c>null</c> if there is none.</summary>
    /// <param name="name">The name.</param>
    public XElement? Element(XName name)
    {
        for (var node = first; node != null; node = node.next)
        {
            if (node is XElement element && element.Name == name)
                return element;
        }

        return null;
    }

    /// <summary>Returns all nodes contained in this node in document order.</summary>
    public IEnumerable<XNode> DescendantNodes() => GetDescendantNodes(false);

    internal IEnumerable<XNode> GetDescendantNodes(bool includeSelf)
    {
        for (var node = includeSelf ? this : Following(this, this); node != null; node = Following(node, this))
            yield return node;
    }

    /// <summary>Returns all elements contained in this node in document order.</summary>
    public IEnumerable<XElement> Descendants() => GetDescendants(null, false);

    /// <summary>Returns all elements with a given name contained in this node in document order.</summary>
    /// <param name="name">The name.</param>
    public IEnumerable<XElement> Descendants(XName? name) => name is null ? [] : GetDescendants(name, false);

    internal IEnumerable<XElement> GetDescendants(XName? name, bool includeSelf)
    {
        for (var node = includeSelf ? this : Following(this, this); node != null; node = Following(node, this))
        {
            if (node is XElement element && (name is null || element.Name == name))
                yield return element;
        }
    }

    /// <summary>Adds copies of all nodes contained in <paramref name="source"/>.</summary>
    private protected void CopyContent(XContainer source)
    {
        var target = this;

        for (var node = source.first; node != null;)
        {
            // for elements, this copies only the name and attributes
            var copy = node is XElement element ? element.CloneWithoutContent() : node.Clone();
            target.InsertNode(copy, null);

            if (node is XElement { FirstNode: { } child })
            {
                target = (XElement)copy;
                node = child;
                continue;
            }

            while (node.next == null)
            {
                node = node.parent!;

                if (node == source)
                    return;

                target = target.parent!;
            }

            node = node.next;
        }
    }

    /// <summary>
    /// Adds nodes from a reader, starting with the current one, until the end tag of this element or the end of the input is reached.
    /// </summary>
    internal void ReadContent(XmlReader reader, LoadOptions options)
    {
        var container = this;

        do
        {
            switch (reader.NodeType)
            {
                case XmlNodeType.EndElement:
                    if (container == this)
                        return;

                    container = container.parent!;
                    break;

                case XmlNodeType.Text or XmlNodeType.SignificantWhitespace:
                    container.InsertText(reader.Value, null);
                    break;

                case XmlNodeType.Whitespace:
                    if ((options & LoadOptions.PreserveWhitespace) != 0)
                        container.InsertText(reader.Value, null);
                    break;

                case XmlNodeType.EntityReference:
                    reader.CheckEntityIsDeclared();
                    break;

                case XmlNodeType.XmlDeclaration:
                    if (container is XDocument document)
                        document.Declaration = new XDeclaration(reader.GetAttribute("version"), reader.GetAttribute("encoding"), reader.GetAttribute("standalone"));
                    break;

                default:
                    if (CreateNode(reader) is not { } node)
                        break;

                    container.InsertNode(node, null);

                    if (node is XElement element && !reader.IsEmptyElement)
                        container = element;
                    break;
            }
        }
        while (reader.Read());
    }

    /// <summary>
    /// Creates a node from the current node of a reader. Elements are created without their content.
    /// </summary>
    internal static XNode? CreateNode(XmlReader reader)
    {
        switch (reader.NodeType)
        {
            case XmlNodeType.Element:
                var element = new XElement(reader.IsEmptyElement, reader.ExpandedName!);

                while (reader.MoveToNextAttribute())
                    element.AppendAttribute(new XAttribute(reader.ExpandedName!, reader.Value));

                reader.MoveToElement();

                return element;

            case XmlNodeType.Text or XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace:
                return new XText(reader.Value);

            case XmlNodeType.CDATA:
                return new XCData(reader.Value);

            case XmlNodeType.Comment:
                return new XComment(reader.Value);

            case XmlNodeType.ProcessingInstruction:
                return new XProcessingInstruction(reader.Name, reader.Value);

            case XmlNodeType.DocumentType:
                return new XDocumentType(reader.Name, reader.GetAttribute("PUBLIC"), reader.GetAttribute("SYSTEM"), reader.Value);

            default:
                return null;
        }
    }
}
