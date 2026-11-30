# TrustMaint — WinForms port of the HTML prototype

C# / Windows Forms (.NET 8) version of the TrustMaint 12" tablet prototype: the same screens, functions, sample jobs and test logging as the HTML version, plus the changes from the WinForms build plan.

## Open and run
1. Open `TrustMaint.sln` in Visual Studio 2022. You need the **.NET desktop development** workload.
2. Press **F5**. The app opens fullscreen, with a fixed 1280×800 frame centred on the screen.
3. Press **Esc** to exit. Esc is ignored while a dialog is open, so it can't be used to skip the mandatory pause reason.

If your labs used a different .NET version, change `<TargetFramework>` in `TrustMaint.csproj` (for example `net6.0-windows`).

## Moderator hotkeys (invisible to testers)
| Keys | Action |
|---|---|
| Ctrl+Shift+S | Ask for the participant ID and start logging |
| Ctrl+Shift+E | End early (abandoned task): save and stop |
| Ctrl+Shift+L | Results panel: metrics, seconds per screen, event timeline, Export JSON/CSV, Copy, Delete |

Backup keys, in case another program takes the Ctrl+Shift shortcuts: **F6** start · **F7** end early · **F8** results.

Results are saved as `Documents\hci_<ID>.json`, one file per participant. A record is saved on submit, saved again on Undo, and saved if the app is closed mid-session.

## Where things are
| HTML | C# |
|---|---|
| `state`, `jobs` | `Models/AppState.cs`, `Models/Job.cs`, `Models/JobData.cs` |
| `showScreen` / overlays / onclick wiring | `MainForm.cs` |
| Screen 1 logic (login, Switch User, 3 s re-mask) | `MainForm.Login.cs` |
| Screen 2 logic (filters, cards) | `MainForm.JobList.cs` |
| Screens 3–4 (details, safety gate, map) | `MainForm.Details.cs` |
| Screen 5 / State 6–7 (timer engine, pause dialog) | `MainForm.Timer.cs` |
| Screen 8 (notes, photo, 00:00 override) | `MainForm.Complete.cs` |
| State 9–10 (summary dialog, 10 s Undo) | `MainForm.Submit.cs` |
| Test logger, hotkeys | `MainForm.Logging.cs`, `Logging/*` |
| Screen layouts (one UserControl each) | `Screens/*` |
| Pause / summary dialogs (ShowDialog) | `Dialogs/Dialogs.cs` |
| Custom-painted controls, colours, maps | `UI/*` |

Function names match the HTML (`selectJob` → `SelectJob`, `confirmFinalSubmission` → `ConfirmFinalSubmission`, …).

## Differences from the HTML version
- **Locked buttons** (Start Timer, Confirm Pause, Submit, LOG IN while signing in) look disabled but still receive taps. A tap is logged as `disabled-tap`, and on Start Timer the safety row flashes "Tick the safety check first".
- **Maps** are drawn with `Graphics` straight from the SVG coordinates instead of from a PNG, so the room labels, pin, route and highlight all change per job.
- **Touch scrolling:** the job list and fault description use a custom drag-to-scroll view (`UI/TouchScroll.cs`). Content follows the finger, keeps gliding after a flick, and the mouse wheel and touchpad scroll smoothly. Drags are never counted as taps or dead taps.
- **Size:** the app runs DPI-unaware with GDI scaling, so 1 design px = 1 browser CSS px. On a 150% display, such as a 1920×1200 laptop, the 1280×800 frame is drawn 1.5× and fills the screen, just like the browser.
- **Dead taps** are logged for taps on anything that isn't a control, including the gaps between job cards.
- The **results panel** only opens with Ctrl+Shift+L, so a tester never sees their own results. To open it automatically when the Undo window ends, set `AutoOpenResultsAfterUndoWindow` in `MainForm.cs`.
- Screens are built in code, not in the Designer, so the files open as code (`DesignerCategory("Code")`).
