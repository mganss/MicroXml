using System;
using System.Collections.Generic;

namespace MicroXml;

/// <summary>
/// Options for loading XML.
/// </summary>
[Flags]
public enum LoadOptions
{
    /// <summary>Text that consists only of white space is dropped, unless it is in the scope of <c>xml:space="preserve"</c>.</summary>
    None = 0,
    /// <summary>All white space is kept.</summary>
    PreserveWhitespace = 1,
}

/// <summary>
/// Options for writing XML.
/// </summary>
[Flags]
public enum SaveOptions
{
    /// <summary>Elements are written on separate lines and indented.</summary>
    None = 0,
    /// <summary>The XML is written without additional white space.</summary>
    DisableFormatting = 1,
}

/// <summary>
/// A node or attribute.
/// </summary>
public abstract class XObject
{
    internal XContainer? parent;

    private protected XObject()
    {
    }

    /// <summary>Gets the type of the node.</summary>
    public abstract XmlNodeType NodeType { get; }

    /// <summary>Gets the parent element, or <c>null</c> if there is none.</summary>
    public XElement? Parent => parent as XElement;

    /// <summary>Gets the document that contains this node, or <c>null</c> if there is none.</summary>
    public XDocument? Document
    {
        get
        {
            var o = this;

            while (o.parent != null)
                o = o.parent;

            return o as XDocument;
        }
    }
}

/// <summary>
/// A node: an element, text, a comment, a processing instruction, a document type declaration, or a document.
/// </summary>
public abstract class XNode : XObject
{
    internal XNode? previous;
    internal XNode? next;

    private protected XNode()
    {
    }

    /// <summary>Gets the next sibling, or <c>null</c> if there is none.</summary>
    public XNode? NextNode => next;

    /// <summary>Gets the previous sibling, or <c>null</c> if there is none.</summary>
    public XNode? PreviousNode => previous;

    /// <summary>Creates a copy of this node without a parent.</summary>
    internal abstract XNode Clone();

    /// <summary>
    /// Writes this node.
    /// </summary>
    /// <param name="writer">The writer.</param>
    public virtual void WriteTo(XmlWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteNode(this);
    }

    /// <summary>Returns the indented XML of this node.</summary>
    public override string ToString() => ToString(SaveOptions.None);

    /// <summary>Returns the XML of this node.</summary>
    /// <param name="options">Whether to indent the XML.</param>
    public string ToString(SaveOptions options)
    {
        var writer = new XmlWriter { Indent = (options & SaveOptions.DisableFormatting) == 0 };
        writer.WriteNode(this);

        return writer.ToString();
    }

    /// <summary>
    /// Creates a node from the current node of a reader. For an element, this includes its content. The reader is moved to the node after it.
    /// This makes it possible to process large documents one element at a time.
    /// </summary>
    /// <param name="reader">The reader.</param>
    /// <exception cref="InvalidOperationException">The reader is not positioned on a node that can be read.</exception>
    public static XNode ReadFrom(XmlReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        reader.MoveToElement();

        var node = XContainer.CreateNode(reader) ?? throw new InvalidOperationException("The reader is not positioned on a node.");

        if (node is XElement element && !reader.IsEmptyElement)
        {
            reader.Read();
            element.ReadContent(reader, LoadOptions.PreserveWhitespace);
        }

        reader.Read();

        return node;
    }

    /// <summary>Removes this node from its parent.</summary>
    /// <exception cref="InvalidOperationException">The node has no parent.</exception>
    public void Remove() => GetContainer().RemoveNode(this);

    /// <summary>Replaces this node.</summary>
    /// <param name="content">The new content, see <see cref="XContainer.Add(object?)"/>.</param>
    /// <exception cref="InvalidOperationException">The node has no parent.</exception>
    public void ReplaceWith(object? content)
    {
        var container = GetContainer();
        var before = next;
        container.RemoveNode(this);
        container.Insert(content, before);
    }

    /// <summary>Replaces this node.</summary>
    /// <param name="content">The new content, see <see cref="XContainer.Add(object?)"/>.</param>
    /// <exception cref="InvalidOperationException">The node has no parent.</exception>
    public void ReplaceWith(params object?[] content) => ReplaceWith((object?)content);

    /// <summary>Adds content after this node.</summary>
    /// <param name="content">The content, see <see cref="XContainer.Add(object?)"/>.</param>
    /// <exception cref="InvalidOperationException">The node has no parent.</exception>
    public void AddAfterSelf(object? content) => GetContainer().Insert(content, next);

    /// <summary>Adds content after this node.</summary>
    /// <param name="content">The content, see <see cref="XContainer.Add(object?)"/>.</param>
    /// <exception cref="InvalidOperationException">The node has no parent.</exception>
    public void AddAfterSelf(params object?[] content) => AddAfterSelf((object?)content);

    /// <summary>Adds content before this node.</summary>
    /// <param name="content">The content, see <see cref="XContainer.Add(object?)"/>.</param>
    /// <exception cref="InvalidOperationException">The node has no parent.</exception>
    public void AddBeforeSelf(object? content) => GetContainer().Insert(content, this);

    /// <summary>Adds content before this node.</summary>
    /// <param name="content">The content, see <see cref="XContainer.Add(object?)"/>.</param>
    /// <exception cref="InvalidOperationException">The node has no parent.</exception>
    public void AddBeforeSelf(params object?[] content) => AddBeforeSelf((object?)content);

    XContainer GetContainer() => parent ?? throw new InvalidOperationException("The node has no parent.");

    /// <summary>Returns the elements that contain this node, starting with its parent.</summary>
    public IEnumerable<XElement> Ancestors() => GetAncestors(Parent, null);

    /// <summary>Returns the elements with a given name that contain this node, starting with the innermost one.</summary>
    /// <param name="name">The name.</param>
    public IEnumerable<XElement> Ancestors(XName? name) => name is null ? [] : GetAncestors(Parent, name);

    internal static IEnumerable<XElement> GetAncestors(XElement? element, XName? name)
    {
        for (; element != null; element = element.Parent)
        {
            if (name is null || element.Name == name)
                yield return element;
        }
    }

    /// <summary>Returns the following siblings.</summary>
    public IEnumerable<XNode> NodesAfterSelf()
    {
        for (var node = next; node != null; node = node.next)
            yield return node;
    }

    /// <summary>Returns the preceding siblings in document order.</summary>
    public IEnumerable<XNode> NodesBeforeSelf()
    {
        for (var node = parent?.FirstNode; node != null && node != this; node = node.next)
            yield return node;
    }

    /// <summary>Returns the following siblings that are elements.</summary>
    public IEnumerable<XElement> ElementsAfterSelf() => FilterElements(NodesAfterSelf(), null);

    /// <summary>Returns the following siblings that are elements with a given name.</summary>
    /// <param name="name">The name.</param>
    public IEnumerable<XElement> ElementsAfterSelf(XName? name) => name is null ? [] : FilterElements(NodesAfterSelf(), name);

    /// <summary>Returns the preceding siblings that are elements in document order.</summary>
    public IEnumerable<XElement> ElementsBeforeSelf() => FilterElements(NodesBeforeSelf(), null);

    /// <summary>Returns the preceding siblings that are elements with a given name in document order.</summary>
    /// <param name="name">The name.</param>
    public IEnumerable<XElement> ElementsBeforeSelf(XName? name) => name is null ? [] : FilterElements(NodesBeforeSelf(), name);

    static IEnumerable<XElement> FilterElements(IEnumerable<XNode> nodes, XName? name)
    {
        foreach (var node in nodes)
        {
            if (node is XElement element && (name is null || element.Name == name))
                yield return element;
        }
    }

    /// <summary>
    /// Gets the next node in document order within <paramref name="root"/>, starting with the content of <paramref name="node"/>.
    /// All traversals are based on this instead of recursion, so that deeply nested documents cannot exhaust the stack.
    /// </summary>
    internal static XNode? Following(XNode node, XNode root)
    {
        if (node is XContainer { FirstNode: { } first })
            return first;

        for (var n = node; n != null && n != root; n = n.parent)
        {
            if (n.next != null)
                return n.next;
        }

        return null;
    }

    /// <summary>
    /// Determines whether two nodes have the same names, attributes (in the same order), and content.
    /// </summary>
    /// <param name="n1">The first node.</param>
    /// <param name="n2">The second node.</param>
    public static bool DeepEquals(XNode? n1, XNode? n2)
    {
        var a = n1;
        var b = n2;

        while (a != null && b != null)
        {
            if (!a.ShallowEquals(b))
                return false;

            // The trees have the same shape if the nodes are at the same depth, i.e. if the next nodes are both children, both siblings, ...
            var nextA = Following(a, n1!);
            var nextB = Following(b, n2!);

            if (nextA != null && nextB != null && !HaveSameRelation(a, nextA, b, nextB))
                return false;

            a = nextA;
            b = nextB;
        }

        return a == null && b == null;
    }

    static bool HaveSameRelation(XNode a, XNode nextA, XNode b, XNode nextB)
    {
        // go up from a and b at the same time until the parents of the next nodes are reached
        XObject? x = a;
        XObject? y = b;

        while (x != nextA.parent && y != nextB.parent)
        {
            x = x!.parent;
            y = y!.parent;
        }

        return x == nextA.parent && y == nextB.parent;
    }

    internal virtual bool ShallowEquals(XNode other) => NodeType == other.NodeType;
}
