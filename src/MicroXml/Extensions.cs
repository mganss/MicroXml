using System;
using System.Collections.Generic;

namespace MicroXml;

/// <summary>
/// Extension methods for sequences of nodes and attributes.
/// </summary>
public static class Extensions
{
    /// <summary>Returns the child elements of all nodes.</summary>
    /// <param name="source">The nodes.</param>
    public static IEnumerable<XElement> Elements<T>(this IEnumerable<T?> source) where T : XContainer
    {
        foreach (var container in source)
        {
            if (container == null)
                continue;

            foreach (var element in container.Elements())
                yield return element;
        }
    }

    /// <summary>Returns the child elements with a given name of all nodes.</summary>
    /// <param name="source">The nodes.</param>
    /// <param name="name">The name.</param>
    public static IEnumerable<XElement> Elements<T>(this IEnumerable<T?> source, XName? name) where T : XContainer
    {
        foreach (var container in source)
        {
            if (container == null)
                continue;

            foreach (var element in container.Elements(name))
                yield return element;
        }
    }

    /// <summary>Returns all elements contained in the nodes.</summary>
    /// <param name="source">The nodes.</param>
    public static IEnumerable<XElement> Descendants<T>(this IEnumerable<T?> source) where T : XContainer
    {
        foreach (var container in source)
        {
            if (container == null)
                continue;

            foreach (var element in container.Descendants())
                yield return element;
        }
    }

    /// <summary>Returns all elements with a given name contained in the nodes.</summary>
    /// <param name="source">The nodes.</param>
    /// <param name="name">The name.</param>
    public static IEnumerable<XElement> Descendants<T>(this IEnumerable<T?> source, XName? name) where T : XContainer
    {
        foreach (var container in source)
        {
            if (container == null)
                continue;

            foreach (var element in container.Descendants(name))
                yield return element;
        }
    }

    /// <summary>Returns the child nodes of all nodes.</summary>
    /// <param name="source">The nodes.</param>
    public static IEnumerable<XNode> Nodes<T>(this IEnumerable<T?> source) where T : XContainer
    {
        foreach (var container in source)
        {
            if (container == null)
                continue;

            foreach (var node in container.Nodes())
                yield return node;
        }
    }

    /// <summary>Returns all elements that contain the nodes.</summary>
    /// <param name="source">The nodes.</param>
    public static IEnumerable<XElement> Ancestors<T>(this IEnumerable<T?> source) where T : XNode
    {
        foreach (var node in source)
        {
            if (node == null)
                continue;

            foreach (var element in node.Ancestors())
                yield return element;
        }
    }

    /// <summary>Returns the attributes of all elements.</summary>
    /// <param name="source">The elements.</param>
    public static IEnumerable<XAttribute> Attributes(this IEnumerable<XElement?> source)
    {
        foreach (var element in source)
        {
            if (element == null)
                continue;

            for (var attribute = element.FirstAttribute; attribute != null; attribute = attribute.NextAttribute)
                yield return attribute;
        }
    }

    /// <summary>Returns the attributes with a given name of all elements.</summary>
    /// <param name="source">The elements.</param>
    /// <param name="name">The name.</param>
    public static IEnumerable<XAttribute> Attributes(this IEnumerable<XElement?> source, XName? name)
    {
        foreach (var element in source)
        {
            if (name is not null && element?.Attribute(name) is { } attribute)
                yield return attribute;
        }
    }

    /// <summary>Removes the nodes from their parents.</summary>
    /// <param name="source">The nodes.</param>
    public static void Remove<T>(this IEnumerable<T?> source) where T : XNode
    {
        // removing a node would end the enumeration if the nodes are its siblings
        foreach (var node in new List<T?>(source))
            node?.Remove();
    }

    /// <summary>Removes the attributes from their elements.</summary>
    /// <param name="source">The attributes.</param>
    public static void Remove(this IEnumerable<XAttribute?> source)
    {
        foreach (var attribute in new List<XAttribute?>(source))
            attribute?.Remove();
    }
}
