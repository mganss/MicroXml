using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SystemLinq = System.Xml.Linq;
using SystemXml = System.Xml;

namespace MicroXml.Tests;

/// <summary>
/// Loads all documents of the W3C XML Conformance Test Suite with MicroXml and with System.Xml.Linq and compares the results.
/// </summary>
[TestFixture]
public class XDocumentComparisonTests
{
    // documents for which the results are different on purpose
    static readonly string[] Differences =
    [
        // Declarations follow a reference to an external parameter entity that is not read. XML 1.0 (section 5.1) requires that they are
        // ignored in this case, but System.Xml uses them.
        "valid-sa-097",
        "valid-not-sa-026",
        // System.Xml.Linq does not write a line break between a processing instruction and the root element if they follow white space.
        "o-p27pass4",
    ];

    static IEnumerable<TestCaseData> Files() =>
        W3CTestSuite.Cases.Where(c => c.Namespaces && !Differences.Contains(c.Id)).DistinctBy(c => c.File).Select(c => new TestCaseData(c).SetName($"{{m}}({c.Id})"));

    static SystemLinq.XDocument? LoadExpected(string file, SystemLinq.LoadOptions options)
    {
        using var stream = File.OpenRead(file);
        var settings = new SystemXml.XmlReaderSettings
        {
            DtdProcessing = SystemXml.DtdProcessing.Parse,
            XmlResolver = null,
            IgnoreWhitespace = (options & SystemLinq.LoadOptions.PreserveWhitespace) == 0,
        };

        try
        {
            using var reader = SystemXml.XmlReader.Create(stream, settings);
            return SystemLinq.XDocument.Load(reader, options);
        }
        catch (Exception e) when (e is SystemXml.XmlException or ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    [TestCaseSource(nameof(Files))]
    public void LoadsSameDocument(W3CTestCase test)
    {
        Compare(test, LoadOptions.None, SystemLinq.LoadOptions.None);
        Compare(test, LoadOptions.PreserveWhitespace, SystemLinq.LoadOptions.PreserveWhitespace);
    }

    static void Compare(W3CTestCase test, LoadOptions options, SystemLinq.LoadOptions systemOptions)
    {
        var expected = LoadExpected(test.File, systemOptions);

        if (expected == null)
            return;

        XDocument actual;

        try
        {
            actual = XDocument.Load(test.File, options);
        }
        catch (XmlException)
        {
            if (test.Type is "not-wf" or "error")
                return;

            throw;
        }

        Assert.That(Dump(actual), Is.EqualTo(Dump(expected)));

        // System.Xml.Linq replaces line ends within values and writes empty internal subsets
        Assert.That(NormalizeLineEnds(actual.ToString()), Is.EqualTo(NormalizeLineEnds(expected.ToString())));
        Assert.That(NormalizeLineEnds(actual.ToString(SaveOptions.DisableFormatting)),
            Is.EqualTo(NormalizeLineEnds(expected.ToString(SystemLinq.SaveOptions.DisableFormatting))));

        // round trip
        var copy = XDocument.Parse(actual.ToString(SaveOptions.DisableFormatting), LoadOptions.PreserveWhitespace);
        Assert.That(Dump(copy), Is.EqualTo(Dump(actual)));
        Assert.That(XNode.DeepEquals(new XDocument(actual), actual));
    }

    static string NormalizeLineEnds(string s) => s.Replace("&#xD;", "\r").Replace("\r\n", "\n").Replace('\r', '\n').Replace("[]>", ">");

    static string Dump(XDocument document)
    {
        var s = new StringBuilder();

        foreach (var node in document.DescendantNodes())
        {
            s.Append(node.Ancestors().Count()).Append(' ').Append(node.NodeType).Append(' ');
            s.AppendLine(node switch
            {
                XElement e => e.Name + " " + e.IsEmpty + " " + string.Join(' ', e.Attributes().Select(a => a.Name + "=" + a.Value)),
                XText t => t.Value,
                XComment c => c.Value,
                XProcessingInstruction p => p.Target + " " + p.Data,
                XDocumentType d => d.Name + " " + d.PublicId + " " + d.SystemId + " " + d.InternalSubset,
                _ => "",
            });
        }

        return s.ToString();
    }

    static string Dump(SystemLinq.XDocument document)
    {
        var s = new StringBuilder();

        foreach (var node in document.DescendantNodes())
        {
            s.Append(node.Ancestors().Count()).Append(' ').Append(node.NodeType).Append(' ');
            s.AppendLine(node switch
            {
                SystemLinq.XElement e => e.Name + " " + e.IsEmpty + " " + string.Join(' ', e.Attributes().Select(a => a.Name + "=" + a.Value)),
                SystemLinq.XText t => t.Value,
                SystemLinq.XComment c => c.Value,
                SystemLinq.XProcessingInstruction p => p.Target + " " + p.Data,
                SystemLinq.XDocumentType d => d.Name + " " + d.PublicId + " " + d.SystemId + " " + d.InternalSubset,
                _ => "",
            });
        }

        return s.ToString();
    }
}
