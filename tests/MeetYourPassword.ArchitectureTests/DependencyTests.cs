using System.Xml.Linq;

namespace MeetYourPassword.ArchitectureTests;

/// <summary>Enforces the dependency rules of the Constitution, Article I, Section 2.</summary>
public sealed class DependencyTests
{
    private static readonly string RepoRoot = FindRepoRoot();

    [Fact]
    public void Domain_ReferencesNothing()
    {
        var (projects, packages) = ReadReferences("Domain");

        Assert.Empty(projects);
        Assert.Empty(packages);
    }

    [Fact]
    public void Application_ReferencesOnlyDomainAndAbstractions()
    {
        var (projects, packages) = ReadReferences("Application");

        Assert.Equal(["MeetYourPassword.Domain"], projects);
        Assert.All(packages, package =>
        {
            Assert.StartsWith("Microsoft.Extensions.", package, StringComparison.Ordinal);
            Assert.EndsWith(".Abstractions", package, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void Infrastructure_ReferencesOnlyApplication()
    {
        var (projects, _) = ReadReferences("Infrastructure");

        Assert.Equal(["MeetYourPassword.Application"], projects);
    }

    [Fact]
    public void Desktop_UsesInfrastructureOnlyInTheCompositionRoot()
    {
        var offenders = SourceFiles("Desktop")
            .Where(path => Path.GetFileName(path) != "App.xaml.cs")
            .Where(path => File.ReadAllText(path).Contains("MeetYourPassword.Infrastructure", StringComparison.Ordinal))
            .Select(Path.GetFileName);

        Assert.Empty(offenders);
    }

    [Theory]
    [InlineData("Domain")]
    [InlineData("Application")]
    [InlineData("Infrastructure")]
    public void CoreProjects_NeverTargetWindows(string project)
    {
        var text = File.ReadAllText(ProjectPath(project));

        Assert.DoesNotContain("-windows", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("UseWPF", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Source_NeverUsesNetworkLoggingOrWeakRandomness()
    {
        string[] forbidden = ["System.Net", "HttpClient", "Console.Write", "Debug.Write", "Trace.Write", "ILogger", "new Random(", "Random.Shared"];
        var offenders =
            from project in new[] { "Domain", "Application", "Infrastructure", "Desktop" }
            from path in SourceFiles(project)
            let text = File.ReadAllText(path)
            from word in forbidden
            where text.Contains(word, StringComparison.Ordinal)
            select $"{Path.GetFileName(path)}: {word}";

        Assert.Empty(offenders);
    }

    [Fact]
    public void Palettes_LightAndDark_DefineTheSameColorsUsedDynamically()
    {
        var desktop = Path.GetDirectoryName(ProjectPath("Desktop"))!;
        var light = PaletteKeys("Light");
        Assert.NotEmpty(light);
        Assert.Equal(light, PaletteKeys("Dark"));

        // A StaticResource color would stay in the old mode after the user switches.
        var offenders =
            from path in Directory.EnumerateFiles(desktop, "*.xaml", SearchOption.AllDirectories)
            let text = File.ReadAllText(path)
            from key in light
            where text.Contains($"{{StaticResource {key}}}", StringComparison.Ordinal)
            select $"{Path.GetFileName(path)}: {key}";
        Assert.Empty(offenders);

        List<string> PaletteKeys(string mode) =>
            [.. XDocument.Load(Path.Combine(desktop, $"Palette.{mode}.xaml")).Root!.Elements()
                .Select(e => e.Attributes().Single(a => a.Name.LocalName == "Key").Value).Order()];
    }

    private static string ProjectPath(string project) => Path.Combine(
        RepoRoot, "src", $"MeetYourPassword.{project}", $"MeetYourPassword.{project}.csproj");

    private static IEnumerable<string> SourceFiles(string project)
    {
        var root = Path.GetDirectoryName(ProjectPath(project))!;
        var files = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(path => !Path.GetRelativePath(root, path).StartsWith("obj", StringComparison.OrdinalIgnoreCase)
                && !Path.GetRelativePath(root, path).StartsWith("bin", StringComparison.OrdinalIgnoreCase))
            .ToList();
        Assert.NotEmpty(files);
        return files;
    }

    private static (List<string> Projects, List<string> Packages) ReadReferences(string project)
    {
        var document = XDocument.Load(ProjectPath(project));
        return (
            [.. Includes(document, "ProjectReference").Select(v => Path.GetFileNameWithoutExtension(v.Replace('\\', '/')))],
            [.. Includes(document, "PackageReference")]);
    }

    private static IEnumerable<string> Includes(XDocument document, string element) =>
        document.Descendants(element).Select(e => e.Attribute("Include")?.Value).OfType<string>();

    private static string FindRepoRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "MeetYourPassword.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("Could not locate MeetYourPassword.slnx from the test output directory.");
    }
}
