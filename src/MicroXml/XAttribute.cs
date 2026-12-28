using System;

namespace MicroXml;

/// <summary>
/// An attribute.
/// </summary>
/// <remarks>
/// The value can be converted to common types with a cast, e.g. <c>(int)attribute</c>, or <c>(int?)attribute</c> if the attribute can be
/// missing.
/// </remarks>
public partial class XAttribute : XObject
{
    internal XAttribute? next;
    string value;

    /// <summary>Initializes a new instance of the <see cref="XAttribute"/> class.</summary>
    /// <param name="name">The name.</param>
    /// <param name="value">The value. Objects other than strings are converted to text.</param>
    public XAttribute(XName name, object value)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(value);
        Name = name;
        this.value = value as string ?? XmlValue.ToString(value);
    }

    // avoids the reference to the conversion code when loading documents
    internal XAttribute(XName name, string value)
    {
        Name = name;
        this.value = value;
    }

    /// <summary>Initializes a new instance of the <see cref="XAttribute"/> class as a copy.</summary>
    /// <param name="other">The attribute to copy.</param>
    public XAttribute(XAttribute other)
    {
        ArgumentNullException.ThrowIfNull(other);
        Name = other.Name;
        value = other.value;
    }

    /// <inheritdoc/>
    public override XmlNodeType NodeType => XmlNodeType.Attribute;

    /// <summary>Gets the name.</summary>
    public XName Name { get; }

    /// <summary>Gets or sets the value.</summary>
    public string Value
    {
        get => value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            this.value = value;
        }
    }

    /// <summary>Gets a value indicating whether this attribute is a namespace declaration.</summary>
    public bool IsNamespaceDeclaration =>
        Name.NamespaceName.Length == 0 ? Name.LocalName == "xmlns" : Name.Namespace == XNamespace.Xmlns;

    /// <summary>Gets the next attribute of the element, or <c>null</c> if there is none.</summary>
    public XAttribute? NextAttribute => next;

    /// <summary>Gets the previous attribute of the element, or <c>null</c> if there is none.</summary>
    public XAttribute? PreviousAttribute
    {
        get
        {
            var attribute = Parent?.FirstAttribute;

            if (attribute == this)
                return null;

            while (attribute != null && attribute.next != this)
                attribute = attribute.next;

            return attribute;
        }
    }

    /// <summary>Removes this attribute from its element.</summary>
    /// <exception cref="InvalidOperationException">The attribute has no parent.</exception>
    public void Remove()
    {
        if (Parent == null)
            throw new InvalidOperationException("The attribute has no parent.");

        Parent.RemoveAttribute(this);
    }

    /// <summary>Sets the value.</summary>
    /// <param name="value">The value. Objects other than strings are converted to text.</param>
    public void SetValue(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value as string ?? XmlValue.ToString(value);
    }

    /// <summary>Returns the attribute as XML, e.g. <c>id="1"</c>.</summary>
    public override string ToString()
    {
        var writer = new XmlWriter();
        writer.WriteStartElement("a");
        // for a prefixed name, only the attribute itself is of interest, not the generated namespace declaration
        writer.AddAttribute(Name, value);
        writer.WriteEndElement();

        var xml = writer.ToString();
        var end = xml.IndexOf('"', xml.IndexOf('"') + 1) + 1;

        return xml[3..end];
    }
}
