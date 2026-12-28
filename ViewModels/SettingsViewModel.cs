using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FocusLog.Services;

namespace FocusLog.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly TimerService _timerService;

    [ObservableProperty]
    private string _focusMinutesText = "25";

    [ObservableProperty]
    private string _shortBreakMinutesText = "5";

    [ObservableProperty]
    private string _longBreakMinutesText = "15";

    [ObservableProperty]
    private bool _autoStartBreaks;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public SettingsViewModel(TimerService timerService)
    {
        _timerService = timerService;
        LoadFromService();
    }

    [RelayCommand]
    private void LoadFromService()
    {
        FocusMinutesText = _timerService.FocusMinutes.ToString();
        ShortBreakMinutesText = _timerService.ShortBreakMinutes.ToString();
        LongBreakMinutesText = _timerService.LongBreakMinutes.ToString();
        AutoStartBreaks = _timerService.AutoStartBreaks;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    private void Save()
    {
        if (!TryParseMinutes(FocusMinutesText, 1, 180, out var focusMinutes))
        {
            StatusMessage = "Focus duration must be a number between 1 and 180 minutes.";
            return;
        }

        if (!TryParseMinutes(ShortBreakMinutesText, 1, 60, out var shortBreakMinutes))
        {
            StatusMessage = "Short break duration must be a number between 1 and 60 minutes.";
            return;
        }

        if (!TryParseMinutes(LongBreakMinutesText, 1, 90, out var longBreakMinutes))
        {
            StatusMessage = "Long break duration must be a number between 1 and 90 minutes.";
            return;
        }

        _timerService.ApplySettings(focusMinutes, shortBreakMinutes, longBreakMinutes, AutoStartBreaks);
        StatusMessage = "Settings saved.";
    }

    private static bool TryParseMinutes(string? text, int min, int max, out int value)
    {
        if (int.TryParse(text?.Trim(), out value) && value >= min && value <= max)
        {
            return true;
        }

        value = 0;
        return false;
    }
}
