using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using YszsTools.Models;

namespace YszsTools.Views;

public partial class GoldView : UserControl
{
    private static readonly string StatePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "YszsTools",
        "gold-data.json");

    private bool _initialized;

    public ObservableCollection<MaterialGoldRow> MaterialRows { get; } = new();

    public GoldView()
    {
        InitializeComponent();
        MaterialList.ItemsSource = MaterialRows;
        LoadState();
        _initialized = true;
        UpdateAll();
        Application.Current.Exit += OnAppExit;
        Unloaded += OnUnloaded;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Application.Current.Exit -= OnAppExit;
        SaveState();
    }

    private void OnAppExit(object sender, ExitEventArgs e)
    {
        SaveState();
    }

    private void AddMaterialRow(string value = "800", string page = "", string stack = "", string piece = "")
    {
        var row = new MaterialGoldRow { Value = value, Page = page, Stack = stack, Piece = piece };
        row.PropertyChanged += (_, _) => UpdateAll();
        MaterialRows.Add(row);
    }

    private void AddMaterial_Click(object sender, RoutedEventArgs e)
    {
        AddMaterialRow();
    }

    private void ClearMaterial_Click(object sender, RoutedEventArgs e)
    {
        MaterialRows.Clear();
        UpdateAll();
    }

    private void ClearWujin_Click(object sender, RoutedEventArgs e)
    {
        WujinBoxInput.Text = "0";
        WujinBagInput.Text = "0";
        WujinPieceInput.Text = "0";
        UpdateAll();
    }

    private void RemoveMaterial_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is MaterialGoldRow row)
        {
            MaterialRows.Remove(row);
            UpdateAll();
        }
    }

    private void GoldInput_Changed(object sender, TextChangedEventArgs e)
    {
        UpdateAll();
    }

    private void TaxToggle_Click(object sender, RoutedEventArgs e)
    {
        UpdateAll();
    }

    private void AddHeller_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button anchor)
            return;

        OpenAddPopup(anchor, "赫勒", () => ParseDecimal(HellerInput.Text), value => HellerInput.Text = FormatNumber(value));
    }

    private void AddWujinBox_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button anchor)
            return;

        OpenAddPopup(anchor, "乌金 · 箱", () => ParseLong(WujinBoxInput.Text), value => WujinBoxInput.Text = FormatNumber(value));
    }

    private void AddWujinBag_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button anchor)
            return;

        OpenAddPopup(anchor, "乌金 · 袋", () => ParseLong(WujinBagInput.Text), value => WujinBagInput.Text = FormatNumber(value));
    }

    private void AddWujinPiece_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button anchor)
            return;

        OpenAddPopup(anchor, "乌金 · 个", () => ParseLong(WujinPieceInput.Text), value => WujinPieceInput.Text = FormatNumber(value));
    }

    private void AddMaterialPage_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: MaterialGoldRow row } anchor)
            return;

        OpenAddPopup(anchor, "材料金 · 页", () => row.PageValue, value => row.Page = FormatNumber(value));
    }

    private void AddMaterialStack_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: MaterialGoldRow row } anchor)
            return;

        OpenAddPopup(anchor, "材料金 · 组", () => row.StackValue, value => row.Stack = FormatNumber(value));
    }

    private void AddMaterialPiece_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: MaterialGoldRow row } anchor)
            return;

        OpenAddPopup(anchor, "材料金 · 个", () => row.PieceValue, value => row.Piece = FormatNumber(value));
    }

    private void OpenAddPopup(Button anchor, string title, Func<decimal> getValue, Action<decimal> setValue)
    {
        var amountBox = new TextBox
        {
            Text = "1",
            Width = 120,
            Style = (Style)FindResource("SearchTextBoxStyle"),
            Margin = new Thickness(0, 8, 0, 0),
            VerticalContentAlignment = VerticalAlignment.Center,
        };

        var addButton = new Button
        {
            Content = "＋ 添加",
            Style = (Style)FindResource("PrimaryButtonStyle"),
            Margin = new Thickness(0, 8, 6, 0),
        };

        var subtractButton = new Button
        {
            Content = "－ 减去",
            Style = (Style)FindResource("SecondaryButtonStyle"),
            Margin = new Thickness(0, 8, 0, 0),
        };

        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        buttons.Children.Add(addButton);
        buttons.Children.Add(subtractButton);

        var content = new StackPanel();
        content.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 12,
            Foreground = (Brush)FindResource("TextSecondaryBrush"),
        });
        content.Children.Add(amountBox);
        content.Children.Add(buttons);

        var popup = new Popup
        {
            PlacementTarget = anchor,
            Placement = PlacementMode.Bottom,
            HorizontalOffset = -76,
            VerticalOffset = 6,
            StaysOpen = false,
            AllowsTransparency = true,
            Child = new Border
            {
                Background = (Brush)FindResource("CardBrush"),
                BorderBrush = (Brush)FindResource("CardBorderBrush"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(12),
                Child = content,
            },
        };

        void Apply(int sign)
        {
            var delta = ParseDecimal(amountBox.Text);
            if (delta <= 0)
                return;

            var next = getValue() + sign * delta;
            setValue(next < 0 ? 0 : next);
            popup.IsOpen = false;
        }

        addButton.Click += (_, _) => Apply(1);
        subtractButton.Click += (_, _) => Apply(-1);
        amountBox.KeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter)
            {
                Apply(1);
                args.Handled = true;
            }
        };
        popup.Opened += (_, _) =>
        {
            amountBox.Focus();
            amountBox.SelectAll();
        };

        popup.IsOpen = true;
    }

    private void UpdateAll()
    {
        if (!_initialized)
            return;

        var priceWan = ParseDecimal(GoldPriceInput.Text);
        var taxed = TaxIncludedToggle.IsChecked == true;
        var actualWan = taxed && priceWan > 0 ? priceWan / 0.94m : priceWan;
        ActualPriceText.Text = $"实际需要提供 {FormatWan(actualWan)}w";

        var heller = ParseLong(HellerInput.Text);

        var materialHeller = 0m;
        var materialCount = 0L;
        var materialTypes = 0;
        foreach (var row in MaterialRows)
        {
            materialHeller += row.SubtotalValue;
            materialCount += row.TotalPieces;
            if (row.TotalPieces > 0)
                materialTypes++;
        }

        var box = ParseLong(WujinBoxInput.Text);
        var bag = ParseLong(WujinBagInput.Text);
        var piece = ParseLong(WujinPieceInput.Text);
        var wujinHeller = box * 250_000L + bag * 5_000L + piece * 100L;

        var total = heller + materialHeller + wujinHeller;

        HellerTotalText.Text = heller.ToString("N0");
        MaterialTotalText.Text = materialHeller.ToString("N0");
        MaterialMetaText.Text = $"{materialTypes} 种 · {materialCount} 个";
        WujinTotalText.Text = wujinHeller.ToString("N0");
        WujinMetaText.Text = $"箱 {box} · 袋 {bag} · 个 {piece}";
        TotalText.Text = total.ToString("N0");

        var rmb = actualWan > 0 ? total / (actualWan * 10_000m) : 0;
        RmbText.Text = rmb.ToString("N2");
        PriceSummaryText.Text = $"实供 1 RMB = {FormatWan(actualWan)}w";
    }

    private void LoadState()
    {
        try
        {
            if (!File.Exists(StatePath))
            {
                AddMaterialRow();
                return;
            }

            var state = JsonSerializer.Deserialize<GoldState>(File.ReadAllText(StatePath));
            if (state is null)
            {
                AddMaterialRow();
                return;
            }

            GoldPriceInput.Text = string.IsNullOrWhiteSpace(state.GoldPrice) ? "9.4" : state.GoldPrice;
            TaxIncludedToggle.IsChecked = state.TaxIncluded;
            HellerInput.Text = string.IsNullOrWhiteSpace(state.Heller) ? "0" : state.Heller;
            WujinBoxInput.Text = string.IsNullOrWhiteSpace(state.WujinBox) ? "0" : state.WujinBox;
            WujinBagInput.Text = string.IsNullOrWhiteSpace(state.WujinBag) ? "0" : state.WujinBag;
            WujinPieceInput.Text = string.IsNullOrWhiteSpace(state.WujinPiece) ? "0" : state.WujinPiece;

            if (state.Materials.Count == 0)
            {
                AddMaterialRow();
            }
            else
            {
                foreach (var material in state.Materials)
                    AddMaterialRow(material.Value ?? "800", material.Page ?? "", material.Stack ?? "", material.Piece ?? "");
            }
        }
        catch
        {
            if (MaterialRows.Count == 0)
                AddMaterialRow();
        }
    }

    private void SaveState()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StatePath)!);
            var state = new GoldState
            {
                GoldPrice = GoldPriceInput.Text,
                TaxIncluded = TaxIncludedToggle.IsChecked == true,
                Heller = HellerInput.Text,
                WujinBox = WujinBoxInput.Text,
                WujinBag = WujinBagInput.Text,
                WujinPiece = WujinPieceInput.Text,
                Materials = MaterialRows
                    .Select(row => new MaterialState { Value = row.Value, Page = row.Page, Stack = row.Stack, Piece = row.Piece })
                    .ToList(),
            };
            File.WriteAllText(StatePath, JsonSerializer.Serialize(state));
        }
        catch
        {
            // Persistence is best-effort; the in-memory values still work.
        }
    }

    private static decimal ParseDecimal(string? text) => decimal.TryParse(text, out var value) ? value : 0;

    private static long ParseLong(string? text) => long.TryParse(text, out var value) ? value : 0;

    private static string FormatWan(decimal value) => value.ToString("0.##");

    private static string FormatNumber(decimal value) => value.ToString("0.##");

    private sealed class GoldState
    {
        public string? GoldPrice { get; set; }
        public bool TaxIncluded { get; set; } = true;
        public string? Heller { get; set; }
        public string? WujinBox { get; set; }
        public string? WujinBag { get; set; }
        public string? WujinPiece { get; set; }
        public List<MaterialState> Materials { get; set; } = new();
    }

    private sealed class MaterialState
    {
        public string? Value { get; set; }
        public string? Page { get; set; }
        public string? Stack { get; set; }
        public string? Piece { get; set; }
    }
}
