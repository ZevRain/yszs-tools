using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Navigation;
using System.Windows.Threading;
using YszsTools.Models;

namespace YszsTools.Views;

public partial class BlockTrainingView : UserControl
{
    private static readonly long[] Delays = [2000, 500, 700, 500, 700, 1300];
    private static readonly Lazy<byte[]> SuccessBeep = new(CreateSuccessBeep);

    private readonly DispatcherTimer _markerTimer = new() { Interval = TimeSpan.FromMilliseconds(10) };
    private readonly DispatcherTimer _hitEndTimer = new();
    private readonly DispatcherTimer _titleHideTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly Stopwatch _hitClock = new();
    private readonly ObservableCollection<BlockHitResult> _results = new();

    private Window? _hostWindow;
    private Key _blockKey = Key.LeftAlt;
    private int _holdTime = 75;
    private bool _waitingKey;
    private bool _running;
    private bool _hitRecorded;
    private bool _videoReady;
    private int _currentHit;
    private long _hitDuration;

    public BlockTrainingView()
    {
        InitializeComponent();
        ResultsList.ItemsSource = _results;
        _markerTimer.Tick += OnMarkerTick;
        _hitEndTimer.Tick += OnHitEndTick;
        _titleHideTimer.Tick += OnTitleHideTick;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        UpdateKeyDisplay("Alt");
        UpdateMarker(0);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _hostWindow = Window.GetWindow(this);
        if (_hostWindow is not null)
            _hostWindow.PreviewKeyDown += HostWindow_PreviewKeyDown;

        LoadVideo();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_hostWindow is not null)
            _hostWindow.PreviewKeyDown -= HostWindow_PreviewKeyDown;

        _running = false;
        StopTimers();
        try
        {
            if (_videoReady)
                TrainVideo.Pause();
        }
        catch
        {
        }
    }

    private void LoadVideo()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Assets", "Video", "demo.mp4");
            if (!File.Exists(path))
            {
                _videoReady = false;
                TrainVideo.Visibility = Visibility.Collapsed;
                VideoTip.Text = "未找到视频文件\n请确认 demo.mp4 已放入 Assets/Video";
                VideoTip.Visibility = Visibility.Visible;
                return;
            }

            VideoTip.Text = "视频加载中…";
            VideoTip.Visibility = Visibility.Visible;
            TrainVideo.Source = new Uri(path);
            TrainVideo.Play();
        }
        catch
        {
            _videoReady = false;
            TrainVideo.Visibility = Visibility.Collapsed;
            VideoTip.Text = "视频加载失败";
            VideoTip.Visibility = Visibility.Visible;
        }
    }

    private void TrainVideo_MediaOpened(object sender, RoutedEventArgs e)
    {
        _videoReady = true;
        TrainVideo.Visibility = Visibility.Visible;
        VideoTip.Visibility = Visibility.Collapsed;

        if (!_running)
        {
            try
            {
                TrainVideo.Pause();
                TrainVideo.Position = TimeSpan.Zero;
            }
            catch
            {
            }
        }
    }

    private void TrainVideo_MediaFailed(object sender, ExceptionRoutedEventArgs e)
    {
        _videoReady = false;
        TrainVideo.Visibility = Visibility.Collapsed;
        VideoTip.Text = "视频加载失败\n请确认 demo.mp4 格式受支持";
        VideoTip.Visibility = Visibility.Visible;
    }

    private void BindKey_Click(object sender, RoutedEventArgs e)
    {
        _waitingKey = true;
        StatusText.Text = "请按下你想要设置的格挡按键";
    }

    private void VideoResizeThumb_DragDelta(object sender, DragDeltaEventArgs e)
    {
        var maxWidth = Math.Max(260, RootGrid.ActualWidth - 16 - 360);
        var maxHeight = Math.Max(150, RootGrid.ActualHeight - 430);

        VideoCard.Width = Math.Clamp(VideoCard.Width + e.HorizontalChange, 260, maxWidth);
        VideoArea.Height = Math.Clamp(VideoArea.Height + e.VerticalChange, 150, maxHeight);
    }

    private void RootGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!IsLoaded || VideoCard is null || VideoArea is null)
            return;

        var maxWidth = Math.Max(260, RootGrid.ActualWidth - 16 - 360);
        var maxHeight = Math.Max(150, RootGrid.ActualHeight - 430);

        if (VideoCard.Width > maxWidth)
            VideoCard.Width = maxWidth;
        if (VideoArea.Height > maxHeight)
            VideoArea.Height = maxHeight;
    }

    private void Attribution_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = e.Uri.AbsoluteUri,
                UseShellExecute = true,
            });
            e.Handled = true;
        }
        catch
        {
        }
    }

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        StartRound();
    }

    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        StopAll();
    }

    private void HostWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        key = NormalizeKey(key);

        if (_waitingKey)
        {
            e.Handled = true;
            _blockKey = key;
            UpdateKeyDisplay(KeyDisplayName(key));
            _waitingKey = false;
            StatusText.Text = $"按键绑定成功：{KeyDisplayName(key)}";
            return;
        }

        if (!_running || key != _blockKey)
            return;

        e.Handled = true;
        if (_hitRecorded)
            return;

        var elapsed = _hitClock.ElapsedMilliseconds;
        var diff = elapsed - _hitDuration;
        var success = Math.Abs(diff) <= _holdTime;
        var percent = _hitDuration > 0
            ? Math.Min(100.0, elapsed / (double)_hitDuration * 100.0)
            : 100.0;

        if (success)
            PlayBeep();

        AddImprint(success, percent);
        AddResult(diff, success);
        _hitRecorded = true;
    }

    private void StartRound()
    {
        StopAll();

        if (int.TryParse(HoldMsBox.Text.Trim(), out var hold) && hold >= 0 && hold <= 1000)
        {
            _holdTime = hold;
        }
        else
        {
            _holdTime = 75;
            HoldMsBox.Text = "75";
        }

        _currentHit = 0;
        _results.Clear();
        EmptyResultsHint.Visibility = Visibility.Visible;
        SummaryBox.Visibility = Visibility.Collapsed;
        SummaryText.Text = string.Empty;
        ResultsScroll.ScrollToTop();

        if (TrainVideo.Source is not null)
        {
            try
            {
                TrainVideo.Position = TimeSpan.Zero;
                TrainVideo.Play();
            }
            catch
            {
            }
        }

        ShowTitleOverlay();

        _running = true;
        StartSingleHit();
    }

    private void StartSingleHit()
    {
        _hitDuration = Delays[_currentHit];
        _hitRecorded = false;
        _hitClock.Restart();

        StatusText.Text = $"准备第 {_currentHit + 1} 击，等待攻击";
        UpdateMarker(0);

        _markerTimer.Stop();
        _markerTimer.Start();

        _hitEndTimer.Stop();
        _hitEndTimer.Interval = TimeSpan.FromMilliseconds(_hitDuration + _holdTime);
        _hitEndTimer.Start();
    }

    private void OnMarkerTick(object? sender, EventArgs e)
    {
        if (!_running)
            return;

        var elapsed = _hitClock.ElapsedMilliseconds;
        var percent = _hitDuration > 0
            ? Math.Min(100.0, elapsed / (double)_hitDuration * 100.0)
            : 100.0;
        UpdateMarker(percent);
    }

    private void OnHitEndTick(object? sender, EventArgs e)
    {
        _hitEndTimer.Stop();
        if (!_running)
            return;

        if (!_hitRecorded)
        {
            var diff = _hitClock.ElapsedMilliseconds - _hitDuration;
            AddImprint(false, 100);
            AddResult(diff, false);
        }

        NextHit();
    }

    private void NextHit()
    {
        _markerTimer.Stop();
        _hitEndTimer.Stop();

        _currentHit++;
        if (_currentHit >= Delays.Length)
        {
            _running = false;
            _hitClock.Stop();
            if (_videoReady)
            {
                try
                {
                    TrainVideo.Pause();
                }
                catch
                {
                }
            }

            ShowSummary();
            StatusText.Text = "一轮 6 连击训练完成";
            return;
        }

        StartSingleHit();
    }

    private void StopAll()
    {
        _running = false;
        _waitingKey = false;
        StopTimers();

        if (_videoReady)
        {
            try
            {
                TrainVideo.Pause();
            }
            catch
            {
            }
        }

        HideTitleOverlay();
        UpdateMarker(0);
        ClearImprints();
        StatusText.Text = "训练结束，准备就绪";
    }

    private void AddResult(long diff, bool success)
    {
        _results.Add(new BlockHitResult
        {
            Hit = _currentHit + 1,
            DiffMs = diff,
            Success = success,
        });

        EmptyResultsHint.Visibility = Visibility.Collapsed;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => ResultsScroll.ScrollToEnd()));
    }

    private void ShowSummary()
    {
        var total = _results.Count;
        if (total == 0)
            return;

        var successCount = _results.Count(result => result.Success);
        var rate = successCount * 100.0 / total;
        var avgError = _results.Average(result => Math.Abs(result.DiffMs));

        SummaryText.Text = $"训练总结：一共 {total} 击  |  成功：{successCount} 击  |  成功率：{rate:0.0}%  |  平均误差：{avgError:0.0} ms";
        SummaryBox.Visibility = Visibility.Visible;
    }

    private void AddImprint(bool success, double percent)
    {
        var clamped = Math.Clamp(percent, 0, 100);
        var x = Math.Max(0, TimelineGrid.ActualWidth - 6) * clamped / 100.0;
        var imprint = new Border
        {
            Width = 6,
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = (Brush)FindResource(success ? "SuccessBrush" : "DangerBrush"),
            RenderTransform = new TranslateTransform(x, 0),
            Tag = clamped,
            IsHitTestVisible = false,
        };
        ImprintLayer.Children.Add(imprint);
    }

    private void ClearImprints()
    {
        ImprintLayer.Children.Clear();
    }

    private void UpdateMarker(double percent)
    {
        var trackWidth = Math.Max(0, TimelineGrid.ActualWidth - MarkerWhite.Width);
        MarkerTransform.X = trackWidth * Math.Clamp(percent, 0, 100) / 100.0;
    }

    private void TimelineGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var percent = _running && _hitDuration > 0
            ? Math.Min(100.0, _hitClock.ElapsedMilliseconds / (double)_hitDuration * 100.0)
            : 0;
        UpdateMarker(percent);

        foreach (var child in ImprintLayer.Children.OfType<Border>())
        {
            if (child.Tag is double p && child.RenderTransform is TranslateTransform transform)
                transform.X = Math.Max(0, TimelineGrid.ActualWidth - 6) * Math.Clamp(p, 0, 100) / 100.0;
        }
    }

    private void ShowTitleOverlay()
    {
        TitleOverlay.Visibility = Visibility.Visible;
        TitleOverlay.Opacity = 0;

        var scale = new ScaleTransform(0.9, 0.9);
        TitleOverlay.RenderTransformOrigin = new Point(0.5, 0.5);
        TitleOverlay.RenderTransform = scale;

        var opacity = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(3) };
        opacity.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        opacity.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(480))));
        opacity.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2490))));
        opacity.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(3))));

        var scaleAnimation = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(3) };
        scaleAnimation.KeyFrames.Add(new EasingDoubleKeyFrame(0.9, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        scaleAnimation.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(480))));
        scaleAnimation.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2490))));
        scaleAnimation.KeyFrames.Add(new EasingDoubleKeyFrame(1.05, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(3))));

        TitleOverlay.BeginAnimation(OpacityProperty, opacity);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnimation);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnimation);

        _titleHideTimer.Stop();
        _titleHideTimer.Start();
    }

    private void OnTitleHideTick(object? sender, EventArgs e)
    {
        _titleHideTimer.Stop();
        TitleOverlay.Visibility = Visibility.Collapsed;
        TitleOverlay.Opacity = 0;
    }

    private void HideTitleOverlay()
    {
        _titleHideTimer.Stop();
        TitleOverlay.BeginAnimation(OpacityProperty, null);
        TitleOverlay.Visibility = Visibility.Collapsed;
        TitleOverlay.Opacity = 0;
    }

    private void StopTimers()
    {
        _markerTimer.Stop();
        _hitEndTimer.Stop();
        _titleHideTimer.Stop();
        _hitClock.Stop();
    }

    private void UpdateKeyDisplay(string name)
    {
        KeyBox.Text = name;
    }

    private static Key NormalizeKey(Key key)
    {
        return key switch
        {
            Key.RightAlt => Key.LeftAlt,
            Key.RightCtrl => Key.LeftCtrl,
            Key.RightShift => Key.LeftShift,
            _ => key,
        };
    }

    private static string KeyDisplayName(Key key)
    {
        return key switch
        {
            Key.LeftAlt => "Alt",
            Key.LeftCtrl => "Ctrl",
            Key.LeftShift => "Shift",
            Key.Space => "Space",
            Key.Enter => "Enter",
            _ => key.ToString(),
        };
    }

    private static void PlayBeep()
    {
        try
        {
            PlaySound(SuccessBeep.Value, IntPtr.Zero, 0x0001 | 0x0002 | 0x0004);
        }
        catch
        {
        }
    }

    private static byte[] CreateSuccessBeep()
    {
        const int sampleRate = 44100;
        const double duration = 0.1;
        const double frequency = 600;
        var sampleCount = (int)(sampleRate * duration);
        var dataSize = sampleCount * 2;
        var wav = new byte[44 + dataSize];

        using (var stream = new MemoryStream(wav))
        using (var writer = new BinaryWriter(stream))
        {
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataSize);
            writer.Write(Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(sampleRate);
            writer.Write(sampleRate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(dataSize);

            for (var i = 0; i < sampleCount; i++)
            {
                var time = i / (double)sampleRate;
                var envelope = 0.15 * (1.0 - i / (double)sampleCount);
                var sample = Math.Sin(2 * Math.PI * frequency * time) >= 0 ? envelope : -envelope;
                writer.Write((short)(sample * short.MaxValue));
            }
        }

        return wav;
    }

    [DllImport("winmm.dll")]
    private static extern bool PlaySound(byte[] sound, IntPtr module, uint flags);
}
