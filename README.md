# LookupEngine

A high-performance .NET library for runtime object analysis that provides deep inspection of object members through reflection, with built-in performance metrics and configurable evaluation strategies.

## Features

- Runtime inspection of public, private and static fields, properties and methods of any object.
- Built-in computation time and memory allocation tracking for each evaluated member.
- Extensible type descriptor system with custom resolvers and value converters.
- Context-aware member resolution for enhanced metadata and value evaluation.
- Support for multiple value variants based on method overloads and parameters.
- Deferred method evaluation with namespace and return type policies, per-member descriptor overrides, and on-demand force evaluation.
- Safe execution model with configurable error handling and member access control.

## Installation

GitHub Packages stores the packages and requires a token to read them.

1. Create a [personal access token](https://github.com/settings/tokens/new?scopes=read:packages) with the `read:packages` scope.
2. Add the package feed with your GitHub user name and the token:

   ```shell
   dotnet nuget add source https://nuget.pkg.github.com/lookup-foundation/index.json --name lookup-foundation --username <user name> --password <token>
   ```

   On Linux and macOS, add the `--store-password-in-clear-text` option.
   NuGet can encrypt the token only on Windows.

3. Add the engine to your project:

   ```shell
   dotnet add package LookupEngine
   ```

A project that only declares descriptors needs only the `LookupEngine.Abstractions` package.
Both packages support .NET Framework 4.8, .NET 8, and .NET 10.

## How to use

Basic Example:

```C#
var data = Colors.Red;
var decomposition = LookupComposer.Decompose(data);
```

Static object:

```C#
var data = typeof(Colors);
var decomposition = LookupComposer.Decompose(data);
```

Using context to provide additional metadata to the engine:

```C#
// Any object can be used as a context.
// It is used by descriptors that require context to resolve members, or add in-context extensions.
var data = Colors.Red;
var options = new DecomposeOptions<ExecutionContext>
{
    Context = new ExecutionContext
    {
        Version = "1.0",
        Runtime = "CoreCLR",
        Description = "LookupEngine Context"
    }
};

var decomposition = LookupComposer.Decompose(data, options);
```

Custom options:

```C#
var data = Colors.Red;
var options = new DecomposeOptions
{
    IncludeRoot = false,
    IncludeFields = false,
    IncludeEvents = true,
    IncludeUnsupported = false,
    IncludePrivateMembers = false,
    IncludeStaticMembers = true,
    EnableExtensions = true,
    EnableRedirection = true,
    EvaluationPolicy = MethodEvaluationPolicy.All,
    Descriptors = SystemDescriptors.Default
};

var decomposition = LookupComposer.Decompose(data, options);
```

Decomposition output:

```json
{
    "Name": "#FFFF0000",
    "TypeName": "Color",
    "TypeFullName": "System.Windows.Media.Color",
    "Members": [
        {
            "Name": "R",
            "DeclaringTypeName": "Color",
            "DeclaringTypeFullName": "System.Windows.Media.Color",
            "ComputationTime": 0.0008,
            "AllocatedBytes": 192,
            "MemberAttributes": 8,
            "Value": {
                "Name": "255",
                "TypeName": "Byte",
                "TypeFullName": "System.Byte"
            }
        },
        {
            "Name": "G",
            "DeclaringTypeName": "Color",
            "DeclaringTypeFullName": "System.Windows.Media.Color",
            "ComputationTime": 0.0004,
            "AllocatedBytes": 192,
            "MemberAttributes": 8,
            "Value": {
                "Name": "0",
                "TypeName": "Byte",
                "TypeFullName": "System.Byte"
            }
        },
        {
            "Name": "B",
            "DeclaringTypeName": "Color",
            "DeclaringTypeFullName": "System.Windows.Media.Color",
            "ComputationTime": 0.0005,
            "AllocatedBytes": 192,
            "MemberAttributes": 8,
            "Value": {
                "Name": "0",
                "TypeName": "Byte",
                "TypeFullName": "System.Byte"
            }
        }
    ]
}
```

`DecomposedMember.MemberInfo` is the reflection data of a member: its declared type, its parameters, and its setter.
It tells what a member is when its value is `null`:

```C#
foreach (var member in decomposition.Members)
{
    if (member is { Value.RawValue: null, MemberInfo: PropertyInfo property })
    {
        Console.WriteLine($"{member.Name} is a missing {property.PropertyType.Name}");
    }
}
```

`MemberInfo` is `null` for an extension and for an item of a collection.
The JSON of a result doesn't contain it.

### Large collections

A collection adds each of its items to the result.
By default, the engine reads the whole collection.
To limit the number of items, set `MaxItems`:

```C#
var options = new DecomposeOptions { MaxItems = 50 };
var decomposition = LookupComposer.Decompose(collection, options);

if (decomposition.HasMoreItems)
{
    Console.WriteLine("The collection has more than 50 items");
}
```

The engine requests one item past the limit to set `HasMoreItems`.
If `MaxItems` is 0, the engine doesn't read the collection. `HasMoreItems` is then `false`.

If the enumeration of the collection fails, the result contains the items before the failure and then the exception.

### Member paths

To read a few values of an object, name them with paths.
The engine evaluates only the members on these paths:

```C#
MemberPath[] paths =
[
    MemberPath.Parse("Owner.Name"),
    MemberPath.Parse("GetLayers()[0].Width"),
    MemberPath.Parse("GetLayers()['Glass'].Width")
];

var members = LookupComposer.DecomposeMembers(building, paths);
```

The result contains one member for each path, in the order of the paths.
Paths with the same beginning share its members.
In the example, `GetLayers()` runs once.

A path consists of steps:

| Step                     | Selected value                                                                                                                                     |
|--------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------|
| `Name` or `Name()`       | A property, a field, an extension, a method without parameters, or a member with parameters that a descriptor [resolves](#idescriptorconfigurator) |
| `Close()`                | The result of a `void` method: the engine calls the method and returns `null` of the type `Void`                                                   |
| `[0]`                    | An item of a collection by its index                                                                                                               |
| `["Glass"]`, `['Glass']` | The first item of a collection with this name or [alias](#aliases), or the variant with this description                                           |

- Names and keys are case-sensitive.
- The name of an item is the `Value.Name` that the complete list of members shows for it.
- A key selects a variant with a description only by this description.
  It selects a variant without a description by the name or an alias of its value.
- In a key, a backslash precedes each backslash and each quotation mark that encloses the key, for example `['5\' 6"']`.
- The options that include members apply to each object on the path.
  To read an extension, set `EnableExtensions`.
  To read a private member, set `IncludePrivateMembers`.
- The engine evaluates the selected members regardless of `EvaluationPolicy`, `DeferEvaluation`, and a deferral by a descriptor.
  The engine doesn't evaluate a disabled member.
- An index selects an item at any position, also past `MaxItems`.
  The search for a key ends after `MaxItems` items.

`MemberPath.Parse` throws a `FormatException` for a text that isn't a path.
To check the input of a user without an exception, call `MemberPath.TryParse`.

If a path ends before its last step, the result is the step at which it ended.
The value of this step is an exception.
The [state](#member-state) of this step is `Failed` or `Disabled`.
The other paths return their values:

| Reason                                                                    | Exception                       |
|---------------------------------------------------------------------------|---------------------------------|
| The object doesn't have the member or the item                            | `MissingMemberException`        |
| The first `MaxItems` items don't contain the key                          | `MissingMemberException`        |
| The value of the step is `null`, or the member is disabled or unsupported | `InvalidOperationException`     |
| The member throws an exception                                            | The exception of the member     |
| The [descriptor of the type fails](#failed-descriptors)                   | The exception of the descriptor |
| No item has the key, and the descriptor of an item fails                  | The exception of the descriptor |

## Descriptors

Descriptors describe exactly how the engine should handle types, parametric methods, and provide additional metadata for the object.

### DescriptorMap

A `DescriptorMap` is an immutable set of descriptors.
`DescriptorMapBuilder` registers the descriptor of each type and creates the set:

```C#
public static class SampleDescriptors
{
    public static DescriptorMap Default { get; } = new DescriptorMapBuilder()
        .Add<Color>(static color => new ColorDescriptor(color))
        .Add<Shape>(static shape => new ShapeDescriptor(shape))
        .Build();
}
```

The engine uses `SystemDescriptors.Default`.
This set describes `bool`, `string`, collections, dictionary entries, and exceptions.
`ObjectDescriptor` describes every other object by its text representation.
If the type of the object doesn't override `ToString()`, the engine shows the type name.
The engine also shows the type name if `ToString()` of the object or `Message` of an exception fails.
To add your descriptors, combine the sets and assign the result to the `Descriptors` option:

```C#
var options = new DecomposeOptions
{
    Descriptors = DescriptorMap.Combine(SystemDescriptors.Default, SampleDescriptors.Default)
};
```

If two sets describe the same type, the later set wins.
Create the set once and share it: the set caches the match of each type and is safe for concurrent use.

The order of the registrations has no effect.
The first match in this list describes an object:

1. The type of the object.
2. For a collection, its nearest base type that is a collection.
3. For a collection, its interface that is a collection, for example `IEnumerable`.
4. The nearest base type.
5. An interface.
6. `object`.

An interface that extends another matching interface precedes it.
If several unrelated interfaces match, the first full name in the ordinal order wins.
To select another descriptor for a type, register the type itself.

The engine writes the members of each type in the hierarchy of an object separately and looks up the descriptor of that type to configure them.
For this lookup, a type matches its own descriptor, the descriptor of its interface, or the descriptor of `object`, but never the descriptor of its base type.

To replace the descriptor of every object without a match, register `object`.
Its factory also receives `null` for the static members of a type:

```C#
var descriptors = new DescriptorMapBuilder()
    .Add<object?>(static value => new CustomObjectDescriptor(value))
    .Build();
```

Describing an object is implemented with interfaces.

### Failed descriptors

A descriptor fails if its constructor or its factory throws an exception, for example for an object that its host deleted.
`ObjectDescriptor` then describes the object.
`Description` contains the message of the exception.

If `TryRedirect` throws, the result contains the original object.
Its `Description` contains the message of the exception.

A failed descriptor can't disable a member.
If the constructor, the factory, or `Configure` throws, the engine applies no part of the configuration and evaluates no member of the described type.
Each of these members has the state `Disabled` and the exception as its value.
If the condition of a `When` throws, only the member with this condition has this state and this value.
The engine evaluates the members of the other types in the hierarchy.

### Aliases

`Aliases` lists the other names of an object.
A step of a [member path](#member-paths) selects an item of a collection by its `Name` or by one of its aliases.
With an identifier as an alias, one path finds the item in every language of the application:

```C#
public sealed class LayerDescriptor : Descriptor
{
    private readonly Layer _layer;

    public LayerDescriptor(Layer layer)
    {
        _layer = layer;
        Name = layer.LocalizedName;
    }

    public override IReadOnlyList<string> Aliases => [_layer.Id];
}
```

The engine reads `Aliases` only for a step with a key, up to the first item that has it.

The key of a dictionary entry is an alias of the entry.
The path `Prices["one"]` selects the entry with the key `one`.
If the key isn't a text, the alias is its text in the invariant culture, for example `Prices["1.5"]`.

### IDescriptorConfigurator

A single place to configure how the engine handles a type: resolve member handlers, override the evaluation policy per member, and register synthetic extension members.
`configuration.Member(name)` configures an existing member; `configuration.Extension(name)` adds a member the type does not have.

```c#
public sealed class ElementDescriptor(Element element) : Descriptor, IDescriptorConfigurator
{
    public void Configure(IMemberConfigurator configuration)
    {
        // existing members
        configuration.Member(nameof(Element.IsHidden)).Resolve(() => element.IsHidden(Context.ActiveView));
        configuration.Member(nameof(Element.CanBeHidden)).Defer(() => element.CanBeHidden(Context.ActiveView));
        configuration.Member(nameof(Element.Delete)).Disable();

        // synthetic members
        configuration.Extension("HEX").Register(() => ColorRepresentationUtils.ColorToHex(element.Color));
    }
}
```

For existing members:

`Resolve` - handler, evaluated per the global evaluation policy.
`Defer` - force the policy to defer evaluation.
`Evaluate` - force the policy to auto member evaluation.
`Disable` - force the policy to disable evaluation.

For synthetic members:

`Register` - handler, evaluated eagerly.
`Defer` - defer evaluation. The handler runs only on force evaluation.
`Disable` - register the member as disabled.
`NotSupported` - register the member as unsupported.
`AsStatic` - mark the member static. It appears only when `IncludeStaticMembers` is enabled.
`Map` - tie the member to a real API name via `nameof` for compile-time tracking across API versions.

Handlers may return a plain value, which is wrapped automatically, or an `IVariant` from the `Variants` class when you need an evaluation-context description or multiple values:

```c#
public sealed class ElementDescriptor(Element element) : Descriptor, IDescriptorConfigurator
{
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Element.Name)).Resolve(() => element.Name); // plain value
        configuration.Member(nameof(Element.IsHidden)).Resolve(() => Variants.Value(element.IsHidden(Context.ActiveView), "Active view")); // value with description

        configuration.Member(nameof(Element.GetBoundingBox)).Resolve(() => Variants.Values<BoundingBoxXYZ>(2) // multiple values
            .Add(element.get_BoundingBox(null), "Model")
            .Add(element.get_BoundingBox(Context.ActiveView), "Active view"));
    }
}
```

If a call can throw an exception, pass it to `Add` as a function:

```c#
var variants = Variants.Values<double>(segmentIds.Count);
foreach (var segmentId in segmentIds)
{
    variants.Add(() => section.GetSegmentLength(segmentId), segmentId.ToString());
}
```

The state of the item with the exception is `Failed`.
The other items contain their values.

`When` can filter members by its runtime parameters:

```c#
public sealed class EntityDescriptor(Entity entity) : Descriptor, IDescriptorConfigurator
{
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Entity.Get))
            .When(parameters => parameters is [{ParameterType: var type}] && type == typeof(string))
            .Resolve(() => entity.Get<string>(/* ... */));
    }
}
```

If you need an evaluation context, use the generic interface version.
The context is passed to the engine as an option and is single for all descriptors. The generic and non-generic versions can live in the same class:

```C#
public sealed class ReferenceDescriptor(Reference reference) : Descriptor, IDescriptorConfigurator<Document>
{
    public void Configure(IMemberConfigurator<Document> configuration)
    {
        configuration.Member(nameof(Reference.ConvertToStableRepresentation))
            .Resolve(document => reference.ConvertToStableRepresentation(document));
    }
}
```

### IDescriptorRedirector

Redirects the evaluation of the current object to another object.
As a result, you will get a new evaluated value instead of the original one.
For example, you can get the object itself instead of its ID in the output:

```c#
public sealed class ElementIdDescriptor(long elementId) : Descriptor, IDescriptorRedirector
{
    public bool TryRedirect(string target, out object result)
    {
        if (elementId < 0) return false;

        result = Database.GetElementById(elementId);
        return true;
    }
}
```

If you need an evaluation context for redirection, use the generic interface version.
Context is passed to the engine as an option and is single for all descriptors:

```c#
public sealed class ElementIdDescriptor(ElementId elementId) : Descriptor, IDescriptorRedirector<Document>
{
    public bool TryRedirect(string target, Document context, out object result)
    {
        if (elementId == ElementId.InvalidElementId) return false;

        result = elementId.ToElement(context);
        return true;
    }
}
```

### IDescriptorCollector

Serves as a marker that the object is maintainable, and available for internal component analysis. Advantage of being used as a marker in UI applications. Does not have any effect for CLI applications.

```c#
public sealed class ApplicationDescriptor : Descriptor, IDescriptorCollector
{
    public ApplicationDescriptor(Application application)
    {
        Name = application.VersionName;
    }
}
```

## Evaluation policy

Invoking methods during decomposition can cause side effects, so the engine defers them by default.
Deferred methods are included in the decomposition without being invoked and can be evaluated later on demand.

To evaluate methods automatically, set the `EvaluationPolicy` property of `DecomposeOptions`, that controls which methods are allowed to be invoked:

```C#
// Defer all methods (default)
var options = new DecomposeOptions
{
    EvaluationPolicy = MethodEvaluationPolicy.None
};

// Evaluate all methods except those returning void
var options = new DecomposeOptions
{
    EvaluationPolicy = MethodEvaluationPolicy.All
};

// Evaluate methods selected by a custom filter
var options = new DecomposeOptions
{
    EvaluationPolicy = new MethodEvaluationPolicy
    {
        EvaluatedFilter = (member, declaringType) =>
        {
            if (declaringType.Namespace is null) return false;
            if (declaringType.Namespace.StartsWith("System", StringComparison.Ordinal)) return true;
            return false;
        }
};
```

`EvaluatedFilter` receives the method and the type currently being decomposed, and returns whether to evaluate the method eagerly.
The `All` policy evaluates everything except methods returning `void`, so side-effect-only methods are never auto-invoked.

### Member evaluation policy overrides

Descriptors override the evaluation policy for specific members through `IDescriptorConfigurator`, in both directions and for methods and properties alike:

```C#
public sealed class DocumentDescriptor(Document document) : Descriptor, IDescriptorConfigurator
{
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Document.GetTypeOfStorage)).Evaluate(); // evaluate during decomposition, even when the policy defers
        configuration.Member(nameof(Document.EnumerateUserDefinedParameters)).Defer(); // never evaluate automatically, force evaluation runs it
        configuration.Member(nameof(Document.Close)).Disable(); // never evaluate; force evaluation throws
    }
}
```

### Deferred list

Set `DeferEvaluation` to `true` to list the members of an object without calling them:

```C#
var options = new DecomposeOptions { DeferEvaluation = true };
var members = LookupComposer.DecomposeMembers(data, options);

foreach (var member in members)
{
    if (member.State == MemberState.Pending)
    {
        member.Evaluate();
    }
}
```

The preceding code requests the whole list and then evaluates the members one by one.

- A pending or a deferred member contains its declared type instead of the value.
- The engine reads the items of a collection, up to `MaxItems`.

`Decompose` also reads the name of the object: `ObjectDescriptor` calls `ToString()`.
The `ToString()` of a record reads its properties.

### Member state

`State` tells how the engine obtained the value of a member:

| State         | Member                                                                           | `CanEvaluate` |
|---------------|----------------------------------------------------------------------------------|---------------|
| `Evaluated`   | The member returned its value.                                                   | `true`        |
| `Failed`      | The member threw an exception. The exception is its value.                       | `true`        |
| `Pending`     | `DeferEvaluation` lists the member. Without the option, the engine evaluates it. | `true`        |
| `Deferred`    | `EvaluationPolicy` or the descriptor defers the member.                          | `true`        |
| `Disabled`    | The descriptor disables the member or [fails](#failed-descriptors).              | `false`       |
| `Unsupported` | The engine can't evaluate the member.                                            | `false`       |

If a member returns an exception without throwing it, its state is `Evaluated`.
`CanEvaluate` is also `false` for an event, an item of a collection, and a member restored from JSON.

### Force evaluation

To evaluate a member on demand, for example by a user action in the UI, call `Evaluate()`.
The call updates the value, the state, and the performance metrics of the member:

```C#
foreach (var member in LookupComposer.DecomposeMembers(data))
{
    if (member.State == MemberState.Deferred)
    {
        member.Evaluate();
    }

    if (member.State == MemberState.Failed)
    {
        ShowError((Exception)member.Value.RawValue!);
    }
}
```

Each call of `Evaluate()` evaluates the member again.
If `CanEvaluate` is `false`, the call throws an `InvalidOperationException`.

Force evaluation runs the same pipeline as the decomposition: the resolver handler or the method invocation, with redirection, type resolution and metrics.
