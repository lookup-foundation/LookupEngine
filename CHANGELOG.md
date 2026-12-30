# 3.0.0

- `LookupEngine` and `LookupEngine.Abstractions` are published as NuGet packages to GitHub Packages. The packages contain the XML documentation, the debug symbols, and the link to the source.
- Updated `System.Text.Json` to 10.0.16 on .NET Framework 4.8. Version 10.0.12 has a vulnerability of high severity ([GHSA-mr7c-36pq-2g89](https://github.com/advisories/GHSA-mr7c-36pq-2g89)).
- Added `DescriptorMap`, an immutable set of descriptors. `DescriptorMapBuilder` registers the descriptors by type, and `DescriptorMap.Combine` merges the sets of several packages. For the same type, the later set wins.
- Added `SystemDescriptors.Default`, the set of the built-in descriptors.
- The descriptor of an interface configures the members of every type in the hierarchy that implements the interface.
- Added `DecomposedMember.MemberInfo`, the reflection data of a member. It contains the declared type of a member whose value is `null`.
- Added `DecomposeOptions.DeferEvaluation`. The option lists the members of an object without calling them. `DecomposedMember.Evaluate()` evaluates one member.
- Added `MemberState.Pending`, the state of a listed member that the engine evaluates without `DeferEvaluation`.
- Added `MemberState.Failed`, the state of a member that threw an exception. A member that returned an exception is `Evaluated`.
- Added `DecomposeOptions.MaxItems`, the maximum number of items that the engine reads from a collection. `DecomposedObject.HasMoreItems` tells whether the collection has more items.
- Added `MemberPath` and the overloads of `LookupComposer.DecomposeMembers` that read only the members on the paths, for example `GetLayers()[0].Width`.
- Added `Descriptor.Aliases`, the other names of an object. The step `["Glass"]` of a path selects an item by its name or by an alias, and a variant by its description.
- Added `KeyValuePairDescriptor<TKey, TValue>`, the descriptor of a dictionary entry. The key of the entry is its alias: the path `Prices["one"]` selects the entry with the key `one`.
- Added the overload of `IVariantsCollection<T>.Add` that takes a function. If the function throws an exception, only this variant is `Failed`. `IVariant.Exception` contains the exception.
- The objects of a type share its formatted names and the list of its members. The decomposition of 1,000 objects with 20 properties takes 25 to 40% less time and allocates 32 to 43% less memory on .NET 10.

## Fixes

- The method `GetEnumerator` of a collection is `Disabled`. Its value was an empty list of variants.
- The result of a collection whose enumeration fails contains its members, the items before the failure, and then the exception. `Decompose` and `DecomposeMembers` threw this exception.
- The result contains the text of an object also if the text starts with the namespace of its type or if the type has no namespace. The result contained the type name instead of the text.
- If `ToString()` of an object or `Message` of an exception throws, the result contains the object under its type name. `Decompose` and `DecomposeMembers` threw this exception.
- If the creation of a descriptor throws, `ObjectDescriptor` describes the object. `Description` contains the message of the exception. The members of the described type are `Disabled` and have the exception as their value. `Decompose` and `DecomposeMembers` threw this exception.
- If `Configure` of a descriptor throws, no part of the configuration applies. The members of the described type are `Disabled` and have the exception as their value. `Decompose` and `DecomposeMembers` threw this exception.
- If the condition of a `When` throws, only the member with this condition is `Disabled` and has the exception as its value. `Decompose` and `DecomposeMembers` threw this exception.
- If `TryRedirect` of a descriptor throws, the result contains the original object. `Description` contains the message of the exception. `Decompose` and `DecomposeMembers` threw this exception.
- If `TryRedirect` returns `false` or a `null` substitute, the result contains the original object. The `result` of a failed redirection replaced the object. A `null` substitute caused a `NullReferenceException`.

## Breaking changes

- `DecomposeOptions.Descriptors` of the type `DescriptorMap` replaces `DecomposeOptions.TypeResolver`. Register each branch of the `switch` expression with `DescriptorMapBuilder.Add<T>` and combine the set with `SystemDescriptors.Default`.
- `MemberState` replaces `MemberEvaluationPolicy`. `DecomposedMember.State` replaces `DecomposedMember.EvaluationPolicy`. The states have other numbers in JSON.
- `DecomposedMember.CanEvaluate` replaces the check `Evaluator is not null`. The property `Evaluator` is deleted.
- `IVariantsCollection<T>` derives from `IVariant`. Delete the call of `Consume()` and return the collection. The interface `IVariantsCollection` without a type parameter is deleted.
- The descriptor of an interface or of `object` adds an extension only to the first type in the hierarchy that it matches. The extension also appeared in each derived type.
- The result contains the `Name` of a descriptor unchanged. The engine replaced a `Name` that starts with the namespace of the described type with the type name. If the type doesn't override `ToString()`, set `Name` to `null` instead of `value.ToString()`.

# 2.0.6

- `DecomposedMember.Evaluate()` is now repeatable: it no longer clears `Evaluator` after invoking, so the value can be refreshed on demand. Evaluated members now carry an `Evaluator`, and `Evaluator != null` means the member is evaluable.
- `Evaluate()` on a `Disabled` member now throws `InvalidOperationException` instead of reporting a synthetic disabled result; disabled and unsupported members have a `null` `Evaluator`.

# 2.0.5

## Fixes

- Methods returning `void` now report a `void` value type instead of `Object`.
- Write-only properties now honor `DecomposeOptions.IncludeUnsupported` and are skipped when unsupported members are excluded.

# 2.0.4

## Breaking changes

- Replaced `MethodEvaluationPolicy.IncludedNamespaces` and `ExcludedReturnTypes` with a single `EvaluatedFilter` predicate of type `Func<MethodInfo, Type, bool>` that decides per method whether to evaluate it eagerly.

# 2.0.3

- Added `ExtensionBuilder.Defer(Action)` and `ExtensionBuilder<TContext>.Defer(Action<TContext>)` overloads for deferring void extensions. The extension resolves to no value on force evaluation.

# 2.0.2

- Added deferred evaluation for synthetic extensions: `ExtensionBuilder.Defer(handler)` registers an extension whose value is computed only on force evaluation, mirroring the member builder.

## Breaking changes

- Renamed `ExtensionBuilder.AsDisabled()` to `Disable()` and `ExtensionBuilder.AsNotSupported()` to `NotSupported()`, aligning the extension terminal verbs with the member builder.

# 2.0.1

- Object-returning extension and member handlers no longer allocate a wrapping closure or a variant on each evaluation. The builder constructor callbacks now carry `Func<object?>` instead of `Func<IVariant>`; variant-returning handlers are unchanged.

# 2.0.0

## Engine

- Added force evaluation support: deferred members carry an `Evaluator` handle and can be evaluated on demand via `DecomposedMember.Evaluate()`.
- Added `MethodEvaluationPolicy` to control which methods are evaluated automatically during decomposition, with namespace wildcard matching and return-type exclusions (`None` and `All` presets, configurable via `DecomposeOptions.EvaluationPolicy`).
- Added `MemberEvaluationPolicy` (`Evaluated`, `Deferred`, `Disabled`, `Unsupported`) to expose the evaluation state of each decomposed member.
- Per-member configuration now supports forcing evaluation, deferring, disabling, marking as unsupported, and narrowing to a specific overload with `When`.
- Engine skips writing unsupported extension members based on configuration.

## Fixes

- Fixed concurrent access to the extension ownership cache.
- Fixed negative evaluation metrics reported for throwing members.
- Fixed full type name formatting for types without a namespace.
- Fixed unbounded redirection loops.
- Fixed description leakage between members through shared descriptors.
- Fixed inconsistent depth of enumerated collection items.
- Fixed repeated enumeration of collection sources.

## Performance

- Added object decomposition benchmarks.
- Added extension registration benchmarks for the new configuration API.

## Testing

- Added evaluation override, method evaluation, redirection, and enumerable test suites.
- Added regression tests for the fixed engine defects.
- Extended serialization round-trip checks and added more target frameworks to the test project.

## Breaking changes

- Replaced the extension registration API with a unified member configuration API. `IExtensionManager` and `IDescriptorResolver` are removed in favor of `IDescriptorConfigurator`, which exposes a single `Configure(IMemberConfigurator configuration)` entry point.
- Member handlers, evaluation overrides, and synthetic extensions are now declared through the fluent `MemberResolverBuilder` (`configuration.Member(name)`) and `ExtensionBuilder` (`configuration.Extension(name)`) builders instead of the old `Register`/`Resolve` methods.

# 1.1.0

## Global changes

- Migrated from `Nuke` to `ModularPipelines` build system.
- Support for .NET 10.
- Removed legacy `.sln` file in favor of `.slnx`.

## Engine

- Added support for serialization of decomposition results.
- Added exception handling for fields evaluation.
- Improved enumerator handling with proper disposal.
- Improved `DeclaringTypeFullName` formatting for types in global namespace.
- Replaced directives with `#if NET` for better cross-framework support.

## Performance

- Added new performance benchmarks for object decomposition.
- Refactored existing benchmarks for better organization and naming consistency.
- Optimized memory allocations in core engine paths.

## Testing

- Added ~100 new tests for the engine.

# 1.0.0

Initial release. Enjoy!