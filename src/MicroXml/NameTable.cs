using System;

namespace MicroXml;

/// <summary>
/// A name that occurs in a document, together with everything the reader knows about it.
/// </summary>
internal sealed class NameEntry
{
    public NameEntry(string name, int hash, NameEntry? next)
    {
        Name = name;
        Hash = hash;
        Next = next;

        var colon = name.IndexOf(':');

        if (colon < 0)
        {
            LocalName = name;
        }
        else
        {
            HasColon = true;
            Prefix = name[..colon];
            LocalName = name[(colon + 1)..];
            IsQName = colon > 0 && XmlChar.IsNCName(LocalName);
        }
    }

    public readonly string Name;
    public readonly string Prefix = "";
    public readonly string LocalName;
    public readonly bool HasColon;

    /// <summary>Whether this is a valid name in terms of Namespaces in XML (at most one colon, no empty parts).</summary>
    public readonly bool IsQName = true;

    public readonly int Hash;
    public NameEntry? Next;

    /// <summary>The number of the last element with an attribute of this name, to detect duplicate attributes.</summary>
    public int Stamp;

    // the declarations for this name in the document type definition
    public Entity? Entity;
    public Entity? ParameterEntity;
    public AttributeList? AttributeList;

    /// <summary>The declaration of the attribute with this name for the element that is currently being read.</summary>
    public AttributeDefinition? AttributeDefinition;

    // elements and attributes with the same name usually have the same namespace, so keep the last expanded name
    XName? expandedName;

    public XName GetExpandedName(XNamespace ns)
    {
        if (expandedName is null || expandedName.Namespace != ns)
            expandedName = new XName(ns, LocalName);

        return expandedName;
    }
}

/// <summary>
/// A hash table of the names in a document, so that each name is only allocated once.
/// </summary>
internal sealed class NameTable
{
    NameEntry?[] buckets = new NameEntry?[64];
    int count;

    /// <summary>
    /// Gets the entry for a name. Returns <c>null</c> if the name contains an unpaired surrogate.
    /// </summary>
    public NameEntry? Get(ReadOnlySpan<char> name)
    {
        // randomized per process, so documents cannot be crafted to cause collisions
        var hash = string.GetHashCode(name);

        for (var entry = buckets[hash & (buckets.Length - 1)]; entry != null; entry = entry.Next)
        {
            if (entry.Hash == hash && name.SequenceEqual(entry.Name))
                return entry;
        }

        if (!XmlChar.HasValidSurrogates(name))
            return null;

        if (count == buckets.Length)
            Grow();

        count++;
        ref var bucket = ref buckets[hash & (buckets.Length - 1)];

        return bucket = new NameEntry(name.ToString(), hash, bucket);
    }

    void Grow()
    {
        var grown = new NameEntry?[buckets.Length * 2];

        foreach (var bucket in buckets)
        {
            for (var entry = bucket; entry != null;)
            {
                var next = entry.Next;
                ref var target = ref grown[entry.Hash & (grown.Length - 1)];
                entry.Next = target;
                target = entry;
                entry = next;
            }
        }

        buckets = grown;
    }
}
