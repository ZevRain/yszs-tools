using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace YszsTools.Views;

public partial class CalculatorWindow : Window
{
    private decimal? _accumulator;
    private char? _pendingOp;
    private string _current = "0";
    private bool _fresh = true;

    public CalculatorWindow()
    {
        InitializeComponent();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Digit_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string digit })
            return;

        if (_fresh)
        {
            _current = digit;
            _fresh = false;
        }
        else if (_current == "0")
        {
            _current = digit;
        }
        else if (_current == "-0")
        {
            _current = "-" + digit;
        }
        else if (_current.Count(char.IsDigit) < 15)
        {
            _current += digit;
        }

        DisplayText.Text = _current;
    }

    private void Dot_Click(object sender, RoutedEventArgs e)
    {
        if (_fresh)
        {
            _current = "0.";
            _fresh = false;
        }
        else if (!_current.Contains('.'))
        {
            _current += ".";
        }

        DisplayText.Text = _current;
    }

    private void Operator_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string symbol } || symbol.Length == 0)
            return;

        var op = symbol[0];
        var value = ParseCurrent();

        if (_pendingOp is not null && _accumulator is not null)
        {
            if (!_fresh)
            {
                if (!TryCompute(_accumulator.Value, value, _pendingOp.Value, out var result))
                    return;
                _accumulator = result;
            }
        }
        else
        {
            _accumulator = value;
        }

        _pendingOp = op;
        _fresh = true;
        _current = Format(_accumulator ?? value);
        DisplayText.Text = _current;
        ExpressionText.Text = $"{_current} {Symbol(op)}";
    }

    private void Equals_Click(object sender, RoutedEventArgs e)
    {
        if (_pendingOp is null || _accumulator is null)
            return;

        var value = ParseCurrent();
        var left = _accumulator.Value;
        var op = _pendingOp.Value;
        if (!TryCompute(left, value, op, out var result))
            return;

        ExpressionText.Text = $"{Format(left)} {Symbol(op)} {Format(value)} =";
        _current = Format(result);
        DisplayText.Text = _current;
        _accumulator = null;
        _pendingOp = null;
        _fresh = true;
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        _accumulator = null;
        _pendingOp = null;
        _current = "0";
        _fresh = true;
        ExpressionText.Text = string.Empty;
        DisplayText.Text = _current;
    }

    private void Backspace_Click(object sender, RoutedEventArgs e)
    {
        if (_fresh)
            return;

        _current = _current.Length > 1 ? _current[..^1] : "0";
        if (_current is "" or "-")
            _current = "0";

        DisplayText.Text = _current;
    }

    private bool TryCompute(decimal left, decimal right, char op, out decimal result)
    {
        switch (op)
        {
            case '+':
                result = left + right;
                return true;
            case '-':
                result = left - right;
                return true;
            case '×':
                result = left * right;
                return true;
            case '÷':
                if (right == 0)
                {
                    result = 0;
                    ResetWithMessage("不能除以 0");
                    return false;
                }

                result = left / right;
                return true;
            default:
                result = right;
                return true;
        }
    }

    private void ResetWithMessage(string message)
    {
        _accumulator = null;
        _pendingOp = null;
        _current = "0";
        _fresh = true;
        DisplayText.Text = _current;
        ExpressionText.Text = message;
    }

    private decimal ParseCurrent()
    {
        return decimal.TryParse(_current, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : 0;
    }

    private static string Format(decimal value) => value.ToString("0.##########", CultureInfo.InvariantCulture);

    private static string Symbol(char op) => op switch
    {
        '-' => "−",
        _ => op.ToString(),
    };
}
