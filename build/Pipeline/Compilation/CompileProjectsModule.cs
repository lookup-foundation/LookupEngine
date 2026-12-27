using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using Sourcy.DotNet;

namespace Build.Pipeline.Compilation;

/// <summary>
///     Represents the pipeline step that compiles every project of the solution in the <c>Release</c> configuration.
/// </summary>
[DependsOn<CleanProjectsModule>(Optional = true)]
public sealed class CompileProjectsModule : Module
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        await context.Tools.DotNet.BuildAsync(new DotNetBuildOptions
        {
            ProjectSolution = Solutions.LookupEngine.FullName,
            Configuration = "Release"
        }, cancellationToken: cancellationToken);
    }
}
