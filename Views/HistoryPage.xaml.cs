using FocusLog.ViewModels;

namespace FocusLog.Views;

public partial class HistoryPage : ContentPage
{
    private readonly HistoryViewModel _viewModel;

    public HistoryPage(HistoryViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InitializeAsync();
    }

    private void OnCalendarDayTapped(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: CalendarDayItem day })
        {
            _viewModel.SelectDayCommand.Execute(day);
        }
    }
}
