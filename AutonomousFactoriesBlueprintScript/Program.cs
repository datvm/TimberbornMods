using System.Text.Json;
using System.Text.Json.Nodes;

var projectDir = FindProjectDir();
var repoRoot = Directory.GetParent(projectDir)?.FullName
    ?? throw new InvalidOperationException($"No repository root above {projectDir}.");
var configPath = Path.Combine(projectDir, "config.json");
var buildingsDir = Path.Combine(repoRoot, "AutonomousFactories", "Root", "Buildings", "AutonomousFactories");

if (!File.Exists(configPath))
{
    throw new InvalidOperationException($"Config not found: {configPath}");
}

if (!Directory.Exists(buildingsDir))
{
    throw new InvalidOperationException($"Blueprint folder not found: {buildingsDir}");
}

var buildings = LoadBuildings(configPath);
var files = Directory.GetFiles(buildingsDir, "*.blueprint.json", SearchOption.AllDirectories);
var patcher = new BlueprintPatcher();
var patched = 0;
var unchanged = 0;
var skipped = 0;

Console.WriteLine($"Config: {configPath}");
new IconStamper(projectDir, buildingsDir).Write(buildings);

foreach (var (id, building) in buildings)
{
    List<string> hits = [];
    foreach (var file in files)
    {
        var root = JsonNode.Parse(File.ReadAllText(file)) as JsonObject;
        if (root is not null && MatchesBuilding(file, root, id))
        {
            hits.Add(file);
        }
    }

    if (hits.Count == 0)
    {
        skipped++;
        Console.WriteLine($"Skip {id}: no blueprint file.");
        continue;
    }

    foreach (var file in hits.OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
    {
        var result = patcher.Apply(file, building);
        var relative = Path.GetRelativePath(repoRoot, result.Path);
        if (result.Changed)
        {
            patched++;
            Console.WriteLine($"Patched {relative}: {string.Join(", ", result.Changes)}");
            continue;
        }

        unchanged++;
        Console.WriteLine($"Unchanged {relative}");
    }
}

Console.WriteLine($"Patched {patched}, unchanged {unchanged}, skipped {skipped}.");

static bool MatchesBuilding(string path, JsonObject root, string id)
{
    var name = Path.GetFileName(path);
    var fileMatch = name.StartsWith(id + ".", StringComparison.Ordinal)
        && name.EndsWith(".blueprint.json", StringComparison.Ordinal);
    var template = root["TemplateSpec"]?["TemplateName"]?.GetValue<string>();
    var templateMatch = template == id || (template?.StartsWith(id + ".", StringComparison.Ordinal) ?? false);
    return fileMatch || templateMatch;
}

static List<(string Id, BuildingConfig Config)> LoadBuildings(string path)
{
    var root = JsonNode.Parse(File.ReadAllText(path))?.AsObject()
        ?? throw new InvalidOperationException($"Config {path} is not a JSON object.");
    if (root["Buildings"] is not JsonObject buildings || buildings.Count == 0)
    {
        throw new InvalidOperationException($"Config {path} has no Buildings.");
    }

    List<(string Id, BuildingConfig Config)> loaded = [];
    foreach (var (id, node) in buildings)
    {
        if (string.IsNullOrWhiteSpace(id) || node is null)
        {
            throw new InvalidOperationException($"Config has an empty building entry.");
        }

        try
        {
            var config = node.Deserialize<BuildingConfig>();
            loaded.Add((id, config));
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Config building {id} is invalid: {ex.Message}", ex);
        }
    }

    return loaded;
}

static string FindProjectDir()
{
    foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
    {
        var dir = new DirectoryInfo(start);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "AutonomousFactoriesBlueprintScript.csproj")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }
    }

    throw new InvalidOperationException("Could not find AutonomousFactoriesBlueprintScript.csproj.");
}
