using System.ComponentModel;
using System.Text.Json.Serialization;

namespace YszsTools.Models;

public sealed class ForgeRecipe
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Price { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Note { get; set; } = string.Empty;

    public string ImageFile { get; set; } = string.Empty;

    public bool ContainsMagicEssence { get; set; }

    public string MagicEssenceTier { get; set; } = string.Empty;

    public int MagicEssenceQuantity { get; set; }

    public List<ForgeIngredient> Ingredients { get; set; } = new();

    public bool IsCustom { get; set; }

    [JsonIgnore]
    public string SourceLabel => IsCustom ? "用户添加" : "Wiki 内置";

    [JsonIgnore]
    public string PriceDisplay => string.IsNullOrWhiteSpace(Price) ? "未填写价格" : Price;

    [JsonIgnore]
    public string Subtitle => $"{Category} · {PriceDisplay}";

    [JsonIgnore]
    public string MagicEssenceDisplay
    {
        get
        {
            if (!ContainsMagicEssence)
                return string.Empty;

            var tier = string.IsNullOrWhiteSpace(MagicEssenceTier) ? "魔素" : $"{MagicEssenceTier}魔素";
            return MagicEssenceQuantity > 0
                ? $"{tier} ×{MagicEssenceQuantity}"
                : $"{tier} ×数量未标注";
        }
    }

    [JsonIgnore]
    public bool HasMissingMagicQuantity => ContainsMagicEssence && MagicEssenceQuantity <= 0;

    public ForgeRecipe Clone()
    {
        return new ForgeRecipe
        {
            Id = Id,
            Name = Name,
            Category = Category,
            Price = Price,
            Description = Description,
            Note = Note,
            ImageFile = ImageFile,
            ContainsMagicEssence = ContainsMagicEssence,
            MagicEssenceTier = MagicEssenceTier,
            MagicEssenceQuantity = MagicEssenceQuantity,
            Ingredients = Ingredients.Select(ingredient => ingredient.Clone()).ToList(),
            IsCustom = IsCustom,
        };
    }
}

public sealed class ForgeIngredient : INotifyPropertyChanged
{
    private string _name = string.Empty;
    private string _description = string.Empty;
    private string _quantity = "1";
    private string _imageFile = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Name
    {
        get => _name;
        set
        {
            _name = value;
            OnChanged(nameof(Name));
        }
    }

    public string Description
    {
        get => _description;
        set
        {
            _description = value;
            OnChanged(nameof(Description));
            OnChanged(nameof(DescriptionDisplay));
        }
    }

    [JsonIgnore]
    public string DescriptionDisplay => string.IsNullOrWhiteSpace(Description) ? "暂无介绍" : Description;

    public string Quantity
    {
        get => _quantity;
        set
        {
            _quantity = value;
            OnChanged(nameof(Quantity));
            OnChanged(nameof(QuantityDisplay));
            OnChanged(nameof(QuantityValue));
        }
    }

    [JsonIgnore]
    public int QuantityValue => int.TryParse(Quantity, out var quantity) ? quantity : 0;

    [JsonIgnore]
    public string QuantityDisplay => QuantityValue > 0 ? $"×{QuantityValue}" : "数量未标注";

    public string ImageFile
    {
        get => _imageFile;
        set
        {
            _imageFile = value;
            OnChanged(nameof(ImageFile));
        }
    }

    public ForgeIngredient Clone()
    {
        return new ForgeIngredient
        {
            Name = Name,
            Description = Description,
            Quantity = Quantity,
            ImageFile = ImageFile,
        };
    }

    private void OnChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class ForgeMaterial : INotifyPropertyChanged
{
    private string _name = string.Empty;
    private string _description = string.Empty;
    private string _imageFile = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name
    {
        get => _name;
        set
        {
            _name = value;
            OnChanged(nameof(Name));
        }
    }

    public string Description
    {
        get => _description;
        set
        {
            _description = value;
            OnChanged(nameof(Description));
        }
    }

    public string ImageFile
    {
        get => _imageFile;
        set
        {
            _imageFile = value;
            OnChanged(nameof(ImageFile));
        }
    }

    public bool IsCustom { get; set; }

    [JsonIgnore]
    public string SourceLabel => IsCustom ? "自定义" : "内置";

    public ForgeMaterial Clone()
    {
        return new ForgeMaterial
        {
            Id = Id,
            Name = Name,
            Description = Description,
            ImageFile = ImageFile,
            IsCustom = IsCustom,
        };
    }

    private void OnChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class ForgeSeed
{
    public int SchemaVersion { get; set; } = 1;

    public List<ForgeRecipe> Recipes { get; set; } = new();

    public List<ForgeMaterial> Materials { get; set; } = new();
}
