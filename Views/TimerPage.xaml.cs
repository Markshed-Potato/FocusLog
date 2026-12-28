using System.ComponentModel;
using FocusLog.ViewModels;

namespace FocusLog.Views;

public partial class TimerPage : ContentPage
{
    private const string ProgressAnimationName = "TimerProgress";
    private readonly TimerViewModel _viewModel;
    private readonly CircularTimerDrawable _timerDrawable;
    private readonly CircularTimerDrawable _fullScreenDrawable;
    private bool _isFullScreen;

    public TimerPage(TimerViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;

        _timerDrawable = CreateDrawable(14f);
        _fullScreenDrawable = CreateDrawable(18f);
        TimerRing.Drawable = _timerDrawable;
        FullScreenRing.Drawable = _fullScreenDrawable;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        SyncRingProgress();
        await _viewModel.InitializeAsync();
    }

    protected override void OnDisappearing()
    {
        this.AbortAnimation(ProgressAnimationName);
        if (_isFullScreen)
        {
            SetFullScreen(false);
        }

        base.OnDisappearing();
    }

    protected override bool OnBackButtonPressed()
    {
        if (_isFullScreen)
        {
            SetFullScreen(false);
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private void OnToggleFullScreenTapped(object? sender, TappedEventArgs e)
    {
        SetFullScreen(!_isFullScreen);
    }

    private void OnExitFullScreenClicked(object? sender, EventArgs e)
    {
        SetFullScreen(false);
    }

    private void SetFullScreen(bool enabled)
    {
        if (_isFullScreen == enabled)
        {
            return;
        }

        _isFullScreen = enabled;

        if (enabled)
        {
            _fullScreenDrawable.Progress = _timerDrawable.Progress;
            StandardLayout.IsVisible = false;
            FullScreenOverlay.IsVisible = true;
            Shell.SetNavBarIsVisible(this, false);
            Shell.SetTabBarIsVisible(this, false);
            UpdateFullScreenLayout();
        }
        else
        {
            FullScreenOverlay.IsVisible = false;
            StandardLayout.IsVisible = true;
            Shell.SetNavBarIsVisible(this, DefaultNavBarVisible);
            Shell.SetTabBarIsVisible(this, true);
        }
    }

    private static bool DefaultNavBarVisible => DeviceInfo.Platform != DevicePlatform.WinUI;

    private void OnFullScreenOverlaySizeChanged(object? sender, EventArgs e)
    {
        UpdateFullScreenLayout();
    }

    private void UpdateFullScreenLayout()
    {
        if (!_isFullScreen)
        {
            return;
        }

        var width = FullScreenOverlay.Width;
        var height = FullScreenOverlay.Height;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var horizontalPadding = DeviceInfo.Idiom == DeviceIdiom.Phone ? 32d : 48d;
        const double reservedForControls = 180d;
        var size = Math.Clamp(
            Math.Min(width - horizontalPadding, height - reservedForControls),
            180d,
            560d);

        FullScreenRingHost.WidthRequest = size;
        FullScreenRingHost.HeightRequest = size;
        FullScreenReadout.WidthRequest = Math.Max(140d, size * 0.72d);
        FullScreenCountdownLabel.FontSize = Math.Round(Math.Clamp(size * 0.22d, 44d, 112d));
        FullScreenSubjectLabel.FontSize = Math.Round(Math.Clamp(size * 0.05d, 13d, 20d));

        _fullScreenDrawable.StrokeThickness = (float)Math.Clamp(size * 0.042d, 12d, 24d);
        FullScreenRing.Invalidate();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(TimerViewModel.Progress))
        {
            return;
        }

        var target = Math.Clamp(_viewModel.Progress, 0d, 1d);
        this.AbortAnimation(ProgressAnimationName);

        var animation = new Animation(
            ApplyProgress,
            _timerDrawable.Progress,
            target,
            Easing.CubicInOut);

        animation.Commit(this, ProgressAnimationName, 16, 420);
    }

    private void ApplyProgress(double value)
    {
        _timerDrawable.Progress = value;
        _fullScreenDrawable.Progress = value;
        TimerRing.Invalidate();
        FullScreenRing.Invalidate();
    }

    private void SyncRingProgress()
    {
        var progress = Math.Clamp(_viewModel.Progress, 0d, 1d);
        _timerDrawable.Progress = progress;
        _fullScreenDrawable.Progress = progress;
        TimerRing.Invalidate();
        FullScreenRing.Invalidate();
    }

    private static CircularTimerDrawable CreateDrawable(float strokeThickness)
    {
        return new CircularTimerDrawable
        {
            TrackColor = GetResourceColor("TimerRingTrack"),
            TrackAccentColor = GetResourceColor("TimerRingAccent"),
            ProgressColor = GetResourceColor("Primary"),
            StrokeThickness = strokeThickness
        };
    }

    private static Color GetResourceColor(string key)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Color color)
        {
            return color;
        }

        return Colors.Transparent;
    }
}
