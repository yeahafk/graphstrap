<div align="center">

<img src="Images/Graphstrap-Logo.png" alt="Graphstrap Logo" width="160" />

# Graphstrap

[![Build Graphstrap](https://github.com/yeahafk/graphstrap/actions/workflows/build.yml/badge.svg)](https://github.com/yeahafk/graphstrap/actions/workflows/build.yml)

</div>

Graphstrap is a Windows Roblox bootstrapper forked from [Fishstrap](https://github.com/fishstrap/fishstrap), which itself is a fork of [Bloxstrap](https://github.com/bloxstraplabs/bloxstrap).

I'm 15 years old, just starting to vibecode and learn programming with almost 0 prior coding skills, and I'd really appreciate any support (a star on the repo, feedback, or bug reports helps a lot!). The main focus of this fork is graphics quality, verified working tweaks, working Multi-Roblox / Multifarm, and built-in AI optimization without digging through XML files or the Windows Registry by hand.

## Screenshots

### Purple Settings & Graphics Tab
![Graphstrap Graphics Tab](docs/screenshots/graphics.jpg)

### Multifarm & Ultra Potato Mode (with Multi-Roblox)
![Graphstrap Multifarm](docs/screenshots/multifarm.png)

### Built-in AI Assistant
![Graphstrap AI Assistant](docs/screenshots/ai-assistant.png)

## What's different in Graphstrap

- **Purple menu theme and new icon**: Replaced the default system accent with a purple UI theme and a black/purple glitch logo.
- **Built-in AI Assistant**:
  - Dedicated **AI Assistant** tab plus inline AI optimizers inside **Graphics** and **FastFlags / Multifarm**.
  - Reads your GPU, monitor resolution & refresh rate (Hz), RAM, CPU threads, and active settings to realistically evaluate what your PC can run and apply graphics, FPS, general, and multi-instance tweaks with one click.
  - Defaults to English and lets you choose your preferred AI response language in the **AI Assistant** tab.
  - Supports a shared proxy URL (see [docs/AI_SETUP.md](docs/AI_SETUP.md)) or a local encrypted API key stored per user.
- **Graphics tab (verified tweaks only, auto-saved)**:
  - Direct `GlobalBasicSettings_13.xml` controls: Graphics Quality slider (1-10), Framerate Cap slider (15-240 FPS), Max Quality Mode, Engine Optimization Mode (Quality vs Efficiency), Graphics API (Automatic, Direct3D 11, Vulkan, OpenGL), Fullscreen, Start Maximized, Performance Stats, Reduced Motion, Screen Vignette, and Read-Only lock.
  - Verified Roblox allowlisted FastFlag controls: Anti-Aliasing (MSAA up to 8x), Texture Quality, 3D Model Detail (Mesh LOD), Terrain Grass Distance, Still Grass, Native Crisp Resolution (DPI Scaling), Alt+Enter Exclusive Fullscreen, Gray Skybox, and Pause Lighting Voxelizer. Non-working/blocked FastFlags were removed.
  - Windows and GPU tweaks: High CPU process priority for `RobloxPlayerBeta.exe`, High-Performance GPU binding, Disable Fullscreen Optimizations + High-DPI override, Windows Game Mode ON, GameDVR off, and NVIDIA/AMD driver quality registry tweaks.
- **Multifarm & Multi-Roblox** (in the FastFlags tab):
  - **Allow Multiple Roblox Windows (Multi-Instance)**: Holds `ROBLOX_singletonMutex` / `ROBLOX_singletonEvent` and strips Roblox's App NoReload IPC handles (`RobloxPlayerBeta.exe.mtx`, `.shm`, `RBXMAINWND-`) so opening 2 or more Roblox windows works on modern Roblox builds.
  - **Optimize Roblox to Multifarm** (30 FPS, low quality/LOD/textures, no grass, Multi-Instance ON) and **Ultra Potato Multifarm (15 FPS)**.
- **Simplified navigation**: Removed the Appearance and Shortcuts tabs, and moved all graphics settings out of FastFlags into Graphics.

## Transparency & VirusTotal

- **Open-source builds**: [GitHub Actions](.github/workflows/build.yml) compiles `Graphstrap.exe` directly from this public repository so anyone can verify the binary matches the source code.
- **VirusTotal**: Each release on the [Releases page](https://github.com/yeahafk/graphstrap/releases) includes the SHA-256 hash and direct VirusTotal report link for `Graphstrap.exe`.

## Requirements

- Windows 10 or Windows 11
- [.NET 6.0 Desktop Runtime (x64)](https://dotnet.microsoft.com/en-us/download/dotnet/6.0)

## Building from source

If you want to build it yourself, you need the .NET 6.0 SDK and git submodules initialized:

```powershell
git submodule update --init --recursive
dotnet restore
dotnet publish -p:PublishSingleFile=true -r win-x64 -c Release --self-contained false .\Bloxstrap\Bloxstrap.csproj
```

## Credits

- [Bloxstrap](https://github.com/bloxstraplabs/bloxstrap) for the original bootstrapper.
- [Fishstrap](https://github.com/fishstrap/fishstrap) for the fork this is built on top of.
