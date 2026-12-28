using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using SystemXml = System.Xml;
using SystemLinq = System.Xml.Linq;

namespace MicroXml.Tests;

/// <summary>
/// A test case of the W3C XML Conformance Test Suite.
/// </summary>
/// <param name="Id">The ID.</param>
/// <param name="Type">valid, invalid (well-formed, but not valid), not-wf (not well-formed), or error (reporting an error is optional).</param>
/// <param name="Entities">The kind of external entities a processor has to read to get the expected result: none, general, parameter, or both.</param>
/// <param name="File">The path of the document.</param>
/// <param name="Output">The path of the expected output in canonical form, if there is one.</param>
/// <param name="Namespaces">Whether the document conforms to Namespaces in XML.</param>
/// <param name="Description">The description.</param>
public sealed record W3CTestCase(string Id, string Type, string Entities, string File, string? Output, bool Namespaces, string Description)
{
    public override string ToString() => Id;
}

/// <summary>
/// Reads the W3C XML Conformance Test Suite (see W3C/README.md).
/// </summary>
public static class W3CTestSuite
{
    public static IReadOnlyList<W3CTestCase> Cases { get; } = Load();

    static List<W3CTestCase> Load()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "W3C", "xmlts20130923");

        if (!Directory.Exists(directory))
        {
            var temp = directory + "." + Guid.NewGuid().ToString("N");
            ZipFile.ExtractToDirectory(directory + ".zip", temp);
            Directory.Move(temp, directory);
        }

        // the catalog is split into external entities, which MicroXml does not read
        var settings = new SystemXml.XmlReaderSettings { DtdProcessing = SystemXml.DtdProcessing.Parse, XmlResolver = new SystemXml.XmlUrlResolver() };
        using var reader = SystemXml.XmlReader.Create(Path.Combine(directory, "xmlconf", "xmlconf.xml"), settings);

        return SystemLinq.XDocument.Load(reader, SystemLinq.LoadOptions.SetBaseUri).Descendants("TEST").Where(IsApplicable).Select(Create).ToList();
    }

    // MicroXml implements XML 1.0 (fifth edition) and Namespaces in XML 1.0
    static bool IsApplicable(SystemLinq.XElement test) =>
        (string?)test.Attribute("RECOMMENDATION") is not ("XML1.1" or "NS1.1")
        && (string?)test.Attribute("VERSION") is null or "1.0"
        && ((string?)test.Attribute("EDITION"))?.Split(' ').Contains("5") != false;

    static W3CTestCase Create(SystemLinq.XElement test)
    {
        // the base URI is the URI of the catalog file that contains the test
        var directory = Path.GetDirectoryName(new Uri(test.BaseUri).LocalPath)!;

        return new(
            (string)test.Attribute("ID")!,
            (string)test.Attribute("TYPE")!,
            (string?)test.Attribute("ENTITIES") ?? "none",
            Path.Combine(directory, (string)test.Attribute("URI")!),
            test.Attribute("OUTPUT") is { } output ? Path.Combine(directory, output.Value) : null,
            (string?)test.Attribute("NAMESPACE") != "no",
            string.Join(' ', test.Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));
    }
}
