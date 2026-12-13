using Fallout.Common;
using Fallout.Common.IO;
using Fallout.Common.Tools.DotNet;
using Fallout.Common.Tools.MinVer;
using Fallout.Solutions;

using Serilog;

class Build : FalloutBuild
{
    public static int Main() => Execute<Build>(x => x.Push);

    [Parameter("Configuration to build - Default is 'Debug' (local) or 'Release' (server)")]
    readonly Configuration Configuration = IsLocalBuild
        ? Configuration.Debug
        : Configuration.Release;

    [Solution(GenerateProjects = true)]
    readonly Solution Solution;

    [MinVer]
    readonly MinVer MinVer;

    [Secret]
    readonly string NugetApiKey;

    const string Feed = "https://api.nuget.org/v3/index.json";

    Project Templates => Solution.StackedDeck_Project_Templates;

    AbsolutePath Artifacts => Templates.Directory / "bin" / Configuration;

    Target Clean => _ => _
        .Description("Cleans-up the compilation & publication artifacts.")
        .Before(Restore)
        .Executes(() =>
        {
            DotNetTasks.DotNetClean(s => s
                    .SetProject(Solution)
                    .SetConfiguration(Configuration));
        });

    Target Restore => _ => _
        .Description("Restores the NuGet package dependencies for the assemblies in the solution.")
        .DependsOn(Clean)
        .Executes(() => DotNetTasks.DotNetRestore(s => s.SetProjectFile(Solution)));

    Target Compile => _ => _
        .Description("Builds the assemblies in the solution.")
        .DependsOn(Restore)
        .Executes(() =>
        {
            DotNetTasks.DotNetBuild(s => s
                .SetProjectFile(Solution)
                .SetConfiguration(Configuration)
                .SetAssemblyVersion(MinVer.AssemblyVersion)
                .SetFileVersion(MinVer.FileVersion)
                .SetInformationalVersion(MinVer.PackageVersion)
                .SetVersion(MinVer.MinVerVersion)
                .EnableNoRestore());
        });

    Target Pack => _ => _
        .Description("Packs the nuget package.")
        .DependsOn(Compile)
        .Executes(() =>
        {
            DotNetTasks.DotNetPack(s => s
                .SetProject(Solution)
                .SetConfiguration(Configuration)
                .SetAssemblyVersion(MinVer.AssemblyVersion)
                .SetFileVersion(MinVer.FileVersion)
                .SetInformationalVersion(MinVer.PackageVersion)
                .SetVersion(MinVer.MinVerVersion)
                .EnableNoBuild());
        });

    Target Push => _ => _
        .DependsOn(Pack)
        .Executes(() =>
        {
            Log.Information(Artifacts / $"StackedDeck.Project.Templates.{MinVer.MinVerVersion}.nupkg");
            // DotNetTasks.DotNetNuGetPush(s => s
            //     .SetApiKey(NugetApiKey)
            //     .SetSource(Feed)
            //     .SetTargetPath(Artifacts / $"StackedDeck.Project.Templates.{MinVer.MinVerVersion}.nupkg"));
        });
}
