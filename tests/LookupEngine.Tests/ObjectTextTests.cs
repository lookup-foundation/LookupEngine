using System.Collections;
using LookupEngine.Abstractions.Decomposition;

namespace LookupEngine.Tests;

/// <summary>
///     Tests for the text of an object in the result and for the type name that replaces a missing text.
/// </summary>
public sealed class ObjectTextTests
{
    [Test]
    public async Task DecomposeMembers_TextStartsWithNamespaceOfType_ReturnsText()
    {
        // Arrange
        var folders = new FolderCatalog();

        // Act
        var members = LookupComposer.DecomposeMembers(folders);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Single(static member => member.Name == nameof(FolderCatalog.First)).Value.Name).IsEqualTo("System folder");
            await Assert.That(members.Single(static member => member.Name == nameof(FolderCatalog.Second)).Value.Name).IsEqualTo("Wall folder");
        }
    }

    [Test]
    public async Task Decompose_TextStartsWithNamespaceOfType_ReturnsText()
    {
        // Arrange
        var value = new TextObject("LookupEngine.Tests folder");

        // Act
        var result = LookupComposer.Decompose(value);

        // Assert
        await Assert.That(result.Name).IsEqualTo("LookupEngine.Tests folder");
    }

    [Test]
    public async Task Decompose_ItemTextStartsWithNamespaceOfType_ReturnsText()
    {
        // Arrange
        var folders = new[] { "System folder", "Wall folder" };

        // Act
        var result = LookupComposer.Decompose(folders);

        // Assert
        var items = result.Members.Where(static member => member.DeclaringTypeName == nameof(IEnumerable)).Select(static member => member.Value.Name);
        await Assert.That(items).IsEquivalentTo(folders);
    }

    [Test]
    public async Task Decompose_MessageStartsWithNamespaceOfException_ReturnsMessage()
    {
        // Arrange
        var exception = new Exception("System failure");

        // Act
        var result = LookupComposer.Decompose(exception);

        // Assert
        await Assert.That(result.Name).IsEqualTo("System failure");
    }

    [Test]
    public async Task Decompose_TypeWithoutNamespace_ReturnsText()
    {
        // Arrange
        var value = new ObjectWithoutNamespace();

        // Act
        var result = LookupComposer.Decompose(value);

        // Assert
        await Assert.That(result.Name).IsEqualTo("Front door");
    }

    [Test]
    [MethodDataSource(nameof(CreateObjectsWithoutText))]
    public async Task Decompose_TypeWithoutText_ReturnsTypeName(object value, string expectedName)
    {
        // Arrange
        var options = new DecomposeOptions
        {
            Descriptors = new DescriptorMapBuilder().Build()
        };

        // Act
        var result = LookupComposer.Decompose(value, options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Name).IsEqualTo(expectedName);
            await Assert.That(result.Descriptor!.Name).IsNull();
        }
    }

    public static IEnumerable<Func<(object Value, string ExpectedName)>> CreateObjectsWithoutText()
    {
        yield return static () => (new object(), "Object");
        yield return static () => (new Box<int>(), "Box<Int32>");
        yield return static () => (new Box<List<int>>(), "Box<List<Int32>>");
        yield return static () => (new Box<int>.Lid<string>(), "Lid<Int32, String>");
        yield return static () => (new NestedObject(), nameof(NestedObject));
        yield return static () => (new TextlessValue(), nameof(TextlessValue));
        yield return static () => (new TextlessObjectWithoutNamespace(), nameof(TextlessObjectWithoutNamespace));
        yield return static () => (new Action(static () => { }), "Action");
        yield return static () => (new int[2], "Int32[]");
        yield return static () => (new int[1, 1], "Int32[,]");
        yield return static () => (new List<int>[1], "List`1[]");
        yield return static () => (new List<int>(), "List<Int32>");
    }

    [Test]
    [MethodDataSource(nameof(CreateObjectsWithText))]
    public async Task Decompose_TypeWithText_ReturnsText(object value, string expectedName)
    {
        // Act
        var result = LookupComposer.Decompose(value);

        // Assert
        await Assert.That(result.Name).IsEqualTo(expectedName);
    }

    public static IEnumerable<Func<(object Value, string ExpectedName)>> CreateObjectsWithText()
    {
        yield return static () => (DayOfWeek.Monday, "Monday");
        yield return static () => ((DayOfWeek)42, "42");
        yield return static () => (new { Width = 100 }, "{ Width = 100 }");
        yield return static () => (new DerivedObject(), "LookupEngine.Tests.ObjectTextTests+BaseObject");
        yield return static () => (new TextObject(string.Empty), string.Empty);
    }

    [Test]
    public async Task Decompose_ToStringReturnsNull_ReturnsTypeName()
    {
        // Arrange
        var value = new TextObject(null);

        // Act
        var result = LookupComposer.Decompose(value);

        // Assert
        await Assert.That(result.Name).IsEqualTo(nameof(TextObject));
    }

    [Test]
    public async Task DecomposeMembers_ValueIsType_ReturnsFullNameOfValue()
    {
        // Arrange
        var holder = new Box<Type> { Content = typeof(string) };

        // Act
        var members = LookupComposer.DecomposeMembers(holder);

        // Assert
        await Assert.That(members.Single(static member => member.Name == nameof(Box<>.Content)).Value.Name).IsEqualTo("System.String");
    }

    [Test]
    public async Task Decompose_DescriptorNameStartsWithNamespaceOfType_ReturnsDescriptorName()
    {
        // Arrange
        var options = new DecomposeOptions
        {
            Descriptors = new DescriptorMapBuilder()
                .Add<Box<int>>(static _ => new NamedDescriptor("LookupEngine.Tests box"))
                .Build()
        };

        // Act
        var result = LookupComposer.Decompose(new Box<int>(), options);

        // Assert
        await Assert.That(result.Name).IsEqualTo("LookupEngine.Tests box");
    }

    [Test]
    public async Task Decompose_StaticType_ReturnsTypeName()
    {
        // Act
        var result = LookupComposer.Decompose(typeof(Environment));

        // Assert
        await Assert.That(result.Name).IsEqualTo(nameof(Environment));
    }

    private sealed class FolderCatalog
    {
        public string First => "System folder";
        public string Second => "Wall folder";
    }

    private sealed class TextObject(string? text)
    {
        public override string? ToString()
        {
            return text;
        }
    }

    private class BaseObject
    {
        public override string ToString()
        {
            return typeof(BaseObject).ToString();
        }
    }

    private sealed class DerivedObject : BaseObject;

    private sealed class NestedObject;

    private struct TextlessValue;

    private sealed class Box<T>
    {
        public T? Content { get; init; }

        [PublicAPI]
        public sealed class Lid<TLid>
        {
            public TLid? Handle { get; init; }
        }
    }

    private sealed class NamedDescriptor : Descriptor
    {
        public NamedDescriptor(string name)
        {
            Name = name;
        }
    }
}
