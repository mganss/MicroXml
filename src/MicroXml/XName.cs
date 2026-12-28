using System;

namespace MicroXml;

/// <summary>
/// The name of an element or attribute: a local name and a namespace.
/// </summary>
/// <remarks>
/// Strings convert implicitly to names. The string is either a local name (<c>"title"</c>) or
/// an expanded name (<c>"{http://www.w3.org/2005/Atom}title"</c>).
/// </remarks>
public sealed class XName : IEquatable<XName>
{
    /// <summary>Initializes a name that is already known to be valid.</summary>
    internal XName(XNamespace ns, string localName)
    {
        Namespace = ns;
        LocalName = localName;
    }

    /// <summary>Gets the local part of the name.</summary>
    public string LocalName { get; }

    /// <summary>Gets the namespace.</summary>
    public XNamespace Namespace { get; }

    /// <summary>Gets the URI of the namespace, or an empty string if the name is not in a namespace.</summary>
    public string NamespaceName => Namespace.NamespaceName;

    /// <summary>
    /// Gets the name for a string.
    /// </summary>
    /// <param name="expandedName">A local name or an expanded name of the form <c>{namespace}localname</c>.</param>
    /// <exception cref="ArgumentException">The name is not valid.</exception>
    public static XName Get(string expandedName)
    {
        ArgumentNullException.ThrowIfNull(expandedName);

        if (!expandedName.StartsWith('{'))
            return Get(expandedName, "");

        var end = expandedName.LastIndexOf('}');

        if (end <= 1)
            throw InvalidName(expandedName);

        return Get(expandedName[(end + 1)..], expandedName[1..end]);
    }

    /// <summary>
    /// Gets the name for a local name and a namespace.
    /// </summary>
    /// <param name="localName">The local name.</param>
    /// <param name="namespaceName">The namespace URI.</param>
    /// <exception cref="ArgumentException">The name is not valid.</exception>
    public static XName Get(string localName, string namespaceName) => XNamespace.Get(namespaceName).GetName(localName);

    internal static ArgumentException InvalidName(string name) => new("Invalid XML name '" + name + "'.");

    /// <summary>Converts a string to a name, see <see cref="Get(string)"/>.</summary>
    /// <param name="expandedName">A local name or an expanded name of the form <c>{namespace}localname</c>.</param>
    [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(expandedName))]
    public static implicit operator XName?(string? expandedName) => expandedName is null ? null : Get(expandedName);

    /// <summary>Determines whether two names are equal.</summary>
    /// <param name="left">The first name.</param>
    /// <param name="right">The second name.</param>
    public static bool operator ==(XName? left, XName? right) => left is null ? right is null : left.Equals(right);

    /// <summary>Determines whether two names are different.</summary>
    /// <param name="left">The first name.</param>
    /// <param name="right">The second name.</param>
    public static bool operator !=(XName? left, XName? right) => !(left == right);

    /// <inheritdoc/>
    public bool Equals(XName? other) =>
        ReferenceEquals(this, other) || (other is not null && LocalName == other.LocalName && Namespace == other.Namespace);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as XName);

    /// <inheritdoc/>
    public override int GetHashCode() => LocalName.GetHashCode() ^ (Namespace.GetHashCode() * 31);

    /// <summary>Returns the expanded name, e.g. <c>{http://www.w3.org/2005/Atom}title</c>.</summary>
    public override string ToString() => NamespaceName.Length == 0 ? LocalName : "{" + NamespaceName + "}" + LocalName;
}

/// <summary>
/// An XML namespace. Strings convert implicitly to namespaces, and adding a string to a namespace creates an <see cref="XName"/>.
/// </summary>
public sealed class XNamespace : IEquatable<XNamespace>
{
    internal const string XmlUri = "http://www.w3.org/XML/1998/namespace";
    internal const string XmlnsUri = "http://www.w3.org/2000/xmlns/";

    XNamespace(string namespaceName) => NamespaceName = namespaceName;

    /// <summary>Gets the namespace of names that are not in a namespace.</summary>
    public static XNamespace None { get; } = new("");

    /// <summary>Gets the namespace of the <c>xml</c> prefix.</summary>
    public static XNamespace Xml { get; } = new(XmlUri);

    /// <summary>Gets the namespace of the <c>xmlns</c> prefix.</summary>
    public static XNamespace Xmlns { get; } = new(XmlnsUri);

    /// <summary>Gets the URI of the namespace.</summary>
    public string NamespaceName { get; }

    /// <summary>Gets the namespace for a URI.</summary>
    /// <param name="namespaceName">The URI.</param>
    public static XNamespace Get(string namespaceName)
    {
        ArgumentNullException.ThrowIfNull(namespaceName);

        return namespaceName switch
        {
            "" => None,
            XmlUri => Xml,
            XmlnsUri => Xmlns,
            _ => new(namespaceName),
        };
    }

    /// <summary>Gets a name in this namespace.</summary>
    /// <param name="localName">The local name.</param>
    /// <exception cref="ArgumentException">The name is not valid.</exception>
    public XName GetName(string localName)
    {
        ArgumentNullException.ThrowIfNull(localName);

        if (!XmlChar.IsNCName(localName))
            throw XName.InvalidName(localName);

        return new(this, localName);
    }

    /// <summary>Converts a URI to a namespace.</summary>
    /// <param name="namespaceName">The URI.</param>
    [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(namespaceName))]
    public static implicit operator XNamespace?(string? namespaceName) => namespaceName is null ? null : Get(namespaceName);

    /// <summary>Gets a name in a namespace.</summary>
    /// <param name="ns">The namespace.</param>
    /// <param name="localName">The local name.</param>
    public static XName operator +(XNamespace ns, string localName)
    {
        ArgumentNullException.ThrowIfNull(ns);
        return ns.GetName(localName);
    }

    /// <summary>Determines whether two namespaces are equal.</summary>
    /// <param name="left">The first namespace.</param>
    /// <param name="right">The second namespace.</param>
    public static bool operator ==(XNamespace? left, XNamespace? right) => left is null ? right is null : left.Equals(right);

    /// <summary>Determines whether two namespaces are different.</summary>
    /// <param name="left">The first namespace.</param>
    /// <param name="right">The second namespace.</param>
    public static bool operator !=(XNamespace? left, XNamespace? right) => !(left == right);

    /// <inheritdoc/>
    public bool Equals(XNamespace? other) =>
        ReferenceEquals(this, other) || (other is not null && NamespaceName == other.NamespaceName);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as XNamespace);

    /// <inheritdoc/>
    public override int GetHashCode() => NamespaceName.GetHashCode();

    /// <summary>Returns the URI of the namespace.</summary>
    public override string ToString() => NamespaceName;
}
