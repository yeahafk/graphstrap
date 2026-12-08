<div align="center">

<img src="Images/Graphstrap-Logo.png" alt="Graphstrap Logo" width="160" />

# Graphstrap

</div>

Graphstrap is a Windows Roblox bootstrapper forked from [Fishstrap](https://github.com/fishstrap/fishstrap), which itself is a fork of [Bloxstrap](https://github.com/bloxstraplabs/bloxstrap).

This project was made using AI with almost 0 coding skills. The whole point of this fork is to focus on graphics quality, quick FPS/quality controls, and making Roblox easier to tweak without digging through XML or JSON files by hand.

## What's different in Graphstrap

- **Purple menu theme**: Replaced the default system accent with a dark purple UI theme and a custom black/purple glitch logo.
- **Graphics tab**:
  - Direct `GlobalBasicSettings_13.xml` controls (not just FastFlags), including a **Set Graphics to 1** button, a 1-10 quality slider, FPS cap slider, graphics mode selector (Automatic, Direct3D 11, OpenGL, Vulkan), fullscreen toggle, performance stats toggle, and a read-only lock so Roblox doesn't reset your settings.
  - One-click presets (Ultra Cinematic, Balanced HD, Competitive / Max FPS, Potato / Low-End PC) and 24 deduplicated toggles for lighting, shadows, textures, fog, mesh LOD, and rendering pipeline options.
- **Multifarm optimization buttons** (in the FastFlags tab):
  - **Optimize Roblox to Multifarm** (30 FPS, low render/texture/mesh settings, no shadows/grass/postfx) and **Ultra Potato Multifarm (15 FPS)** for running multiple accounts at once.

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
