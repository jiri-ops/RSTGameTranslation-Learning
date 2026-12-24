# Changes in this fork

This is a modified version of [RSTGameTranslation](https://github.com/thanhkeke97/RSTGameTranslation) 6.4 by Thanh Pham, distributed under the same licence, [GPL-3.0](LICENSE.md).

## 2026-12-24
- **Learning mode** (F8): `src/Learning/`, `app/Learning/`, tests in `tests/Learning.Tests/`.
- Community translations are looked up in files the user supplies; the repository only links to them.
- Czech interface (`app/Languages/cs.json`). The list of interface languages is read from the `Languages` folder.
- First-start languages follow the display language of Windows.
- The program no longer asks for administrator rights (`app.manifest`). "Start with Windows" may not work because of it.
- The automatic update check is off: an original release would overwrite this version.
- Builds without the Windows SDK (`Directory.Build.props`).

Modified files: `RST.csproj`, `app.manifest`, `.gitignore`, `README.md`, `app/Languages/*.json`, `src/App.xaml.cs`, `src/ConfigManager.cs`, `src/FirefoxTranslationService.cs`, `src/GamepadShortcuts.cs`, `src/KeyboardShortcuts.cs`, `src/LocalizationManager.cs`, `src/MainWindow.xaml`, `src/MainWindow.xaml.cs`, `src/SettingsWindow.xaml.cs`, `src/SplashManager.cs`.
