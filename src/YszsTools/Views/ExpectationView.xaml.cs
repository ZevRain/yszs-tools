using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using YszsTools.Models;
using YszsTools.Services;

namespace YszsTools.Views;

public partial class ExpectationView : UserControl
{
    public ObservableCollection<ExpectationRecord> Records { get; } = new();

    public ExpectationView()
    {
        InitializeComponent();
        SavedList.ItemsSource = Records;
        LoadRecords();
    }

    private void Calculate_Click(object sender, RoutedEventArgs e)
    {
        CalculateExpectation();
    }

    private void MainInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.OriginalSource is not TextBox || e.Key != Key.Enter)
            return;

        CalculateExpectation();
        e.Handled = true;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        CalculateExpectation();
        var result = ResultText.Text;

        if (result == "0.00")
        {
            var confirmation = MessageBox.Show(
                Window.GetWindow(this),
                "当前结果为 0，是否确认保存？",
                "确认保存",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmation != MessageBoxResult.Yes)
                return;
        }

        var record = new ExpectationRecord
        {
            PhysicPanel = PhysicPanelInput.Text,
            CritRate = CritRateInput.Text,
            CritDmg = CritDmgInput.Text,
            PveDmg = PveDmgInput.Text,
            CopyDmg = CopyDmgInput.Text,
            IsChangka = ChangkaSwitch.IsChecked == true,
            IsNurseWind = NurseWindSwitch.IsChecked == true,
            IsNurse3Fire = Nurse3FireSwitch.IsChecked == true,
            NurseMagic = NurseMagicInput.Text,
            IsNurseUlt = NurseUltSwitch.IsChecked == true,
            NurseUltBuff = NurseUltBuffInput.Text,
            IsDefaultBuff = DefaultBuffSwitch.IsChecked == true,
            DamageUp = DamageUpInput.Text,
            Result = result,
            Remark = string.Empty,
        };

        record.PropertyChanged += Record_PropertyChanged;
        Records.Add(record);
        RefreshRecordIndexes();
        SaveRecords();

        MessageBox.Show(
            Window.GetWindow(this),
            "数据保存成功！",
            "保存成功",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void DeleteRecord_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: ExpectationRecord record })
            return;

        record.PropertyChanged -= Record_PropertyChanged;
        Records.Remove(record);
        RefreshRecordIndexes();
        SaveRecords();
        ResetComparison();
    }

    private void Compare_Click(object sender, RoutedEventArgs e)
    {
        CalculateDifference();
    }

    private void CompareInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        CalculateDifference();
        e.Handled = true;
    }

    private void PercentInput_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is not TextBox input || string.IsNullOrWhiteSpace(input.Text))
            return;

        if (!ExpectationCalculator.TryParseNumber(input.Text, out var value))
            return;

        input.Text = Math.Round(value, 2, MidpointRounding.AwayFromZero)
            .ToString("0.00", CultureInfo.InvariantCulture);
    }

    private string CalculateExpectation()
    {
        var input = new ExpectationInput(
            PhysicPanelInput.Text,
            CritRateInput.Text,
            CritDmgInput.Text,
            PveDmgInput.Text,
            CopyDmgInput.Text,
            ChangkaSwitch.IsChecked == true,
            NurseWindSwitch.IsChecked == true,
            Nurse3FireSwitch.IsChecked == true,
            NurseMagicInput.Text,
            NurseUltSwitch.IsChecked == true,
            NurseUltBuffInput.Text,
            DefaultBuffSwitch.IsChecked == true,
            DamageUpInput.Text);

        var result = ExpectationCalculator.FormatResult(ExpectationCalculator.Calculate(input));
        ResultText.Text = result;
        return result;
    }

    private void CalculateDifference()
    {
        if (!TryParsePositiveInteger(CompareFirstInput.Text, out var first) ||
            !TryParsePositiveInteger(CompareSecondInput.Text, out var second))
        {
            SetCompareMessage("请输入有效的序号（正整数）", "DangerBrush");
            return;
        }

        if (first > Records.Count || second > Records.Count)
        {
            SetCompareMessage($"序号超出范围（当前仅保存 {Records.Count} 组数据）", "DangerBrush");
            return;
        }

        if (first == second)
        {
            SetCompareMessage("请输入不同的序号进行对比", "DangerBrush");
            return;
        }

        var firstRecord = Records[first - 1];
        var secondRecord = Records[second - 1];

        if (!ExpectationCalculator.TryParseNumber(firstRecord.Result, out var firstValue) ||
            !ExpectationCalculator.TryParseNumber(secondRecord.Result, out var secondValue))
        {
            SetCompareMessage("保存的数据无效，无法计算差异百分比", "DangerBrush");
            return;
        }

        if (firstValue == 0m || secondValue == 0m)
        {
            SetCompareMessage("结果为 0 时无法计算差异百分比", "DangerBrush");
            return;
        }

        var maximum = Math.Max(firstValue, secondValue);
        var minimum = Math.Min(firstValue, secondValue);
        var difference = (maximum / minimum - 1m) * 100m;

        SetCompareMessage(
            $"{first}号（{firstRecord.Result}）与{second}号（{secondRecord.Result}）的差异：{difference.ToString("0.00", CultureInfo.InvariantCulture)}%",
            "TextPrimaryBrush");
    }

    private void LoadRecords()
    {
        foreach (var record in ExpectationStore.Load())
        {
            record.PropertyChanged += Record_PropertyChanged;
            Records.Add(record);
        }

        RefreshRecordIndexes();
    }

    private void Record_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ExpectationRecord.Remark))
            SaveRecords();
    }

    private void RefreshRecordIndexes()
    {
        for (var i = 0; i < Records.Count; i++)
            Records[i].Index = i + 1;

        CountText.Text = $"{Records.Count} 组";
        EmptyState.Visibility = Records.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SaveRecords()
    {
        ExpectationStore.Save(Records);
    }

    private void ResetComparison()
    {
        CompareFirstInput.Text = string.Empty;
        CompareSecondInput.Text = string.Empty;
        SetCompareMessage("请输入序号并点击计算按钮", "TextTertiaryBrush");
    }

    private void SetCompareMessage(string message, string brushResourceKey)
    {
        CompareResult.Text = message;
        CompareResult.SetResourceReference(TextBlock.ForegroundProperty, brushResourceKey);
    }

    private static bool TryParsePositiveInteger(string? text, out int value) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) && value > 0;
}
