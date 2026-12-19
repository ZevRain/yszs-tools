using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using YszsTools.Models;
using YszsTools.Services;

namespace YszsTools.Views;

public partial class RecipeEditorWindow : Window
{
    private const string ImageFilter = "图片文件 (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif";

    private readonly PotionRecipe? _editing;
    private readonly ObservableCollection<RecipeIngredient> _ingredients = new();
    private string _productImageFile = string.Empty;

    public PotionRecipe? Result { get; private set; }

    public RecipeEditorWindow() : this(null)
    {
    }

    public RecipeEditorWindow(PotionRecipe? existing)
    {
        InitializeComponent();
        _editing = existing;
        TitleText.Text = existing is null ? "添加配方" : "编辑配方";
        IngredientEditorList.ItemsSource = _ingredients;

        if (existing is not null)
        {
            NameBox.Text = existing.Name;
            CategoryBox.Text = existing.Category;
            LevelBox.Text = existing.Level;
            OutputBox.Text = existing.PerfectOutput;
            EffectBox.Text = existing.Effect;
            NoteBox.Text = existing.Note;
            _productImageFile = existing.ImageFile;

            foreach (var ingredient in existing.Ingredients)
                _ingredients.Add(ingredient.Clone());
        }

        if (_ingredients.Count == 0)
            _ingredients.Add(new RecipeIngredient());

        NoRecipeToggle.IsChecked = existing is not null && existing.Ingredients.Count == 0;
        UpdateNoRecipeState();
        UpdateProductImage();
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
        var imported = PickAndImportImage("选择成品图片");
        if (imported is null)
            return;

        _productImageFile = imported;
        UpdateProductImage();
    }

    private void ClearProductImage_Click(object sender, RoutedEventArgs e)
    {
        _productImageFile = string.Empty;
        UpdateProductImage();
    }

    private void PickIngredientImage_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: RecipeIngredient ingredient })
            return;

        var imported = PickAndImportImage("选择物品图片");
        if (imported is null)
            return;

        ingredient.ImageFile = imported;
    }

    private void ClearIngredientImage_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: RecipeIngredient ingredient })
            ingredient.ImageFile = string.Empty;
    }

    private void AddIngredient_Click(object sender, RoutedEventArgs e)
    {
        _ingredients.Add(new RecipeIngredient());
        ContentScroll.ScrollToEnd();
    }

    private void NoRecipeToggle_Click(object sender, RoutedEventArgs e)
    {
        UpdateNoRecipeState();
    }

    private void UpdateNoRecipeState()
    {
        var noRecipe = NoRecipeToggle.IsChecked == true;
        AddIngredientButton.Visibility = noRecipe ? Visibility.Collapsed : Visibility.Visible;
        IngredientEditorList.Visibility = noRecipe ? Visibility.Collapsed : Visibility.Visible;
    }

    private void RemoveIngredient_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: RecipeIngredient ingredient })
            _ingredients.Remove(ingredient);
    }

    private void SaveRecipe_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text))
        {
            NameBox.Focus();
            return;
        }

        Result = new PotionRecipe
        {
            Id = _editing?.Id ?? Guid.NewGuid(),
            Name = NameBox.Text.Trim(),
            Category = CategoryBox.Text.Trim(),
            Level = LevelBox.Text.Trim(),
            Effect = EffectBox.Text.Trim(),
            PerfectOutput = OutputBox.Text.Trim(),
            Note = NoteBox.Text.Trim(),
            ImageFile = _productImageFile,
            Ingredients = NoRecipeToggle.IsChecked == true
                ? new List<RecipeIngredient>()
                : _ingredients
                    .Where(ingredient =>
                        !string.IsNullOrWhiteSpace(ingredient.Name) ||
                        !string.IsNullOrWhiteSpace(ingredient.Description) ||
                        !string.IsNullOrWhiteSpace(ingredient.Time) ||
                        !string.IsNullOrWhiteSpace(ingredient.ImageFile))
                    .OrderBy(ingredient => ingredient.TimeSeconds)
                    .Select(ingredient => ingredient.Clone())
                    .ToList(),
        };

        DialogResult = true;
        Close();
    }

    private string? PickAndImportImage(string title)
    {
        var dialog = new OpenFileDialog
        {
            Title = title,
            Filter = ImageFilter,
        };

        if (dialog.ShowDialog(this) != true)
            return null;

        return RecipeImageStore.Import(dialog.FileName);
    }

    private void UpdateProductImage()
    {
        var image = RecipeImageStore.Load(_productImageFile);
        ProductImage.Source = image;
        ProductPlaceholder.Visibility = image is null ? Visibility.Visible : Visibility.Collapsed;
    }
}
