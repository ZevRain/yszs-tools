using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using YszsTools.Models;
using YszsTools.Services;

namespace YszsTools.Views;

public partial class CodexView : UserControl
{
    private static readonly string[] Categories =
    [
        "全部栏目",
        "强化石",
        "进阶材料",
        "图纸制作",
        "武器锻造",
        "副手/防具锻造",
        "饰品制作",
        "腰带/护手制作",
        "自定义",
    ];

    private List<ForgeRecipe> _all = new();
    private bool _loaded;

    public CodexView()
    {
        InitializeComponent();
        CategoryFilter.ItemsSource = Categories;
        CategoryFilter.SelectedIndex = 0;
        _all = ForgeStore.LoadRecipes();
        _loaded = true;
        RefreshList();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ClearSearchButton.Visibility = string.IsNullOrEmpty(SearchBox.Text)
            ? Visibility.Collapsed
            : Visibility.Visible;
        RefreshList();
    }

    private void ClearSearch_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = string.Empty;
    }

    private void CategoryFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        RefreshList();
    }

    private void RefreshList(string? selectId = null)
    {
        if (!_loaded)
            return;

        var term = SearchBox.Text?.Trim() ?? string.Empty;
        var category = CategoryFilter.SelectedItem as string ?? "全部栏目";
        var filtered = _all
            .Where(recipe => MatchesCategory(recipe, category))
            .Where(recipe => Matches(recipe, term))
            .ToList();

        var keepId = selectId ?? (RecipeList.SelectedItem as ForgeRecipe)?.Id.ToString();
        RecipeList.ItemsSource = filtered;
        RecipeCountText.Text = $"{filtered.Count} 条";

        if (filtered.Count == 0)
        {
            ShowDetail(null);
            return;
        }

        var target = keepId is not null
            ? filtered.FirstOrDefault(recipe => recipe.Id.ToString() == keepId)
            : null;
        RecipeList.SelectedItem = target ?? filtered[0];
        RecipeList.ScrollIntoView(RecipeList.SelectedItem);
    }

    private static bool MatchesCategory(ForgeRecipe recipe, string category)
    {
        if (category == "全部栏目")
            return true;

        return string.Equals(recipe.Category, category, StringComparison.OrdinalIgnoreCase);
    }

    private static bool Matches(ForgeRecipe recipe, string term)
    {
        if (term.Length == 0)
            return true;

        static bool Contains(string? source, string value) =>
            !string.IsNullOrEmpty(source) && source.Contains(value, StringComparison.OrdinalIgnoreCase);

        return Contains(recipe.Name, term) ||
               Contains(recipe.Category, term) ||
               Contains(recipe.Price, term) ||
               Contains(recipe.PriceAmount, term) ||
               Contains(recipe.PriceCurrency, term) ||
               Contains(recipe.PriceDisplay, term) ||
               Contains(recipe.Description, term) ||
               Contains(recipe.Note, term) ||
               Contains(recipe.MagicEssenceTier, term) ||
               recipe.Ingredients.Any(ingredient =>
                   Contains(ingredient.Name, term) ||
                   Contains(ingredient.Description, term));
    }

    private void RecipeList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ShowDetail(RecipeList.SelectedItem as ForgeRecipe);
    }

    private void ShowDetail(ForgeRecipe? recipe)
    {
        if (recipe is null)
        {
            DetailName.Text = "暂无配方";
            DetailCategory.Text = string.Empty;
            DetailPrice.Text = string.Empty;
            DetailDescription.Text = "调整筛选条件，或点击「+ 添加配方」创建新的锻造配方。";
            DetailActions.Visibility = Visibility.Collapsed;
            MagicPanel.Visibility = Visibility.Collapsed;
            DetailNote.Visibility = Visibility.Collapsed;
            IngredientsHeader.Visibility = Visibility.Collapsed;
            IngredientList.ItemsSource = null;
            ProductImage.Source = null;
            ProductPlaceholder.Visibility = Visibility.Visible;
            return;
        }

        DetailName.Text = string.IsNullOrWhiteSpace(recipe.Name) ? "未命名配方" : recipe.Name;
        DetailCategory.Text = string.IsNullOrWhiteSpace(recipe.Category) ? "未分类" : recipe.Category;
        DetailPrice.Text = recipe.PriceDisplay;
        DetailDescription.Text = string.IsNullOrWhiteSpace(recipe.Description)
            ? "暂无介绍"
            : recipe.Description;
        DetailActions.Visibility = Visibility.Visible;
        DeleteButton.Visibility = Visibility.Visible;

        if (recipe.ContainsMagicEssence)
        {
            MagicPanel.Visibility = Visibility.Visible;
            DetailMagic.Text = recipe.MagicEssenceDisplay;

            if (recipe.MagicEssenceQuantity <= 0)
            {
                DetailMagicConversion.Text = "Wiki 未标注魔素数量，暂时无法换算最下级等值、材料金与解构手续费。";
            }
            else
            {
                var materialGold = MagicEssenceRules.GetLowestEquivalent(
                    recipe.MagicEssenceTier,
                    recipe.MagicEssenceQuantity);
                var fee = MagicEssenceRules.GetDeconstructionHeller(materialGold);
                DetailMagicConversion.Text =
                    $"最下级等价：{materialGold.ToString("N0", CultureInfo.InvariantCulture)}；" +
                    $"解构材料金：{materialGold.ToString("N0", CultureInfo.InvariantCulture)}；" +
                    $"手续费：{fee.ToString("N0", CultureInfo.InvariantCulture)} 赫勒。" +
                    $"自动转化：{MagicEssenceRules.FormatMaterialGoldBreakdown(materialGold)}";
            }
        }
        else
        {
            MagicPanel.Visibility = Visibility.Collapsed;
        }

        DetailNote.Text = string.IsNullOrWhiteSpace(recipe.Note)
            ? string.Empty
            : $"获取途径 / 备注：{recipe.Note}";
        DetailNote.Visibility = string.IsNullOrWhiteSpace(recipe.Note)
            ? Visibility.Collapsed
            : Visibility.Visible;

        var ingredients = recipe.Ingredients
            .Where(ingredient => !string.IsNullOrWhiteSpace(ingredient.Name))
            .ToList();
        IngredientsHeader.Visibility = ingredients.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        IngredientList.ItemsSource = ingredients;

        var image = RecipeImageStore.Load(recipe.ImageFile);
        ProductImage.Source = image;
        ProductPlaceholder.Visibility = image is null ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Materials_Click(object sender, RoutedEventArgs e)
    {
        var window = new ForgeMaterialLibraryWindow { Owner = Window.GetWindow(this) };
        window.ShowDialog();
    }

    private void OpenProductImageFolder_Click(object sender, RoutedEventArgs e)
    {
        OpenImageFolder((RecipeList.SelectedItem as ForgeRecipe)?.ImageFile);
    }

    private void IngredientImage_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ForgeIngredient ingredient })
        {
            OpenImageFolder(ingredient.ImageFile);
            e.Handled = true;
        }
    }

    private void OpenImageFolder(string? imageFile)
    {
        var imagePath = RecipeImageStore.ResolvePath(imageFile);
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
                Window.GetWindow(this),
                $"无法打开图片目录：{ex.Message}",
                "打开失败",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void AddRecipe_Click(object sender, RoutedEventArgs e)
    {
        var editor = new ForgeRecipeEditorWindow { Owner = Window.GetWindow(this) };
        if (editor.ShowDialog() != true || editor.Result is null)
            return;

        _all.Add(editor.Result);
        ForgeStore.SaveRecipes(_all);

        if (!string.IsNullOrEmpty(SearchBox.Text))
            SearchBox.Text = string.Empty;
        CategoryFilter.SelectedIndex = 0;
        RefreshList(editor.Result.Id.ToString());
    }

    private void EditRecipe_Click(object sender, RoutedEventArgs e)
    {
        if (RecipeList.SelectedItem is not ForgeRecipe current)
            return;

        var editor = new ForgeRecipeEditorWindow(current) { Owner = Window.GetWindow(this) };
        if (editor.ShowDialog() != true || editor.Result is null)
            return;

        var index = _all.FindIndex(recipe => recipe.Id == current.Id);
        if (index >= 0)
            _all[index] = editor.Result;

        ForgeStore.SaveRecipes(_all);
        RefreshList(editor.Result.Id.ToString());
    }

    private void DeleteRecipe_Click(object sender, RoutedEventArgs e)
    {
        if (RecipeList.SelectedItem is not ForgeRecipe current)
            return;

        var confirm = MessageBox.Show(
            Window.GetWindow(this),
            $"确定删除锻造配方「{current.Name}」吗？",
            "删除配方",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes)
            return;

        _all.Remove(current);
        RecipeImageStore.DeleteUserImage(current.ImageFile);
        ForgeStore.SaveRecipes(_all);
        RefreshList();
    }
}
