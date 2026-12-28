# PC Evaluator

Tells you, in plain language, whether your Windows PC is good or bad, and why.

https://github.com/user-attachments/assets/02dc0849-791d-418b-8017-d67d0f593feb

## Get it

1. **[Download PCEval-Setup.exe](https://github.com/usivagna/pc-eval/releases/latest/download/PCEval-Setup.exe)**
2. Open it and select **Install**. You don't need an administrator password.
3. Read your score. Next time, open **PC Evaluator** from the Start menu.

It works on Windows 11, and on Windows 10 version 2004 or later. Nothing it finds leaves your PC.

> **If Windows warns you:** that's because the app isn't signed, not because something is wrong with it.
> If your browser asks, select **Keep**. If Windows says it protected your PC, select **More info**, then **Run anyway**.

To remove it, go to **Settings > Apps > Installed apps**.

## Use it

**Your PC** opens first and checks your PC by itself.

- **The answer:** one score out of 10, plus the strongest and weakest parts.
- **Six scored parts:** processor (CPU), graphics (GPU), AI (NPU), display, memory (RAM)
  and storage. Select one to see what it does, what your PC has, and whether you can improve it.
- **What it can handle:** a yes, no or "with some waiting" for things like video calls,
  photo editing, new games and Windows' AI features.
- **Free fixes:** if your screen is set below what it can do, or your drive is nearly full,
  it says so and tells you what to do.
- **Screen sharpness check:** open *Display* to change the screen size or how far away you
  sit, and see whether you could still pick out single dots (what Apple calls "Retina").

**Compare laptops** scores three new computers next to your PC, using the same rules.

- **Choose any of 317 Windows laptops and 15 Macs.** Select a laptop's name to open the list. Search it by
  name, brand or chip, or narrow it down by brand, price and kind.
- **See every spec side by side,** with a check mark on the best one. **See in store** opens the page
  the price came from.

**Compare with Macs** says for each Mac whether it or your PC is ahead, and on what.

## How the score works

| Part | Counts for | Based on |
|------|-----------|----------|
| Processor | 25% | Geekbench 6 averages for that chip family |
| Memory | 20% | How much there is |
| Display | 20% | Sharpness at your distance, color range, refresh rate, HDR |
| Graphics | 15% | 3DMark Time Spy averages for that chip |
| Storage | 10% | Kind of drive and size |
| AI | 10% | NPU speed. Windows' AI features need 40 TOPS and 16 GB of memory. Macs go by memory, because Apple gives no speed for its newest AI chips |

| Score | 1–2 | 3–4 | 5–6 | 7–8 | 9–10 |
|-------|-----|-----|-----|-----|------|
| Means | Poor | Weak | OK | Good | Excellent |

The yardstick is a laptop you could buy new in 2026. It isn't a live speed test: the app
looks up your parts by name and uses rounded, published averages. A part that can't be
checked is left out of the score, never counted as zero.

## Where the numbers come from

Everything was last checked in **December 2026**.

| What | Source |
|------|--------|
| Processor speeds | Geekbench 6 averages from Notebookcheck and EveryMac |
| Graphics speeds | 3DMark Time Spy averages from Notebookcheck. Macs can't run that test, so theirs are worked out from 3DMark Steel Nomad Light |
| 15 Macs | Specs and US prices from apple.com, for the cheapest version of each |
| 317 Windows laptops | Specs from the makers' own sites, Best Buy and, for a few screens, published reviews. Each is the cheapest version we found new, at the US price of the store it links to |

The laptops are from Acer, Alienware, ASUS, Dell, Framework, Gigabyte, HP, Lenovo, LG, Microsoft, MSI,
Razer and Samsung. Chromebooks, refurbished PCs and anything that wasn't on sale are left out. When a
detail isn't published, the app says so. A screen with no stated refresh rate or color range is scored
as a basic one.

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
│   │   ├── OemCatalogLogic.cs        # Scores, searches and sorts the laptops and Macs
│   │   ├── PcSnapshotService.cs      # Checks the PC once, shared by every page
│   │   └── *Service.cs               # Read the hardware on each operating system
│   ├── ViewModels/                   # One per page, plus one per row
│   ├── Views/                        # OverviewPage ("Your PC"), OemComparePage, LaptopPickerPage, MacLineupPage
│   ├── Resources/Raw/oem-catalog.json  # Laptops on the comparison page
│   └── Platforms/
│       ├── Windows/WindowsHardware.cs  # Reads hardware with Win32 and registry calls
│       └── MacCatalyst, iOS, Android
└── PCEval.Tests/                     # xUnit tests for all the logic above
```

### Keep it up to date

New chips and laptops come out all the time, so check these about once a year:

- **Chips:** the tables in `ProcessorLogic.cs` and `GraphicsLogic.cs`.
- **Macs:** the list in `MacLineupLogic.cs`.
- **Windows laptops:** `Resources/Raw/oem-catalog.json`, one per line. Leave out whatever the maker doesn't say.
  The tests fail if a laptop has a processor the app has no figures for.
- **What counts as good:** the scoring rules and wording in `PcScoreLogic.cs`.
- **The date people see:** at the bottom of `OemComparePage.xaml`, at the top of `MacLineupPage.xaml`, and above.

### What you need to build it

- Windows 11, or Windows 10 version 2004 or later
- The .NET 9 SDK. `global.json` picks it, because newer ones refuse to build .NET 9 apps
- The .NET MAUI tools: `dotnet workload install maui`

### Build and run it

```bash
cd src
dotnet build PCEval/PCEval.csproj -f net9.0-windows10.0.19041.0
dotnet run   --project PCEval/PCEval.csproj -f net9.0-windows10.0.19041.0
```

### Run the unit tests (no MAUI tools needed)

```bash
cd src
dotnet test PCEval.Tests/PCEval.Tests.csproj
```

The tests cover scoring, processor and graphics lookup, both comparison pages, EDID
parsing, color range (Sutherland-Hodgman) and pixel density.

### Publish a release

1. On GitHub, go to **Actions > Release > Run workflow**.
2. Leave the branch on `main`, type a version such as `1.0.0`, and select **Run workflow**.

Pushing a tag such as `v1.0.0` does the same. A few minutes later the release has two files:

| File | For |
|------|-----|
| `PCEval-Setup.exe` | Most people. `src/installer.iss` makes it |
| `PCEval-<version>-windows-x64.zip` | People who don't want to install anything. Extract it all, then open `PCEval.exe` inside |

Pull requests run the tests and the same build, but never publish anything.

### Other platforms

This app is for Windows. It reads the hardware through the registry, Win32 and the data each
screen sends (EDID), without admin rights and without starting other programs.

The project also has Mac, iOS and Android versions, but they can't read the hardware yet.
Every part shows as "Not checked", so releases leave them out.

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

