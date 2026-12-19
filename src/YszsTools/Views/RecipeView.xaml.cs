using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using YszsTools.Models;
using YszsTools.Services;

namespace YszsTools.Views;

public partial class RecipeView : UserControl
{
    private readonly List<PotionRecipe> _all;
    private bool _loaded;

    public RecipeView()
    {
        InitializeComponent();
        _all = RecipeStore.Load();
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

    private void RefreshList(string? selectId = null)
    {
        if (!_loaded)
            return;

        var term = SearchBox.Text?.Trim() ?? string.Empty;
        var filtered = _all.Where(recipe => Matches(recipe, term)).ToList();
        var keepId = selectId ?? (RecipeList.SelectedItem as PotionRecipe)?.Id.ToString();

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
    }

    private static bool Matches(PotionRecipe recipe, string term)
    {
        if (string.IsNullOrEmpty(term))
            return true;

        static bool Contains(string? source, string value) =>
            !string.IsNullOrEmpty(source) && source.Contains(value, StringComparison.OrdinalIgnoreCase);

        return Contains(recipe.Name, term) ||
               Contains(recipe.Category, term) ||
               Contains(recipe.Level, term) ||
               Contains(recipe.Effect, term) ||
               Contains(recipe.PerfectOutput, term) ||
               Contains(recipe.Note, term) ||
               recipe.Ingredients.Any(ingredient =>
                   Contains(ingredient.Name, term) ||
                   Contains(ingredient.Description, term) ||
                   Contains(ingredient.Time, term));
    }

    private void RecipeList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ShowDetail(RecipeList.SelectedItem as PotionRecipe);
    }

    private void ShowDetail(PotionRecipe? recipe)
    {
        if (recipe is null)
        {
            DetailName.Text = "暂无配方";
            CategoryChip.Visibility = Visibility.Collapsed;
            LevelChip.Visibility = Visibility.Collapsed;
            OutputChip.Visibility = Visibility.Collapsed;
            DetailEffect.Text = "点击上方「+ 添加配方」创建自己的配方。";
            DetailTimeline.Text = "—";
            DetailTimeline.Foreground = (Brush)FindResource("TextSecondaryBrush");
            DetailNote.Text = string.Empty;
            DetailNote.Visibility = Visibility.Collapsed;
            IngredientsHeader.Visibility = Visibility.Collapsed;
            IngredientList.ItemsSource = null;
            ProductImage.Source = null;
            ProductPlaceholder.Visibility = Visibility.Visible;
            EditButton.IsEnabled = false;
            DeleteButton.IsEnabled = false;
            return;
        }

        DetailName.Text = recipe.Name;
        DetailCategory.Text = string.IsNullOrWhiteSpace(recipe.Category) ? "未分类" : recipe.Category;
        DetailLevel.Text = string.IsNullOrWhiteSpace(recipe.Level) ? "无等级" : $"等级 {recipe.Level}";
        DetailOutput.Text = string.IsNullOrWhiteSpace(recipe.PerfectOutput) ? "未填写产出" : $"产出 {recipe.PerfectOutput}";
        DetailEffect.Text = string.IsNullOrWhiteSpace(recipe.Effect) ? "暂无介绍" : recipe.Effect;

        CategoryChip.Visibility = Visibility.Visible;
        LevelChip.Visibility = Visibility.Visible;
        OutputChip.Visibility = Visibility.Visible;
        EditButton.IsEnabled = true;
        DeleteButton.IsEnabled = true;

        var ordered = recipe.Ingredients
            .OrderBy(ingredient => ingredient.TimeSeconds)
            .ToList();
        DetailTimeline.Text = ordered.Count == 0
            ? "无配方"
            : string.Join("  →  ", ordered.Select(ingredient => $"{ingredient.TimeDisplay} {ingredient.Name}"));
        DetailTimeline.Foreground = (Brush)FindResource(ordered.Count == 0 ? "DangerBrush" : "AccentBrush");
        DetailNote.Text = string.IsNullOrWhiteSpace(recipe.Note) ? string.Empty : $"获取途径 / 备注：{recipe.Note}";
        DetailNote.Visibility = string.IsNullOrWhiteSpace(recipe.Note) ? Visibility.Collapsed : Visibility.Visible;
        IngredientsHeader.Visibility = ordered.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        IngredientList.ItemsSource = ordered;

        var image = RecipeImageStore.Load(recipe.ImageFile);
        ProductImage.Source = image;
        ProductPlaceholder.Visibility = image is null ? Visibility.Visible : Visibility.Collapsed;
    }

    private void AddRecipe_Click(object sender, RoutedEventArgs e)
    {
        var editor = new RecipeEditorWindow { Owner = Window.GetWindow(this) };
        if (editor.ShowDialog() != true || editor.Result is null)
            return;

        _all.Add(editor.Result);
        RecipeStore.Save(_all);

        if (!string.IsNullOrEmpty(SearchBox.Text))
            SearchBox.Text = string.Empty;
        RefreshList(editor.Result.Id.ToString());
    }

    private void EditRecipe_Click(object sender, RoutedEventArgs e)
    {
        if (RecipeList.SelectedItem is not PotionRecipe current)
            return;

        var editor = new RecipeEditorWindow(current) { Owner = Window.GetWindow(this) };
        if (editor.ShowDialog() != true || editor.Result is null)
            return;

        var index = _all.FindIndex(recipe => recipe.Id == current.Id);
        if (index >= 0)
            _all[index] = editor.Result;

        RecipeStore.Save(_all);
        RefreshList(editor.Result.Id.ToString());
    }

    private void DeleteRecipe_Click(object sender, RoutedEventArgs e)
    {
        if (RecipeList.SelectedItem is not PotionRecipe current)
            return;

        var confirm = MessageBox.Show(
            $"确定删除配方「{current.Name}」吗？",
            "删除配方",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes)
            return;

        _all.Remove(current);
        RecipeStore.Save(_all);
        RefreshList();
    }
}
