namespace FocusLog;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();
#if WINDOWS
		Loaded += OnShellLoaded;
#endif
	}

#if WINDOWS
	private void OnShellLoaded(object? sender, EventArgs e)
	{
		Platforms.Windows.WindowsUiTweaks.AlignShellTabs(this);
	}
#endif
}
