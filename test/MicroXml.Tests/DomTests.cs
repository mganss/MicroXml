using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SystemLinq = System.Xml.Linq;

namespace MicroXml.Tests;

[TestFixture]
public class DomTests
{
    const string Books = """
        <books xmlns:x="urn:x">
          <book id="1" x:lang="en"><title>A</title><price>1.50</price></book>
          <book id="2"><title>B</title></book>
          <!-- end -->
        </books>
        """;

    static string Compact(XNode node) => node.ToString(SaveOptions.DisableFormatting);

    [Test]
    public void Queries()
    {
        var document = XDocument.Parse(Books);
        var root = document.Root!;
        var books = root.Elements("book").ToList();

        Assert.That(books.Select(b => (int)b.Attribute("id")!), Is.EqualTo(new[] { 1, 2 }));
        Assert.That((decimal?)books[0].Element("price"), Is.EqualTo(1.50m));
        Assert.That((decimal?)books[1].Element("price"), Is.Null);
        Assert.That((string?)books[0].Attribute("{urn:x}lang"), Is.EqualTo("en"));
        Assert.That((string?)books[0].Attribute(root.GetNamespaceOfPrefix("x")! + "lang"), Is.EqualTo("en"));
        Assert.That(document.Descendants("title").Select(t => t.Value), Is.EqualTo(new[] { "A", "B" }));
        Assert.That(root.Elements().Elements("title").Count(), Is.EqualTo(2));
        Assert.That(books.Attributes("id").Count(), Is.EqualTo(2));
        Assert.That(books.Attributes().Count(), Is.EqualTo(3));
        Assert.That(books.Descendants().Count(), Is.EqualTo(3));
        Assert.That(books.Descendants("price").Ancestors().Select(e => e.Name.LocalName), Is.EqualTo(new[] { "book", "books" }));
        Assert.That(books.Nodes().Count(), Is.EqualTo(3));
        Assert.That(root.LastNode, Is.TypeOf<XComment>());
        Assert.That(root.Elements((XName?)null), Is.Empty);
        Assert.That(books[0].Value, Is.EqualTo("A1.50"));
        Assert.That(books[0].HasElements && books[0].HasAttributes);
        Assert.That(books[0].Element("title")!.HasElements, Is.False);
        Assert.That(books[1].ElementsBeforeSelf().Single(), Is.SameAs(books[0]));
        Assert.That(books[0].ElementsAfterSelf("book").Single(), Is.SameAs(books[1]));
        Assert.That(books[0].NodesAfterSelf().Count(), Is.EqualTo(2));
        Assert.That(books[1].PreviousNode, Is.SameAs(books[0]));
        Assert.That(books[0].AncestorsAndSelf().Count(), Is.EqualTo(2));
        Assert.That(books[0].DescendantsAndSelf().Count(), Is.EqualTo(3));
        Assert.That(books[0].DescendantNodesAndSelf().Count(), Is.EqualTo(5));
        Assert.That(books[0].Document, Is.SameAs(document));
        Assert.That(root.Parent, Is.Null);
        Assert.That(books[0].LastAttribute!.PreviousAttribute, Is.SameAs(books[0].FirstAttribute));
    }

    [Test]
    public void ConstructsAndWrites()
    {
        var element = new XElement("a", new XAttribute("id", 1), "x<", new XElement("b", true), new[] { new XElement("c"), new XElement("d", "") }, null, 1.5, new XCData("]]>"), new XComment("-"), new XProcessingInstruction("p", "?>"));

        Assert.That(Compact(element), Is.EqualTo("<a id=\"1\">x&lt;<b>true</b><c /><d></d>1.5<![CDATA[]]]]><![CDATA[>]]><!--- --><?p ? >?></a>"));
        Assert.That(element.Attribute("id")!.ToString(), Is.EqualTo("id=\"1\""));

        // indented like System.Xml.Linq
        const string xml = "<a><b /><c><d /></c><e>t<f><g /></f></e><h></h><!--c--></a>";
        Assert.That(XElement.Parse(xml).ToString(), Is.EqualTo(SystemLinq.XElement.Parse(xml).ToString()));
    }

    [Test]
    public void EscapesValues()
    {
        const string value = "<>&\"'\r\n\t\u00E4\uD83D\uDE00";
        var element = new XElement("a", new XAttribute("b", value), value);

        Assert.That(Compact(element), Is.EqualTo("<a b=\"&lt;&gt;&amp;&quot;'&#xD;&#xA;&#x9;\u00E4\uD83D\uDE00\">&lt;&gt;&amp;\"'&#xD;\n\t\u00E4\uD83D\uDE00</a>"));
        Assert.That(XNode.DeepEquals(XElement.Parse(Compact(element)), element));
        Assert.Throws<ArgumentException>(() => new XElement("a", "\u0001").ToString());
        Assert.Throws<ArgumentException>(() => new XElement("a", "\uD83D").ToString());
    }

    [Test]
    public void WritesNamespaces()
    {
        XNamespace u = "urn:u";
        XNamespace v = "urn:v";

        Assert.That(Compact(new XElement(u + "a", new XAttribute(v + "x", 1), new XElement(u + "b"), new XElement("c"))),
            Is.EqualTo("<a p1:x=\"1\" xmlns:p1=\"urn:v\" xmlns=\"urn:u\"><b /><c xmlns=\"\" /></a>"));
        Assert.That(Compact(new XElement(u + "a", new XAttribute(XNamespace.Xmlns + "p", "urn:u"), new XElement(u + "b", new XAttribute(u + "c", ""), new XAttribute(XNamespace.Xml + "space", "preserve")))),
            Is.EqualTo("<p:a xmlns:p=\"urn:u\"><p:b p:c=\"\" xml:space=\"preserve\" /></p:a>"));
        // the prefix is redeclared
        Assert.That(XNode.DeepEquals(XElement.Parse("<p:a xmlns:p='urn:u'><p:b xmlns:p='urn:v'/></p:a>"),
            XElement.Parse(XElement.Parse("<p:a xmlns:p='urn:u'><p:b xmlns:p='urn:v'/></p:a>").ToString())));
        Assert.That(Compact(new XElement(u + "a", new XAttribute(XNamespace.Xmlns + "p", "urn:u"), new XElement("b", new XAttribute(XNamespace.Xmlns + "p", "urn:v"), new XElement(u + "c")))),
            Is.EqualTo("<p:a xmlns:p=\"urn:u\"><b xmlns:p=\"urn:v\"><c xmlns=\"urn:u\" /></b></p:a>"));
        Assert.Throws<InvalidOperationException>(() => new XElement("a", new XAttribute("xmlns", "u")).ToString());

        var element = XElement.Parse("<a xmlns='d' xmlns:p='urn:u'><b xmlns:p='urn:v'/></a>").Elements().Single();
        Assert.That(element.GetDefaultNamespace().NamespaceName, Is.EqualTo("d"));
        Assert.That(element.GetPrefixOfNamespace("urn:v"), Is.EqualTo("p"));
        Assert.That(element.GetPrefixOfNamespace("urn:u"), Is.Null);
        Assert.That(element.GetNamespaceOfPrefix("q"), Is.Null);
    }

    [Test]
    public void Names()
    {
        XName name = "{urn:u}a";
        Assert.That((name.LocalName, name.NamespaceName, name.ToString()), Is.EqualTo(("a", "urn:u", "{urn:u}a")));
        Assert.That(name == XNamespace.Get("urn:u") + "a" && name != "a" && name.GetHashCode() == XName.Get("a", "urn:u").GetHashCode());
        Assert.That((XName?)(string?)null, Is.Null);

        foreach (var invalid in new[] { "", "1", "a b", "a:b", "{u}", "{a", "{}a" })
            Assert.Throws<ArgumentException>(() => XName.Get(invalid), invalid);
    }

    [Test]
    public void Modifies()
    {
        var a = new XElement("a", new XElement("b"), "t");
        var b = a.Element("b")!;

        b.AddBeforeSelf(new XElement("x"), "1");
        b.AddAfterSelf("2");
        a.AddFirst("0");
        a.Add("u", new XAttribute("y", 1));
        Assert.That(Compact(a), Is.EqualTo("<a y=\"1\">0<x />1<b />2tu</a>"));

        b.ReplaceWith(new XElement("c"), new XElement("d"));
        Assert.That(b.Parent, Is.Null);
        a.Elements("x").Remove();
        a.SetAttributeValue("y", 2);
        a.SetAttributeValue("z", true);
        a.SetElementValue("c", "v");
        a.SetElementValue("d", null);
        a.SetElementValue("e", 5);
        Assert.That(Compact(a), Is.EqualTo("<a y=\"2\" z=\"true\">01<c>v</c>2tu<e>5</e></a>"));

        a.Attributes().Remove();
        a.ReplaceNodes(a.Elements());
        Assert.That(Compact(a), Is.EqualTo("<a><c>v</c><e>5</e></a>"));

        a.ReplaceAll(new XAttribute("q", 1), "n");
        a.ReplaceAttributes(new XAttribute("r", 1));
        Assert.That(Compact(a), Is.EqualTo("<a r=\"1\">n</a>"));
        a.Value = "m";
        a.FirstAttribute!.Remove();
        a.Name = "o";
        Assert.That(Compact(a), Is.EqualTo("<o>m</o>"));
        a.RemoveAll();
        Assert.That(a.FirstNode, Is.Null);
        Assert.Throws<InvalidOperationException>(a.Remove);
        Assert.Throws<InvalidOperationException>(() => new XElement("a", new XAttribute("b", 1), new XAttribute("b", 1)));
    }

    [Test]
    public void CopiesNodesWithParent()
    {
        var a = new XElement("a", new XElement("b", new XAttribute("c", 1), "t"));
        var d = new XElement("d", a.Element("b"), a.Element("b")!.Attributes());
        Assert.That(Compact(d), Is.EqualTo("<d c=\"1\"><b c=\"1\">t</b></d>"));
        Assert.That(Compact(a), Is.EqualTo("<a><b c=\"1\">t</b></a>"));

        // adding an element to itself
        a.Element("b")!.Add(a);
        Assert.That(Compact(a), Is.EqualTo("<a><b c=\"1\">t<a><b c=\"1\">t</b></a></b></a>"));
    }

    [Test]
    public void ComparesNodes()
    {
        static bool Equal(string x, string y) => XNode.DeepEquals(XElement.Parse(x), XElement.Parse(y));

        Assert.That(Equal("<a><b/><c x='1'>t</c></a>", "<a ><b /><c x=\"1\">t</c></a>"));
        Assert.That(Equal("<a><b/><c/></a>", "<a><b><c/></b></a>"), Is.False);
        Assert.That(Equal("<a><b><c/></b><d/></a>", "<a><b><c/><d/></b></a>"), Is.False);
        Assert.That(Equal("<a x='1'/>", "<a x='2'/>"), Is.False);
        Assert.That(Equal("<a>t</a>", "<a><![CDATA[t]]></a>"), Is.False);
        Assert.That(Equal("<a/>", "<a><b/></a>"), Is.False);
        Assert.That(XNode.DeepEquals(null, null));
    }

    [Test]
    public void DocumentRules()
    {
        var document = new XDocument(new XDeclaration("1.0", "utf-8", "yes"), new XDocumentType("a", null, "a.dtd", null), new XElement("a"));
        Assert.That(document.Declaration!.ToString(), Is.EqualTo("<?xml version=\"1.0\" encoding=\"utf-8\" standalone=\"yes\"?>"));
        Assert.That(Compact(document), Is.EqualTo("<!DOCTYPE a SYSTEM \"a.dtd\"><a />"));
        Assert.Throws<InvalidOperationException>(() => document.Add(new XElement("b")));
        Assert.Throws<InvalidOperationException>(() => document.Add(new XDocumentType("a", null, null, null)));
        Assert.Throws<ArgumentException>(() => document.Add("text"));
        Assert.Throws<ArgumentException>(() => document.Add(new XAttribute("a", 1)));
        Assert.Throws<ArgumentException>(() => document.Root!.Add(new XDocument()));
    }

    [Test]
    public void SavesAndLoads()
    {
        var document = XDocument.Parse("<?xml version='1.0' encoding='iso-8859-1' standalone='yes'?><a>\u00E4</a>");

        var stream = new MemoryStream();
        document.Save(stream, SaveOptions.DisableFormatting);
        Assert.That(Encoding.UTF8.GetString(stream.ToArray()), Is.EqualTo("<?xml version=\"1.0\" encoding=\"utf-8\" standalone=\"yes\"?><a>\u00E4</a>"));
        stream.Position = 0;
        Assert.That(XDocument.Load(stream).Root!.Value, Is.EqualTo("\u00E4"));

        var writer = new StringWriter();
        document.Root!.Save(writer);
        Assert.That(writer.ToString(), Is.EqualTo($"<?xml version=\"1.0\" encoding=\"utf-16\"?>{Environment.NewLine}<a>\u00E4</a>"));
        Assert.That(XElement.Load(new StringReader(writer.ToString())).Value, Is.EqualTo("\u00E4"));

        var path = Path.GetTempFileName();

        try
        {
            // larger than the buffers
            var large = new XElement("r", Enumerable.Range(0, 5000).Select(i => new XElement("item", new XAttribute("id", i), "\u20AC" + i)));
            large.Save(path);
            Assert.That(XNode.DeepEquals(XElement.Load(path), large));
            Assert.That(XDocument.Load(path).Declaration!.Encoding, Is.EqualTo("utf-8"));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public void StreamsElements()
    {
        var reader = new XmlReader("<r><i>1</i><i>2</i>\n<i>3<x/></i></r>");
        var sum = 0;

        for (var found = reader.ReadToFollowing("i"); found; found = (reader.NodeType == XmlNodeType.Element && reader.Name == "i") || reader.ReadToFollowing("i"))
            sum += (int)(XElement)XNode.ReadFrom(reader);

        Assert.That(sum, Is.EqualTo(6));
        Assert.Throws<InvalidOperationException>(() => XNode.ReadFrom(reader));
    }

    [Test]
    public void WriterWritesDocument()
    {
        var output = new StringWriter();
        var writer = new XmlWriter(output);
        writer.WriteDeclaration(new XDeclaration("1.0", "utf-8", null));
        writer.WriteDocType("a", "p", "s\"", "<!ENTITY e ''>");
        writer.WriteStartElement("a");
        writer.WriteAttributeString("x", "1");
        Assert.Throws<InvalidOperationException>(() => writer.WriteAttributeString("x", "2"));
        writer.WriteElementString("b", "t");
        writer.WriteElementString("c", null);
        Assert.Throws<InvalidOperationException>(() => writer.WriteAttributeString("y", "2"));
        writer.WriteStartElement("d");
        writer.WriteFullEndElement();
        writer.WriteRaw("<e/>");
        writer.WriteEndElement();
        Assert.Throws<InvalidOperationException>(writer.WriteEndElement);
        writer.Flush();

        Assert.That(output.ToString(), Is.EqualTo("<?xml version=\"1.0\" encoding=\"utf-8\"?><!DOCTYPE a PUBLIC \"p\" 's\"'[<!ENTITY e ''>]><a x=\"1\"><b>t</b><c /><d></d><e/></a>"));
    }
}
