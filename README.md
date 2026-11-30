# Hospital Maintenance Tablet Prototype

A working prototype of a touchscreen interface for hospital maintenance technicians, built for an HCI assignment.

Designed for a 12" tablet in landscape (1280×800). A technician can log in, review assigned jobs, check safety isolation requirements, time their work and submit a completed job record.

The design comes from a hierarchical task analysis and a PHEA error analysis. The interface includes forcing functions, confirmation gates and an undo buffer to catch the errors those analyses predicted.

## Two versions — pick one

Both versions have the same screens, sample jobs, behaviour and hidden usability-test logging.

| | Option A — HTML | Option B — C# WinForms |
|---|---|---|
| Where | [`index.html`](index.html) | [`winforms/`](winforms/) |
| Needs | Any browser | Windows + Visual Studio 2022 (.NET desktop development workload) |
| Run | **[Open the prototype](https://soulsagate.github.io/hci-maintenance-prototype/)**, or open `index.html` | Open `winforms/TrustMaint.sln`, press **F5** |
| Display | 1280×800 frame in the browser | Fullscreen, 1280×800 frame centred (Esc exits) |
| Test results | Saved in the browser (`localStorage`) | Saved as `Documents\hci_<ID>.json` |

### Option A — HTML
Open the link above, or clone the repo and open `index.html` in any browser. It's a single file with no dependencies, best viewed at 1280×800 or on a tablet in landscape.

### Option B — C# WinForms (Visual Studio 2022)
1. Clone or download the repo (**Code → Download ZIP**) and extract it.
2. Open `winforms/TrustMaint.sln` in Visual Studio 2022.
3. Press **F5**.

It targets .NET 8. To use a different version, change `<TargetFramework>` in `winforms/TrustMaint.csproj`. See [`winforms/README.md`](winforms/README.md) for how the code is laid out.

## Usability-test logging (moderator only)
Testers can't see the logging. Start a session before reading out the task.

| Action | HTML | WinForms |
|---|---|---|
| Start session (asks for participant ID) | Ctrl+Shift+S | F6 or Ctrl+Shift+S |
| End early (abandoned task) | Ctrl+Shift+E | F7 or Ctrl+Shift+E |
| Show / export results | Ctrl+Shift+L (console table + copies JSON) | F8 or Ctrl+Shift+L (results window, Export JSON/CSV) |

The logger records timestamps only (screens, taps, safety-tick delay, pause reasons, undo use, missed taps). It stores no personal data.
