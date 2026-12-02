<div align="center">

<img src="logo.png" alt="OptiStrap Logo" width="84" />

# OptiStrap

**A lightweight, obsidian-themed Roblox bootstrapper, performance optimizer, and server region selector for Windows.**

<p>
  <a href="https://github.com/admissble/Optistrap/releases/latest">
    <img src="https://img.shields.io/github/v/release/admissble/Optistrap?style=for-the-badge&color=ffffff&labelColor=141418" alt="Latest Release" />
  </a>
  <a href="https://github.com/admissble/Optistrap/releases">
    <img src="https://img.shields.io/github/downloads/admissble/Optistrap/total?style=for-the-badge&color=34d399&labelColor=141418" alt="Total Downloads" />
  </a>
  <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11-60a5fa?style=for-the-badge&labelColor=141418" alt="Windows 10/11" />
  <img src="https://img.shields.io/badge/Runtime-.NET%20Framework%204.x-a1a1aa?style=for-the-badge&labelColor=141418" alt=".NET Framework 4.x" />
</p>

<p>
  <a href="https://github.com/admissble/Optistrap/releases/latest/download/OptiStrap.exe"><strong>Download OptiStrap.exe</strong></a>
  &nbsp;·&nbsp;
  <a href="#features">Features</a>
  &nbsp;·&nbsp;
  <a href="#quick-start">Quick Start</a>
  &nbsp;·&nbsp;
  <a href="#supported-regions">Supported Regions</a>
  &nbsp;·&nbsp;
  <a href="#building-from-source">Build from Source</a>
</p>

</div>

---

## Features

<table>
  <tr>
    <td width="50%" valign="top">
      <h3>Server Region Targeting</h3>
      <ul>
        <li><strong>Pre-Join Region Lock</strong> — Automatically scans public servers and routes joins into <strong>Los Angeles (LAX)</strong> or 16+ other datacenters.</li>
        <li><strong>Quick Join by Place ID</strong> — Launch directly into your chosen region from inside OptiStrap.</li>
        <li><strong>Live Region Overlay</strong> — Tails Roblox logs to display a brief rounded badge with your connected server city (works even without a cookie).</li>
      </ul>
    </td>
    <td width="50%" valign="top">
      <h3>Web Browser Integration</h3>
      <ul>
        <li><strong>Seamless <code>roblox.com</code> Support</strong> — Automatically keeps <code>roblox-player://</code> routed through OptiStrap for Chrome, Edge, Firefox, and Brave.</li>
        <li><strong>Userscript Export</strong> — One-click export of <code>OptiStrap_Web.user.js</code> for Tampermonkey / Violentmonkey to show your active region on game pages.</li>
      </ul>
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <h3>Performance &amp; CPU Tuning</h3>
      <ul>
        <li><strong>Scheduler &amp; Affinity</strong> — Set process priority, skip Core 0 interrupts, or pin to physical cores.</li>
        <li><strong>Low-Latency System Tweaks</strong> — Disable EcoQoS power throttling, enable <code>0.5ms</code> timer resolution, auto-switch to High Performance power plan, and disable DWM fullscreen optimizations.</li>
        <li><strong>Working-Set Trimmer</strong> — Periodically trims idle Roblox memory pages above your configured threshold.</li>
      </ul>
    </td>
    <td width="50%" valign="top">
      <h3>Engine Settings &amp; Fast Flags</h3>
      <ul>
        <li><strong>FPS &amp; Rendering</strong> — Target FPS cap, <code>&gt;240</code> FPS unlock attempt, D3D11 / Vulkan / OpenGL backend, MSAA (1x / 2x / 4x), and Voxelizer / Gray Sky toggles.</li>
        <li><strong>Quality &amp; Geometry</strong> — Texture mip override, FRM quality level, grass distance, CSG LOD distance, and <code>1x1</code> terrain/sky texture stubs.</li>
        <li><strong>Live JSON Preview</strong> — Merge custom Fast Flags and preview the generated <code>ClientAppSettings.json</code>.</li>
      </ul>
    </td>
  </tr>
</table>

---

## Quick Start

1. Download **`OptiStrap.exe`** from the [**Latest Release**](https://github.com/admissble/Optistrap/releases/latest).
2. Open **`OptiStrap.exe`** and go to the **Server Region** tab.
3. Enable **Lock Server Region on Join** and select **`Los Angeles, US`** (or any preferred region).
4. *(Optional, for pre-join region locking & Quick Join)* Paste your `.ROBLOSECURITY` cookie and click **Save Cookie** — it is encrypted locally using **Windows DPAPI** (`CurrentUser` scope) and never stored in plaintext.
5. Click **Play** on `roblox.com` or use **Quick Join by Place ID**.

---

## Supported Regions

<details>
<summary>View all 16 supported datacenter regions</summary>

<br />

| Region | Code | Coverage |
| :--- | :---: | :--- |
| **Los Angeles, US** | `LAX` | US-West (Southern California) |
| **San Jose, US** | `SJC` | US-West (Bay Area) |
| **Seattle, US** | `SEA` | US-West (Pacific Northwest) |
| **Dallas, US** | `DFW` | US-Central (Texas) |
| **Chicago, US** | `ORD` | US-Central (Midwest) |
| **Ashburn, US** | `IAD` | US-East (Virginia) |
| **New York, US** | `NYC` | US-East (NY / NJ) |
| **Miami, US** | `MIA` | US-Southeast (Florida) |
| **London, UK** | `LHR` | Europe (United Kingdom) |
| **Frankfurt, DE** | `FRA` | Europe (Germany) |
| **Amsterdam, NL** | `AMS` | Europe (Netherlands) |
| **Paris, FR** | `CDG` | Europe (France) |
| **Tokyo, JP** | `NRT` | Asia-Pacific (Japan) |
| **Singapore, SG** | `SIN` | Asia-Pacific (Singapore) |
| **Sydney, AU** | `SYD` | Oceania (Australia) |
| **Sao Paulo, BR** | `GRU` | South America (Brazil) |

</details>

---

## Building from Source

OptiStrap compiles as a single self-contained executable with zero external dependencies using the built-in Windows .NET Framework 4.x compiler (`csc.exe`):

```bat
git clone https://github.com/admissble/Optistrap.git
cd Optistrap
build.bat
```

### Verify Release Checksum

```powershell
Get-FileHash .\OptiStrap.exe -Algorithm SHA256
```
