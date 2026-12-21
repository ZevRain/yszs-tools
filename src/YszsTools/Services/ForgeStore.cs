using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using YszsTools.Models;

namespace YszsTools.Services;

public static class ForgeStore
{
    private const int CurrentSeedVersion = 3;

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string DataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "YszsTools",
        "forge");

    public static string RecipesFile { get; } = Path.Combine(DataDirectory, "forge-recipes.json");

    public static string MaterialsFile { get; } = Path.Combine(DataDirectory, "forge-materials.json");

    private static string SeedVersionFile { get; } = Path.Combine(DataDirectory, "seed-version.txt");

    public static List<ForgeRecipe> LoadRecipes()
    {
        var recipes = ReadList<ForgeRecipe>(RecipesFile);
        var migrated = MigratePrices(recipes);

        if (!File.Exists(RecipesFile) || ReadSeedVersion() < CurrentSeedVersion)
        {
            var seed = LoadSeed();
            foreach (var recipe in seed.Recipes)
            {
                var index = recipes.FindIndex(existing => existing.Id == recipe.Id);
                if (index < 0)
                {
                    recipes.Add(recipe);
                }
                else if (!recipes[index].IsCustom)
                {
                    recipes[index] = recipe;
                }
            }

            SaveRecipes(recipes);
            WriteSeedVersion();
        }
        else if (migrated)
        {
            SaveRecipes(recipes);
        }

        return recipes;
    }

    public static void SaveRecipes(IEnumerable<ForgeRecipe> recipes)
    {
        WriteList(RecipesFile, recipes.ToList());
    }

    public static List<ForgeMaterial> LoadMaterials()
    {
        var materials = ReadList<ForgeMaterial>(MaterialsFile);
        if (materials.Count == 0 || ReadSeedVersion() < CurrentSeedVersion)
        {
            var seed = LoadSeed();
            foreach (var material in seed.Materials)
            {
                var existing = materials.FirstOrDefault(item =>
                    string.Equals(item.Name, material.Name, StringComparison.OrdinalIgnoreCase));
                if (existing is null)
                {
                    materials.Add(material);
                }
                else if (!existing.IsCustom &&
                         string.IsNullOrWhiteSpace(existing.ImageFile) &&
                         !string.IsNullOrWhiteSpace(material.ImageFile))
                {
                    existing.ImageFile = material.ImageFile;
                }
            }

            SaveMaterials(materials);
            WriteSeedVersion();
        }

        return materials;
    }

    public static void SaveMaterials(IEnumerable<ForgeMaterial> materials)
    {
        WriteList(MaterialsFile, materials.ToList());
    }

    public static void AddMissingMaterials(IEnumerable<ForgeIngredient> ingredients)
    {
        var materials = LoadMaterials();
        var changed = false;

        foreach (var ingredient in ingredients)
        {
            var name = ingredient.Name?.Trim() ?? string.Empty;
            if (name.Length == 0 ||
                materials.Any(material =>
                    string.Equals(material.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            materials.Add(new ForgeMaterial
            {
                Id = Guid.NewGuid(),
                Name = name,
                Description = string.IsNullOrWhiteSpace(ingredient.Description)
                    ? "自定义扩展的基础锻造材料。"
                    : ingredient.Description.Trim(),
                ImageFile = ingredient.ImageFile,
                IsCustom = true,
            });
            changed = true;
        }

        if (changed)
            SaveMaterials(materials);
    }

    private static bool MigratePrices(List<ForgeRecipe> recipes)
    {
        var changed = false;
        foreach (var recipe in recipes)
        {
            if (!string.IsNullOrWhiteSpace(recipe.PriceAmount))
            {
                var normalized = ForgePrice.NormalizeCurrency(recipe.PriceCurrency);
                if (recipe.PriceCurrency != normalized)
                {
                    recipe.PriceCurrency = normalized;
                    changed = true;
                }

                continue;
            }

            if (!ForgePrice.TryParseLegacy(recipe.Price, out var amount, out var currency, out var extraNote))
                continue;

            recipe.PriceAmount = amount;
            recipe.PriceCurrency = currency;
            recipe.Price = string.Empty;
            if (!string.IsNullOrWhiteSpace(extraNote) && string.IsNullOrWhiteSpace(recipe.Note))
                recipe.Note = extraNote;
            changed = true;
        }

        return changed;
    }

    private static ForgeSeed LoadSeed()
    {
        try
        {
            using var stream = typeof(ForgeStore).Assembly
                .GetManifestResourceStream("YszsTools.Resources.forge-seed.json");
            if (stream is null)
                return new ForgeSeed();

            using var reader = new StreamReader(stream);
            return JsonSerializer.Deserialize<ForgeSeed>(reader.ReadToEnd(), ReadOptions) ?? new ForgeSeed();
        }
        catch
        {
            return new ForgeSeed();
        }
    }

    private static List<T> ReadList<T>(string path)
    {
        try
        {
            if (!File.Exists(path))
                return new List<T>();

            return JsonSerializer.Deserialize<List<T>>(File.ReadAllText(path), ReadOptions)
                   ?? new List<T>();
        }
        catch
        {
            return new List<T>();
        }
    }

    private static void WriteList<T>(string path, List<T> items)
    {
        try
        {
            Directory.CreateDirectory(DataDirectory);
            File.WriteAllText(path, JsonSerializer.Serialize(items, WriteOptions));
        }
        catch
        {
            // Persistence is best-effort; in-memory edits continue to work.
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
            // Seed merge remains idempotent.
        }
    }
}
