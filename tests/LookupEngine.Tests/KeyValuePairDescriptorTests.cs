using System.Globalization;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Descriptors;
using LookupEngine.Options;
using TUnit.Assertions.Enums;

namespace LookupEngine.Tests;

/// <summary>
///     Tests for <see cref="KeyValuePairDescriptor{TKey, TValue}" />: the name, the alias, and the selection of a dictionary entry by its key.
/// </summary>
public sealed class KeyValuePairDescriptorTests
{
    [Test]
    public async Task DecomposeMembers_KeyOfEntry_ReturnsCurrentValue()
    {
        // Arrange
        var catalog = new Catalog { Prices = { ["one"] = 1, ["two"] = 2 } };

        // Act
        var value = ReadMember(catalog, "Prices['two'].Value").Value.RawValue;
        catalog.Prices["two"] = 20;
        var changedValue = ReadMember(catalog, "Prices['two'].Value").Value.RawValue;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(value).IsEqualTo(2);
            await Assert.That(changedValue).IsEqualTo(20);
        }
    }

    [Test]
    public async Task DecomposeMembers_NameOfEntry_ReturnsEntry()
    {
        // Arrange
        var catalog = new Catalog { Prices = { ["one"] = 1, ["two"] = 2 } };

        // Act
        var member = ReadMember(catalog, "Prices['[two, 2]']");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.Value.Name).IsEqualTo("[two, 2]");
            await Assert.That(member.Value.RawValue).IsEqualTo(new KeyValuePair<string, int>("two", 2));
        }
    }

    [Test]
    public async Task Decompose_Dictionary_ReturnsTextsOfEntries()
    {
        // Arrange
        var prices = new Dictionary<string, int> { ["one"] = 1, ["two"] = 2 };

        // Act
        var result = LookupComposer.Decompose(prices);

        // Assert
        var names = result.Members.Where(static member => member.DeclaringTypeName == "IEnumerable").Select(static member => member.Value.Name);
        await Assert.That(names).IsEquivalentTo(["[one, 1]", "[two, 2]"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task DecomposeMembers_KeyOfEntryInOtherCollections_ReturnsEntry()
    {
        // Arrange
        object[] collections =
        [
            new SortedDictionary<string, int> { ["one"] = 1 },
            new SortedList<string, int> { ["one"] = 1 },
            new List<KeyValuePair<string, int>> { new("one", 1) }
        ];

        // Act
        var values = collections.Select(static collection => ReadMember(collection, "['one'].Value").Value.RawValue!);

        // Assert
        await Assert.That(values).IsEquivalentTo(new object[] { 1, 1, 1 });
    }

    [Test]
    [NotInParallel(nameof(CultureInfo))]
    public async Task Aliases_NumberInOtherCulture_ReturnsInvariantText()
    {
        // Arrange
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

        // Act
        var descriptor = new KeyValuePairDescriptor<double, int>(new KeyValuePair<double, int>(1.5, 3));
        var aliases = descriptor.Aliases;
        CultureInfo.CurrentCulture = culture;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(descriptor.Name).IsEqualTo("[1,5, 3]");
            await Assert.That(aliases).IsEquivalentTo(["1.5"]);
        }
    }

    [Test]
    public async Task DecomposeMembers_NullKey_SelectsOnlyOtherEntries()
    {
        // Arrange
        var entries = new List<KeyValuePair<string?, int>> { new(null, 1), new("two", 2) };

        // Act
        var entry = ReadMember(entries, "['two'].Value");
        var missingEntry = ReadMember(entries, "['']");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(new KeyValuePairDescriptor<string?, int>(entries[0]).Aliases).IsEmpty();
            await Assert.That(entry.Value.RawValue).IsEqualTo(2);
            await Assert.That(missingEntry.Value.RawValue).IsTypeOf<MissingMemberException>();
        }
    }

    [Test]
    public async Task DecomposeMembers_TextOfKeyFails_ReturnsOtherEntriesAndException()
    {
        // Arrange
        var entries = new List<KeyValuePair<object, int>> { new(new FailedKey(), 1), new("two", 2) };

        // Act
        var name = ReadMember(entries, "[0]").Value.Name;
        var entry = ReadMember(entries, "['two'].Value");
        var missingEntry = ReadMember(entries, "['three']");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(name).IsEqualTo("KeyValuePair<Object, Int32>");
            await Assert.That(entry.Value.RawValue).IsEqualTo(2);
            await Assert.That(missingEntry.Value.RawValue).IsTypeOf<TimeoutException>();
        }
    }

    [Test]
    public async Task GetDescriptor_DescribedEntryType_ReturnsDescriptorOfApplication()
    {
        // Arrange
        var descriptors = new DescriptorMapBuilder()
            .Add<KeyValuePair<string, int>>(static _ => new EntryDescriptor())
            .Add<object>(static _ => new ObjectDescriptor("Object"))
            .Build();

        var map = DescriptorMap.Combine(SystemDescriptors.Default, descriptors);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(map.GetDescriptor(new KeyValuePair<string, int>("one", 1))).IsTypeOf<EntryDescriptor>();
            await Assert.That(map.GetDescriptor(new KeyValuePair<string, long>("one", 1))).IsTypeOf<KeyValuePairDescriptor<string, long>>();
        }
    }

    [Test]
    public async Task GetDescriptor_MemberTypeOfEntry_ReturnsDescriptorOfObject()
    {
        // Arrange
        var descriptors = new DescriptorMapBuilder().Add<object>(static _ => new ObjectDescriptor("Object")).Build();
        var map = DescriptorMap.Combine(SystemDescriptors.Default, descriptors);
        var entry = new KeyValuePair<string, int>("one", 1);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(map.GetDescriptor(entry, typeof(KeyValuePair<string, int>))).IsTypeOf<ObjectDescriptor>();
            await Assert.That(map.GetDescriptor(entry, typeof(KeyValuePair<,>))).IsTypeOf<ObjectDescriptor>();
        }
    }

    [Test]
    public async Task DecomposeMembers_DeferredEntry_RunsNoTextOfValue()
    {
        // Arrange
        var value = new CountedText();
        var options = new DecomposeOptions { DeferEvaluation = true };

        // Act
        var members = LookupComposer.DecomposeMembers(new KeyValuePair<string, CountedText>("one", value), options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Select(static member => member.Name)).Contains(nameof(KeyValuePair<,>.Value));
            await Assert.That(value.Calls).IsEqualTo(0);
        }
    }

    private static DecomposedMember ReadMember(object value, string path)
    {
        return LookupComposer.DecomposeMembers(value, [MemberPath.Parse(path)])[0];
    }
}

[PublicAPI]
file sealed class Catalog
{
    public Dictionary<string, int> Prices { get; } = [];
}

file sealed class FailedKey
{
    public override string ToString()
    {
        throw new TimeoutException();
    }
}

file sealed class CountedText
{
    public int Calls { get; private set; }

    public override string ToString()
    {
        Calls++;
        return "Text";
    }
}

file sealed class EntryDescriptor : Descriptor;
