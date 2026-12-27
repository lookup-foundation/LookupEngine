using Build.Pipeline;
using Build.Pipeline.Compilation;
using Build.Pipeline.Packaging;
using Build.Pipeline.Publishing;
using Build.Pipeline.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ModularPipelines.Requirements;

var builder = Pipeline.CreateBuilder(args);

builder.Configuration.AddJsonFile("appsettings.json");
builder.Configuration.AddUserSecrets<Program>();
builder.Configuration.AddEnvironmentVariables();

builder.Services.AddOptionsWithValidateOnStart<BuildOptions>()
    .Bind(builder.Configuration.GetSection(BuildOptions.ConfigurationSectionName));
builder.Services.AddSingleton<IValidateOptions<BuildOptions>, BuildOptionsValidator>();
builder.Services.AddOptions<NuGetOptions>()
    .Bind(builder.Configuration.GetSection(NuGetOptions.ConfigurationSectionName));

if (args.Length == 0 || args.Contains("compile"))
{
    builder.AddModule<CompileProjectsModule>();
}

if (args.Contains("test"))
{
    builder.AddModule<TestProjectsModule>();
}

if (args.Contains("pack"))
{
    builder.AddModule<CleanProjectsModule>();
    builder.AddModule<PackNuGetPackageModule>();
}

if (args.Contains("release"))
{
    builder.AddRequirement(Require.Ci(
        "The release argument runs only in the Publish release workflow. Use the pack argument to build the packages on a developer machine."));

    builder.Services.AddOptionsWithValidateOnStart<NuGetOptions>();
    builder.Services.AddSingleton<IValidateOptions<NuGetOptions>, NuGetOptionsValidator>();

    builder.AddModule<VerifyVersionModule>();
    builder.AddModule<PublishNuGetPackageModule>();
    builder.AddModule<ReadChangelogModule>();
    builder.AddModule<PublishGitHubModule>();
}

await builder.RunAsync();
