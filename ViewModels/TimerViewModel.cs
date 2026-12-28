using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FocusLog.Models;
using FocusLog.Services;

namespace FocusLog.ViewModels;

public partial class TimerViewModel : ObservableObject
{
    private readonly TimerService _timerService;
    private readonly DatabaseService _databaseService;
    private bool _isInitialized;

    public ObservableCollection<Subject> Subjects { get; } = new();

    [ObservableProperty]
    private Subject? _selectedSubject;

    [ObservableProperty]
    private string _remainingText = "25:00";

    [ObservableProperty]
    private string _currentModeDisplay = "Focus";

    [ObservableProperty]
    private bool _isRunning;

    [ObservableProperty]
    private double _progress;

    [ObservableProperty]
    private string _statusMessage = "Ready to focus.";

    [ObservableProperty]
    private string _sessionNote = string.Empty;

    [ObservableProperty]
    private bool _isFocusMode = true;

    [ObservableProperty]
    private bool _isShortBreakMode;

    [ObservableProperty]
    private bool _isLongBreakMode;

    public TimerViewModel(TimerService timerService, DatabaseService databaseService)
    {
        _timerService = timerService;
        _databaseService = databaseService;

        _timerService.StateChanged += OnTimerStateChanged;
        _timerService.FocusSessionCompleted += OnFocusSessionCompleted;
        SyncFromService();
    }

    public async Task InitializeAsync()
    {
        if (_isInitialized)
        {
            await LoadSubjectsAsync();
            return;
        }

        await _databaseService.InitializeAsync();
        await LoadSubjectsAsync();
        _isInitialized = true;
        SyncFromService();
    }

    [RelayCommand]
    public async Task LoadSubjectsAsync()
    {
        var subjects = await _databaseService.GetSubjectsAsync(includeArchived: false);
        var previouslySelectedId = SelectedSubject?.Id;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            Subjects.Clear();
            foreach (var subject in subjects)
            {
                Subjects.Add(subject);
            }

            if (previouslySelectedId.HasValue)
            {
                SelectedSubject = Subjects.FirstOrDefault(s => s.Id == previouslySelectedId.Value);
            }

            if (SelectedSubject == null && Subjects.Count > 0)
            {
                SelectedSubject = Subjects[0];
            }
        });
    }

    [RelayCommand]
    private async Task ToggleTimerAsync()
    {
        if (_timerService.IsRunning)
        {
            _timerService.Pause();
            StatusMessage = "Paused.";
            return;
        }

        if (_timerService.CurrentMode == SessionMode.Focus && SelectedSubject == null)
        {
            await Shell.Current.DisplayAlertAsync("Subject required", "Create and select a subject before starting a focus session.", "OK");
            return;
        }

        _timerService.Start();
        StatusMessage = _timerService.CurrentMode == SessionMode.Focus
            ? "Focus session in progress."
            : "Break in progress.";
    }

    [RelayCommand]
    private void ResetTimer()
    {
        _timerService.Reset();
        StatusMessage = "Timer reset.";
    }

    [RelayCommand]
    private void SkipTimer()
    {
        _timerService.Skip();
        StatusMessage = "Skipped to the next interval.";
    }

    [RelayCommand]
    private void SetMode(string mode)
    {
        _timerService.SetMode(mode);
        StatusMessage = mode switch
        {
            SessionMode.Focus => "Focus mode ready.",
            SessionMode.ShortBreak => "Short break ready.",
            SessionMode.LongBreak => "Long break ready.",
            _ => "Ready."
        };
    }

    private void OnTimerStateChanged()
    {
        MainThread.BeginInvokeOnMainThread(SyncFromService);
    }

    private void OnFocusSessionCompleted(FocusSession session)
    {
        MainThread.BeginInvokeOnMainThread(async () => await HandleFocusSessionCompletedAsync(session));
    }

    private async Task HandleFocusSessionCompletedAsync(FocusSession session)
    {
        try
        {
            if (SelectedSubject == null)
            {
                StatusMessage = "Focus session completed, but no subject was selected so it was not saved.";
                return;
            }

            string? note = await Shell.Current.DisplayPromptAsync(
                "Session complete",
                "Add an optional note for this session.",
                accept: "Save",
                cancel: "Skip note",
                placeholder: "What did you work on?",
                maxLength: 200,
                keyboard: Keyboard.Text,
                initialValue: string.Empty);

            session.SubjectId = SelectedSubject.Id;
            session.Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();

            await _databaseService.AddSessionAsync(session);
            StatusMessage = $"Saved {session.DurationMinutes} min focus session for {SelectedSubject.Name}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Could not save session: {ex.Message}";
        }
    }

    private void SyncFromService()
    {
        RemainingText = FormatTime(_timerService.Remaining);
        CurrentModeDisplay = SessionMode.ToDisplay(_timerService.CurrentMode);
        IsRunning = _timerService.IsRunning;
        IsFocusMode = _timerService.CurrentMode == SessionMode.Focus;
        IsShortBreakMode = _timerService.CurrentMode == SessionMode.ShortBreak;
        IsLongBreakMode = _timerService.CurrentMode == SessionMode.LongBreak;

        var totalSeconds = _timerService.CurrentDuration.TotalSeconds;
        var remainingSeconds = _timerService.Remaining.TotalSeconds;
        Progress = totalSeconds <= 0 ? 0 : Math.Clamp((totalSeconds - remainingSeconds) / totalSeconds, 0, 1);
    }

    private static string FormatTime(TimeSpan time)
    {
        var totalMinutes = (int)Math.Floor(time.TotalMinutes);
        return $"{totalMinutes:00}:{time.Seconds:00}";
    }
}
