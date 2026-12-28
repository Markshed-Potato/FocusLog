using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FocusLog.Models;
using FocusLog.Services;

namespace FocusLog.ViewModels;

public partial class SubjectsViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;
    private bool _isInitialized;

    public ObservableCollection<Subject> Subjects { get; } = new();

    public ObservableCollection<string> ColorOptions { get; } = new(new[]
    {
        "#4F8EF7",
        "#7C5CFC",
        "#2ECC71",
        "#F39C12",
        "#E74C3C",
        "#1ABC9C",
        "#E67E22",
        "#3498DB"
    });

    [ObservableProperty]
    private bool _showArchived;

    [ObservableProperty]
    private string _newSubjectName = string.Empty;

    [ObservableProperty]
    private string _newSubjectColorHex = "#4F8EF7";

    [ObservableProperty]
    private string _newWeeklyGoalHoursText = "0";

    [ObservableProperty]
    private Subject? _editingSubject;

    [ObservableProperty]
    private string _editSubjectName = string.Empty;

    [ObservableProperty]
    private string _editSubjectColorHex = "#4F8EF7";

    [ObservableProperty]
    private string _editWeeklyGoalHoursText = "0";

    [ObservableProperty]
    private bool _isEditing;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public SubjectsViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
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
    }

    [RelayCommand]
    public async Task LoadSubjectsAsync()
    {
        try
        {
            var subjects = await _databaseService.GetSubjectsAsync(includeArchived: ShowArchived);
            MainThread.BeginInvokeOnMainThread(() =>
            {
                Subjects.Clear();
                foreach (var subject in subjects)
                {
                    Subjects.Add(subject);
                }
            });
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to load subjects: {ex.Message}";
        }
    }

    partial void OnShowArchivedChanged(bool value)
    {
        _ = LoadSubjectsAsync();
    }

    [RelayCommand]
    private async Task AddSubjectAsync()
    {
        var name = NewSubjectName?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            StatusMessage = "Subject name is required.";
            return;
        }

        if (!TryParseGoal(NewWeeklyGoalHoursText, out var goalHours))
        {
            StatusMessage = "Weekly goal must be a number 0 or greater.";
            return;
        }

        try
        {
            var subject = new Subject
            {
                Name = name,
                ColorHex = NormalizeColor(NewSubjectColorHex),
                WeeklyGoalHours = goalHours,
                IsArchived = false
            };

            await _databaseService.AddSubjectAsync(subject);

            NewSubjectName = string.Empty;
            NewSubjectColorHex = "#4F8EF7";
            NewWeeklyGoalHoursText = "0";
            StatusMessage = "Subject added.";

            await LoadSubjectsAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to add subject: {ex.Message}";
        }
    }

    [RelayCommand]
    private void BeginEdit(Subject? subject)
    {
        if (subject == null) return;

        EditingSubject = subject;
        EditSubjectName = subject.Name;
        EditSubjectColorHex = subject.ColorHex;
        EditWeeklyGoalHoursText = subject.WeeklyGoalHours.ToString("0.##");
        IsEditing = true;
        StatusMessage = $"Editing {subject.Name}.";
    }

    [RelayCommand]
    private void CancelEdit()
    {
        EditingSubject = null;
        EditSubjectName = string.Empty;
        EditSubjectColorHex = "#4F8EF7";
        EditWeeklyGoalHoursText = "0";
        IsEditing = false;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    private async Task SaveEditAsync()
    {
        if (EditingSubject == null)
        {
            return;
        }

        var name = EditSubjectName?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            StatusMessage = "Subject name is required.";
            return;
        }

        if (!TryParseGoal(EditWeeklyGoalHoursText, out var goalHours))
        {
            StatusMessage = "Weekly goal must be a number 0 or greater.";
            return;
        }

        try
        {
            EditingSubject.Name = name;
            EditingSubject.ColorHex = NormalizeColor(EditSubjectColorHex);
            EditingSubject.WeeklyGoalHours = goalHours;

            await _databaseService.UpdateSubjectAsync(EditingSubject);
            StatusMessage = "Subject updated.";

            CancelEdit();
            await LoadSubjectsAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to update subject: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ToggleArchiveAsync(Subject? subject)
    {
        if (subject == null) return;

        try
        {
            await _databaseService.SetSubjectArchivedAsync(subject.Id, !subject.IsArchived);
            StatusMessage = subject.IsArchived ? "Subject unarchived." : "Subject archived.";

            if (EditingSubject?.Id == subject.Id)
            {
                CancelEdit();
            }

            await LoadSubjectsAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to update subject: {ex.Message}";
        }
    }

    private static bool TryParseGoal(string? text, out double value)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            value = 0;
            return true;
        }

        if (double.TryParse(text.Trim(), out value) && value >= 0)
        {
            value = Math.Round(value, 2);
            return true;
        }

        value = 0;
        return false;
    }

    private static string NormalizeColor(string? colorHex)
    {
        if (string.IsNullOrWhiteSpace(colorHex))
        {
            return "#4F8EF7";
        }

        var trimmed = colorHex.Trim();
        if (!trimmed.StartsWith('#'))
        {
            trimmed = "#" + trimmed;
        }

        return trimmed.ToUpperInvariant();
    }
}
