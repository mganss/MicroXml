using System;

namespace MicroXml;

/// <summary>
/// Text.
/// </summary>
public class XText : XNode
{
    string value;

    /// <summary>Initializes a new instance of the <see cref="XText"/> class.</summary>
    /// <param name="value">The text.</param>
    public XText(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>Initializes a new instance of the <see cref="XText"/> class as a copy.</summary>
    /// <param name="other">The node to copy.</param>
    public XText(XText other)
    {
        ArgumentNullException.ThrowIfNull(other);
        value = other.value;
    }

    /// <inheritdoc/>
    public override XmlNodeType NodeType => XmlNodeType.Text;

    /// <summary>Gets or sets the text.</summary>
    public string Value
    {
        get => value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            this.value = value;
        }
    }

    internal override XNode Clone() => new XText(this);

    /// <inheritdoc/>
    public override void WriteTo(XmlWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteString(value);
    }

    internal override bool ShallowEquals(XNode other) => base.ShallowEquals(other) && value == ((XText)other).value;
}

/// <summary>
/// A CDATA section.
/// </summary>
public class XCData : XText
{
    /// <summary>Initializes a new instance of the <see cref="XCData"/> class.</summary>
    /// <param name="value">The text.</param>
    public XCData(string value) : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XCData"/> class as a copy.</summary>
    /// <param name="other">The node to copy.</param>
    public XCData(XCData other) : base(other)
    {
    }

    /// <inheritdoc/>
    public override XmlNodeType NodeType => XmlNodeType.CDATA;

    internal override XNode Clone() => new XCData(this);

    /// <inheritdoc/>
    public override void WriteTo(XmlWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteCData(Value);
    }
}

/// <summary>
/// A comment.
/// </summary>
public class XComment : XNode
{
    string value;

    /// <summary>Initializes a new instance of the <see cref="XComment"/> class.</summary>
    /// <param name="value">The text of the comment.</param>
    public XComment(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>Initializes a new instance of the <see cref="XComment"/> class as a copy.</summary>
    /// <param name="other">The node to copy.</param>
    public XComment(XComment other)
    {
        ArgumentNullException.ThrowIfNull(other);
        value = other.value;
    }

    /// <inheritdoc/>
    public override XmlNodeType NodeType => XmlNodeType.Comment;

    /// <summary>Gets or sets the text of the comment.</summary>
    public string Value
    {
        get => value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            this.value = value;
        }
    }

    internal override XNode Clone() => new XComment(this);

    /// <inheritdoc/>
    public override void WriteTo(XmlWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteComment(value);
    }

    internal override bool ShallowEquals(XNode other) => base.ShallowEquals(other) && value == ((XComment)other).value;
}

/// <summary>
/// A processing instruction.
/// </summary>
public class XProcessingInstruction : XNode
{
    string target;
    string data;

    /// <summary>Initializes a new instance of the <see cref="XProcessingInstruction"/> class.</summary>
    /// <param name="target">The target.</param>
    /// <param name="data">The data.</param>
    /// <exception cref="ArgumentException">The target is not a valid name.</exception>
    public XProcessingInstruction(string target, string data)
    {
        CheckTarget(target);
        ArgumentNullException.ThrowIfNull(data);
        this.target = target;
        this.data = data;
    }

    /// <summary>Initializes a new instance of the <see cref="XProcessingInstruction"/> class as a copy.</summary>
    /// <param name="other">The node to copy.</param>
    public XProcessingInstruction(XProcessingInstruction other)
    {
        ArgumentNullException.ThrowIfNull(other);
        target = other.target;
        data = other.data;
    }

    static void CheckTarget(string target)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (!XmlChar.IsNCName(target) || target.Equals("xml", StringComparison.OrdinalIgnoreCase))
            throw XName.InvalidName(target);
    }

    /// <inheritdoc/>
    public override XmlNodeType NodeType => XmlNodeType.ProcessingInstruction;

    /// <summary>Gets or sets the target.</summary>
    /// <exception cref="ArgumentException">The target is not a valid name.</exception>
    public string Target
    {
        get => target;
        set
        {
            CheckTarget(value);
            target = value;
        }
    }

    /// <summary>Gets or sets the data.</summary>
    public string Data
    {
        get => data;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            data = value;
        }
    }

    internal override XNode Clone() => new XProcessingInstruction(this);

    /// <inheritdoc/>
    public override void WriteTo(XmlWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteProcessingInstruction(target, data);
    }

    internal override bool ShallowEquals(XNode other) =>
        base.ShallowEquals(other) && target == ((XProcessingInstruction)other).target && data == ((XProcessingInstruction)other).data;
}

/// <summary>
/// A document type declaration.
/// </summary>
public class XDocumentType : XNode
{
    /// <summary>Initializes a new instance of the <see cref="XDocumentType"/> class.</summary>
    /// <param name="name">The name of the root element.</param>
    /// <param name="publicId">The public identifier or <c>null</c>.</param>
    /// <param name="systemId">The system identifier or <c>null</c>.</param>
    /// <param name="internalSubset">The internal subset or <c>null</c>.</param>
    public XDocumentType(string name, string? publicId, string? systemId, string? internalSubset)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        Name = name;
        PublicId = publicId;
        SystemId = systemId;
        InternalSubset = internalSubset ?? "";
    }

    /// <summary>Initializes a new instance of the <see cref="XDocumentType"/> class as a copy.</summary>
    /// <param name="other">The node to copy.</param>
    public XDocumentType(XDocumentType other)
    {
        ArgumentNullException.ThrowIfNull(other);
        Name = other.Name;
        PublicId = other.PublicId;
        SystemId = other.SystemId;
        InternalSubset = other.InternalSubset;
    }

    /// <inheritdoc/>
    public override XmlNodeType NodeType => XmlNodeType.DocumentType;

    /// <summary>Gets or sets the name of the root element.</summary>
    public string Name { get; set; }

    /// <summary>Gets or sets the public identifier.</summary>
    public string? PublicId { get; set; }

    /// <summary>Gets or sets the system identifier.</summary>
    public string? SystemId { get; set; }

    /// <summary>Gets or sets the internal subset, i.e. the text between <c>[</c> and <c>]</c>.</summary>
    public string InternalSubset { get; set; }

    internal override XNode Clone() => new XDocumentType(this);

    /// <inheritdoc/>
    public override void WriteTo(XmlWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteDocType(Name, PublicId, SystemId, InternalSubset);
    }

    internal override bool ShallowEquals(XNode other) =>
        other is XDocumentType o && Name == o.Name && PublicId == o.PublicId && SystemId == o.SystemId && InternalSubset == o.InternalSubset;
}

/// <summary>
/// An XML declaration.
/// </summary>
public class XDeclaration
{
    /// <summary>Initializes a new instance of the <see cref="XDeclaration"/> class.</summary>
    /// <param name="version">The version of XML, usually <c>1.0</c>.</param>
    /// <param name="encoding">The name of the encoding or <c>null</c>.</param>
    /// <param name="standalone"><c>yes</c>, <c>no</c>, or <c>null</c>.</param>
    public XDeclaration(string? version, string? encoding, string? standalone)
    {
        Version = version;
        Encoding = encoding;
        Standalone = standalone;
    }

    /// <summary>Initializes a new instance of the <see cref="XDeclaration"/> class as a copy.</summary>
    /// <param name="other">The declaration to copy.</param>
    public XDeclaration(XDeclaration other)
    {
        ArgumentNullException.ThrowIfNull(other);
        Version = other.Version;
        Encoding = other.Encoding;
        Standalone = other.Standalone;
    }

    /// <summary>Gets or sets the version of XML.</summary>
    public string? Version { get; set; }

    /// <summary>Gets or sets the name of the encoding.</summary>
    public string? Encoding { get; set; }

    /// <summary>Gets or sets whether the document is independent of external declarations (<c>yes</c> or <c>no</c>).</summary>
    public string? Standalone { get; set; }

    /// <summary>Returns the XML declaration.</summary>
    public override string ToString()
    {
        var s = "<?xml version=\"" + (Version ?? "1.0") + "\"";

        if (Encoding != null)
            s += " encoding=\"" + Encoding + "\"";

        if (Standalone != null)
            s += " standalone=\"" + Standalone + "\"";

        return s + "?>";
    }
}
