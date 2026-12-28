using FocusLog.Models;

namespace FocusLog.Services;

public sealed class TimerService : IDisposable
{
    private readonly System.Timers.Timer _timer;
    private int _completedFocusSessions;
    private DateTime? _currentIntervalStartedAt;

    public event Action? StateChanged;
    public event Action<FocusSession>? FocusSessionCompleted;
    public event Action? IntervalFinished;

    public string CurrentMode { get; private set; } = SessionMode.Focus;
    public bool IsRunning { get; private set; }
    public TimeSpan Remaining { get; private set; }
    public TimeSpan CurrentDuration { get; private set; }

    public int FocusMinutes { get; private set; } = 25;
    public int ShortBreakMinutes { get; private set; } = 5;
    public int LongBreakMinutes { get; private set; } = 15;
    public bool AutoStartBreaks { get; private set; }

    public TimerService()
    {
        _timer = new System.Timers.Timer(1000);
        _timer.AutoReset = true;
        _timer.Elapsed += OnTick;
        LoadSettings();
        ResetToCurrentMode();
    }

    public void LoadSettings()
    {
        FocusMinutes = Math.Clamp(Preferences.Get(SettingsKeys.FocusMinutes, 25), 1, 180);
        ShortBreakMinutes = Math.Clamp(Preferences.Get(SettingsKeys.ShortBreakMinutes, 5), 1, 60);
        LongBreakMinutes = Math.Clamp(Preferences.Get(SettingsKeys.LongBreakMinutes, 15), 1, 90);
        AutoStartBreaks = Preferences.Get(SettingsKeys.AutoStartBreaks, false);
    }

    public void ApplySettings(int focusMinutes, int shortBreakMinutes, int longBreakMinutes, bool autoStartBreaks)
    {
        FocusMinutes = Math.Clamp(focusMinutes, 1, 180);
        ShortBreakMinutes = Math.Clamp(shortBreakMinutes, 1, 60);
        LongBreakMinutes = Math.Clamp(longBreakMinutes, 1, 90);
        AutoStartBreaks = autoStartBreaks;

        Preferences.Set(SettingsKeys.FocusMinutes, FocusMinutes);
        Preferences.Set(SettingsKeys.ShortBreakMinutes, ShortBreakMinutes);
        Preferences.Set(SettingsKeys.LongBreakMinutes, LongBreakMinutes);
        Preferences.Set(SettingsKeys.AutoStartBreaks, AutoStartBreaks);

        if (!IsRunning)
        {
            ResetToCurrentMode();
        }

        NotifyStateChanged();
    }

    public void Start()
    {
        if (IsRunning) return;

        if (Remaining <= TimeSpan.Zero)
        {
            ResetToCurrentMode();
        }

        _currentIntervalStartedAt ??= DateTime.Now.Subtract(CurrentDuration - Remaining);
        IsRunning = true;
        _timer.Start();
        NotifyStateChanged();
    }

    public void Pause()
    {
        if (!IsRunning) return;

        IsRunning = false;
        _timer.Stop();
        NotifyStateChanged();
    }

    public void Reset()
    {
        IsRunning = false;
        _timer.Stop();
        _currentIntervalStartedAt = null;
        ResetToCurrentMode();
        NotifyStateChanged();
    }

    public void Skip()
    {
        IsRunning = false;
        _timer.Stop();
        _currentIntervalStartedAt = null;
        AdvanceToNextMode(completedNaturally: false);
        NotifyStateChanged();
        IntervalFinished?.Invoke();
    }

    public void SetMode(string mode)
    {
        if (mode != SessionMode.Focus && mode != SessionMode.ShortBreak && mode != SessionMode.LongBreak)
        {
            return;
        }

        IsRunning = false;
        _timer.Stop();
        _currentIntervalStartedAt = null;
        CurrentMode = mode;
        ResetToCurrentMode();
        NotifyStateChanged();
    }

    private void OnTick(object? sender, System.Timers.ElapsedEventArgs e)
    {
        if (!IsRunning) return;

        var next = Remaining.Subtract(TimeSpan.FromSeconds(1));
        if (next <= TimeSpan.Zero)
        {
            Remaining = TimeSpan.Zero;
            IsRunning = false;
            _timer.Stop();
            HandleIntervalCompleted();
            return;
        }

        Remaining = next;
        NotifyStateChanged();
    }

    private void HandleIntervalCompleted()
    {
        var completedMode = CurrentMode;
        var startedAt = _currentIntervalStartedAt ?? DateTime.Now.Subtract(CurrentDuration);
        var completedAt = DateTime.Now;
        _currentIntervalStartedAt = null;

        if (completedMode == SessionMode.Focus)
        {
            var session = new FocusSession
            {
                SubjectId = 0,
                DurationMinutes = (int)Math.Max(1, Math.Round(CurrentDuration.TotalMinutes)),
                Mode = SessionMode.Focus,
                StartedAt = startedAt,
                CompletedAt = completedAt
            };

            _completedFocusSessions++;
            AdvanceToNextMode(completedNaturally: true);
            NotifyStateChanged();
            FocusSessionCompleted?.Invoke(session);
        }
        else
        {
            AdvanceToNextMode(completedNaturally: true);
            NotifyStateChanged();
        }

        IntervalFinished?.Invoke();

        if (AutoStartBreaks)
        {
            // Auto-start the next interval (whether it's a break or focus depending on transition)
            Start();
        }
    }

    private void AdvanceToNextMode(bool completedNaturally)
    {
        if (CurrentMode == SessionMode.Focus)
        {
            if (completedNaturally && _completedFocusSessions % 4 == 0)
            {
                CurrentMode = SessionMode.LongBreak;
            }
            else
            {
                CurrentMode = SessionMode.ShortBreak;
            }
        }
        else
        {
            CurrentMode = SessionMode.Focus;
        }

        ResetToCurrentMode();
    }

    private void ResetToCurrentMode()
    {
        CurrentDuration = TimeSpan.FromMinutes(GetMinutesForMode(CurrentMode));
        Remaining = CurrentDuration;
    }

    private int GetMinutesForMode(string mode) => mode switch
    {
        SessionMode.Focus => FocusMinutes,
        SessionMode.ShortBreak => ShortBreakMinutes,
        SessionMode.LongBreak => LongBreakMinutes,
        _ => FocusMinutes
    };

    private void NotifyStateChanged()
    {
        StateChanged?.Invoke();
    }

    public void Dispose()
    {
        _timer.Elapsed -= OnTick;
        _timer.Dispose();
    }
}

public static class SettingsKeys
{
    public const string FocusMinutes = "settings.focusMinutes";
    public const string ShortBreakMinutes = "settings.shortBreakMinutes";
    public const string LongBreakMinutes = "settings.longBreakMinutes";
    public const string AutoStartBreaks = "settings.autoStartBreaks";
}
