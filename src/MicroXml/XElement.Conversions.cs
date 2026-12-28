using System;
using System.Diagnostics.CodeAnalysis;

namespace MicroXml;

// Conversion operators. Only the ones that an app uses end up in its binary.
partial class XElement
{
    /// <summary>Gets the text content of an element, or <c>null</c> if the element is <c>null</c>.</summary>
    /// <param name="element">The element.</param>
    [return: NotNullIfNotNull(nameof(element))]
    public static explicit operator string?(XElement? element) => element?.Value;

    /// <summary>Converts the text content of an element to a <see cref="bool"/>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="ArgumentNullException">The element is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator bool(XElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return XmlValue.ToBoolean(element.Value);
    }

    /// <summary>Converts the text content of an element to a <see cref="bool"/>, or returns <c>null</c> if the element is <c>null</c>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(element))]
    public static explicit operator bool?(XElement? element) => element == null ? null : XmlValue.ToBoolean(element.Value);

    /// <summary>Converts the text content of an element to a <see cref="int"/>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="ArgumentNullException">The element is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator int(XElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return XmlValue.ToInt32(element.Value);
    }

    /// <summary>Converts the text content of an element to a <see cref="int"/>, or returns <c>null</c> if the element is <c>null</c>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(element))]
    public static explicit operator int?(XElement? element) => element == null ? null : XmlValue.ToInt32(element.Value);

    /// <summary>Converts the text content of an element to a <see cref="uint"/>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="ArgumentNullException">The element is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator uint(XElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return XmlValue.ToUInt32(element.Value);
    }

    /// <summary>Converts the text content of an element to a <see cref="uint"/>, or returns <c>null</c> if the element is <c>null</c>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(element))]
    public static explicit operator uint?(XElement? element) => element == null ? null : XmlValue.ToUInt32(element.Value);

    /// <summary>Converts the text content of an element to a <see cref="long"/>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="ArgumentNullException">The element is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator long(XElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return XmlValue.ToInt64(element.Value);
    }

    /// <summary>Converts the text content of an element to a <see cref="long"/>, or returns <c>null</c> if the element is <c>null</c>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(element))]
    public static explicit operator long?(XElement? element) => element == null ? null : XmlValue.ToInt64(element.Value);

    /// <summary>Converts the text content of an element to a <see cref="ulong"/>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="ArgumentNullException">The element is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator ulong(XElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return XmlValue.ToUInt64(element.Value);
    }

    /// <summary>Converts the text content of an element to a <see cref="ulong"/>, or returns <c>null</c> if the element is <c>null</c>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(element))]
    public static explicit operator ulong?(XElement? element) => element == null ? null : XmlValue.ToUInt64(element.Value);

    /// <summary>Converts the text content of an element to a <see cref="float"/>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="ArgumentNullException">The element is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator float(XElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return XmlValue.ToSingle(element.Value);
    }

    /// <summary>Converts the text content of an element to a <see cref="float"/>, or returns <c>null</c> if the element is <c>null</c>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(element))]
    public static explicit operator float?(XElement? element) => element == null ? null : XmlValue.ToSingle(element.Value);

    /// <summary>Converts the text content of an element to a <see cref="double"/>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="ArgumentNullException">The element is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator double(XElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return XmlValue.ToDouble(element.Value);
    }

    /// <summary>Converts the text content of an element to a <see cref="double"/>, or returns <c>null</c> if the element is <c>null</c>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(element))]
    public static explicit operator double?(XElement? element) => element == null ? null : XmlValue.ToDouble(element.Value);

    /// <summary>Converts the text content of an element to a <see cref="decimal"/>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="ArgumentNullException">The element is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator decimal(XElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return XmlValue.ToDecimal(element.Value);
    }

    /// <summary>Converts the text content of an element to a <see cref="decimal"/>, or returns <c>null</c> if the element is <c>null</c>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(element))]
    public static explicit operator decimal?(XElement? element) => element == null ? null : XmlValue.ToDecimal(element.Value);

    /// <summary>Converts the text content of an element to a <see cref="DateTime"/>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="ArgumentNullException">The element is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator DateTime(XElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return XmlValue.ToDateTime(element.Value);
    }

    /// <summary>Converts the text content of an element to a <see cref="DateTime"/>, or returns <c>null</c> if the element is <c>null</c>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(element))]
    public static explicit operator DateTime?(XElement? element) => element == null ? null : XmlValue.ToDateTime(element.Value);

    /// <summary>Converts the text content of an element to a <see cref="DateTimeOffset"/>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="ArgumentNullException">The element is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator DateTimeOffset(XElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return XmlValue.ToDateTimeOffset(element.Value);
    }

    /// <summary>Converts the text content of an element to a <see cref="DateTimeOffset"/>, or returns <c>null</c> if the element is <c>null</c>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(element))]
    public static explicit operator DateTimeOffset?(XElement? element) => element == null ? null : XmlValue.ToDateTimeOffset(element.Value);

    /// <summary>Converts the text content of an element to a <see cref="TimeSpan"/>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="ArgumentNullException">The element is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator TimeSpan(XElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return XmlValue.ToTimeSpan(element.Value);
    }

    /// <summary>Converts the text content of an element to a <see cref="TimeSpan"/>, or returns <c>null</c> if the element is <c>null</c>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(element))]
    public static explicit operator TimeSpan?(XElement? element) => element == null ? null : XmlValue.ToTimeSpan(element.Value);

    /// <summary>Converts the text content of an element to a <see cref="Guid"/>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="ArgumentNullException">The element is <c>null</c>.</exception>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    public static explicit operator Guid(XElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return XmlValue.ToGuid(element.Value);
    }

    /// <summary>Converts the text content of an element to a <see cref="Guid"/>, or returns <c>null</c> if the element is <c>null</c>.</summary>
    /// <param name="element">The element.</param>
    /// <exception cref="FormatException">The text is not a valid value.</exception>
    [return: NotNullIfNotNull(nameof(element))]
    public static explicit operator Guid?(XElement? element) => element == null ? null : XmlValue.ToGuid(element.Value);
}
