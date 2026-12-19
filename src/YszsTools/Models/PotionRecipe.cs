using System.Linq;
using System.Text.Json.Serialization;

namespace YszsTools.Models;

public sealed class PotionRecipe
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Level { get; set; } = string.Empty;

    public string Effect { get; set; } = string.Empty;

    public string PerfectOutput { get; set; } = string.Empty;

    public string Note { get; set; } = string.Empty;

    public string ImageFile { get; set; } = string.Empty;

    public List<RecipeIngredient> Ingredients { get; set; } = new();

    [JsonIgnore]
    public bool HasRecipe => Ingredients.Count > 0;

    public PotionRecipe Clone()
    {
        return new PotionRecipe
        {
            Id = Id,
            Name = Name,
            Category = Category,
            Level = Level,
            Effect = Effect,
            PerfectOutput = PerfectOutput,
            Note = Note,
            ImageFile = ImageFile,
            Ingredients = Ingredients.Select(ingredient => ingredient.Clone()).ToList(),
        };
    }
}
