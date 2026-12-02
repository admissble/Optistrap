# OptiStrap

Lightweight, rounded-UI Roblox bootstrapper, performance optimizer, and server region selector for Windows.

## Features

- **Server Region Targeting**: Lock joins to **Los Angeles, US** (or 16+ other datacenter regions) via `roblox-player://` web integration or Quick Join by Place ID, plus a live log-based server region overlay.
- **Performance & CPU Tuning**: Process priority, CPU core affinity, EcoQoS power throttling disable, 0.5ms system timer resolution, High Performance power plan switching, fullscreen optimizations toggle, and working-set memory trimmer.
- **Engine Settings & Fast Flags**: Target FPS cap, >240 FPS unlock attempt, graphics backend (D3D11 / Vulkan / OpenGL), MSAA, texture/FRM quality overrides, grass/CSG LOD distance, and custom `ClientAppSettings.json` overrides.
- **Web Browser Integration**: Keeps `roblox-player://` routed through OptiStrap for `roblox.com` Play clicks, with optional Tampermonkey/Violentmonkey userscript export.

## Building from Source

Requires Windows with .NET Framework 4.x (`csc.exe`):

```bat
build.bat
```

## Downloading

Download the latest `OptiStrap.exe` from the **Releases** page.
