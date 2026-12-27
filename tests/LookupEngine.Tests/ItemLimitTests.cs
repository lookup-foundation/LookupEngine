using System.Collections;
using System.Text.Json;
using LookupEngine.Abstractions;
using LookupEngine.Options;
using TUnit.Assertions.Enums;

namespace LookupEngine.Tests;

/// <summary>
///     Tests for <see cref="DecomposeOptions.MaxItems" /> and <see cref="DecomposedObject.HasMoreItems" />.
/// </summary>
public sealed class ItemLimitTests
{
    [Test]
    [Arguments(50, 100_000, 50, true)]
    [Arguments(50, 51, 50, true)]
    [Arguments(50, 50, 50, false)]
    [Arguments(50, 49, 49, false)]
    [Arguments(50, 0, 0, false)]
    [Arguments(1, 2, 1, true)]
    [Arguments(int.MaxValue, 60, 60, false)]
    public async Task Decompose_LimitedCollection_ReturnsItemsUpToLimit(int maxItems, int itemCount, int expectedItems, bool hasMoreItems)
    {
        // Arrange
        var collection = new CountedCollection(itemCount);
        var options = new DecomposeOptions { MaxItems = maxItems };

        // Act
        var result = LookupComposer.Decompose(collection, options);

        // Assert
        var items = result.Members.Where(IsItem).Select(static member => member.Value.Name);
        using (Assert.Multiple())
        {
            await Assert.That(items).IsEquivalentTo(Enumerable.Range(0, expectedItems).Select(static item => item.ToString()), CollectionOrdering.Matching);
            await Assert.That(result.HasMoreItems).IsEqualTo(hasMoreItems);
        }
    }

    [Test]
    [Timeout(10_000)]
    public async Task Decompose_EndlessCollection_ReadsOneItemPastLimit(CancellationToken cancellationToken)
    {
        // Arrange
        var collection = new CountedCollection(itemCount: null);
        var options = new DecomposeOptions { MaxItems = 50 };

        // Act
        var result = LookupComposer.Decompose(collection, options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Members.Count(IsItem)).IsEqualTo(50);
            await Assert.That(result.HasMoreItems).IsTrue();
            await Assert.That(collection.ReadItems).IsEqualTo(51);
            await Assert.That(collection.DisposedEnumerators).IsEqualTo(1);
        }
    }

    [Test]
    public async Task Decompose_LimitOfZero_DoesNotReadCollection()
    {
        // Arrange
        var collection = new CountedCollection(itemCount: null);
        var options = new DecomposeOptions { MaxItems = 0 };

        // Act
        var result = LookupComposer.Decompose(collection, options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Members.Any(IsItem)).IsFalse();
            await Assert.That(result.Members).IsNotEmpty();
            await Assert.That(result.HasMoreItems).IsFalse();
            await Assert.That(collection.ReadItems).IsEqualTo(0);
        }
    }

    [Test]
    public async Task Decompose_WithoutLimit_ReadsWholeCollection()
    {
        // Arrange
        var collection = new CountedCollection(itemCount: 1000);

        // Act
        var result = LookupComposer.Decompose(collection);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Members.Count(IsItem)).IsEqualTo(1000);
            await Assert.That(result.HasMoreItems).IsFalse();
        }
    }

    [Test]
    public async Task DecomposeMembers_LimitedCollection_ReturnsItemsUpToLimit()
    {
        // Arrange
        var options = new DecomposeOptions<string>
        {
            MaxItems = 2,
            Context = "Context"
        };

        // Act
        var members = LookupComposer.DecomposeMembers(new CountedCollection(itemCount: 3), options);

        // Assert
        await Assert.That(members.Count(IsItem)).IsEqualTo(2);
    }

    [Test]
    public async Task MaxItems_NegativeValue_ThrowsWithoutChangingLimit()
    {
        // Arrange
        var options = new DecomposeOptions { MaxItems = 5 };

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(() => options.MaxItems = -1).ThrowsExactly<ArgumentOutOfRangeException>();
            await Assert.That(options.MaxItems).IsEqualTo(5);
            await Assert.That(new DecomposeOptions().MaxItems).IsEqualTo(int.MaxValue);
        }
    }

    [Test]
    public async Task Serialize_LimitedCollection_RestoresHasMoreItems()
    {
        // Arrange
        var options = new DecomposeOptions { MaxItems = 1 };
        var result = LookupComposer.Decompose(new CountedCollection(itemCount: 2), options);

        // Act
        var restoredResult = JsonSerializer.Deserialize<DecomposedObject>(JsonSerializer.Serialize(result));

        // Assert
        await Assert.That(restoredResult!.HasMoreItems).IsTrue();
    }

    private static bool IsItem(DecomposedMember member)
    {
        return member.DeclaringTypeName == nameof(IEnumerable);
    }
}

file sealed class CountedCollection(int? itemCount) : IEnumerable
{
    internal int ReadItems { get; private set; }
    internal int DisposedEnumerators { get; private set; }

    public IEnumerator GetEnumerator()
    {
        try
        {
            for (var i = 0; itemCount is null || i < itemCount; i++)
            {
                ReadItems++;
                yield return i;
            }
        }
        finally
        {
            DisposedEnumerators++;
        }
    }
}
