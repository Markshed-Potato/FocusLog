# FocusLog

FocusLog is a dark-mode-first Pomodoro timer and deep-work session logger built with .NET MAUI and SQLite. It helps you plan focus sessions, track study or work time by subject, and review your progress on Windows desktop and Android.

## Downloads

Prebuilt packages are published on the [GitHub Releases page](https://github.com/Markshed-Potato/FocusLog/releases).

| Platform | Requirements | Package | Download |
| --- | --- | --- | --- |
| Windows | Windows 10 (1809+) or 11, x64 | Zipped unpackaged `win-x64` build (`FocusLog.exe`) | [Latest Windows release](https://github.com/Markshed-Potato/FocusLog/releases/latest) |
| Android | Android 7.0+ (API 24+) | Signed `.apk` (`com.companyname.focuslog-Signed.apk`) | [Latest Android release](https://github.com/Markshed-Potato/FocusLog/releases/latest) |

Release assets are named `FocusLog-win-x64.zip` for Windows and `com.companyname.focuslog-Signed.apk` for Android. If no release has been published yet, build from source with the steps below.

## Features

- **Pomodoro modes**: Focus, Short Break, and Long Break, with configurable durations and an option to auto-start breaks.
- **Full-screen timer mode**: Tap the timer ring to hide navigation, headers, and session controls, leaving only a large ring, countdown, and Start/Pause/Exit. Tap the ring again, press Exit, or use Android Back to return.
- **Subject tracking**: Add subjects with a color tag and weekly hour goal, edit them, archive or unarchive them, and filter archived subjects.
- **Session history**: Weekly focus totals, a study calendar heatmap, per-subject progress toward weekly goals, recent sessions, notes, and session deletion.
- **Dark-mode minimalist UI**: Centralized dark theme, centered responsive layouts, a top tab strip on Windows, a bottom tab bar on Android, and comfortable touch targets on phones.
- **Local-first storage**: Subjects and sessions are stored in a local SQLite database in the app data directory.

## Tech Stack

- .NET MAUI targeting `net11.0-windows10.0.19041.0` and `net11.0-android`
- CommunityToolkit.Mvvm for MVVM bindings and commands
- Microsoft.Data.Sqlite for local persistence
- Centralized styles in `Resources/Styles`

## Build and Run

### Prerequisites

- .NET 11 SDK
- .NET MAUI workload: `dotnet workload install maui`
- Windows: Windows 10 version 1809 or later, or Windows 11
- Android: Android SDK (API 24 or later) and JDK 17

### Windows

```powershell
dotnet build -f net11.0-windows10.0.19041.0
dotnet run -f net11.0-windows10.0.19041.0
```

The unpackaged executable is written to `bin/Debug/net11.0-windows10.0.19041.0/win-x64/FocusLog.exe`.

### Android

```powershell
dotnet build -f net11.0-android
dotnet build -t:Run -f net11.0-android
```

The signed debug APK is written to `bin/Debug/net11.0-android/com.companyname.focuslog-Signed.apk`.

If the Android SDK or JDK is not detected automatically, pass their locations explicitly:

```powershell
dotnet build -f net11.0-android -p:AndroidSdkDirectory="<path-to-android-sdk>" -p:JavaSdkDirectory="<path-to-jdk-17>"
```

## Project Structure

| Path | Purpose |
| --- | --- |
| `Models/` | Subject and focus session models |
| `Services/` | SQLite database service and timer service |
| `ViewModels/` | Timer, Subjects, History, and Settings view models |
| `Views/` | Pages and the circular timer drawable |
| `Resources/Styles/` | Shared colors and control styles |
| `Platforms/` | Windows and Android platform code |
