# Redstrap

> [!NOTE]
> **Redstrap** is a customized fork of **[Bloxstrap](https://github.com/bloxstraplabs/bloxstrap)** (via Corestrap), rebranded with a red-and-black theme, custom icon/wordmark, and stability improvements.

## What's New in This Update

- **Rebranding to Redstrap:** Full rename from Corestrap/Bloxstrap to **Redstrap**, including new red-and-black UI theme, forced dark mode with `#E50914` accent, custom `App.ico` (crimson sword slicing the Roblox icon), and updated `WordmarkDark.png` / `WordmarkLight.png`.
- **Stability & Crash Fixes:** Fixed unexpected crashes during launch and settings saving, including safe `LaunchHandler.LaunchRoblox` integration and clean executable/wrapper handling.
- **Save & Play ("Guardar y Jugar"):** Added a direct button in Settings to save all configuration, state, and FastFlags and immediately launch Roblox.
- **Windows System Language:** Configured default locale (`nil` / `CurrentUICulture`) to adapt automatically to the Windows display language.

## Building from Source

Requires the **.NET 6.0 SDK** (`net6.0-windows`):

```powershell
cd Bloxstrap
dotnet build -c Release
```

## License

Licensed under the [MIT License](LICENSE). Forked from [Bloxstrap](https://github.com/bloxstraplabs/bloxstrap).
