using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Options;

namespace LookupEngine.Tests;

/// <summary>
///     Tests for <see cref="IDescriptorRedirector" /> functionality and value redirection behavior.
/// </summary>
public sealed class RedirectionTests
{
    private static readonly DescriptorMap LinkDescriptors = new DescriptorMapBuilder()
        .Add<Link>(static link => new LinkDescriptor(link))
        .Build();

    [Test]
    public async Task Decompose_ExcludingRedirection_ValueStaysOriginalType()
    {
        // Arrange
        var data = new RedirectContainerObject();
        var options = new DecomposeOptions
        {
            EnableRedirection = false,
            Descriptors = new DescriptorMapBuilder()
                .Add<RedirectableObject>(static _ => new RedirectionDescriptor())
                .Build()
        };

        // Act
        var defaultResult = LookupComposer.Decompose(data);
        var comparableResult = LookupComposer.Decompose(data, options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(defaultResult.Members).IsNotEmpty();
            await Assert.That(comparableResult.Members).IsNotEmpty();
            await Assert.That(comparableResult.Members[0].Value.TypeName).IsEqualTo(defaultResult.Members[0].Value.TypeName);
        }
    }

    [Test]
    public async Task Decompose_IncludingRedirection_RedirectedToAnotherValue()
    {
        // Arrange
        var data = new RedirectContainerObject();
        var options = new DecomposeOptions
        {
            EnableRedirection = true,
            Descriptors = new DescriptorMapBuilder()
                .Add<RedirectableObject>(static _ => new RedirectionDescriptor())
                .Build()
        };

        // Act
        var defaultResult = LookupComposer.Decompose(data);
        var comparableResult = LookupComposer.Decompose(data, options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(defaultResult.Members).IsNotEmpty();
            await Assert.That(comparableResult.Members).IsNotEmpty();
            await Assert.That(comparableResult.Members[0].Value.TypeName).IsNotEqualTo(defaultResult.Members[0].Value.TypeName);
        }
    }

    [Test]
    public async Task Decompose_IncludingContextRedirection_RedirectedToAnotherValue()
    {
        // Arrange
        var context = new EngineTestContext();
        var data = new RedirectContainerObject();
        var options = new DecomposeOptions
        {
            EnableRedirection = true,
            Descriptors = new DescriptorMapBuilder()
                .Add<RedirectableObject>(static _ => new RedirectionDescriptor())
                .Build()
        };

        var contextOptions = new DecomposeOptions<EngineTestContext>
        {
            Context = context,
            EnableRedirection = true,
            Descriptors = new DescriptorMapBuilder()
                .Add<RedirectableObject>(static _ => new RedirectionDescriptor())
                .Build()
        };

        // Act
        var defaultResult = LookupComposer.Decompose(data);
        var comparableResult = LookupComposer.Decompose(data, options);
        var comparableContextResult = LookupComposer.Decompose(data, contextOptions);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(defaultResult.Members).IsNotEmpty();
            await Assert.That(comparableResult.Members).IsNotEmpty();
            await Assert.That(comparableContextResult.Members).IsNotEmpty();
            await Assert.That(comparableContextResult.Members[0].Value.TypeName).IsNotEqualTo(defaultResult.Members[0].Value.TypeName);
            await Assert.That(comparableContextResult.Members[0].Value.TypeName).IsNotEqualTo(comparableResult.Members[0].Value.TypeName);
        }
    }

    [Test]
    public async Task Decompose_CyclicRedirection_Terminates()
    {
        // Arrange
        var data = new CycleContainerObject();
        var options = new DecomposeOptions
        {
            EnableRedirection = true,
            Descriptors = new DescriptorMapBuilder()
                .Add<CycleFirstObject>(static _ => new CycleFirstDescriptor())
                .Add<CycleSecondObject>(static _ => new CycleSecondDescriptor())
                .Build()
        };

        // Act
        var result = LookupComposer.Decompose(data, options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result).IsNotNull();
            await Assert.That(result.Members).IsNotEmpty();
        }
    }

    [Test]
    public async Task Decompose_CyclicContextRedirection_Terminates()
    {
        // Arrange
        var data = new CycleContainerObject();
        var contextOptions = new DecomposeOptions<EngineTestContext>
        {
            Context = new EngineTestContext(),
            EnableRedirection = true,
            Descriptors = new DescriptorMapBuilder()
                .Add<CycleFirstObject>(static _ => new CycleContextDescriptor())
                .Add<CycleSecondObject>(static _ => new CycleContextDescriptor())
                .Build()
        };

        // Act
        var result = LookupComposer.Decompose(data, contextOptions);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result).IsNotNull();
            await Assert.That(result.Members).IsNotEmpty();
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Decompose_RedirectionFails_ReturnsOriginalObject(bool useContext)
    {
        // Arrange
        var link = new Link(static () => throw new TimeoutException("The host deleted the object"));
        var options = new DecomposeOptions { EnableRedirection = true, Descriptors = LinkDescriptors };
        var contextOptions = new DecomposeOptions<EngineTestContext> { Context = new EngineTestContext(), EnableRedirection = true, Descriptors = LinkDescriptors };

        // Act
        var result = useContext ? LookupComposer.Decompose(link, contextOptions) : LookupComposer.Decompose(link, options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.RawValue).IsSameReferenceAs(link);
            await Assert.That(result.Name).IsEqualTo("Link");
            await Assert.That(result.Description).IsEqualTo("The host deleted the object");
        }
    }

    [Test]
    public async Task Decompose_RedirectionOfPropertyFails_ReturnsAllMembers()
    {
        // Arrange
        var value = new { Size = 2, Link = new Link(static () => throw new TimeoutException("The host deleted the object")) };

        // Act
        var result = LookupComposer.Decompose(value, new DecomposeOptions { EnableRedirection = true, Descriptors = LinkDescriptors });

        // Assert
        var link = result.Members.Single(static member => member.Name == "Link").Value;
        using (Assert.Multiple())
        {
            await Assert.That(link.RawValue).IsSameReferenceAs(value.Link);
            await Assert.That(link.Description).IsEqualTo("The host deleted the object");
            await Assert.That(result.Members.Single(static member => member.Name == "Size").Value.RawValue).IsEqualTo(2);
        }
    }

    [Test]
    public async Task DecomposeMembers_RedirectionInMiddleOfPathFails_ReadsOriginalObject()
    {
        // Arrange
        var value = new { Size = 2, Link = new Link(static () => throw new TimeoutException()) };

        // Act
        var members = LookupComposer.DecomposeMembers(value, [MemberPath.Parse("Link.Target"), MemberPath.Parse("Size")], new DecomposeOptions { EnableRedirection = true, Descriptors = LinkDescriptors });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value.RawValue).IsSameReferenceAs(value.Link.Target);
            await Assert.That(members[1].Value.RawValue).IsEqualTo(2);
        }
    }

    [Test]
    public async Task Decompose_SecondRedirectionFails_ReturnsLastObject()
    {
        // Arrange
        var lastLink = new Link(static () => throw new TimeoutException("The host deleted the object"));
        var firstLink = new Link(() => (true, lastLink));

        // Act
        var result = LookupComposer.DecomposeObject(firstLink, new DecomposeOptions { EnableRedirection = true, Descriptors = LinkDescriptors });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.RawValue).IsSameReferenceAs(lastLink);
            await Assert.That(result.Description).IsEqualTo("The host deleted the object");
        }
    }

    [Test]
    [Arguments(true, null)]
    [Arguments(false, null)]
    [Arguments(false, "Other")]
    public async Task Decompose_RedirectionWithoutSubstitute_ReturnsOriginalObject(bool isRedirected, string? substitute)
    {
        // Arrange
        var link = new Link(() => (isRedirected, substitute));

        // Act
        var result = LookupComposer.Decompose(link, new DecomposeOptions { EnableRedirection = true, Descriptors = LinkDescriptors });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.RawValue).IsSameReferenceAs(link);
            await Assert.That(result.Description).IsNull();
        }
    }
}

[PublicAPI]
file sealed class RedirectContainerObject
{
    public RedirectableObject PropertyToRedirect => new();
}

[PublicAPI]
file sealed class CycleContainerObject
{
    public CycleFirstObject PropertyToRedirect => new();
}

[PublicAPI]
file sealed class CycleFirstObject;

[PublicAPI]
file sealed class CycleSecondObject;

[PublicAPI]
file sealed class CycleFirstDescriptor : Descriptor, IDescriptorRedirector
{
    public bool TryRedirect(string target, out object result)
    {
        result = new CycleSecondObject();
        return true;
    }
}

[PublicAPI]
file sealed class CycleSecondDescriptor : Descriptor, IDescriptorRedirector
{
    public bool TryRedirect(string target, out object result)
    {
        result = new CycleFirstObject();
        return true;
    }
}

[PublicAPI]
file sealed class CycleContextDescriptor : Descriptor, IDescriptorRedirector<EngineTestContext>
{
    public bool TryRedirect(string target, EngineTestContext context, out object result)
    {
        result = new CycleSecondObject();
        return true;
    }
}

[PublicAPI]
file sealed class RedirectableObject
{
    public Random Random { get; set; } = new(69);
}

[PublicAPI]
file sealed class EngineTestContext
{
    public int Version { get; } = 1;
    public string Metadata { get; } = "Test context";
}

[PublicAPI]
file sealed class RedirectionDescriptor : Descriptor, IDescriptorRedirector, IDescriptorRedirector<EngineTestContext>
{
    public RedirectionDescriptor()
    {
        Name = "Redirection";
    }

    public bool TryRedirect(string target, out object result)
    {
        result = 69;
        return true;
    }

    public bool TryRedirect(string target, EngineTestContext context, out object result)
    {
        result = context.Version switch
        {
            1 => $"Target: {target}, context: {context.Metadata}",
            _ => $"Target: {target}, context: {context.Version}"
        };

        return true;
    }
}

[PublicAPI]
file sealed class Link(Func<(bool IsRedirected, object? Substitute)> target)
{
    public Func<(bool IsRedirected, object? Substitute)> Target { get; } = target;
}

file sealed class LinkDescriptor : Descriptor, IDescriptorRedirector, IDescriptorRedirector<EngineTestContext>
{
    private readonly Link _link;

    public LinkDescriptor(Link link)
    {
        _link = link;
        Name = "Link";
    }

    public bool TryRedirect(string target, out object result)
    {
        result = "Incomplete";
        var (isRedirected, substitute) = _link.Target();
        result = substitute!;
        return isRedirected;
    }

    public bool TryRedirect(string target, EngineTestContext context, out object result)
    {
        return TryRedirect(target, out result);
    }
}
