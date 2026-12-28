using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FocusLog.Models;
using FocusLog.Services;

namespace FocusLog.ViewModels;

public partial class WeeklySubjectSummary : ObservableObject
{
    public int SubjectId { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#4F8EF7";
    public double GoalHours { get; set; }
    public double ActualHours { get; set; }
    public double Progress => GoalHours <= 0 ? 0 : Math.Min(ActualHours / GoalHours, 1);
    public string ActualText => $"{ActualHours:0.##} h";
    public string GoalText => GoalHours > 0 ? $"{GoalHours:0.##} h goal" : "No goal";
    public string ProgressText => GoalHours > 0
        ? $"{ActualHours:0.##} / {GoalHours:0.##} h"
        : $"{ActualHours:0.##} h logged";
}

public partial class SessionListItem : ObservableObject
{
    public int Id { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public string SubjectColorHex { get; set; } = "#4F8EF7";
    public string ModeDisplay { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public string DurationText => $"{DurationMinutes} min";
    public DateTime CompletedAt { get; set; }
    public string CompletedAtText => CompletedAt.ToLocalTime().ToString("MMM d, yyyy h:mm tt");
    public string CompletedTimeText => CompletedAt.ToLocalTime().ToString("h:mm tt");
    public string? Note { get; set; }
    public bool HasNote => !string.IsNullOrWhiteSpace(Note);
}

public partial class CalendarDayItem : ObservableObject
{
    [ObservableProperty]
    private bool _isSelected;

    public DateTime Date { get; init; }
    public int Row { get; init; }
    public int Column { get; init; }
    public string DayNumber { get; init; } = string.Empty;
    public string HoursText { get; init; } = string.Empty;
    public string HeatLevel { get; init; } = "None";
    public bool HasSessions { get; init; }
    public bool IsCurrentMonth { get; init; }
    public bool IsToday { get; init; }
}

public partial class HistoryViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;
    private bool _isInitialized;
    private DateTime _displayedMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime _selectedDate = DateTime.Today;
    private Dictionary<DateTime, int> _monthMinutes = new();

    public ObservableCollection<WeeklySubjectSummary> WeeklySummaries { get; } = new();
    public ObservableCollection<SessionListItem> RecentSessions { get; } = new();
    public ObservableCollection<CalendarDayItem> CalendarDays { get; } = new();
    public ObservableCollection<SessionListItem> SelectedDaySessions { get; } = new();

    [ObservableProperty]
    private string _totalWeekHoursText = "0 h";

    [ObservableProperty]
    private string _weekRangeText = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private string _monthTitle = string.Empty;

    [ObservableProperty]
    private string _selectedDateText = string.Empty;

    [ObservableProperty]
    private string _selectedDayTotalText = "0 min";

    [ObservableProperty]
    private bool _isSelectedDayEmpty = true;

    public HistoryViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    public async Task InitializeAsync()
    {
        if (_isInitialized)
        {
            await LoadAsync();
            return;
        }

        await _databaseService.InitializeAsync();
        await LoadAsync();
        _isInitialized = true;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        try
        {
            var (weekStart, weekEnd) = GetCurrentWeekRange();
            var monthStart = new DateTime(_displayedMonth.Year, _displayedMonth.Month, 1);
            var monthEnd = monthStart.AddMonths(1);
            var dayStart = _selectedDate.Date;
            var dayEnd = dayStart.AddDays(1);

            var subjects = await _databaseService.GetSubjectsAsync(includeArchived: true);
            var weeklyMinutes = await _databaseService.GetFocusMinutesBySubjectInRangeAsync(weekStart, weekEnd);
            var monthMinutes = await _databaseService.GetFocusMinutesByDateAsync(monthStart, monthEnd);
            var recentSessions = await _databaseService.GetRecentSessionsAsync(50);
            var selectedDaySessions = await _databaseService.GetSessionsInRangeAsync(dayStart, dayEnd);

            var summaries = subjects
                .Where(s => !s.IsArchived || weeklyMinutes.ContainsKey(s.Id))
                .Select(s =>
                {
                    weeklyMinutes.TryGetValue(s.Id, out var minutes);
                    return new WeeklySubjectSummary
                    {
                        SubjectId = s.Id,
                        SubjectName = s.Name,
                        ColorHex = s.ColorHex,
                        GoalHours = s.WeeklyGoalHours,
                        ActualHours = Math.Round(minutes / 60.0, 2)
                    };
                })
                .OrderByDescending(s => s.ActualHours)
                .ThenBy(s => s.SubjectName)
                .ToList();

            var totalMinutes = weeklyMinutes.Values.Sum();
            var totalHours = Math.Round(totalMinutes / 60.0, 2);
            var sessionItems = recentSessions.Select(ToSessionListItem).ToList();
            var previewItems = BuildDayPreviewItems(selectedDaySessions);

            MainThread.BeginInvokeOnMainThread(() =>
            {
                WeekRangeText = $"{weekStart:MMM d} - {weekEnd.AddDays(-1):MMM d, yyyy}";
                TotalWeekHoursText = $"{totalHours:0.##} h";

                WeeklySummaries.Clear();
                foreach (var summary in summaries)
                {
                    WeeklySummaries.Add(summary);
                }

                RecentSessions.Clear();
                foreach (var item in sessionItems)
                {
                    RecentSessions.Add(item);
                }

                _monthMinutes = monthMinutes;
                BuildCalendar();
                ApplySelectedDay(dayStart, previewItems);
            });
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to load history: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task PreviousMonthAsync()
    {
        _displayedMonth = _displayedMonth.AddMonths(-1);
        await ChangeMonthAsync();
    }

    [RelayCommand]
    private async Task NextMonthAsync()
    {
        _displayedMonth = _displayedMonth.AddMonths(1);
        await ChangeMonthAsync();
    }

    [RelayCommand]
    private async Task SelectDayAsync(CalendarDayItem? day)
    {
        if (day == null || !day.IsCurrentMonth)
        {
            return;
        }

        _selectedDate = day.Date.Date;
        foreach (var item in CalendarDays)
        {
            item.IsSelected = item.Date.Date == _selectedDate;
        }

        try
        {
            var sessions = await _databaseService.GetSessionsInRangeAsync(_selectedDate, _selectedDate.AddDays(1));
            ApplySelectedDay(_selectedDate, BuildDayPreviewItems(sessions));
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to load day sessions: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task DeleteSessionAsync(SessionListItem? session)
    {
        if (session == null) return;

        bool confirm = await Shell.Current.DisplayAlertAsync(
            "Delete session",
            "Delete this session record? This cannot be undone.",
            "Delete",
            "Cancel");

        if (!confirm) return;

        try
        {
            await _databaseService.DeleteSessionAsync(session.Id);
            StatusMessage = "Session deleted.";
            await LoadAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to delete session: {ex.Message}";
        }
    }

    private async Task ChangeMonthAsync()
    {
        try
        {
            var monthStart = new DateTime(_displayedMonth.Year, _displayedMonth.Month, 1);
            var monthEnd = monthStart.AddMonths(1);
            var monthMinutes = await _databaseService.GetFocusMinutesByDateAsync(monthStart, monthEnd);

            if (_selectedDate.Year != _displayedMonth.Year || _selectedDate.Month != _displayedMonth.Month)
            {
                _selectedDate = monthStart;
            }

            var selectedDate = _selectedDate;
            var sessions = await _databaseService.GetSessionsInRangeAsync(selectedDate, selectedDate.AddDays(1));
            var previewItems = BuildDayPreviewItems(sessions);

            MainThread.BeginInvokeOnMainThread(() =>
            {
                _monthMinutes = monthMinutes;
                BuildCalendar();
                ApplySelectedDay(selectedDate, previewItems);
            });
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to load calendar: {ex.Message}";
        }
    }

    private void BuildCalendar()
    {
        var firstDay = new DateTime(_displayedMonth.Year, _displayedMonth.Month, 1);
        var daysInMonth = DateTime.DaysInMonth(firstDay.Year, firstDay.Month);
        var leadingDays = ((int)firstDay.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        var cellCount = (int)Math.Ceiling((leadingDays + daysInMonth) / 7.0) * 7;
        var gridStart = firstDay.AddDays(-leadingDays);
        var today = DateTime.Today;

        var items = new List<CalendarDayItem>(cellCount);
        for (var i = 0; i < cellCount; i++)
        {
            var date = gridStart.AddDays(i);
            var isCurrentMonth = date.Year == firstDay.Year && date.Month == firstDay.Month;
            var minutes = 0;
            if (isCurrentMonth)
            {
                _monthMinutes.TryGetValue(date, out minutes);
            }

            items.Add(new CalendarDayItem
            {
                Date = date,
                Row = i / 7,
                Column = i % 7,
                DayNumber = date.Day.ToString(CultureInfo.InvariantCulture),
                IsCurrentMonth = isCurrentMonth,
                IsToday = date == today,
                IsSelected = date == _selectedDate,
                HasSessions = minutes > 0,
                HoursText = minutes > 0 ? FormatCompactHours(minutes) : string.Empty,
                HeatLevel = GetHeatLevel(minutes)
            });
        }

        MonthTitle = firstDay.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
        CalendarDays.Clear();
        foreach (var item in items)
        {
            CalendarDays.Add(item);
        }
    }

    private void ApplySelectedDay(DateTime date, IReadOnlyList<SessionListItem> sessions)
    {
        var totalMinutes = sessions.Sum(s => s.DurationMinutes);

        SelectedDateText = date.ToString("dddd, MMMM d, yyyy", CultureInfo.InvariantCulture);
        SelectedDayTotalText = FormatDuration(totalMinutes);
        SelectedDaySessions.Clear();
        foreach (var session in sessions)
        {
            SelectedDaySessions.Add(session);
        }

        IsSelectedDayEmpty = SelectedDaySessions.Count == 0;
    }

    private static List<SessionListItem> BuildDayPreviewItems(IEnumerable<FocusSession> sessions)
    {
        return sessions
            .OrderByDescending(s => s.CompletedAt)
            .Select(ToSessionListItem)
            .ToList();
    }

    private static SessionListItem ToSessionListItem(FocusSession session)
    {
        return new SessionListItem
        {
            Id = session.Id,
            SubjectName = session.SubjectName,
            SubjectColorHex = session.SubjectColorHex,
            ModeDisplay = SessionMode.ToDisplay(session.Mode),
            DurationMinutes = session.DurationMinutes,
            CompletedAt = session.CompletedAt,
            Note = session.Note
        };
    }

    private static string GetHeatLevel(int minutes) => minutes switch
    {
        <= 0 => "None",
        < 60 => "Low",
        < 120 => "Medium",
        _ => "High"
    };

    private static string FormatCompactHours(int minutes)
    {
        if (minutes < 60)
        {
            return $"{minutes}m";
        }

        var hours = minutes / 60.0;
        return $"{hours.ToString("0.##", CultureInfo.InvariantCulture)}h";
    }

    private static string FormatDuration(int totalMinutes)
    {
        if (totalMinutes <= 0)
        {
            return "0 min";
        }

        var hours = totalMinutes / 60;
        var minutes = totalMinutes % 60;

        if (hours > 0 && minutes > 0)
        {
            return $"{hours} h {minutes} min";
        }

        return hours > 0 ? $"{hours} h" : $"{minutes} min";
    }

    private static (DateTime Start, DateTime End) GetCurrentWeekRange()
    {
        var today = DateTime.Now.Date;
        int diff = ((int)today.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        var start = today.AddDays(-diff);
        var end = start.AddDays(7);
        return (start, end);
    }
}
