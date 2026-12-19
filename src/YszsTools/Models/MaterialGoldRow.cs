using System.ComponentModel;

namespace YszsTools.Models;

public sealed class MaterialGoldRow : INotifyPropertyChanged
{
    private string _value = "800";
    private string _page = string.Empty;
    private string _stack = string.Empty;
    private string _piece = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Value
    {
        get => _value;
        set
        {
            _value = value;
            OnChanged(nameof(Value));
            OnChanged(nameof(Subtotal));
        }
    }

    public string Page
    {
        get => _page;
        set
        {
            _page = value;
            OnChanged(nameof(Page));
            OnChanged(nameof(PiecesText));
            OnChanged(nameof(Subtotal));
        }
    }

    public string Stack
    {
        get => _stack;
        set
        {
            _stack = value;
            OnChanged(nameof(Stack));
            OnChanged(nameof(PiecesText));
            OnChanged(nameof(Subtotal));
        }
    }

    public string Piece
    {
        get => _piece;
        set
        {
            _piece = value;
            OnChanged(nameof(Piece));
            OnChanged(nameof(PiecesText));
            OnChanged(nameof(Subtotal));
        }
    }

    public string Subtotal => SubtotalValue.ToString("N0");

    public string PiecesText => $"共 {TotalPieces} 个";

    public decimal SubtotalValue => ValueDecimal * TotalPieces;

    public decimal ValueDecimal => decimal.TryParse(_value, out var value) ? value : 0;

    public long TotalPieces => PageValue * 2_304L + StackValue * 64L + PieceValue;

    public long PageValue => long.TryParse(_page, out var value) ? value : 0;

    public long StackValue => long.TryParse(_stack, out var value) ? value : 0;

    public long PieceValue => long.TryParse(_piece, out var value) ? value : 0;

    private void OnChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
