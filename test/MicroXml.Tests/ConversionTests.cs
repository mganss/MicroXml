using System;
using System.Collections.Generic;
using NUnit.Framework;
using SystemLinq = System.Xml.Linq;

namespace MicroXml.Tests;

/// <summary>
/// Compares conversions of values with System.Xml.Linq.
/// </summary>
[TestFixture]
public class ConversionTests
{
    static IEnumerable<object> Values() =>
    [
        true, false, 42, -1L, ulong.MaxValue, 1.5f, 1e20, 0.1, double.NaN, double.PositiveInfinity, float.NegativeInfinity, 1.50m, 'c', Guid.Parse("12345678-1234-1234-1234-123456789abc"),
        DayOfWeek.Friday,
        new DateTime(2020, 1, 2), new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc).AddTicks(1200000), new DateTime(2020, 7, 2, 3, 4, 5, DateTimeKind.Local),
        new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.Zero), new DateTimeOffset(2020, 1, 2, 3, 4, 5, 6, TimeSpan.FromMinutes(-90)),
        TimeSpan.Zero, TimeSpan.FromDays(2), TimeSpan.FromSeconds(-90.25), TimeSpan.FromHours(49), new TimeSpan(1), TimeSpan.MinValue, TimeSpan.MaxValue,
    ];

    [TestCaseSource(nameof(Values))]
    public void WritesLikeXDocument(object value)
    {
        Assert.That(new XElement("a", value).Value, Is.EqualTo(new SystemLinq.XElement("a", value).Value));
        Assert.That(new XAttribute("a", value).Value, Is.EqualTo(new SystemLinq.XAttribute("a", value).Value));
    }

    static void Same<T>(string text, Func<XElement, T> actual, Func<SystemLinq.XElement, T> expected)
    {
        object? expectedResult;

        try
        {
            expectedResult = expected(new SystemLinq.XElement("a", text));
        }
        catch (Exception e) when (e is FormatException or OverflowException)
        {
            Assert.That(() => actual(new XElement("a", text)), Throws.TypeOf(e.GetType()), typeof(T) + ": '" + text + "'");
            return;
        }

        object? result = actual(new XElement("a", text));
        Assert.That(result, Is.EqualTo(expectedResult), typeof(T) + ": '" + text + "'");

        if (result is DateTime d)
            Assert.That(d.Kind, Is.EqualTo(((DateTime)expectedResult!).Kind), text);
        if (result is DateTimeOffset o)
            Assert.That(o.Offset, Is.EqualTo(((DateTimeOffset)expectedResult!).Offset), text);
    }

    [TestCase("1")]
    [TestCase(" -1\n")]
    [TestCase("+5")]
    [TestCase("1.5")]
    [TestCase("1,5")]
    [TestCase("1e3")]
    [TestCase("99999999999")]
    [TestCase("99999999999999999999999")]
    [TestCase("INF")]
    [TestCase("-INF")]
    [TestCase("NaN")]
    [TestCase("true")]
    [TestCase(" false ")]
    [TestCase("True")]
    [TestCase("")]
    [TestCase("x")]
    public void ReadsNumbersLikeXDocument(string text)
    {
        Same(text, e => (bool)e, e => (bool)e);
        Same(text, e => (int)e, e => (int)e);
        Same(text, e => (uint)e, e => (uint)e);
        Same(text, e => (long)e, e => (long)e);
        Same(text, e => (ulong)e, e => (ulong)e);
        Same(text, e => (float)e, e => (float)e);
        Same(text, e => (double)e, e => (double)e);
        Same(text, e => (decimal)e, e => (decimal)e);
        Same(text, e => (Guid)e, e => (Guid)e);
    }

    [TestCase("2020-01-02")]
    [TestCase("2020-01-02Z")]
    [TestCase("2020-02-30")]
    [TestCase("0000-01-01")]
    [TestCase("2020-01-02T03:04:05")]
    [TestCase(" 2020-01-02T03:04:05Z ")]
    [TestCase("2020-07-02T03:04:05.1234567+02:00")]
    [TestCase("2020-07-02T03:04:05.12345678-05:30")]
    [TestCase("2020-01-02T03:04:05.9999999999")]
    [TestCase("2020-01-02T03:04:05+00:00")]
    [TestCase("2020-01-02T24:00:01")]
    [TestCase("2020-01-02T25:00:00")]
    [TestCase("2020-01-02T03:04:05.")]
    [TestCase("2020-01-02T03:04:05x")]
    [TestCase("20-01-02")]
    [TestCase("")]
    public void ReadsDatesLikeXDocument(string text)
    {
        Same(text, e => (DateTime)e, e => (DateTime)e);
        Same(text, e => (DateTimeOffset)e, e => (DateTimeOffset)e);
    }

    [TestCase("P1D")]
    [TestCase("PT0S")]
    [TestCase("-P1DT2H30M1.5S")]
    [TestCase("P1Y2M3DT4H5M6.7891234S")]
    [TestCase("P1M")]
    [TestCase("PT1M")]
    [TestCase("P1YT1M")]
    [TestCase("PT0.00000009S")]
    [TestCase("PT90M")]
    [TestCase("P")]
    [TestCase("PT")]
    [TestCase("P1DT")]
    [TestCase("P1")]
    [TestCase("PT1.5M")]
    [TestCase("P1H")]
    [TestCase("PT1S1M")]
    [TestCase("PT1S1")]
    [TestCase("P1D1Y")]
    [TestCase("1D")]
    [TestCase("+P1D")]
    [TestCase("P99999999D")]
    [TestCase("P9999999999999999999999D")]
    [TestCase("")]
    [TestCase("-P10675199DT2H48M5.4775808S")]
    public void ReadsDurationsLikeXDocument(string text) => Same(text, e => (TimeSpan)e, e => (TimeSpan)e);

    // not valid in XML Schema, but accepted by the conversion to DateTime in System.Xml.Linq
    [TestCase("2020-01-02T03:04")]
    [TestCase("2020-01-02 03:04:05")]
    [TestCase("2020-01-02T03:04:05+0200")]
    public void ReadsOtherDatesLikeXDocument(string text) => Same(text, e => (DateTime)e, e => (DateTime)e);

    [Test]
    public void ReadsEndOfDay() =>
        Assert.That((DateTime)new XElement("a", "2020-01-02T24:00:00"), Is.EqualTo(new DateTime(2020, 1, 3)));

    [Test]
    public void UsesUtcIfLocalTimeIsDisabled()
    {
        AppContext.SetSwitch("MicroXml.UseLocalTime", false);

        try
        {
            var time = (DateTime)new XElement("a", "2020-07-02T03:04:05+02:00");
            Assert.That((time, time.Kind), Is.EqualTo((new DateTime(2020, 7, 2, 1, 4, 5), DateTimeKind.Utc)));
            Assert.That(((DateTimeOffset)new XElement("a", "2020-07-02T03:04:05")).Offset, Is.EqualTo(TimeSpan.Zero));
            Assert.That(((DateTimeOffset)new XElement("a", "2020-07-02T03:04:05+02:00")).Offset, Is.EqualTo(TimeSpan.FromHours(2)));
        }
        finally
        {
            AppContext.SetSwitch("MicroXml.UseLocalTime", true);
        }
    }

    [Test]
    public void ConvertsMissingValues()
    {
        Assert.That((string?)(XElement?)null, Is.Null);
        Assert.That((int?)(XElement?)null, Is.Null);
        Assert.That((DateTime?)(XAttribute?)null, Is.Null);
        Assert.Throws<ArgumentNullException>(() => _ = (int)(XElement)null!);
        Assert.Throws<ArgumentNullException>(() => _ = (int)(XAttribute)null!);
        Assert.That((bool)new XAttribute("a", "1"));
        Assert.That((int?)new XAttribute("a", "1"), Is.EqualTo(1));
    }
}
