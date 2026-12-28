# Contributing to LookupEngine

This guide covers issues, pull requests, and your machine: the tools, the build, the tests, and the release.
The [readme](README.md) says what the library does and how an application installs it.
[AGENTS.md](AGENTS.md) states the architecture and the conventions the code follows.

Run every command from the repository root.

## Issues

- Search the existing issues and discussions before you open an issue.
- For a bug, describe what you expected, what happened, and the smallest steps that reproduce it.
  Include the package version.
- For a feature, describe the problem it solves, not only the solution you have in mind.
- For a large or breaking change, open an issue first and agree on the approach before you write code.

Be respectful and write only about the subject of the issue or the pull request.

## Pull requests

1. Fork the repository and clone the fork.
2. Create a branch from `main` for one concern.
   Split unrelated changes into separate pull requests.
3. Push the branch and open a draft pull request against `main`.
4. Match the style and the patterns of the surrounding code.
5. Add or update the tests for the behavior you change.
6. Update the README, the changelog, and the XML documentation in the same pull request as a change of the public API.
   List a removed or renamed member with its replacement under `Breaking changes` in [CHANGELOG.md](CHANGELOG.md).
7. Link the issue that the pull request resolves.
8. Run the [checks of the workflow](#build-pipeline) before you mark the pull request ready for review.

## Prerequisites

You can develop on Windows, Linux, and macOS.

- [.NET SDK](https://dotnet.microsoft.com/download) — the build. [global.json](global.json) selects the version.
- [.NET runtimes](https://dotnet.microsoft.com/download) — the tests. The [test project](tests/LookupEngine.Tests/LookupEngine.Tests.csproj) lists the versions.
- [JetBrains Rider](https://www.jetbrains.com/rider/) or [Visual Studio](https://visualstudio.microsoft.com/) — editing and debugging.

The build of the .NET Framework 4.8 target needs no .NET Framework installation.

## Repository layout

| Folder    | Contains                                                             |
|-----------|----------------------------------------------------------------------|
| `source`  | The engine and its abstractions.                                     |
| `tests`   | The tests and the benchmarks.                                        |
| `build`   | The build pipeline.                                                  |
| `.github` | The workflows and the templates of the issues and the pull requests. |
| `output`  | The packages that the build pipeline writes. Git ignores it.         |

The [repository map](AGENTS.md#repository-map) lists the projects.

## Building

1. Open `LookupEngine.slnx` in JetBrains Rider or Visual Studio.
2. Select the `Debug` configuration.
3. Build the solution with **Build | Build Solution**.

To build from the terminal:

```shell
dotnet build
```

The build treats a warning as an error.
In the projects of the packages, a missing XML documentation comment is a warning.

### Build pipeline

The [build pipeline](build/Program.cs) is the console project that the workflows run.
Each argument adds a stage:

| Argument  | Runs                                                                                    |
|-----------|-----------------------------------------------------------------------------------------|
| `compile` | The compilation of the solution. A run without arguments runs this stage.               |
| `test`    | The tests of the solution.                                                              |
| `pack`    | The packages in `output/packages`.                                                      |
| `release` | The push of the packages and the GitHub release of a [version](#releases). Only for CI. |

For example, build the packages:

```shell
dotnet run --project build -c Release -- pack
```

Before you request a review, run the checks of the [Compile solution](.github/workflows/Compile.yml) workflow:

```shell
dotnet run --project build -c Release -- compile test pack
```

## Tests

In Rider, select **Tests | Run All Tests from Solution**.

To run the tests from the terminal:

```shell
dotnet test
```

To run the tests of one class, name the class in the filter:

```shell
dotnet test --project tests/LookupEngine.Tests --treenode-filter "/*/*/RedirectionTests/*"
```

The tests run on .NET 8 and .NET 10, and on Windows also on .NET Framework 4.8.
To run them on .NET Framework 4.8 without Windows, push the branch: the Windows job of the `Compile solution` workflow runs them.

## Benchmarks

To run every benchmark:

```shell
dotnet run --project tests/LookupEngine.Benchmarks -c Release
```

A full run takes about half an hour.
To run one benchmark class, remove the other classes from [Program.cs](tests/LookupEngine.Benchmarks/Program.cs) for the time of the run.
The comment above each benchmark class contains its last report.
After a run, replace the comment with the new report from `BenchmarkDotNet.Artifacts/results`.

## Releases

GitVersion computes the version from the Git history and the tags:

| Commit                                    | Version                                                    |
|-------------------------------------------|------------------------------------------------------------|
| On `main`, with the tag `3.0.0`           | `3.0.0`                                                    |
| On `main`, with the tag `3.0.0-preview.1` | `3.0.0-preview.1`                                          |
| On `main`, without a tag                  | A preview of the next patch, for example `3.0.1-preview.4` |
| On another branch                         | A prerelease with the name of the branch                   |

### Updating the changelog

Add a section with the version of the release to [CHANGELOG.md](CHANGELOG.md) and merge it into `main`.
The section becomes the notes of the GitHub release.
A preview without a section has the notes that GitHub generates from the merged pull requests.

### Setting the version

Tag the commit on `main` and push the tag:

```shell
git fetch origin
git tag 3.0.0 origin/main
git push origin 3.0.0
```

To publish a preview, add the label and its number to the tag: `3.0.0-preview.1`.
Without a tag, the workflow publishes a preview of the next patch.

### Publishing the release

1. Open **Actions** on the repository page.
2. Select the **Publish release** workflow.
3. Select **Run workflow** on `main`.

The workflow runs the tests, pushes the packages to the NuGet feed of the organization, and creates the GitHub release.
If the commit has no tag, the release creates the tag of the version.
If a test fails or GitHub already has the release of the version, the workflow pushes nothing.

### Finishing a failed release

If the workflow fails after it pushed a package, select **Re-run failed jobs** on the page of the run.
The attempt skips the packages that are already in the feed, pushes the missing ones, and creates the GitHub release.
Don't start another run: the feed already contains packages of this version from the first commit.

## Troubleshooting

| Symptom                                                  | Fix                                                                                        |
|----------------------------------------------------------|--------------------------------------------------------------------------------------------|
| `A compatible .NET SDK was not found`                    | Install the SDK version that [global.json](global.json) selects.                           |
| The tests fail with `You must install or update .NET`    | Install the [.NET runtimes](#prerequisites) that the tests target.                         |
| The version of the packages is below the last release.   | Fetch the tags: `git fetch --tags`.                                                        |
| The version of the packages contains `no-branch`.        | Check out a branch: GitVersion can't compute the version of a detached checkout.           |
| Rider marks symbols as unresolved after `pack`.          | Run `dotnet restore` and reload the project in Rider: `pack` deletes the `obj` folders.    |
| The release fails with `GitHub already has its release`. | Merge a change into `main` or [tag the commit](#setting-the-version) with another version. |
