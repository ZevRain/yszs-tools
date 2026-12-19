using System.IO;
using System.Text.Json;
using YszsTools.Models;

namespace YszsTools.Services;

public static class RecipeStore
{
    private const int CurrentSeedVersion = 3;

    private static readonly HashSet<string> LegacySeedNames =
    [
        "迅捷药水", "力量药水", "治疗药水", "再生药水", "抗火药水", "夜视药水",
        "隐身药水", "跳跃药水", "缓降药水", "水下呼吸药水", "剧毒药水", "虚弱药水",
    ];

    public static string DataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "YszsTools",
        "recipes");

    public static string RecipesFile { get; } = Path.Combine(DataDirectory, "recipes.json");

    private static string SeedVersionFile { get; } = Path.Combine(DataDirectory, "seed-version.txt");

    public static List<PotionRecipe> Load()
    {
        var recipes = new List<PotionRecipe>();

        try
        {
            if (File.Exists(RecipesFile))
            {
                var loaded = JsonSerializer.Deserialize<List<PotionRecipe>>(File.ReadAllText(RecipesFile));
                if (loaded is not null)
                    recipes = loaded;
            }
        }
        catch
        {
            recipes = new List<PotionRecipe>();
        }

        if (ReadSeedVersion() < CurrentSeedVersion)
        {
            recipes.RemoveAll(recipe => LegacySeedNames.Contains(recipe.Name));

            var seed = LoadSeed();
            foreach (var recipe in seed)
            {
                if (recipes.All(existing => existing.Name != recipe.Name))
                    recipes.Add(recipe);
            }

            Save(recipes);
            WriteSeedVersion();
        }
        else if (recipes.Count == 0 && !File.Exists(RecipesFile))
        {
            recipes = LoadSeed();
            Save(recipes);
        }

        return recipes;
    }

    public static void Save(IEnumerable<PotionRecipe> recipes)
    {
        try
        {
            Directory.CreateDirectory(DataDirectory);
            var json = JsonSerializer.Serialize(
                recipes.ToList(),
                new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(RecipesFile, json);
        }
        catch
        {
            // Saving is best-effort; the in-memory list keeps working.
        }
    }

    private static List<PotionRecipe> LoadSeed()
    {
        try
        {
            using var stream = typeof(RecipeStore).Assembly
                .GetManifestResourceStream("YszsTools.Resources.brew-seed.json");
            if (stream is null)
                return new List<PotionRecipe>();

            using var reader = new StreamReader(stream);
            return JsonSerializer.Deserialize<List<PotionRecipe>>(reader.ReadToEnd())
                   ?? new List<PotionRecipe>();
        }
        catch
        {
            return new List<PotionRecipe>();
        }
    }

    private static int ReadSeedVersion()
    {
        try
        {
            return File.Exists(SeedVersionFile) && int.TryParse(File.ReadAllText(SeedVersionFile), out var version)
                ? version
                : 0;
        }
        catch
        {
            return 0;
        }
    }

    private static void WriteSeedVersion()
    {
        try
        {
            Directory.CreateDirectory(DataDirectory);
            File.WriteAllText(SeedVersionFile, CurrentSeedVersion.ToString());
        }
        catch
        {
            // Ignore; the seed is merged by name next time without duplicating.
        }
    }
}
