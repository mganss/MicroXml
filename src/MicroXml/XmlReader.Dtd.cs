using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace MicroXml;

/// <summary>
/// An entity declaration.
/// </summary>
internal sealed class Entity
{
    /// <summary>The replacement text, or <c>null</c> if the entity is external.</summary>
    public char[]? Text;
    public bool IsUnparsed;
    /// <summary>Whether the entity is currently being read, to detect recursion.</summary>
    public bool IsOpen;
}

/// <summary>
/// The declared attributes of an element.
/// </summary>
internal sealed class AttributeList
{
    public readonly List<AttributeDefinition> Definitions = [];
    // to keep only the first declaration of each attribute (a HashSet would add 2 KB to the binary)
    public readonly Dictionary<string, AttributeDefinition> ByName = [];
}

internal sealed class AttributeDefinition(NameEntry entry)
{
    public readonly NameEntry Entry = entry;
    public bool IsTokenized;
    public string? DefaultValue;
}

// Reads the document type declaration. The internal subset is checked for well-formedness and its entities and attribute defaults are used,
// as XML 1.0 requires from every processor. The external subset and external entities are not read.
partial class XmlReader
{
    const string SupportDtdSwitch = "MicroXml.SupportDtd";

    /// <summary>
    /// Gets a value indicating whether document type declarations are supported.
    /// </summary>
    /// <remarks>
    /// Set through the <c>MicroXml.SupportDtd</c> runtime configuration switch (default <c>true</c>). When the switch is set to <c>false</c>
    /// in the project file with <c>Trim="true"</c>, the trimmer and the Native AOT compiler remove the code in this file.
    /// </remarks>
    [FeatureSwitchDefinition(SupportDtdSwitch)]
    internal static bool SupportDtd => !AppContext.TryGetSwitch(SupportDtdSwitch, out var enabled) || enabled;

    // true if there are declarations that were not read (or, following the specification, if any parameter entity was referenced)
    bool hasUnreadDeclarations;
    // true after a reference to a parameter entity that was not read, because that could contain overriding declarations
    bool ignoreDeclarations;

    // the text of the internal subset; captureStart is -1 if it is not being read
    CharBuffer subset;
    int captureStart = -1;

    void CaptureSubset()
    {
        if (captureStart >= 0)
        {
            subset.Append(buffer.AsSpan(captureStart, position - captureStart));
            captureStart = 0;
        }
    }

    void ReadDocumentType()
    {
        state = State.AfterDocumentType;
        RequireWhitespace();

        var root = ReadName();
        var separated = SkipWhitespace();

        if (separated && Peek() is 'S' or 'P')
        {
            ReadExternalId(allowPublicOnly: false, addAttributes: true);
            SkipWhitespace();
            hasUnreadDeclarations = true;
        }

        if (Peek() == '[')
        {
            position++;
            captureStart = position;
            ReadInternalSubset();
            CaptureSubset();
            captureStart = -1;
            subset.Length--; // the closing ]
            SkipWhitespace();
        }

        Expect('>');
        value = subset;
        subset = default;
        nodeEntry = root;
        nodeType = XmlNodeType.DocumentType;
    }

    /// <summary>
    /// Reads <c>SYSTEM "..."</c> or <c>PUBLIC "..." "..."</c>.
    /// </summary>
    void ReadExternalId(bool allowPublicOnly, bool addAttributes = false)
    {
        if (Peek() == 'P')
        {
            Expect("PUBLIC");
            RequireWhitespace();

            var publicId = ReadLiteral();

            foreach (var c in publicId)
            {
                if (!char.IsAsciiLetterOrDigit(c) && !" \n-'()+,./:=?;!*#@$_%".Contains(c))
                    throw Error("Invalid character in public identifier.");
            }

            if (addAttributes)
                AddIdentifier("PUBLIC", publicId);

            var separated = SkipWhitespace();

            if (allowPublicOnly && Peek() == '>')
                return;

            if (!separated)
                throw Error("Expected white space.");
        }
        else
        {
            Expect("SYSTEM");
            RequireWhitespace();
        }

        var systemId = ReadLiteral();

        if (addAttributes)
            AddIdentifier("SYSTEM", systemId);
    }

    void AddIdentifier(string identifierName, string identifier)
    {
        AddAttribute(names.Get(identifierName)!, identifier);
        attributes[attributeCount - 1].Name = new XName(XNamespace.None, identifierName);
    }

    void ReadInternalSubset()
    {
        while (true)
        {
            if (Peek() < 0)
            {
                if (inputCount == 0)
                    throw UnexpectedEnd();

                PopEntity();
                continue;
            }

            var c = Next();

            switch (c)
            {
                case ']' when inputCount == 0:
                    return;

                case '%':
                    ReadParameterEntityReference();
                    break;

                case '<':
                    ReadDeclaration();
                    break;

                default:
                    if (!XmlChar.IsWhitespace(c))
                        throw Error("Expected a declaration.");
                    break;
            }
        }
    }

    void ReadParameterEntityReference()
    {
        var entry = ReadEntityName();
        var e = entry.ParameterEntity;

        if (e == null && (standalone || !hasUnreadDeclarations))
            throw Error("The parameter entity '" + entry.Name + "' is not declared.");

        hasUnreadDeclarations = true;

        if (e?.Text != null)
            PushEntity(e, entry.Name);
        else if (!standalone)
            ignoreDeclarations = true;
    }

    void ReadDeclaration()
    {
        if (Next() == '?')
        {
            ReadProcessingInstruction(allowDeclaration: false);
            return;
        }

        position--;
        Expect('!');

        switch (Next())
        {
            case '-':
                Expect('-');
                ReadUntil('-');
                break;

            case 'E' when Peek() == 'N':
                Expect("NTITY");
                ReadEntityDeclaration();
                break;

            case 'E':
                Expect("LEMENT");
                RequireWhitespace();
                ReadName();
                RequireWhitespace();
                ReadContentModel();
                EndDeclaration();
                break;

            case 'A':
                Expect("TTLIST");
                ReadAttributeListDeclaration();
                break;

            case 'N':
                Expect("OTATION");
                RequireWhitespace();
                CheckNoColon(ReadName());
                RequireWhitespace();
                ReadExternalId(allowPublicOnly: true);
                EndDeclaration();
                break;

            default:
                throw Error("Expected a declaration.");
        }
    }

    void EndDeclaration()
    {
        SkipWhitespace();
        Expect('>');
    }

    void ReadEntityDeclaration()
    {
        RequireWhitespace();

        var isParameter = Peek() == '%';

        if (isParameter)
        {
            position++;
            RequireWhitespace();
        }

        var entry = ReadName();
        CheckNoColon(entry);
        RequireWhitespace();

        var e = new Entity();

        if (Peek() is '"' or '\'')
        {
            e.Text = ReadEntityValue();
        }
        else
        {
            ReadExternalId(allowPublicOnly: false);

            if (SkipWhitespace() && !isParameter && Peek() == 'N')
            {
                Expect("NDATA");
                RequireWhitespace();
                CheckNoColon(ReadName());
                e.IsUnparsed = true;
            }
        }

        EndDeclaration();

        if (ignoreDeclarations)
            return;

        // the first declaration is binding
        if (isParameter)
            entry.ParameterEntity ??= e;
        else
            entry.Entity ??= e;
    }

    /// <summary>
    /// Reads the value of an internal entity. Character references are expanded, entity references are kept.
    /// </summary>
    char[] ReadEntityValue()
    {
        var quote = ReadQuote();
        value.Length = 0;

        while (true)
        {
            var c = Next();

            if (c == quote)
                break;

            if (c == '%')
                throw Error("Parameter entity references are not allowed within declarations in the internal subset.");

            if (c != '&')
            {
                AppendCharacter(c);
            }
            else if (Peek() == '#')
            {
                position++;
                ReadCharacterReference();
            }
            else
            {
                var reference = ReadEntityName();
                value.Append('&');
                value.Append(reference.Name);
                value.Append(';');
            }
        }

        return value.Span.ToArray();
    }

    /// <summary>
    /// Checks the content model of an element declaration.
    /// </summary>
    void ReadContentModel()
    {
        if (Peek() != '(')
        {
            if (ReadName().Name is not ("EMPTY" or "ANY"))
                throw Error("Invalid content model.");

            return;
        }

        position++;
        SkipWhitespace();

        if (Peek() == '#')
        {
            ReadMixedContentModel();
            return;
        }

        // the separator (, or |) for each open parenthesis, \0 if it is not known yet
        value.Length = 0;
        value.Append('\0');

        while (true)
        {
            SkipWhitespace();

            if (Peek() == '(')
            {
                position++;
                value.Append('\0');
                continue;
            }

            ReadName();
            SkipOccurrence();

            while (true)
            {
                SkipWhitespace();

                var c = Next();

                if (c == ')')
                {
                    value.Pop();
                    SkipOccurrence();

                    if (value.Length == 0)
                        return;

                    continue;
                }

                var separator = value.Pop();

                if (c is not (',' or '|') || (separator != '\0' && separator != c))
                    throw Error("Invalid content model.");

                value.Append(c);
                break;
            }
        }
    }

    void SkipOccurrence()
    {
        if (Peek() is '?' or '*' or '+')
            position++;
    }

    void ReadMixedContentModel()
    {
        Expect("#PCDATA");
        SkipWhitespace();

        var hasNames = false;

        while (Peek() == '|')
        {
            position++;
            SkipWhitespace();
            ReadName();
            SkipWhitespace();
            hasNames = true;
        }

        Expect(')');

        if (hasNames)
            Expect('*');
        else if (Peek() == '*')
            position++;
    }

    void ReadAttributeListDeclaration()
    {
        RequireWhitespace();

        var element = ReadName();

        while (true)
        {
            var separated = SkipWhitespace();

            if (Peek() == '>')
            {
                position++;
                return;
            }

            if (!separated)
                throw Error("Expected white space.");

            var definition = new AttributeDefinition(ReadName());
            RequireWhitespace();
            definition.IsTokenized = ReadAttributeType();
            RequireWhitespace();

            var hasDefault = true;

            if (Peek() == '#')
            {
                position++;

                var keyword = ReadName().Name;

                if (keyword == "FIXED")
                    RequireWhitespace();
                else if (keyword is "REQUIRED" or "IMPLIED")
                    hasDefault = false;
                else
                    throw Error("Invalid attribute default.");
            }

            if (hasDefault)
                definition.DefaultValue = ReadAttributeValue(definition.IsTokenized);

            if (ignoreDeclarations)
                continue;

            var list = element.AttributeList ??= new AttributeList();

            // the first declaration is binding
            if (list.ByName.TryAdd(definition.Entry.Name, definition))
                list.Definitions.Add(definition);
        }
    }

    /// <returns><c>false</c> if the type is CDATA, <c>true</c> for all other (tokenized) types.</returns>
    bool ReadAttributeType()
    {
        var isNotation = false;

        if (Peek() != '(')
        {
            switch (ReadName().Name)
            {
                case "CDATA":
                    return false;

                case "ID" or "IDREF" or "IDREFS" or "ENTITY" or "ENTITIES" or "NMTOKEN" or "NMTOKENS":
                    return true;

                case "NOTATION":
                    RequireWhitespace();
                    isNotation = true;
                    break;

                default:
                    throw Error("Invalid attribute type.");
            }
        }

        Expect('(');

        while (true)
        {
            SkipWhitespace();
            ReadName(token: !isNotation);
            SkipWhitespace();

            var c = Next();

            if (c == ')')
                return true;

            if (c != '|')
                throw Error("Expected '|' or ')'.");
        }
    }
}
