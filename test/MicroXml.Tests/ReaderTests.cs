using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace MicroXml.Tests;

[TestFixture]
public class ReaderTests
{
    static void ReadAll(XmlReader reader)
    {
        while (reader.Read())
        {
        }
    }

    static XmlException Fails(string xml) => Assert.Throws<XmlException>(() => ReadAll(new XmlReader(xml)))!;

    [Test]
    public void ReadsNodes()
    {
        var reader = new XmlReader("<?xml version=\"1.0\"?><!--c--><a x='1' p:y='2' xmlns:p='u'>t<b/><![CDATA[<d>]]><?pi data?></a>");

        void Next(XmlNodeType type, string name, string value, int depth)
        {
            Assert.That(reader.Read());
            Assert.That((reader.NodeType, reader.Name, reader.Value, reader.Depth), Is.EqualTo((type, name, value, depth)));
            Assert.That(reader.ValueSpan.ToString(), Is.EqualTo(value));
        }

        Next(XmlNodeType.XmlDeclaration, "xml", "", 0);
        Assert.That(reader.GetAttribute("version"), Is.EqualTo("1.0"));
        Next(XmlNodeType.Comment, "", "c", 0);
        Next(XmlNodeType.Element, "a", "", 0);
        Assert.That(reader.IsEmptyElement, Is.False);
        Assert.That(reader.AttributeCount, Is.EqualTo(3));
        Assert.That(reader.GetAttribute("p:y"), Is.EqualTo("2"));
        Assert.That(reader.GetAttribute("y", "u"), Is.EqualTo("2"));
        Assert.That(reader.GetAttribute("x", null), Is.EqualTo("1"));
        Assert.That(reader.GetAttribute("y"), Is.Null);
        Assert.That(reader.LookupNamespace("p"), Is.EqualTo("u"));
        Assert.That(reader.LookupNamespace("q"), Is.Null);
        Assert.That(reader.MoveToFirstAttribute() && reader.MoveToNextAttribute());
        Assert.That((reader.NodeType, reader.Name, reader.LocalName, reader.Prefix, reader.NamespaceURI, reader.Value, reader.Depth),
            Is.EqualTo((XmlNodeType.Attribute, "p:y", "y", "p", "u", "2", 1)));
        Assert.That(reader.MoveToElement());
        Assert.That(reader.MoveToElement(), Is.False);
        Next(XmlNodeType.Text, "", "t", 1);
        Next(XmlNodeType.Element, "b", "", 1);
        Assert.That(reader.IsEmptyElement);
        Next(XmlNodeType.CDATA, "", "<d>", 1);
        Next(XmlNodeType.ProcessingInstruction, "pi", "data", 1);
        Next(XmlNodeType.EndElement, "a", "", 0);
        Assert.That(reader.Read(), Is.False);
        Assert.That(reader.EOF);
        Assert.That(reader.Read(), Is.False);
    }

    [Test]
    public void NavigatesElements()
    {
        const string xml = "<r><a>1</a><a><b/>x</a><!--c--><c>2<![CDATA[3]]>&#52;</c><d/><c>5</c></r>";

        var reader = new XmlReader(xml);
        Assert.That(reader.MoveToContent(), Is.EqualTo(XmlNodeType.Element));
        Assert.That(reader.ReadToDescendant("c"));
        Assert.That(reader.ReadElementContentAsString(), Is.EqualTo("234"));
        Assert.That(reader.Name, Is.EqualTo("d"));
        Assert.That(reader.ReadToDescendant("x"), Is.False);
        Assert.That(reader.ReadElementContentAsString(), Is.Empty);
        Assert.That(reader.ReadElementContentAsString(), Is.EqualTo("5"));
        Assert.That(reader.NodeType, Is.EqualTo(XmlNodeType.EndElement));
        Assert.Throws<InvalidOperationException>(() => reader.ReadElementContentAsString());

        reader = new XmlReader(xml);
        Assert.That(reader.ReadToFollowing("a"));
        Assert.That(reader.ReadToNextSibling("a"));
        Assert.Throws<XmlException>(() => reader.ReadElementContentAsString());

        reader = new XmlReader(xml);
        reader.ReadToFollowing("a");
        reader.Skip();
        reader.Skip();
        Assert.That(reader.NodeType, Is.EqualTo(XmlNodeType.Comment));
        Assert.That(reader.ReadToNextSibling("a"), Is.False);
        Assert.That(reader.ReadToFollowing("a"), Is.False);
    }

    [Test]
    public void ReportsPosition()
    {
        var e = Fails("<a>\r\n  <b>\r  </c>\n</a>");
        Assert.That((e.LineNumber, e.LinePosition), Is.EqualTo((3, 6)));
        Assert.That(e.Message, Does.Contain("Line 3, position 6"));

        // the position in the document while an entity is being read
        e = Fails("<!DOCTYPE a [<!ENTITY e 'x\n\n\n<b>'>]>\n<a>&e;</a>");
        Assert.That((e.LineNumber, e.LinePosition), Is.EqualTo((5, 7)));

        // independent of the buffer size
        e = Assert.Throws<XmlException>(() => ReadAll(new XmlReader(new StringReader("<a>\r\n  <b>\r  </c>\n</a>"), 1)))!;
        Assert.That((e.LineNumber, e.LinePosition), Is.EqualTo((3, 6)));
    }

    [TestCase("")]
    [TestCase("  ")]
    [TestCase("x")]
    [TestCase("<a>")]
    [TestCase("<a><b></a></b>")]
    [TestCase("<a/><b/>")]
    [TestCase("<a/>x")]
    [TestCase("<a b=1/>")]
    [TestCase("<a b='1'c='2'/>")]
    [TestCase("<a b='1' b='2'/>")]
    [TestCase("<a b='<'/>")]
    [TestCase("<a>]]></a>")]
    [TestCase("<a>&x;</a>")]
    [TestCase("<a>&#0;</a>")]
    [TestCase("<a>&#xD800;</a>")]
    [TestCase("<a>&#x110000;</a>")]
    [TestCase("<a>&#99999999999999999999;</a>")]
    [TestCase("<a>&#xFFFFFFFFF;</a>")]
    [TestCase("<a>\u0001</a>")]
    [TestCase("<a>\uFFFF</a>")]
    [TestCase("<a><!-- -- --></a>")]
    [TestCase("<a><!--->-></a>")]
    [TestCase("<a><?xml version='1.0'?></a>")]
    [TestCase(" <?xml version='1.0'?><a/>")]
    [TestCase("<?xml version='2.0'?><a/>")]
    [TestCase("<?xml version='1.0' standalone='maybe'?><a/>")]
    [TestCase("<a/><!DOCTYPE a>")]
    // namespaces
    [TestCase("<p:a/>")]
    [TestCase("<a p:b=''/>")]
    [TestCase("<a xmlns:p='u' xmlns:q='u' p:b='' q:b=''/>")]
    [TestCase("<a xmlns:p=''/>")]
    [TestCase("<a xmlns:xml='u'/>")]
    [TestCase("<a xmlns:xmlns='u'/>")]
    [TestCase("<a xmlns='http://www.w3.org/2000/xmlns/'/>")]
    [TestCase("<a:b:c xmlns:a='u'/>")]
    [TestCase("<:a/>")]
    [TestCase("<a xmlns:a='u'><a:1/></a>")]
    [TestCase("<a xmlns:p='u'/><p:b/>")]
    [TestCase("<a><b xmlns:p='u'/><p:c/></a>")]
    public void RejectsMalformed(string xml)
    {
        Fails(xml);
        Assert.Throws<XmlException>(() => ReadAll(new XmlReader(new StringReader(xml), 1)));
        Assert.Throws<XmlException>(() => XDocument.Parse(xml));
    }

    // not test cases of the method above because attributes cannot contain unpaired surrogates
    [Test]
    public void RejectsUnpairedSurrogates()
    {
        foreach (var s in new[] { "<a>\uD83D</a>", "<a>\uDE00</a>", "<a>\uD83D", "<a\uD83D/>", "<a\uD83Db/>", "<a b='\uDE00'/>", "<a><!--\uD83D--></a>" })
            RejectsMalformed(s);
    }

    [Test]
    public void ReaderIsAtEndAfterError()
    {
        var reader = new XmlReader("<a></b>");
        Assert.Throws<XmlException>(() => ReadAll(reader));
        Assert.That(reader.Read(), Is.False);
        Assert.That(reader.EOF);
    }

    [Test]
    public void IgnoresNamespacesIfDisabled()
    {
        var reader = new XmlReader("<p:a:b x:y='1' xmlns:p=''/>") { Namespaces = false };
        Assert.That(reader.Read());
        Assert.That((reader.Name, reader.LocalName, reader.Prefix, reader.NamespaceURI), Is.EqualTo(("p:a:b", "p:a:b", "", "")));
        Assert.That(reader.GetAttribute("x:y"), Is.EqualTo("1"));
    }

    // tokens that are longer than the buffer or continue past its end
    [Test]
    public void BufferSizeDoesNotMatter([Values(1, 2, 3, 7, 64, 5000)] int bufferSize)
    {
        var name = new string('n', 100);
        var text = string.Concat(Enumerable.Repeat("a\uD83D\uDE00b]] ", 100));
        var xml = $"<?xml version='1.0'?>\r\n<{name} {name}='{text}\r\n&lt;\"'>\r\n{text}&amp;\r&#13;<!--{text}--><![CDATA[{text}]]]]><?p {text}?></{name}>";

        var document = XDocument.Load(new XmlReader(new StringReader(xml), bufferSize));
        var root = document.Root!;

        Assert.That(root.Attribute(name)!.Value, Is.EqualTo(text + " <\""));
        Assert.That(root.Nodes().Select(n => n switch { XText t => t.Value, XComment c => c.Value, _ => ((XProcessingInstruction)n).Data }),
            Is.EqualTo(new[] { "\n" + text + "&\n\r", text, text + "]]", text }));
    }

    [Test]
    public void DeepNestingDoesNotExhaustStack()
    {
        const int depth = 200_000;
        var xml = string.Concat(Enumerable.Repeat("<a>", depth)) + "x" + string.Concat(Enumerable.Repeat("</a>", depth));
        var document = XDocument.Parse(xml);

        Assert.That(document.Root!.Value, Is.EqualTo("x"));
        Assert.That(document.Descendants().Count(), Is.EqualTo(depth));
        Assert.That(document.ToString(SaveOptions.DisableFormatting), Is.EqualTo(xml));

        var copy = new XDocument(document);
        Assert.That(copy.ToString(SaveOptions.DisableFormatting), Is.EqualTo(xml));
        Assert.That(XNode.DeepEquals(document, copy));

        var groups = string.Concat(Enumerable.Repeat("(", depth)) + "x" + string.Concat(Enumerable.Repeat(")", depth));
        XDocument.Parse($"<!DOCTYPE a [<!ELEMENT a {groups}>]><a/>");
    }

    [Test]
    public void ReadsManyAttributesAndNames()
    {
        var attributes = Enumerable.Range(0, 5000).Select(i => $"p{i % 2}:a{i}='{i}'").ToList();
        var xml = $"<a xmlns:p0='u' xmlns:p1='u' {string.Join(' ', attributes)}";

        Assert.That(XElement.Parse(xml + "/>").Attribute("{u}a4999")!.Value, Is.EqualTo("4999"));
        Fails(xml + " p1:a4998=''/>");
    }

    // document type definitions

    [Test]
    public void ExpandsEntitiesAndAddsDefaults()
    {
        var document = XDocument.Parse("""
            <!DOCTYPE a [
              <!ENTITY e "x<b>&f;</b>">
              <!ENTITY f "&#38;#60;y">
              <!ENTITY e "not used">
              <!ENTITY % p "<!ATTLIST a c CDATA 'default &f;' d NMTOKENS #IMPLIED e (x|y) 'y'>">
              %p;
            ]><a d='  1   2 ' e='x'>&e;</a>
            """);

        Assert.That(document.Root!.ToString(SaveOptions.DisableFormatting), Is.EqualTo("<a d=\"1 2\" e=\"x\" c=\"default &lt;y\">x<b>&lt;y</b></a>"));
        Assert.That(document.DocumentType!.Name, Is.EqualTo("a"));
        Assert.That(document.DocumentType.InternalSubset, Does.StartWith("\n  <!ENTITY e").And.EndsWith("%p;\n"));
    }

    [Test]
    public void LimitsEntityExpansion()
    {
        var entities = string.Concat(Enumerable.Range(1, 9).Select(i => $"<!ENTITY e{i} '{string.Concat(Enumerable.Repeat($"&e{i - 1};", 10))}'>"));
        var xml = $"<!DOCTYPE a [<!ENTITY e0 'lol'>{entities}]><a>&e9;</a>";

        Assert.That(Fails(xml).Message, Does.Contain("too many"));
        Assert.That(Fails(xml.Replace("<a>&e9;</a>", "<a b='&e9;'/>")).Message, Does.Contain("too many"));

        var small = xml.Replace("e9;<", "e3;<");
        Assert.DoesNotThrow(() => ReadAll(new XmlReader(small)));
        Assert.Throws<XmlException>(() => ReadAll(new XmlReader(small) { MaxCharactersFromEntities = 100 }));
        Assert.DoesNotThrow(() => ReadAll(new XmlReader(small) { MaxCharactersFromEntities = 0 }));
    }

    [TestCase("<!ENTITY e '&e;'>", "&e;")]
    [TestCase("<!ENTITY e '&f;'><!ENTITY f '&e;'>", "&e;")]
    [TestCase("<!ENTITY e '<b>'>", "&e;</b>")]
    [TestCase("<!ENTITY e '</a>'>", "&e;")]
    [TestCase("<!ENTITY e SYSTEM 'x' NDATA n>", "&e;")]
    [TestCase("<!ENTITY e '%p;'>", "")]
    [TestCase("%p;", "")]
    [TestCase("<!ELEMENT a (b,c|d)>", "")]
    [TestCase("<!ELEMENT a (#PCDATA|b)>", "")]
    [TestCase("<!ATTLIST a b FOO #IMPLIED>", "")]
    [TestCase("<!FOO>", "")]
    [TestCase("<![INCLUDE[]]>", "")]
    [TestCase("x", "")]
    public void RejectsMalformedDtd(string subset, string content) => Fails($"<!DOCTYPE a [{subset}]><a>{content}</a>");

    [Test]
    public void DoesNotReadExternalEntities()
    {
        const string external = "<!DOCTYPE a [<!ENTITY e SYSTEM 'file:///c:/windows/win.ini'>]><a>1&e;2</a>";
        var reader = new XmlReader(external);
        reader.ReadToFollowing("a");
        Assert.That(reader.Read() && reader.Value == "1");
        Assert.That(reader.Read());
        Assert.That((reader.NodeType, reader.Name, reader.Value), Is.EqualTo((XmlNodeType.EntityReference, "e", "")));
        Assert.That(reader.Read() && reader.Value == "2");
        Assert.That(XDocument.Parse(external).Root!.Value, Is.EqualTo("12"));

        // The declaration might be in the external subset, so this is well-formed, but the content cannot be loaded completely.
        const string undeclared = "<!DOCTYPE a SYSTEM 'a.dtd'><a>1&nbsp;2</a>";
        Assert.DoesNotThrow(() => ReadAll(new XmlReader(undeclared)));
        Assert.Throws<XmlException>(() => XDocument.Parse(undeclared));
        Assert.Throws<XmlException>(() => XDocument.Parse(undeclared.Replace("<!DOCTYPE", "<?xml version='1.0' standalone='yes'?><!DOCTYPE")));
    }

    [Test]
    public void CanProhibitDtd()
    {
        Assert.Throws<XmlException>(() => ReadAll(new XmlReader("<!DOCTYPE a><a/>") { ProhibitDtd = true }));
        Assert.DoesNotThrow(() => ReadAll(new XmlReader("<a/>") { ProhibitDtd = true }));

        AppContext.SetSwitch("MicroXml.SupportDtd", false);

        try
        {
            Assert.Throws<XmlException>(() => XDocument.Parse("<!DOCTYPE a><a/>"));
            Assert.Throws<XmlException>(() => XDocument.Parse("<a>&e;</a>"));
            Assert.That(XDocument.Parse("<a>&lt;</a>").Root!.Value, Is.EqualTo("<"));
        }
        finally
        {
            AppContext.SetSwitch("MicroXml.SupportDtd", true);
        }
    }

    // encodings

    static byte[] Encode(Encoding encoding, string xml, bool mark = false) => [.. mark ? encoding.GetPreamble() : [], .. encoding.GetBytes(xml)];

    [Test]
    public void DetectsEncoding()
    {
        const string xml = "<a>\u00E4\u20AC\uD83D\uDE00</a>";

        static string Load(byte[] bytes) => XDocument.Load(new MemoryStream(bytes)).Root!.Value;

        foreach (var encoding in new[] { Encoding.UTF8, Encoding.Unicode, Encoding.BigEndianUnicode })
        {
            Assert.That(Load(Encode(encoding, xml, mark: true)), Is.EqualTo("\u00E4\u20AC\uD83D\uDE00"));
            Assert.That(Load(Encode(encoding, xml)), Is.EqualTo("\u00E4\u20AC\uD83D\uDE00"));
        }

        Assert.That(Load(Encode(Encoding.Latin1, "<?xml version='1.0' encoding='ISO-8859-1'?><a>\u00E4</a>")), Is.EqualTo("\u00E4"));
        Assert.That(Load(Encode(Encoding.Unicode, "<?xml version='1.0' encoding='UTF-16'?><a>\u00E4</a>", mark: true)), Is.EqualTo("\u00E4"));
        // a stream that returns one byte at a time
        Assert.That(XDocument.Load(new SlowStream(Encode(Encoding.UTF8, xml))).Root!.Value, Is.EqualTo("\u00E4\u20AC\uD83D\uDE00"));
    }

    [Test]
    public void RejectsWrongEncoding()
    {
        static void Rejects(byte[] bytes) => Assert.Throws<XmlException>(() => XDocument.Load(new MemoryStream(bytes)));

        Rejects(Encode(Encoding.Latin1, "<a>\u00E4</a>"));
        Rejects([.. "<a>"u8, 0xC3]);
        Rejects(Encode(Encoding.Latin1, "<?xml version='1.0' encoding='us-ascii'?><a>\u00E4</a>"));
        Rejects(Encode(Encoding.UTF8, "<?xml version='1.0' encoding='utf-16'?><a/>"));
        Rejects(Encode(Encoding.UTF8, "<?xml version='1.0' encoding='iso-8859-1'?><a/>", mark: true));
        Rejects(Encode(Encoding.Unicode, "<?xml version='1.0' encoding='utf-8'?><a/>", mark: true));
        Rejects(Encode(Encoding.UTF8, "<?xml version='1.0' encoding='unknown'?><a/>"));
        Rejects([]);
    }

    sealed class SlowStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override int Read(byte[] buffer, int offset, int count) => base.Read(buffer, offset, Math.Min(count, 1));
    }
}
