using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace MicroXml.Tests;

/// <summary>
/// Runs the W3C XML Conformance Test Suite (see W3C/README.md).
/// </summary>
[TestFixture]
public partial class ConformanceTests
{
    static IEnumerable<TestCaseData> Cases(Func<W3CTestCase, bool> predicate) =>
        W3CTestSuite.Cases.Where(predicate).Select(c => new TestCaseData(c).SetName($"{{m}}({c.Id})"));

    static IEnumerable<TestCaseData> WellFormedCases() => Cases(IsWellFormed);
    static IEnumerable<TestCaseData> NotWellFormedCases() => Cases(c => c.Type == "not-wf" && c.Entities == "none");
    static IEnumerable<TestCaseData> OutputCases() => Cases(c => IsWellFormed(c) && c.Output != null && c.Entities == "none" && c.Id != InstructionInSubset);
    static IEnumerable<TestCaseData> OptionalCases() => Cases(c => c.Type == "error" || (c.Type == "not-wf" && c.Entities != "none"));

    static bool IsWellFormed(W3CTestCase test) => test.Type is "valid" or "invalid";

    // The document contains a reference in an attribute value to an entity that is declared in the external subset. This is only an error
    // because MicroXml does not read that. The suite marks the test accordingly (ENTITIES="parameter").
    const string UndeclaredEntityInAttribute = "not-sa03";

    // The expected output contains a processing instruction from the internal subset, which the reader does not report.
    const string InstructionInSubset = "ibm-valid-P29-ibm29v01.xml";

    // XmlReader is tested with a tiny buffer, too, so that every token is split at some point
    static void Read(W3CTestCase test, int bufferSize = 4096)
    {
        using var stream = File.OpenRead(test.File);
        var reader = new XmlReader(new XmlStreamReader(stream), bufferSize) { Namespaces = test.Namespaces };

        while (reader.Read())
        {
        }
    }

    [Test]
    public void TestSuiteIsComplete()
    {
        Assert.That((WellFormedCases().Count(), NotWellFormedCases().Count(), OptionalCases().Count(), OutputCases().Count()),
            Is.EqualTo((957, 951, 93, 261)));
    }

    [TestCaseSource(nameof(WellFormedCases))]
    public void Accepts(W3CTestCase test)
    {
        if (test.Id == UndeclaredEntityInAttribute)
        {
            Assert.Throws<XmlException>(() => Read(test));
            return;
        }

        Assert.DoesNotThrow(() => Read(test), test.Description);
        Assert.DoesNotThrow(() => Read(test, 2), test.Description);
    }

    [TestCaseSource(nameof(NotWellFormedCases))]
    public void Rejects(W3CTestCase test)
    {
        Assert.Throws<XmlException>(() => Read(test), test.Description);
        Assert.Throws<XmlException>(() => Read(test, 2), test.Description);
    }

    /// <summary>
    /// Processors may accept or reject these documents: either reporting the error is optional, or it can only be detected by reading
    /// external entities.
    /// </summary>
    [TestCaseSource(nameof(OptionalCases))]
    public void DoesNotCrash(W3CTestCase test)
    {
        try
        {
            Read(test);
        }
        catch (XmlException)
        {
            // rejecting is allowed
        }
    }

    [GeneratedRegex(@"<!DOCTYPE.*?\]>\n?", RegexOptions.Singleline)]
    private static partial Regex DocumentType();

    [TestCaseSource(nameof(OutputCases))]
    public void ProducesExpectedOutput(W3CTestCase test)
    {
        // some expected outputs contain a document type declaration with the declared notations, which the reader does not report
        var expected = DocumentType().Replace(File.ReadAllText(test.Output!).Replace("\r\n", "\n"), "");

        Assert.That(GetCanonicalForm(test, 4096), Is.EqualTo(expected), test.Description);
        Assert.That(GetCanonicalForm(test, 2), Is.EqualTo(expected), test.Description);
    }

    /// <summary>
    /// Converts a document to the canonical form of the test suite.
    /// </summary>
    static string GetCanonicalForm(W3CTestCase test, int bufferSize)
    {
        using var stream = File.OpenRead(test.File);
        var reader = new XmlReader(new XmlStreamReader(stream), bufferSize) { Namespaces = test.Namespaces };
        var output = new StringBuilder();

        while (reader.Read())
        {
            switch (reader.NodeType)
            {
                case XmlNodeType.Element:
                    var attributes = new SortedDictionary<string, string>(StringComparer.Ordinal);

                    while (reader.MoveToNextAttribute())
                        attributes.Add(reader.Name, reader.Value);

                    reader.MoveToElement();
                    output.Append('<').Append(reader.Name);

                    foreach (var (name, value) in attributes)
                        output.Append(' ').Append(name).Append("=\"").Append(Escape(value)).Append('"');

                    output.Append('>');

                    if (reader.IsEmptyElement)
                        output.Append("</").Append(reader.Name).Append('>');
                    break;

                case XmlNodeType.EndElement:
                    output.Append("</").Append(reader.Name).Append('>');
                    break;

                case XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.SignificantWhitespace:
                    output.Append(Escape(reader.Value));
                    break;

                case XmlNodeType.Whitespace when reader.Depth > 0:
                    output.Append(Escape(reader.Value));
                    break;

                case XmlNodeType.ProcessingInstruction:
                    output.Append("<?").Append(reader.Name).Append(' ').Append(reader.Value).Append("?>");
                    break;
            }
        }

        return output.ToString();
    }

    static string Escape(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;")
        .Replace("\t", "&#9;").Replace("\n", "&#10;").Replace("\r", "&#13;");
}
