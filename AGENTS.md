# LookupEngine

LookupEngine decomposes any runtime object into its members through reflection, evaluates each value, and records the time and the memory of each evaluation.
Interactive object inspectors call the engine on their hot paths.

## Non-negotiables

* Never crash during decomposition. Capture a reflection failure as the value of the member and set the state of the member to `Failed`. Unwrap `TargetInvocationException` to its inner exception first.
* Never evaluate a member of a type whose descriptor failed in its constructor or in `Configure`, or a member whose `When` condition failed: the descriptor can disable this member. Add the member as `Disabled` with the exception as its value.
* Isolate every call. Each `LookupComposer.Decompose*` call creates its own composer and stores all working state in it. A shared cache is immutable, a `ConcurrentDictionary`, or a `ConditionalWeakTable`.
* Don't make a decomposition slower without a reason in the pull request.
* Declare every type that a custom descriptor needs in `LookupEngine.Abstractions`. This project never references the engine or a UI framework.
* Synchronous only. Reflection is synchronous; add no `async` or `await`.
* Extend through descriptors. Teach the engine about a type with a descriptor that implements the configuration interfaces, never by special-casing a type inside the engine.
* Shape the public surface for its caller. Delete a replaced member in the same change, without `[Obsolete]`, and name the replacement under `Breaking changes` in `CHANGELOG.md`.
* Every type compiles under every target framework.
* A change ships with a test that exercises it.
* Confirm an unfamiliar API before use through official docs or `gh` (`gh api`, `gh search code`).
* A public-surface change updates `README.md`, `CHANGELOG.md`, and the XML docs in the same commit.

## Architecture

* Expose the engine only through the `Decompose`, `DecomposeObject`, and `DecomposeMembers` methods of `LookupComposer`.
* Build the type hierarchy and the binding flags once for an object. Add the members of the base type first and, in each type, the fields, the properties, the methods, the events, and the extensions. Add the items of a collection last, at most `DecomposeOptions.MaxItems`. Add the exception of a failed enumeration as the last item.
* Read the names and the declared members of a type only from `TypeMetadata`. A static cache must not contain a strong reference to a `Type` of a collectible assembly or to a `MemberInfo`: the reference prevents the unload of the assembly or the release of the reflection data of the type.
* Resolve the descriptor of each type in the hierarchy separately through `DecomposeOptions.Descriptors`. The `MemberState` that a descriptor configures overrides the `MethodEvaluationPolicy` of the options.
* Evaluate no member with `DecomposeOptions.DeferEvaluation`. A member that the engine evaluates without this option is `Pending`.
* Evaluate a step of a member path once for all paths that share it. A failure of a step is the result only of the paths that contain it.
* Measure each evaluation with `TimeDiagnoser` and `MemoryDiagnoser` inside `try`/`finally` and write the results to the `DecomposedMember`.
* Throw `EngineException` only for a fault of the engine, never as the value of a member.

## Repository map

* `source/LookupEngine.Abstractions` — the contracts of the descriptors and the model of the result.
* `source/LookupEngine` — the engine, its options, and the built-in descriptors.
* `tests/LookupEngine.Tests` — the TUnit tests.
* `tests/LookupEngine.Benchmarks` — the BenchmarkDotNet benchmarks.
* `build` — the ModularPipelines build.

## Build and verify

* Compile: `dotnet build -c Release`.
* Test: `dotnet test`. Only Windows runs the tests on .NET Framework 4.8; the Windows job of the `Compile solution` workflow covers a change made on Linux.
* Run the checks of the `Compile solution` workflow: `dotnet run --project build -c Release -- compile test pack`.
* Run the benchmarks: set a Job.Dry and run `dotnet run -c Release --project tests/LookupEngine.Benchmarks`.
* After a full run of a benchmark class, replace the comment directly above the class with the new report: the environment block and the table. A comparison with another version belongs in the body of the pull request.
