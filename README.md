<div align="center">

<img src="Images/Graphstrap-Logo.png" alt="Graphstrap Logo" width="160" />

# Graphstrap

</div>

Graphstrap is a Windows Roblox bootstrapper forked from [Fishstrap](https://github.com/fishstrap/fishstrap), which itself is a fork of [Bloxstrap](https://github.com/bloxstraplabs/bloxstrap).

This project was made using AI with almost 0 coding skills. The whole point of this fork is to focus on graphics quality, verified working tweaks, multi-instance farming, and built-in AI optimization without digging through XML or Registry keys by hand.

## What's different in Graphstrap

- **Purple menu theme and new icon**: Replaced the default system accent with a purple UI theme and a black/purple glitch logo.
- **Built-in AI Assistant**:
  - Dedicated **AI Assistant** tab plus inline AI optimizers inside **Graphics** and **FastFlags / Multifarm**.
  - Reads your GPU, CPU threads, and active settings to recommend and apply verified graphics, FPS, and multi-instance tweaks with one click.
  - Supports a shared proxy URL (see [docs/AI_SETUP.md](docs/AI_SETUP.md)) or a local encrypted API key stored per user.
- **Graphics tab (verified tweaks only, auto-saved)**:
  - Direct `GlobalBasicSettings_13.xml` controls: Graphics Quality slider (1-10), Framerate Cap slider (15-240 FPS), Max Quality Mode, Engine Optimization Mode (Quality vs Efficiency), Graphics API (Automatic, Direct3D 11, Vulkan, OpenGL), Fullscreen, Start Maximized, Performance Stats, Reduced Motion, Screen Vignette, and Read-Only lock.
  - Verified Roblox allowlisted FastFlag controls: Anti-Aliasing (MSAA up to 8x), Texture Quality, 3D Model Detail (Mesh LOD), Terrain Grass Distance, Still Grass, Native Crisp Resolution (DPI Scaling), Alt+Enter Exclusive Fullscreen, Gray Skybox, and Pause Lighting Voxelizer. Non-working/blocked FastFlags were removed.
  - Windows and GPU tweaks: High CPU process priority for `RobloxPlayerBeta.exe`, High-Performance GPU binding, Disable Fullscreen Optimizations + High-DPI override, Windows Game Mode ON, GameDVR off, and NVIDIA/AMD driver quality registry tweaks.
- **Multifarm & Multi-Instance** (in the FastFlags and Bootstrapper tabs):
  - **Allow Multiple Roblox Windows (Multi-Instance)**: Holds Roblox's singleton locks (`ROBLOX_singletonMutex` / `ROBLOX_singletonEvent`) so opening 2 or more Roblox accounts doesn't close existing windows.
  - **Optimize Roblox to Multifarm** (30 FPS, low quality/LOD/textures, no grass, Multi-Instance ON) and **Ultra Potato Multifarm (15 FPS)**.
- **Simplified navigation**: Removed the Appearance and Shortcuts tabs, and moved all graphics settings out of FastFlags into Graphics.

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
