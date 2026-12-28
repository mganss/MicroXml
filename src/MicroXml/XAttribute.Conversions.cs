using System;
using System.Diagnostics.CodeAnalysis;

namespace MicroXml;

// Conversion operators. Only the ones that an app uses end up in its binary.
partial class XAttribute
{
    /// <summary>Gets the value of an attribute, or <c>null</c> if the attribute is <c>null</c>.</summary>
    /// <param name="attribute">The attribute.</param>
    [return: NotNullIfNotNull(nameof(attribute))]
    public static explicit operator string?(XAttribute? attribute) => attribute?.Value;

    /// <summary>Converts the value of an attribute to a <see cref="bool"/>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="ArgumentNullException">The attribute is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator bool(XAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        return XmlValue.ToBoolean(attribute.Value);
    }

    /// <summary>Converts the value of an attribute to a <see cref="bool"/>, or returns <c>null</c> if the attribute is <c>null</c>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(attribute))]
    public static explicit operator bool?(XAttribute? attribute) => attribute == null ? null : XmlValue.ToBoolean(attribute.Value);

    /// <summary>Converts the value of an attribute to a <see cref="int"/>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="ArgumentNullException">The attribute is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator int(XAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        return XmlValue.ToInt32(attribute.Value);
    }

    /// <summary>Converts the value of an attribute to a <see cref="int"/>, or returns <c>null</c> if the attribute is <c>null</c>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(attribute))]
    public static explicit operator int?(XAttribute? attribute) => attribute == null ? null : XmlValue.ToInt32(attribute.Value);

    /// <summary>Converts the value of an attribute to a <see cref="uint"/>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="ArgumentNullException">The attribute is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator uint(XAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        return XmlValue.ToUInt32(attribute.Value);
    }

    /// <summary>Converts the value of an attribute to a <see cref="uint"/>, or returns <c>null</c> if the attribute is <c>null</c>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(attribute))]
    public static explicit operator uint?(XAttribute? attribute) => attribute == null ? null : XmlValue.ToUInt32(attribute.Value);

    /// <summary>Converts the value of an attribute to a <see cref="long"/>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="ArgumentNullException">The attribute is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator long(XAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        return XmlValue.ToInt64(attribute.Value);
    }

    /// <summary>Converts the value of an attribute to a <see cref="long"/>, or returns <c>null</c> if the attribute is <c>null</c>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(attribute))]
    public static explicit operator long?(XAttribute? attribute) => attribute == null ? null : XmlValue.ToInt64(attribute.Value);

    /// <summary>Converts the value of an attribute to a <see cref="ulong"/>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="ArgumentNullException">The attribute is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator ulong(XAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        return XmlValue.ToUInt64(attribute.Value);
    }

    /// <summary>Converts the value of an attribute to a <see cref="ulong"/>, or returns <c>null</c> if the attribute is <c>null</c>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(attribute))]
    public static explicit operator ulong?(XAttribute? attribute) => attribute == null ? null : XmlValue.ToUInt64(attribute.Value);

    /// <summary>Converts the value of an attribute to a <see cref="float"/>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="ArgumentNullException">The attribute is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator float(XAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        return XmlValue.ToSingle(attribute.Value);
    }

    /// <summary>Converts the value of an attribute to a <see cref="float"/>, or returns <c>null</c> if the attribute is <c>null</c>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(attribute))]
    public static explicit operator float?(XAttribute? attribute) => attribute == null ? null : XmlValue.ToSingle(attribute.Value);

    /// <summary>Converts the value of an attribute to a <see cref="double"/>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="ArgumentNullException">The attribute is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator double(XAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        return XmlValue.ToDouble(attribute.Value);
    }

    /// <summary>Converts the value of an attribute to a <see cref="double"/>, or returns <c>null</c> if the attribute is <c>null</c>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(attribute))]
    public static explicit operator double?(XAttribute? attribute) => attribute == null ? null : XmlValue.ToDouble(attribute.Value);

    /// <summary>Converts the value of an attribute to a <see cref="decimal"/>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="ArgumentNullException">The attribute is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator decimal(XAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        return XmlValue.ToDecimal(attribute.Value);
    }

    /// <summary>Converts the value of an attribute to a <see cref="decimal"/>, or returns <c>null</c> if the attribute is <c>null</c>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(attribute))]
    public static explicit operator decimal?(XAttribute? attribute) => attribute == null ? null : XmlValue.ToDecimal(attribute.Value);

    /// <summary>Converts the value of an attribute to a <see cref="DateTime"/>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="ArgumentNullException">The attribute is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator DateTime(XAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        return XmlValue.ToDateTime(attribute.Value);
    }

    /// <summary>Converts the value of an attribute to a <see cref="DateTime"/>, or returns <c>null</c> if the attribute is <c>null</c>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(attribute))]
    public static explicit operator DateTime?(XAttribute? attribute) => attribute == null ? null : XmlValue.ToDateTime(attribute.Value);

    /// <summary>Converts the value of an attribute to a <see cref="DateTimeOffset"/>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="ArgumentNullException">The attribute is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator DateTimeOffset(XAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        return XmlValue.ToDateTimeOffset(attribute.Value);
    }

    /// <summary>Converts the value of an attribute to a <see cref="DateTimeOffset"/>, or returns <c>null</c> if the attribute is <c>null</c>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(attribute))]
    public static explicit operator DateTimeOffset?(XAttribute? attribute) => attribute == null ? null : XmlValue.ToDateTimeOffset(attribute.Value);

    /// <summary>Converts the value of an attribute to a <see cref="TimeSpan"/>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="ArgumentNullException">The attribute is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator TimeSpan(XAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        return XmlValue.ToTimeSpan(attribute.Value);
    }

    /// <summary>Converts the value of an attribute to a <see cref="TimeSpan"/>, or returns <c>null</c> if the attribute is <c>null</c>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(attribute))]
    public static explicit operator TimeSpan?(XAttribute? attribute) => attribute == null ? null : XmlValue.ToTimeSpan(attribute.Value);

    /// <summary>Converts the value of an attribute to a <see cref="Guid"/>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="ArgumentNullException">The attribute is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator Guid(XAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        return XmlValue.ToGuid(attribute.Value);
    }

    /// <summary>Converts the value of an attribute to a <see cref="Guid"/>, or returns <c>null</c> if the attribute is <c>null</c>.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(attribute))]
    public static explicit operator Guid?(XAttribute? attribute) => attribute == null ? null : XmlValue.ToGuid(attribute.Value);
}
