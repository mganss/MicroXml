MicroXml
========

[![NuGet version](https://badge.fury.io/nu/MicroXml.svg)](https://badge.fury.io/nu/MicroXml)
[![Build status](https://github.com/mganss/MicroXml/actions/workflows/build.yml/badge.svg?branch=master)](https://github.com/mganss/MicroXml/actions/workflows/build.yml)
[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=mganss_MicroXml&metric=coverage)](https://sonarcloud.io/dashboard?id=mganss_MicroXml)
[![Sonarcloud Quality Gate](https://sonarcloud.io/api/project_badges/measure?project=mganss_MicroXml&metric=alert_status)](https://sonarcloud.io/dashboard?id=mganss_MicroXml)

[![net10.0](https://img.shields.io/badge/net-10.0-brightgreen.svg)](https://img.shields.io/badge/net-10.0-brightgreen.svg)

MicroXml is a minimal XML library for .NET, optimized for [Native AOT](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)
and trimming. Use it where you need XML support and want the smallest binary possible.

It has the API of LINQ to XML (`XDocument`, `XElement`, ...), so for most code, switching from `System.Xml.Linq` means changing a `using`.
It is the sister library of [MicroJson](https://github.com/mganss/MicroJson).

Binary size
-----------

Size added by the same small programs to a Native AOT hello world, measured on win-x64 with .NET 10, `InvariantGlobalization`, and
`UseSystemResourceKeys`:

| | Added to baseline |
|---|---:|
| MicroXml `XDocument` (parse, modify, and write a document) | 99 KB |
| MicroXml `XDocument`, `MicroXml.SupportDtd` off | 78 KB |
| System.Xml.Linq `XDocument` | 5304 KB |
| MicroXml `XmlReader` (read values) | 53.5 KB |
| System.Xml `XmlReader` | 4424 KB |

The sample apps are in [samples/AotSize](samples/AotSize).

Tips for small binaries:

- If your documents have no document type declaration (`<!DOCTYPE ...>`), turn off support for it. Documents that have one are then rejected:

  ```xml
  <ItemGroup>
    <RuntimeHostConfigurationOption Include="MicroXml.SupportDtd" Value="false" Trim="true" />
  </ItemGroup>
  ```

- If you convert elements or attributes to `DateTime` or `DateTimeOffset`, turn off `MicroXml.UseLocalTime` in the same way. This saves about
  200 KB, because .NET's time zone code is not needed. Times with an offset from UTC are then returned as UTC instead of local time, and
  `DateTimeOffset`s without an offset are taken as UTC.
- Loading from a `Stream` adds about 40 KB (mostly .NET's decoders), and file access in .NET about 200 KB, compared to parsing a string.
- Set `InvariantGlobalization` and `UseSystemResourceKeys` in your project.

Documents
---------

```csharp
using MicroXml;

var document = XDocument.Parse("""
    <books>
      <book id="1"><title>Dune</title><price>9.99</price></book>
      <book id="2"><title>Emma</title></book>
    </books>
    """);

foreach (var book in document.Root!.Elements("book"))
{
    var id = (int)book.Attribute("id")!;
    var title = (string?)book.Element("title");
    var price = (decimal?)book.Element("price");   // null if there is no price
}

document.Root.Add(new XElement("book", new XAttribute("id", 3), new XElement("title", "Ulysses")));
Console.WriteLine(document);                       // indented
document.Save("books.xml");
```

`XDocument.Load` and `XElement.Load` read from a file, a `Stream` (UTF-8, UTF-16, or the encoding in the XML declaration, as far as .NET
supports it), a `TextReader`, or an `XmlReader`.

Namespaces work as in LINQ to XML:

```csharp
XNamespace atom = "http://www.w3.org/2005/Atom";
var titles = feed.Descendants(atom + "title");
```

### Differences from System.Xml.Linq

- Not supported: XPath, XSLT, schemas and validation, `XmlSerializer`, asynchronous methods, annotations, change events, `XStreamingElement`,
  base URIs, and line information of nodes. Errors contain the line and position (`XmlException`).
- `Save` writes UTF-8 without a byte order mark, whatever the encoding in `Declaration` is.
- Line ends in text are written unchanged (`\r` as `&#xD;`), so that text survives a round trip. System.Xml.Linq replaces them.
- `DateTime` and `DateTimeOffset` conversions accept ISO 8601 (the XML Schema format), but not the other formats that `DateTime.Parse` accepts.
- Names follow the fifth edition of XML 1.0, which allows more characters than the fourth edition implemented by System.Xml.

Reading large documents
-----------------------

`XmlReader` is the forward-only reader that `XDocument` is built on. The input is read in chunks into a fixed-size buffer, so the document
does not have to be in memory:

```csharp
using var stream = File.OpenRead("books.xml");
var reader = new XmlReader(stream);

while (reader.Read())
{
    if (reader.NodeType == XmlNodeType.Element && reader.Name == "book")
        Console.WriteLine(reader.GetAttribute("id"));
}
```

`XNode.ReadFrom` combines both: it creates an `XElement` from the current element of a reader, so that you can process a large document
one element at a time. It moves the reader to the node after the element:

```csharp
var reader = new XmlReader(stream);
reader.ReadToFollowing("book");

while (!reader.EOF)
{
    if (reader.NodeType == XmlNodeType.Element && reader.Name == "book")
        Process((XElement)XNode.ReadFrom(reader));
    else
        reader.Read();
}
```

`ValueSpan` returns the current value without allocating a string.

Writing
-------

`XmlWriter` writes XML without building a document first:

```csharp
var writer = new XmlWriter { Indent = true };      // or new XmlWriter(textWriter)
writer.WriteStartElement("book");
writer.WriteAttributeString("id", "1");
writer.WriteElementString("title", "Dune");
writer.WriteEndElement();
Console.WriteLine(writer.ToString());
```

Conformance
-----------

MicroXml is a non-validating processor for [XML 1.0 (fifth edition)](https://www.w3.org/TR/xml/) and
[Namespaces in XML 1.0](https://www.w3.org/TR/xml-names/). It is tested with the
[W3C XML Conformance Test Suite](https://www.w3.org/XML/Test/):

- All 951 documents that are not well-formed are rejected, and 956 of 957 well-formed documents are accepted. The remaining one uses an
  entity in an attribute value that is declared in an external file. External files are never read, and an error is better than a wrong value.
- 59 further documents have errors in external files, which MicroXml cannot find for the same reason. The suite
  allows this for processors that do not read external entities.
- The output matches the expected output of the suite, and the loaded documents are compared with those of System.Xml.Linq.

XML 1.1 is not supported.

### Untrusted input

- External entities and external document type definitions are never loaded, so XXE attacks are not possible. References to external entities are
  dropped as in System.Xml.Linq (`XmlReader` reports them as `XmlNodeType.EntityReference`).
- The expansion of entities is limited to 10 million characters ("billion laughs" attack). Use `XmlReader.MaxCharactersFromEntities` to
  change the limit, or `XmlReader.ProhibitDtd` to reject all document type declarations:

  ```csharp
  var document = XDocument.Load(new XmlReader(stream) { ProhibitDtd = true });
  ```

- Nesting is not limited, but deeply nested documents cannot exhaust the stack, because nothing is implemented with recursion.

License
-------

[MIT](LICENSE)
