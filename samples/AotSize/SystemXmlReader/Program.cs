// The same program as MicroXmlReader, using System.Xml for comparison.
using System.Xml;
var reader = XmlReader.Create(new StringReader(args[0]));
var id = "";
var tag = "";
var name = "";
var age = 0;

while (reader.Read())
{
    if (reader.NodeType != XmlNodeType.Element)
        continue;

    if (reader.Name == "person")
    {
        id = reader.GetAttribute("id");
        tag = reader.GetAttribute("tag");
    }
    else if (reader.Name == "name" && reader.Read())
    {
        name = reader.Value;
    }
    else if (reader.Name == "age" && reader.Read())
    {
        age = int.Parse(reader.Value) + 1;
    }
}

Console.WriteLine($"<person id=\"{id}\"><name>{name}</name><age>{age}</age><tag>{tag}</tag></person>");
