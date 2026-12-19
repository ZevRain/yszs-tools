namespace YszsTools.Models;

public sealed class BlockHitResult
{
    public int Hit { get; init; }

    public long DiffMs { get; init; }

    public bool Success { get; init; }

    public string HitLabel => $"第{Hit}击";

    public string ResultText => Success
        ? $"完美格挡，误差 {Math.Abs(DiffMs)} ms"
        : DiffMs < 0
            ? $"按早了 {Math.Abs(DiffMs)} ms"
            : $"按晚了 {DiffMs} ms";

    public string ErrorText => $"{Math.Abs(DiffMs)} ms";

    public double BarWidth => Math.Min(150, Math.Abs(DiffMs) * 0.75);
}
