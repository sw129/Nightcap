# Nightcap 🌙

[Русский](README.md) | **English**

A Windows tray utility that shuts down your PC on a schedule.

## Installation

For Windows 10 and 11 x64. Choose an installer from [GitHub Releases](https://github.com/sw129/Nightcap/releases).

- **`Nightcap-<version>-win-x64-setup.exe`** includes .NET and is recommended for a first install.
- `Nightcap-<version>-win-x64-framework-dependent-setup.exe` requires .NET 10 Desktop Runtime x64. The installer offers to open the download page if the runtime is missing.

Run the installer and choose whether to add a shortcut and start with Windows. Installation in `%LocalAppData%\Programs\Nightcap` is per user and requires no admin rights. Uninstalling removes the startup entry and keeps `%AppData%\Nightcap\settings.json`.

## Using Nightcap

Choose shut down, restart, sleep, hibernate or sign out. Set a delay or a local time and press **Start**. Rescheduling replaces the pending action.

> **Force-closing apps may cause loss of unsaved work.** Quick timers in the tray always run with force-close off.

| Light theme | Dark theme |
|---|---|
| ![Light theme](docs/en/light.png) | ![Dark theme](docs/en/dark.png) |

| Warning | Tray menu |
|---|---|
| ![Warning](docs/en/warning.png) | ![Tray menu](docs/en/tray.png) |

- **After a delay** counts elapsed time including sleep. Changing the clock leaves the delay intact. **At a time** follows local time and selects tomorrow if the chosen time has already arrived.
- Warnings appear at 5 minutes and 1 minute. With 5 minutes or less left, the first warning appears immediately. Postpone by 15 minutes, cancel or dismiss the warning.
- If the timer is up to 2 minutes late, the action runs immediately, including after waking from sleep. Longer delays skip the action.
- **Closing the window** hides it and keeps the timer running. **Exit** in the tray cancels the timer and quits Nightcap. An orange dot indicates an active timer. Quick timers offer 15, 30, 60 or 120 minutes.
- Settings include idle sleep and display prevention, startup, language, theme and accent color. If you move the executable, turn startup off and on again to update its path.

## Testing without shutting down

Exit the regular instance from the tray. Run `Nightcap.exe --dry-run` and check for **Dry run** in the title bar and tray menu. A message replaces the power action. Changes to settings are temporary. Startup and sleep prevention are disabled.

Launching again opens the running window only if the modes match. A mismatch displays a warning. Use `--tray` to start minimized to the tray.

## Building

Requires the .NET 10 SDK.

```powershell
dotnet build Nightcap.csproj
dotnet publish Nightcap.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

Output: `publish\Nightcap.exe`. Running it requires the .NET 10 Desktop Runtime. For a standalone executable, replace `--self-contained false` with `--self-contained true -p:IncludeNativeLibrariesForSelfExtract=true`.

### Installer

Requires [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup`).

```powershell
powershell -ExecutionPolicy Bypass -File tools/build-installer.ps1                 # needs .NET 10 Desktop Runtime
powershell -ExecutionPolicy Bypass -File tools/build-installer.ps1 -SelfContained  # runtime bundled
```

Both installers go to `dist`. The version comes from `Nightcap.csproj`. Open `Nightcap.slnx` in Visual Studio or use Ctrl+Shift+B and *Tasks: Run Task* in VS Code. If a file is locked, exit that copy from the tray. Generate the icon with `tools/make-icon.ps1`.

### Checks

Run from the repository root. Checks use a controlled clock and never perform power actions. Append `-- --screenshots` to the last command to refresh the UI images.

```powershell
dotnet build Nightcap.slnx -c Release
dotnet run --project Tests/Nightcap.Tests.csproj -c Release --no-build
```

### Preparing a release

Push the commit containing the [release workflow](.github/workflows/release.yml) and the desired version in `Nightcap.csproj`. Tag that commit using `vX.Y.Z`. For version `1.1.0`, run

```powershell
git tag v1.1.0
git push origin v1.1.0
```

Follow **Draft Windows release** in [Actions](https://github.com/sw129/Nightcap/actions/workflows/release.yml). Once the tag matches the project version and the build and checks pass, open the draft in [Releases](https://github.com/sw129/Nightcap/releases). Review the notes, both installers and `SHA256SUMS.txt`, then click **Publish release**. The draft job uses the built-in GitHub token with `contents: write` permission.

## License

[MIT](LICENSE)
