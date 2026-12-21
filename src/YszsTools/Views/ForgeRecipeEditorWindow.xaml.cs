using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using YszsTools.Models;
using YszsTools.Services;

namespace YszsTools.Views;

public partial class ForgeRecipeEditorWindow : Window
{
    private const string ImageFilter = "图片文件 (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif";

    private static readonly string[] Categories =
    [
        "强化石",
        "进阶材料",
        "图纸制作",
        "武器锻造",
        "副手/防具锻造",
        "饰品制作",
        "腰带/护手制作",
        "自定义",
    ];

    private readonly ForgeRecipe? _editing;
    private readonly string _initialProductImageFile;
    private readonly HashSet<string> _pendingProductImages = new(StringComparer.OrdinalIgnoreCase);
    private List<ForgeMaterial> _materials;
    private string _productImageFile = string.Empty;
    private bool _sanitizingPrice;

    public ObservableCollection<string> MaterialNames { get; } = new();

    public ObservableCollection<ForgeIngredient> Ingredients { get; } = new();

    public ForgeRecipe? Result { get; private set; }

    public ForgeRecipeEditorWindow() : this(null)
    {
    }

    public ForgeRecipeEditorWindow(ForgeRecipe? existing)
    {
        InitializeComponent();
        DataContext = this;
        _editing = existing;
        _initialProductImageFile = existing?.ImageFile ?? string.Empty;
        TitleText.Text = existing is null ? "添加锻造配方" : "编辑锻造配方";

        CategoryBox.ItemsSource = Categories;
        PriceCurrencyBox.ItemsSource = ForgePrice.Currencies;
        MagicTierBox.ItemsSource = MagicEssenceRules.Tiers;
        MagicTierBox.SelectedItem = "普通级";
        IngredientEditorList.ItemsSource = Ingredients;
        _materials = ForgeStore.LoadMaterials();
        RefreshMaterialNames();

        if (existing is not null)
        {
            NameBox.Text = existing.Name;
            CategoryBox.SelectedItem = Categories.Contains(existing.Category)
                ? existing.Category
                : "自定义";
            var priceAmount = existing.PriceAmount;
            var priceCurrency = existing.PriceCurrency;
            if (string.IsNullOrWhiteSpace(priceAmount) &&
                ForgePrice.TryParseLegacy(existing.Price, out var legacyAmount, out var legacyCurrency, out _))
            {
                priceAmount = legacyAmount;
                priceCurrency = legacyCurrency;
            }

            PriceBox.Text = priceAmount;
            PriceCurrencyBox.SelectedItem = ForgePrice.NormalizeCurrency(priceCurrency);
            DescriptionBox.Text = existing.Description;
            NoteBox.Text = existing.Note;
            _productImageFile = existing.ImageFile;
            MagicToggle.IsChecked = existing.ContainsMagicEssence;

            if (existing.ContainsMagicEssence)
            {
                MagicTierBox.SelectedItem = MagicEssenceRules.Tiers.Contains(existing.MagicEssenceTier)
                    ? existing.MagicEssenceTier
                    : "普通级";
                MagicQuantityBox.Text = existing.MagicEssenceQuantity > 0
                    ? existing.MagicEssenceQuantity.ToString(CultureInfo.InvariantCulture)
                    : string.Empty;
            }

            foreach (var ingredient in existing.Ingredients)
                Ingredients.Add(ingredient.Clone());
        }
        else
        {
            CategoryBox.SelectedItem = "自定义";
            PriceBox.Text = "0";
            PriceCurrencyBox.SelectedItem = "赫勒";
        }

        if (Ingredients.Count == 0)
            Ingredients.Add(new ForgeIngredient { Quantity = "1" });

        UpdateProductImage();
        UpdateMagicState();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void PickProductImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择成品图片",
            Filter = ImageFilter,
        };

        if (dialog.ShowDialog(this) != true)
            return;

        var processingChoice = AskImageProcessingChoice();
        if (processingChoice is null)
            return;

        string? imported;
        if (processingChoice == true)
        {
            imported = ImageProcessor.ProcessAndSave(dialog.FileName);
            if (imported is null)
            {
                MessageBox.Show(
                    this,
                    "图片处理失败，请确认文件是可读取的常见图片格式。",
                    "处理失败",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }
        }
        else
        {
            imported = RecipeImageStore.Import(dialog.FileName);
            if (imported is null)
                return;
        }

        ReplacePendingProductImage(imported);
        UpdateProductImage();
        ProductProcessStatus.Text = processingChoice == true
            ? "已去背并保存为 128×128 PNG"
            : "已按原图添加到资源目录";
        ProductProcessStatus.Visibility = Visibility.Visible;
    }

    private bool? AskImageProcessingChoice()
    {
        var result = MessageBox.Show(
            this,
            "是否对这张图片进行自动处理？\n\n是：去除纯色背景并输出为 128×128 透明 PNG\n否：按原图添加",
            "添加图片",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question);

        return result switch
        {
            MessageBoxResult.Yes => true,
            MessageBoxResult.No => false,
            _ => null,
        };
    }

    private void ClearProductImage_Click(object sender, RoutedEventArgs e)
    {
        if (_pendingProductImages.Contains(_productImageFile))
        {
            RecipeImageStore.DeleteUserImage(_productImageFile);
            _pendingProductImages.Remove(_productImageFile);
        }

        _productImageFile = string.Empty;
        ProductProcessStatus.Visibility = Visibility.Collapsed;
        UpdateProductImage();
    }

    private void OpenProductImageFolder_Click(object sender, RoutedEventArgs e)
    {
        var imagePath = RecipeImageStore.ResolvePath(_productImageFile);
        var directory = imagePath is null
            ? RecipeImageStore.ImagesDirectory
            : Path.GetDirectoryName(imagePath);

        if (string.IsNullOrWhiteSpace(directory))
            directory = RecipeImageStore.ImagesDirectory;

        try
        {
            Directory.CreateDirectory(directory);
            Process.Start(new ProcessStartInfo
            {
                FileName = directory,
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                $"无法打开图片目录：{ex.Message}",
                "打开失败",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void ReplacePendingProductImage(string newImageFile)
    {
        if (_pendingProductImages.Contains(_productImageFile) &&
            !string.Equals(_productImageFile, newImageFile, StringComparison.OrdinalIgnoreCase))
        {
            RecipeImageStore.DeleteUserImage(_productImageFile);
            _pendingProductImages.Remove(_productImageFile);
        }

        _productImageFile = newImageFile;
        _pendingProductImages.Add(newImageFile);
    }

    private void CommitProductImageChange()
    {
        if (!string.Equals(_productImageFile, _initialProductImageFile, StringComparison.OrdinalIgnoreCase))
            RecipeImageStore.DeleteUserImage(_initialProductImageFile);

        _pendingProductImages.Remove(_productImageFile);
        DiscardPendingProductImages();
    }

    private void DiscardPendingProductImages()
    {
        foreach (var fileName in _pendingProductImages)
            RecipeImageStore.DeleteUserImage(fileName);

        _pendingProductImages.Clear();
    }

    protected override void OnClosed(EventArgs e)
    {
        DiscardPendingProductImages();
        base.OnClosed(e);
    }

    private void UpdateProductImage()
    {
        var image = RecipeImageStore.Load(_productImageFile);
        ProductImage.Source = image;
        ProductPlaceholder.Visibility = image is null ? Visibility.Visible : Visibility.Collapsed;
    }

    private void PriceBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_sanitizingPrice || PriceBox is null)
            return;

        var original = PriceBox.Text ?? string.Empty;
        var digits = new string(original.Where(character => character is >= '0' and <= '9').ToArray());
        if (digits.Length > 12)
            digits = digits[..12];

        if (original == digits)
            return;

        var caret = Math.Min(PriceBox.CaretIndex, original.Length);
        var digitsBeforeCaret = original.Take(caret).Count(character => character is >= '0' and <= '9');
        _sanitizingPrice = true;
        PriceBox.Text = digits;
        PriceBox.CaretIndex = Math.Min(digitsBeforeCaret, digits.Length);
        _sanitizingPrice = false;
    }

    private void MagicToggle_Click(object sender, RoutedEventArgs e)
    {
        UpdateMagicState();
    }

    private void MagicInput_Changed(object sender, SelectionChangedEventArgs e)
    {
        UpdateMagicPreview();
    }

    private void MagicQuantity_TextChanged(object sender, TextChangedEventArgs e)
    {
        UpdateMagicPreview();
    }

    private void UpdateMagicState()
    {
        var enabled = MagicToggle.IsChecked == true;
        MagicFields.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        UpdateMagicPreview();
    }

    private void UpdateMagicPreview()
    {
        if (MagicFields is null || MagicPreviewText is null || MagicConversionText is null ||
            MagicFields.Visibility != Visibility.Visible)
            return;

        var tier = MagicTierBox.SelectedItem as string ?? "普通级";
        if (!int.TryParse(MagicQuantityBox.Text, out var quantity) || quantity <= 0)
        {
            MagicPreviewText.Text = "请输入大于 0 的魔素数量";
            MagicConversionText.Text = string.Empty;
            return;
        }

        var materialGold = MagicEssenceRules.GetLowestEquivalent(tier, quantity);
        if (materialGold <= 0)
        {
            MagicPreviewText.Text = "无法计算魔素等值";
            MagicConversionText.Text = string.Empty;
            return;
        }

        var fee = MagicEssenceRules.GetDeconstructionHeller(materialGold);
        MagicPreviewText.Text =
            $"{tier}魔素 ×{quantity.ToString("N0", CultureInfo.InvariantCulture)} = {materialGold.ToString("N0", CultureInfo.InvariantCulture)} 最下级魔素";
        MagicConversionText.Text =
            $"解构材料金：{materialGold.ToString("N0", CultureInfo.InvariantCulture)}，手续费：{fee.ToString("N0", CultureInfo.InvariantCulture)} 赫勒。系统自动转化：{MagicEssenceRules.FormatMaterialGoldBreakdown(materialGold)}";
    }

    private void ManageMaterials_Click(object sender, RoutedEventArgs e)
    {
        var window = new ForgeMaterialLibraryWindow { Owner = this };
        window.ShowDialog();
        if (!window.Changed)
            return;

        _materials = ForgeStore.LoadMaterials();
        RefreshMaterialNames();
    }

    private void RefreshMaterialNames()
    {
        MaterialNames.Clear();
        foreach (var material in _materials.OrderBy(material => material.Name, StringComparer.CurrentCulture))
            MaterialNames.Add(material.Name);
    }

    private void IngredientMaterial_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is not ComboBox { DataContext: ForgeIngredient ingredient } combo ||
            combo.SelectedItem is not string name)
        {
            return;
        }

        ingredient.Name = name;
        var material = _materials.FirstOrDefault(item =>
            string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));

        if (material is null)
            return;

        ingredient.Description = material.Description;
        ingredient.ImageFile = material.ImageFile;
    }

    private void AddIngredient_Click(object sender, RoutedEventArgs e)
    {
        Ingredients.Add(new ForgeIngredient { Quantity = "1" });
        ContentScroll.ScrollToEnd();
    }

    private void RemoveIngredient_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ForgeIngredient ingredient })
            Ingredients.Remove(ingredient);
    }

    private void SaveRecipe_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (name.Length == 0)
        {
            ShowValidation("请输入成品名称。", NameBox);
            return;
        }

        var category = CategoryBox.SelectedItem as string;
        if (string.IsNullOrWhiteSpace(category))
            category = "自定义";

        var priceAmount = PriceBox.Text.Trim();
        if (priceAmount.Length == 0 ||
            !long.TryParse(priceAmount, NumberStyles.None, CultureInfo.InvariantCulture, out _))
        {
            ShowValidation("锻造价格只能填写数字。", PriceBox);
            return;
        }

        var priceCurrency = ForgePrice.NormalizeCurrency(PriceCurrencyBox.SelectedItem as string);

        var activeIngredients = Ingredients
            .Where(ingredient => !string.IsNullOrWhiteSpace(ingredient.Name))
            .ToList();

        if (activeIngredients.Count == 0)
        {
            ShowValidation("请至少选择一种锻造材料。", null);
            return;
        }

        foreach (var ingredient in activeIngredients)
        {
            if (string.IsNullOrWhiteSpace(ingredient.Name))
            {
                ShowValidation("存在未选择名称的锻造材料。", null);
                return;
            }

            if (!int.TryParse(ingredient.Quantity, out var quantity) || quantity <= 0)
            {
                ShowValidation($"材料「{ingredient.Name}」的数量必须是正整数。", null);
                return;
            }
        }

        var containsMagic = MagicToggle.IsChecked == true;
        var magicTier = string.Empty;
        var magicQuantity = 0;
        if (containsMagic)
        {
            magicTier = MagicTierBox.SelectedItem as string ?? string.Empty;
            if (magicTier.Length == 0)
            {
                ShowValidation("请选择魔素等级。", MagicTierBox);
                return;
            }

            if (!int.TryParse(MagicQuantityBox.Text, out magicQuantity) || magicQuantity <= 0)
            {
                ShowValidation("魔素数量必须是正整数。", MagicQuantityBox);
                return;
            }
        }

        var resultIngredients = activeIngredients
            .Select(ingredient => new ForgeIngredient
            {
                Name = ingredient.Name.Trim(),
                Description = ingredient.Description.Trim(),
                Quantity = int.Parse(ingredient.Quantity, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                ImageFile = ingredient.ImageFile,
            })
            .ToList();

        ForgeStore.AddMissingMaterials(resultIngredients);

        Result = new ForgeRecipe
        {
            Id = _editing?.Id ?? Guid.NewGuid(),
            Name = name,
            Category = category,
            Price = string.Empty,
            PriceAmount = priceAmount,
            PriceCurrency = priceCurrency,
            Description = DescriptionBox.Text.Trim(),
            Note = NoteBox.Text.Trim(),
            ImageFile = _productImageFile,
            ContainsMagicEssence = containsMagic,
            MagicEssenceTier = magicTier,
            MagicEssenceQuantity = magicQuantity,
            Ingredients = resultIngredients,
            IsCustom = true,
        };

        CommitProductImageChange();
        DialogResult = true;
        Close();
    }

    private void ShowValidation(string message, Control? focusControl)
    {
        MessageBox.Show(this, message, "配方信息不完整", MessageBoxButton.OK, MessageBoxImage.Warning);
        focusControl?.Focus();
    }
}
