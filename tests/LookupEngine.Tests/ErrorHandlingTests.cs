using System.Collections;
using TUnit.Assertions.Enums;

namespace LookupEngine.Tests;

/// <summary>
///     Tests for exception capture and error behavior.
/// </summary>
public sealed class ErrorHandlingTests
{
    [Test]
    public async Task Decompose_PropertyThrowsException_ExceptionBecomesValue()
    {
        // Arrange
        var testObject = new ThrowingPropertyObject();

        // Act
        var result = LookupComposer.Decompose(testObject);

        // Assert
        await Assert.That(result.Members).IsNotEmpty();
        var throwingMember = result.Members.First(member => member.Name == nameof(ThrowingPropertyObject.ThrowingProperty));

        using (Assert.Multiple())
        {
            await Assert.That(throwingMember.Value.TypeName).Contains(nameof(Exception));
            await Assert.That(throwingMember.Value.RawValue).IsTypeOf<InvalidOperationException>();
        }
    }

    [Test]
    public async Task Decompose_MethodThrowsException_ExceptionBecomesValue()
    {
        // Arrange
        var testObject = new ThrowingMethodObject();
        var options = new DecomposeOptions
        {
            EvaluationPolicy = MethodEvaluationPolicy.All
        };

        // Act
        var result = LookupComposer.Decompose(testObject, options);

        // Assert
        await Assert.That(result.Members).IsNotEmpty();
        var throwingMember = result.Members.First(member => member.Name == nameof(ThrowingMethodObject.ThrowingMethod));

        await Assert.That(throwingMember.Value.TypeName).Contains(nameof(Exception));
    }

    [Test]
    public async Task Decompose_TargetInvocationException_UnwrapsInnerException()
    {
        // Arrange
        var testObject = new ThrowingPropertyObject();

        // Act
        var result = LookupComposer.Decompose(testObject);

        // Assert
        var throwingMember = result.Members.First(member => member.Name == nameof(ThrowingPropertyObject.ThrowingProperty));

        // Should be InvalidOperationException, not TargetInvocationException
        await Assert.That(throwingMember.Value.RawValue).IsTypeOf<InvalidOperationException>();
    }

    [Test]
    public async Task Decompose_FieldWithExceptionValue_HandlesCorrectly()
    {
        // Arrange
        var testObject = new ExceptionFieldObject
        {
            ExceptionField = new ArgumentException("Test")
        };

        // Act
        var result = LookupComposer.Decompose(testObject, new DecomposeOptions { IncludeFields = true });

        // Assert
        await Assert.That(result.Members).IsNotEmpty();
        var exceptionField = result.Members.First(member => member.Name == nameof(ExceptionFieldObject.ExceptionField));

        using (Assert.Multiple())
        {
            await Assert.That(exceptionField.Value.TypeName).Contains("ArgumentException");
            await Assert.That(exceptionField.Value.RawValue).IsTypeOf<ArgumentException>();
        }
    }

    [Test]
    public async Task Decompose_NullReferenceInChain_HandlesGracefully()
    {
        // Arrange
        var testObject = new NullReferenceObject { Value = null };
        var options = new DecomposeOptions { IncludeFields = true };

        // Act
        var result = LookupComposer.Decompose(testObject, options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result).IsNotNull();
            await Assert.That(result.Members).IsNotEmpty();
        }
    }

    [Test]
    public async Task Decompose_MultipleExceptions_AllCaptured()
    {
        // Arrange
        var testObject = new MultipleThrowingObject();

        // Act
        var result = LookupComposer.Decompose(testObject);

        // Assert
        var property1 = result.Members.FirstOrDefault(member => member.Name == nameof(MultipleThrowingObject.ThrowingProperty1));
        var property2 = result.Members.FirstOrDefault(member => member.Name == nameof(MultipleThrowingObject.ThrowingProperty2));

        using (Assert.Multiple())
        {
            await Assert.That(property1).IsNotNull();
            await Assert.That(property2).IsNotNull();
            await Assert.That(property1!.Value.RawValue).IsTypeOf<InvalidOperationException>();
            await Assert.That(property2!.Value.RawValue).IsTypeOf<ArgumentException>();
        }
    }

    [Test]
    public async Task Decompose_ToStringThrows_ReturnsObjectWithTypeName()
    {
        // Arrange
        var value = new FailingTextObject();

        // Act
        var result = LookupComposer.Decompose(value);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Name).IsEqualTo(result.TypeName);
            await Assert.That(result.RawValue).IsSameReferenceAs(value);
            await Assert.That(result.Members.Single(static member => member.Name == nameof(FailingTextObject.Number)).Value.RawValue).IsEqualTo(1);
        }
    }

    [Test]
    public async Task Decompose_ToStringOfPropertyThrows_ReturnsObjectWithTypeName()
    {
        // Arrange
        var holder = new FailingTextHolder();

        // Act
        var result = LookupComposer.Decompose(holder);

        // Assert
        var member = result.Members.Single(static member => member.Name == nameof(FailingTextHolder.Value));
        using (Assert.Multiple())
        {
            await Assert.That(member.Value.Name).IsEqualTo(member.Value.TypeName);
            await Assert.That(member.Value.RawValue).IsSameReferenceAs(holder.Value);
            await Assert.That(result.Members.Single(static member => member.Name == nameof(FailingTextHolder.Size)).Value.RawValue).IsEqualTo(2);
        }
    }

    [Test]
    public async Task Decompose_ToStringOfItemThrows_ReturnsAllItems()
    {
        // Arrange
        var item = new FailingTextObject();

        // Act
        var result = LookupComposer.Decompose(new List<object> { "First", item, "Last" });

        // Assert
        var items = result.Members.Where(static member => member.DeclaringTypeName == nameof(IEnumerable)).ToList();
        using (Assert.Multiple())
        {
            await Assert.That(items.Select(static member => member.Value.RawValue!)).IsEquivalentTo(new object[] { "First", item, "Last" }, CollectionOrdering.Matching);
            await Assert.That(items[1].Value.Name).IsEqualTo(items[1].Value.TypeName);
        }
    }

    [Test]
    [Arguments(nameof(FailingMessageHolder.Value))]
    [Arguments(nameof(FailingMessageHolder.Size))]
    public async Task Decompose_MessageOfExceptionThrows_ReturnsExceptionWithTypeName(string memberName)
    {
        // Arrange
        var holder = new FailingMessageHolder();

        // Act
        var result = LookupComposer.Decompose(holder);

        // Assert
        var value = result.Members.Single(member => member.Name == memberName).Value;
        using (Assert.Multiple())
        {
            await Assert.That(value.Name).IsEqualTo(value.TypeName);
            await Assert.That(value.RawValue).IsSameReferenceAs(holder.Value);
        }
    }
}

// [PublicAPI]
file sealed class ThrowingPropertyObject
{
    public string ThrowingProperty => throw new InvalidOperationException("Property throws");
}

[PublicAPI]
file sealed class ThrowingMethodObject
{
    public string ThrowingMethod()
    {
        throw new InvalidOperationException("Method throws");
    }
}

[PublicAPI]
file sealed class ExceptionFieldObject
{
    public Exception? ExceptionField;
}

[PublicAPI]
file sealed class NullReferenceObject
{
    public string? Value;
}

[PublicAPI]
file sealed class MultipleThrowingObject
{
    public string ThrowingProperty1 => throw new InvalidOperationException("First exception");
    public string ThrowingProperty2 => throw new ArgumentException("Second exception");
}

[PublicAPI]
file sealed class FailingMessageHolder
{
    public FailingMessageException Value { get; } = new();
    public int Size => throw Value;
}

file sealed class FailingMessageException : Exception
{
    public override string Message => throw new TimeoutException();
}

[PublicAPI]
file sealed class FailingTextObject
{
    public int Number => 1;

    public override string ToString()
    {
        throw new TimeoutException();
    }
}

[PublicAPI]
file sealed class FailingTextHolder
{
    public FailingTextObject Value { get; } = new();
    public int Size => 2;
}
