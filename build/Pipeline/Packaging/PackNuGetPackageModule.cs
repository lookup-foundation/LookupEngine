using Build.Pipeline.Compilation;
using Build.Pipeline.Testing;
using Build.Pipeline.Versioning;
using Microsoft.Extensions.Options;
using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using ModularPipelines.FileSystem;
using Sourcy.DotNet;

namespace Build.Pipeline.Packaging;

/// <summary>
///     Represents the pipeline step that compiles the libraries with the version of the build and packs them into NuGet packages.
/// </summary>
/// <remarks>The step writes the packages to the <c>packages</c> folder of the output directory and returns that folder.</remarks>
[DependsOn<ResolveVersioningModule>]
[DependsOn<CleanProjectsModule>(Optional = true)]
[DependsOn<CompileProjectsModule>(Optional = true)]
[DependsOn<TestProjectsModule>(Optional = true)]
public sealed class PackNuGetPackageModule(IOptions<BuildOptions> buildOptions) : Module<FolderPath>
{
    /// <inheritdoc />
    protected override async Task<FolderPath> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var versioningResult = await context.GetModule<ResolveVersioningModule>();
        var versioning = versioningResult.Value;

        var repository = await context.Tools.Git.Information.GetRequiredInfoAsync(cancellationToken);
        var packageFolder = repository.Root.GetFolder(buildOptions.Value.OutputDirectory).GetFolder("packages");

        await context.Tools.DotNet.PackAsync(new DotNetPackOptions
        {
            ProjectSolution = Solutions.LookupEngine.FullName,
            Configuration = "Release",
            Output = packageFolder.Path,
            Properties = versioning.VersionProperties
        }, cancellationToken: cancellationToken);

        return packageFolder;
    }
}
