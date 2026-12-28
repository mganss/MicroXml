// The same program as MicroXmlDom, using System.Xml.Linq for comparison.
using System.Xml.Linq;
var person = XDocument.Parse(args[0]).Root!;
var age = person.Element("age")!;
age.Value = ((int)age + 1).ToString();
person.Add(new XElement("tag", (string?)person.Attribute("tag")));
person.Attribute("tag")!.Remove();
Console.WriteLine(person.ToString(SaveOptions.DisableFormatting));
