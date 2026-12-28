# pc-eval

Tells you, in plain language, whether your Windows PC is good or bad, and why.

PC Evaluator checks the PC it runs on and gives it one score out of 10. It then
scores the six parts reviewers talk about and explains what each one means for you.
No technical knowledge needed, and nothing leaves your PC.

---

## The app

### What you see

**Your PC**

- **The answer:** "This is a good laptop. 7 / 10", plus its strongest and weakest parts.
- **Six scored parts:** processor (CPU), graphics (GPU), AI (NPU), display, memory (RAM)
  and storage. Select one to see what it does, what your PC has, and whether you can improve it.
- **What it can handle:** a yes, no or "with some waiting" for things like video calls,
  photo editing, new games and Windows' AI features.
- **Free fixes:** if your screen is set below what it can do, or your drive is nearly full,
  it says so and tells you what to do.
- **Screen sharpness check:** open *Display* to change the screen size or how far away you
  sit, and see whether you could still pick out single dots (what Apple calls "Retina").

**Compare laptops** scores up to three laptops next to your PC, using the same rules.
Every spec is one click away.

**Compare with Macs** says for each Mac whether it or your PC is ahead, and on what.

### How the score works

| Part | Counts for | Based on |
|------|-----------|----------|
| Processor | 25% | Geekbench 6 averages for that chip family |
| Memory | 20% | How much there is |
| Display | 20% | Sharpness at your distance, color range, refresh rate, HDR |
| Graphics | 15% | 3DMark Time Spy averages for that chip |
| Storage | 10% | Kind of drive and size |
| AI | 10% | NPU speed. Windows' AI features need 40 TOPS and 16 GB of memory |

| Score | 1–2 | 3–4 | 5–6 | 7–8 | 9–10 |
|-------|-----|-----|-----|-----|------|
| Means | Poor | Weak | OK | Good | Excellent |

The yardstick is a laptop you could buy new in 2026. It isn't a live speed test: the app
looks up your parts by name and uses rounded, published averages. A part that can't be
checked is left out of the score, never counted as zero.

To add or correct a chip, edit the table in `ProcessorLogic.cs` or `GraphicsLogic.cs`.
The scoring rules and wording are in `PcScoreLogic.cs`. The 2026 yardstick is set there too,
so review it once a year.

---

## For developers

The app is built with **.NET MAUI**, which uses **WinUI 3** on Windows.

### Project structure

```
src/
├── PCEval.sln                        # Visual Studio solution
├── PCEval/                           # .NET MAUI application
│   ├── MauiProgram.cs                # App entry point and DI setup
│   ├── AppShell.xaml / .cs           # The three tabs
│   ├── Controls/RatingControls.cs    # Score bar, rating colors and labels
│   ├── Models/                       # Detected hardware, the report, comparison data
│   ├── Services/
│   │   ├── PcScoreLogic.cs           # Scores and every plain-language sentence
│   │   ├── ProcessorLogic.cs         # Processor families: speed, year, NPU
│   │   ├── GraphicsLogic.cs          # Graphics chips: speed
│   │   ├── DisplayLogic.cs           # EDID parsing, color range, pixel density
│   │   ├── MacLineupLogic.cs         # Mac data and comparison
│   │   ├── OemCatalogLogic.cs        # Scores catalog laptops with the same rules
│   │   ├── PcSnapshotService.cs      # Checks the PC once, shared by every page
│   │   └── *Service.cs               # Read the hardware on each operating system
│   ├── ViewModels/                   # One per page, plus one per row
│   ├── Views/                        # OverviewPage ("Your PC"), OemComparePage, MacLineupPage
│   ├── Resources/Raw/oem-catalog.json  # Laptops on the comparison page
│   └── Platforms/
│       ├── Windows/WindowsHardware.cs  # Reads hardware with Win32 and registry calls
│       └── MacCatalyst, iOS, Android
└── PCEval.Tests/                     # xUnit tests for all the logic above
```

### Download & Install (pre-built releases)

Pre-built packages for every tagged release are published automatically on the
[GitHub Releases page](https://github.com/usivagna/pc-eval/releases).

| Platform | File | Notes |
|----------|------|-------|
| **Windows** (x64) | `PCEval-<version>-windows-x64.zip` | Extract and run `PCEval.exe` |
| **macOS** (Mac Catalyst) | `PCEval-<version>-macos.pkg` or `PCEval-<version>-macos.zip` | `.pkg` when available (double-click to install); otherwise `.zip` containing a `.app` bundle — drag to Applications. Allow the unsigned app in **System Settings → Privacy & Security**. |
| **Android** | `PCEval-<version>-android.apk` | Enable **Install unknown apps** for your browser/file manager before sideloading |

> **iOS** builds are not included in automated releases because they require an
> Apple Developer certificate. Build from source (see below) or use TestFlight.

### Requirements (build from source)

| Requirement | Version |
|-------------|---------|
| .NET SDK    | 9.0 or later |
| .NET MAUI workload | `dotnet workload install maui` |
| Windows target | Windows 10 1903 / SDK 10.0.19041+ |
| macOS target | Xcode 15+ (macOS 14+) |

### Install the MAUI workload (build from source)

```bash
dotnet workload install maui
```

### Build and run on Windows (WinUI 3)

```bash
cd src
dotnet build PCEval/PCEval.csproj -f net9.0-windows10.0.19041.0
dotnet run   --project PCEval/PCEval.csproj -f net9.0-windows10.0.19041.0
```

### Build and run on macOS

```bash
cd src
dotnet build PCEval/PCEval.csproj -f net9.0-maccatalyst
dotnet run   --project PCEval/PCEval.csproj -f net9.0-maccatalyst
```

### Run the unit tests (no MAUI workload needed)

```bash
cd src
dotnet test PCEval.Tests/PCEval.Tests.csproj
```

The tests cover scoring, processor and graphics lookup, both comparison pages, EDID
parsing, color range (Sutherland-Hodgman) and pixel density.

### Platform support

Windows is the platform this app is for. It reads everything without admin rights and
without starting other programs. On macOS and Linux only the processor and screens are
read, so the other parts show as "Not checked".

| Platform | Processor | Screens | Memory, storage, graphics, NPU |
|----------|-----------|---------|--------------------------------|
| Windows (WinUI 3) | Registry, Win32 | Display Configuration API, EDID | Win32, SMBIOS, registry |
| macOS | `sysctl`, `system_profiler` | `system_profiler`, `ioreg` | Not yet |
| Linux | `/proc/cpuinfo`, `lscpu` | `xrandr`, `/sys/class/drm/*/edid` | Not yet |

---

## Legacy Python Tools

The original Python/tkinter tools remain in the repository root for reference.



### Tab 1 – Display

Auto-detects all connected monitors and scores each one independently against
Apple Retina Display reference targets.

**Multi-monitor support:** when more than one monitor is connected a dropdown
selector appears in the Display tab allowing you to switch between displays.
Each display's detected specs and scorecard update independently.

**Detected per display (self-reported from OS / EDID):**

- Resolution, refresh rate, and adaptive sync range
- HDR support tier
- Colour gamut coverage — sRGB, DCI-P3, and Adobe RGB percentages from EDID
  chromaticity coordinates (Sutherland-Hodgman polygon clipping algorithm)
- Physical diagonal size (from EDID, auto-filled in the input field)
- ICC / colour profile name
- True Tone / ambient colour adjustment (macOS)
- Panel interface type, manufacturer, model, serial, and manufacture date

**Scorecard per display:**

| Metric | Target | Result |
|--------|--------|--------|
| Pixel Density (PPI) | ≥ min PPI for selected viewing distance | PASS / FAIL |
| DCI-P3 gamut | ≥ 95% | PASS / REVIEW / FAIL |
| Refresh Rate | ≥ 120 Hz | PASS / REVIEW / FAIL |
| HDR Support | HDR detected | PASS / FAIL |

An overall letter grade (A–F) is calculated from the four metrics.

### Tab 2 – Processor

Auto-detects the CPU / SoC and scores it across seven dimensions (single-core,
multi-core, memory bandwidth, GPU, ML performance, power efficiency, and core
count) vs the Apple M3 Pro baseline.

### Platform support

| Platform | Resolution / Refresh | EDID | ICC Profile | HDR / Sync |
|----------|---------------------|------|-------------|------------|
| macOS | `system_profiler` | `ioreg` | `~/Library/ColorSync/Profiles` | `system_profiler` |
| Linux | `xrandr` | `/sys/class/drm/*/edid` | Not currently detected | `xrandr` |
| Windows | WMI / PowerShell | `Get-PnpDevice` (Registry) | WMI | WMI |

### Running the tests

```bash
python3 -m unittest test_display_info -v
```

All 67 tests cover EDID parsing, gamut coverage calculation, polygon geometry,
scorecard logic, `get_display_info()`, and the `get_all_displays_info()`
multi-monitor API.

---

## Retina Display Checker (`retina_checker.py`)

A standalone Python/tkinter desktop GUI that tells you whether your display
qualifies as a **Retina Display** (as defined by Apple) based on your screen's
resolution, physical size, and your assumed viewing distance.

### How it works

Apple defines a Retina Display as one where the pixel density is high enough
that individual pixels cannot be distinguished by the human eye at a typical
viewing distance.  The threshold is derived from the eye's angular resolution
limit of **one arcminute**:

```
min_ppi = 1 / (distance_inches × tan(π / 10800))
        ≈ 3438 / distance_inches
```

The app computes your display's actual PPI from its resolution and physical
diagonal size, then compares it against the threshold for the selected viewing
distance.

### Requirements

| Requirement | Version |
|-------------|---------|
| Python | 3.8 or later |
| tkinter | bundled with Python on most platforms |

> **Linux users:** tkinter is sometimes shipped separately.  Install it with:
> ```bash
> # Debian / Ubuntu
> sudo apt-get install python3-tk
>
> # Fedora / RHEL
> sudo dnf install python3-tkinter
>
> # Arch
> sudo pacman -S tk
> ```
>
> **macOS / Windows:** tkinter is included with the standard Python installer
> from [python.org](https://www.python.org/downloads/) — no extra steps needed.

No third-party packages are required.

### Installation

```bash
# 1. Clone the repository
git clone https://github.com/usivagna/pc-eval.git
cd pc-eval

# 2. (Optional) create and activate a virtual environment
python3 -m venv .venv
source .venv/bin/activate   # Windows: .venv\Scripts\activate
```

### Running the app

```bash
python3 retina_checker.py
```

The window will open automatically and detect your screen's resolution.

#### Usage

1. **Screen diagonal** – type the physical diagonal size of your monitor in
   inches (e.g. `27` for a 27-inch monitor).  The value is printed on the box
   or can be found in your display's spec sheet.
2. **Viewing distance** – choose your typical distance from the screen using
   the dropdown menu.
3. The result updates instantly and shows:
   - Your display's computed **PPI**
   - The **minimum PPI** required for Retina at the selected distance
   - A green ✓ **Retina Display** or red ✗ **Not a Retina Display** verdict
   - A plain-English explanation of the result

### Running the tests

```bash
python3 -m unittest test_retina_checker -v
```

All 23 tests should pass.

