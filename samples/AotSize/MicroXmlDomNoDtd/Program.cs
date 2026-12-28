// The same program as MicroXmlDom, with the MicroXml.SupportDtd feature switch turned off.
using MicroXml;
var person = XDocument.Parse(args[0]).Root!;
var age = person.Element("age")!;
age.Value = ((int)age + 1).ToString();
person.Add(new XElement("tag", (string?)person.Attribute("tag")));
person.Attribute("tag")!.Remove();
Console.WriteLine(person.ToString(SaveOptions.DisableFormatting));
