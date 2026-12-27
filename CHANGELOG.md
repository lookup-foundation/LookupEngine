# 3.0.0

- `LookupEngine` and `LookupEngine.Abstractions` are published as NuGet packages to GitHub Packages. The packages contain the XML documentation, the debug symbols, and the link to the source.
- Updated `System.Text.Json` to 10.0.16 on .NET Framework 4.8, which fixes a vulnerability of high severity ([GHSA-mr7c-36pq-2g89](https://github.com/advisories/GHSA-mr7c-36pq-2g89)).
- Added `DescriptorMap`, an immutable set of descriptors. `DescriptorMapBuilder` registers the descriptors by type, and `DescriptorMap.Combine` merges the sets of several packages. For the same type, the later set wins.
- Added `SystemDescriptors.Default`, the set of the built-in descriptors.
- The descriptor of an interface configures the members of every type in the hierarchy that implements the interface.
- Added `DecomposedMember.MemberInfo`, the reflection data of a member. It contains the declared type of a member whose value is `null`.
- Added `DecomposeOptions.DeferEvaluation`, which lists the members of an object without calling them. `DecomposedMember.Evaluate()` evaluates one member.
- Added `DecomposeOptions.MaxItems`, the maximum number of items that the engine reads from a collection, and `DecomposedObject.HasMoreItems`, which tells whether the collection has more items.
- Added `MemberPath` and the overloads of `LookupComposer.DecomposeMembers` that read only the members on the paths, such as `GetLayers()[0].Width`.
- Added `Descriptor.Aliases`, the other names of an object. A step of a path, such as `["Mark"]`, selects an item by its name or by an alias.

## Fixes

- The result of a collection whose enumeration fails contains its members and the items before the failure. The exception takes the place of the next item. `Decompose` and `DecomposeMembers` threw this exception.
- An object whose `ToString()` throws an exception stays in the result under its type name, and so does an exception whose `Message` throws. `Decompose` and `DecomposeMembers` threw this exception.
- An object stays in the result if the creation of its descriptor fails. `Description` contains the message of the exception. The members of a type whose descriptor failed are `Disabled`, and their value is the exception. `Decompose` and `DecomposeMembers` threw this exception.
- An exception from `Configure` has the same effect, and no part of the configuration applies. An object whose `TryRedirect` throws stays in the result, and `Description` contains the message of the exception.
- An object stays in the result if `TryRedirect` returns `false` or a `null` substitute. The `result` of a failed redirection replaced the object, and `null` caused a `NullReferenceException`.

## Breaking changes

- `DecomposeOptions.Descriptors` of the type `DescriptorMap` replaces `DecomposeOptions.TypeResolver`. Register each branch of the `switch` expression with `DescriptorMapBuilder.Add<T>` and combine the set with `SystemDescriptors.Default`.
- An extension that one descriptor adds at several levels of the type hierarchy appears once, at the base type.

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