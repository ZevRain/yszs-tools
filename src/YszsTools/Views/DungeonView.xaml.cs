using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace YszsTools.Views;

public partial class DungeonView : UserControl
{
    private static readonly string[] Directions = ["Left", "Up", "Down", "Right"];
    private const int TotalTrials = 10;

    private readonly Random _random = new();
    private readonly DispatcherTimer _timer = new();

    private int _trial;
    private int _correct;
    private int _streak;
    private int _bestStreak;
    private string _current = "Left";
    private bool _running;

    public DungeonView()
    {
        InitializeComponent();
        _timer.Tick += OnTimerTick;
    }

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        _running = true;
        _trial = 0;
        _correct = 0;
        _streak = 0;
        _bestStreak = 0;
        StartButton.IsEnabled = false;
        ShowFeedback(string.Empty, null);
        PromptGlyph.Foreground = (Brush)FindResource("AccentBrush");
        UpdateStats();
        NextTrial();
    }

    private void Direction_Click(object sender, RoutedEventArgs e)
    {
        if (!_running)
            return;

        _timer.Stop();
        var tag = (sender as FrameworkElement)?.Tag as string;
        if (tag == _current)
        {
            _correct++;
            _streak++;
            _bestStreak = Math.Max(_bestStreak, _streak);
            ShowFeedback("正确", true);
        }
        else
        {
            _streak = 0;
            ShowFeedback("失误", false);
        }

        UpdateStats();
        NextTrial();
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (!_running)
            return;

        _timer.Stop();
        _streak = 0;
        ShowFeedback("超时", false);
        UpdateStats();
        NextTrial();
    }

    private void NextTrial()
    {
        if (_trial >= TotalTrials)
        {
            Finish();
            return;
        }

        _trial++;
        _current = Directions[_random.Next(Directions.Length)];
        PromptGlyph.Text = Glyph(_current);
        PromptGlyph.Foreground = (Brush)FindResource("AccentBrush");
        AnimatePrompt();
        UpdateStats();
        _timer.Interval = TimeSpan.FromMilliseconds(1500);
        _timer.Start();
    }

    private void Finish()
    {
        _running = false;
        _timer.Stop();
        PromptGlyph.Text = "✓";
        PromptGlyph.Foreground = (Brush)FindResource("SuccessBrush");
        ShowFeedback($"完成 {TotalTrials} 轮 · 正确 {_correct} · 最高连击 {_bestStreak}", null);
        StartButton.IsEnabled = true;
    }

    private void UpdateStats()
    {
        ScoreText.Text = _correct.ToString();
        StreakText.Text = _streak.ToString();
        ProgressText.Text = $"{_trial} / {TotalTrials}";
    }

    private void ShowFeedback(string text, bool? good)
    {
        FeedbackText.Text = text;
        FeedbackText.Foreground = good switch
        {
            true => (Brush)FindResource("SuccessBrush"),
            false => (Brush)FindResource("DangerBrush"),
            _ => (Brush)FindResource("TextSecondaryBrush"),
        };
    }

    private void AnimatePrompt()
    {
        var scale = new ScaleTransform(0.9, 0.9);
        PromptGlyph.RenderTransformOrigin = new Point(0.5, 0.5);
        PromptGlyph.RenderTransform = scale;

        var pop = new DoubleAnimation(0.9, 1, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
        };

        scale.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, pop);
    }

    private static string Glyph(string direction)
    {
        return direction switch
        {
            "Left" => "←",
            "Up" => "↑",
            "Down" => "↓",
            _ => "→",
        };
    }
}
