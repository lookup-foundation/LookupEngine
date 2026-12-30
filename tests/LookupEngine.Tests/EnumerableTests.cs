using System.Collections;
using LookupEngine.Abstractions.Enums;
using LookupEngine.Descriptors;
using TUnit.Assertions.Enums;

namespace LookupEngine.Tests;

/// <summary>
///     Tests for <c>IEnumerable</c> decomposition.
/// </summary>
public sealed class EnumerableTests
{
    [Test]
    public async Task Decompose_List_IncludesItemsAsMembers()
    {
        // Arrange
        var list = new List<int> { 1, 2, 3, 4, 5 };

        // Act
        var result = LookupComposer.Decompose(list);

        // Assert
        var enumerableMembers = result.Members.Where(member => member.Name.Contains(nameof(Int32))).ToList();
        using (Assert.Multiple())
        {
            await Assert.That(result.Members).IsNotEmpty();
            await Assert.That(enumerableMembers).Count().IsEqualTo(5);
        }
    }

    [Test]
    public async Task Decompose_Array_IncludesArrayElements()
    {
        // Arrange
        var array = new[] { "First", "Second", "Third" };

        // Act
        var result = LookupComposer.Decompose(array);

        // Assert
        await Assert.That(result.Members).IsNotEmpty();
        var arrayMembers = result.Members.Where(member => member.Name.Contains(nameof(String))).ToList();

        await Assert.That(arrayMembers).Count().IsEqualTo(3);
    }

    [Test]
    public async Task Decompose_ListWithMethods_DisablesEnumerator()
    {
        // Arrange
        var options = new DecomposeOptions { IncludeUnsupported = true };

        // Act
        var result = LookupComposer.Decompose(new List<int> { 1, 2, 3 }, options);

        // Assert
        var enumerator = result.Members.Single(static member => member.Name.StartsWith(nameof(IEnumerable.GetEnumerator)));
        using (Assert.Multiple())
        {
            await Assert.That(enumerator.State).IsEqualTo(MemberState.Disabled);
            await Assert.That(result.Members.Count(static member => member.DeclaringTypeName == nameof(IEnumerable))).IsEqualTo(3);
        }
    }

    [Test]
    public async Task Decompose_EmptyList_HasNoEnumerableMembers()
    {
        // Arrange
        var list = new List<int>();

        // Act
        var result = LookupComposer.Decompose(list);

        // Assert
        var enumerableMembers = result.Members.Where(member => member.Name.Contains(nameof(Int32))).ToList();
        using (Assert.Multiple())
        {
            await Assert.That(result.Members).IsNotNull();
            await Assert.That(enumerableMembers).IsEmpty();
        }
    }

    [Test]
    public async Task Decompose_Dictionary_IncludesKeyValuePairs()
    {
        // Arrange
        var dictionary = new Dictionary<string, int>
        {
            ["one"] = 1,
            ["two"] = 2
        };

        // Act
        var result = LookupComposer.Decompose(dictionary);

        // Assert
        var pairMembers = result.Members
            .Where(member => member.Name.Contains($"{nameof(Dictionary<,>)}<{nameof(String)}, {nameof(Int32)}>"))
            .ToList();

        using (Assert.Multiple())
        {
            await Assert.That(result.Members).IsNotEmpty();
            await Assert.That(pairMembers).Count().IsEqualTo(2);
        }
    }

    [Test]
    public async Task Decompose_CustomEnumerable_HandlesCorrectly()
    {
        // Arrange
        var customEnumerable = new CustomEnumerable();

        // Act
        var result = LookupComposer.Decompose(customEnumerable);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result).IsNotNull();
            await Assert.That(result.Members).IsNotEmpty();
        }
    }

    [Test]
    public async Task Decompose_EnumerableWithNullElements_HandlesNulls()
    {
        // Arrange
        var list = new List<string?> { "First", null, "Third" };

        // Act
        var result = LookupComposer.Decompose(list);

        // Assert
        var enumerableMembers = result.Members.Where(member => member.Name.Contains(nameof(String))).ToList();
        using (Assert.Multiple())
        {
            await Assert.That(result.Members).IsNotEmpty();
            await Assert.That(enumerableMembers).Count().IsEqualTo(3);
        }
    }

    [Test]
    public async Task Decompose_NestedEnumerable_HandlesRecursion()
    {
        // Arrange
        var nestedList = new List<List<int>>
        {
            new() { 1, 2 },
            new() { 3, 4 }
        };

        // Act
        var result = LookupComposer.Decompose(nestedList);

        // Assert
        await Assert.That(result.Members).IsNotEmpty();
    }

    [Test]
    public async Task Decompose_String_TreatedAsEnumerable()
    {
        // Arrange
        const string text = "Test";

        // Act
        var result = LookupComposer.Decompose(text);

        // Assert
        var charMembers = result.Members.Where(member => member.Name.StartsWith($"{nameof(String)}[")).ToList();
        using (Assert.Multiple())
        {
            await Assert.That(result.Members).IsNotEmpty();
            await Assert.That(charMembers).Count().IsEqualTo(4);
        }
    }

    [Test]
    public async Task Decompose_EnumerableIndexing_IsSequential()
    {
        // Arrange
        var list = new List<string> { "A", "B", "C" };

        // Act
        var result = LookupComposer.Decompose(list);

        // Assert
        var enumerableMembers = result.Members.Where(member => member.Name.Contains(nameof(String))).ToList();
        using (Assert.Multiple())
        {
            await Assert.That(enumerableMembers[0].Name).IsEqualTo($"{nameof(List<>)}<{nameof(String)}>[0]");
            await Assert.That(enumerableMembers[1].Name).IsEqualTo($"{nameof(List<>)}<{nameof(String)}>[1]");
            await Assert.That(enumerableMembers[2].Name).IsEqualTo($"{nameof(List<>)}<{nameof(String)}>[2]");
        }
    }

    [Test]
    [Arguments(FailingCall.GetEnumerator, 0)]
    [Arguments(FailingCall.MoveNext, 2)]
    [Arguments(FailingCall.Current, 2)]
    [Arguments(FailingCall.Dispose, 3)]
    public async Task Decompose_EnumerationFails_ReturnsMembersItemsAndException(FailingCall failingCall, int expectedItems)
    {
        // Arrange
        var collection = new FailingCollection(failingCall);

        // Act
        var result = LookupComposer.Decompose(collection);
        var members = LookupComposer.DecomposeMembers(collection);

        // Assert
        var items = result.Members.Where(static member => member.DeclaringTypeName == nameof(IEnumerable)).ToList();
        using (Assert.Multiple())
        {
            await Assert.That(result.Members.Single(static member => member.Name == nameof(FailingCollection.Size)).Value.RawValue).IsEqualTo(3);
            await Assert.That(items.Take(expectedItems).Select(static item => item.Value.Name)).IsEquivalentTo(Enumerable.Range(0, expectedItems).Select(static item => item.ToString()), CollectionOrdering.Matching);
            await Assert.That(items).Count().IsEqualTo(expectedItems + 1);
            await Assert.That(items[^1].Name).EndsWith($"[{expectedItems}]");
            await Assert.That(items[^1].Value.RawValue).IsTypeOf<TimeoutException>();
            await Assert.That(items[^1].Value.Name).IsEqualTo(failingCall.ToString());
            await Assert.That(members.Select(static member => member.Name)).IsEquivalentTo(result.Members.Select(static member => member.Name), CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments(1, 1, true)]
    [Arguments(2, 3, false)]
    public async Task Decompose_LimitedEnumerationFails_ReturnsExceptionOfRequestedItem(int maxItems, int expectedItems, bool hasMoreItems)
    {
        // Arrange
        var options = new DecomposeOptions { MaxItems = maxItems };

        // Act
        var result = LookupComposer.Decompose(new FailingCollection(FailingCall.MoveNext), options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Members.Count(static member => member.DeclaringTypeName == nameof(IEnumerable))).IsEqualTo(expectedItems);
            await Assert.That(result.Members[^1].Value.RawValue is TimeoutException).IsEqualTo(!hasMoreItems);
            await Assert.That(result.HasMoreItems).IsEqualTo(hasMoreItems);
        }
    }

    [Test]
    public async Task Decompose_EnumeratorDisposed_NoMemoryLeak()
    {
        // Arrange
        var disposableEnumerable = new DisposableEnumerable();

        // Act
        var result = LookupComposer.Decompose(disposableEnumerable);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result).IsNotNull();
            await Assert.That(disposableEnumerable.IsDisposed).IsTrue();
        }
    }

    [Test]
    public async Task Decompose_Enumerable_EnumeratesSourceOnce()
    {
        // Arrange
        var countingEnumerable = new CountingEnumerable();

        // Act
        var result = LookupComposer.Decompose(countingEnumerable);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(countingEnumerable.EnumerationCount).IsEqualTo(1);
            await Assert.That(result.Members.Count(member => member.Name.Contains('['))).IsEqualTo(2);
        }
    }

    [Test]
    public async Task Decompose_EnumerableItems_HaveSameDepth()
    {
        // Arrange
        var list = new List<string> { "A", "B", "C" };

        // Act
        var result = LookupComposer.Decompose(list);

        // Assert
        var itemDepths = result.Members
            .Where(member => member.Name.Contains('['))
            .Select(member => member.Depth)
            .Distinct()
            .ToList();

        await Assert.That(itemDepths).Count().IsEqualTo(1);
    }

    [Test]
    public async Task EnumerableDescriptor_IsEmpty_EvaluatesCorrectly()
    {
        // Arrange
        var emptyCollection = new EnumerableDescriptor(new List<int>());
        var filledCollection = new EnumerableDescriptor(new List<int> { 1 });
        var emptyIterator = new EnumerableDescriptor(EmptyIterator());
        var filledIterator = new EnumerableDescriptor(FilledIterator());

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(emptyCollection.IsEmpty).IsTrue();
            await Assert.That(filledCollection.IsEmpty).IsFalse();
            await Assert.That(emptyIterator.IsEmpty).IsTrue();
            await Assert.That(filledIterator.IsEmpty).IsFalse();
        }

        static IEnumerable<int> EmptyIterator()
        {
            yield break;
        }

        static IEnumerable<int> FilledIterator()
        {
            yield return 1;
        }
    }

    [Test]
    public async Task EnumerableDescriptor_Enumerator_ReturnsFreshEnumerator()
    {
        // Arrange
        var descriptor = new EnumerableDescriptor(new List<int> { 1, 2, 3 });

        // Act - IsEmpty must not advance or dispose the exposed enumerator
        var isEmpty = descriptor.IsEmpty;

        var firstPass = 0;
        var enumerator = descriptor.Enumerator;
        while (enumerator.MoveNext())
        {
            firstPass++;
        }

        var secondPass = 0;
        var freshEnumerator = descriptor.Enumerator;
        while (freshEnumerator.MoveNext())
        {
            secondPass++;
        }

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isEmpty).IsFalse();
            await Assert.That(firstPass).IsEqualTo(3);
            await Assert.That(secondPass).IsEqualTo(3);
        }
    }
}

// Test helper classes
file sealed class CountingEnumerable : IEnumerable
{
    public int EnumerationCount { get; private set; }

    public IEnumerator GetEnumerator()
    {
        EnumerationCount++;
        return new[] { 1, 2 }.GetEnumerator();
    }
}

file sealed class CustomEnumerable : IEnumerable<int>
{
    public IEnumerator<int> GetEnumerator()
    {
        yield return 1;
        yield return 2;
        yield return 3;
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}

file sealed class DisposableEnumerable : IEnumerable<int>
{
    public bool IsDisposed { get; private set; }

    public IEnumerator<int> GetEnumerator()
    {
        return new DisposableEnumerator(this);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private sealed class DisposableEnumerator(DisposableEnumerable parent) : IEnumerator<int>
    {
        public int Current { get; private set; }

        object IEnumerator.Current => Current;

        public bool MoveNext()
        {
            if (Current >= 3)
            {
                return false;
            }

            Current++;
            return true;
        }

        public void Reset()
        {
            Current = 0;
        }

        public void Dispose()
        {
            parent.IsDisposed = true;
        }
    }
}

public enum FailingCall
{
    GetEnumerator,
    MoveNext,
    Current,
    Dispose
}

[PublicAPI]
file sealed class FailingCollection(FailingCall failingCall) : IEnumerable
{
    public int Size => 3;

    public IEnumerator GetEnumerator()
    {
        return failingCall == FailingCall.GetEnumerator ? throw new TimeoutException(nameof(FailingCall.GetEnumerator)) : new FailingEnumerator(failingCall);
    }

    private sealed class FailingEnumerator(FailingCall failingCall) : IEnumerator, IDisposable
    {
        private int _index = -1;

        public object Current => failingCall == FailingCall.Current && _index == 2 ? throw new TimeoutException(nameof(FailingCall.Current)) : _index;

        public bool MoveNext()
        {
            _index++;
            return failingCall == FailingCall.MoveNext && _index == 2 ? throw new TimeoutException(nameof(FailingCall.MoveNext)) : _index < 3;
        }

        public void Reset()
        {
            _index = -1;
        }

        public void Dispose()
        {
            if (failingCall == FailingCall.Dispose)
            {
                throw new TimeoutException(nameof(FailingCall.Dispose));
            }
        }
    }
}
