using Microsoft.Extensions.Logging;
using FocusLog.Services;
using FocusLog.ViewModels;
using FocusLog.Views;

namespace FocusLog;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		builder.Services.AddSingleton<DatabaseService>();
		builder.Services.AddSingleton<TimerService>();

		builder.Services.AddSingleton<TimerViewModel>();
		builder.Services.AddSingleton<SubjectsViewModel>();
		builder.Services.AddSingleton<HistoryViewModel>();
		builder.Services.AddSingleton<SettingsViewModel>();

		builder.Services.AddSingleton<TimerPage>();
		builder.Services.AddSingleton<SubjectsPage>();
		builder.Services.AddSingleton<HistoryPage>();
		builder.Services.AddSingleton<SettingsPage>();

#if WINDOWS
		Platforms.Windows.WindowsUiTweaks.ConfigurePickerPlaceholder();
#endif

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
