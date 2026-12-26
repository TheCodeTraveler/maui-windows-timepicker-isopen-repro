# .NET MAUI: `TimePicker.IsOpen` doesn't follow the clock on Windows

```csharp
timePicker.IsOpen = true;   // the clock opens
// The user presses Escape: the clock closes, IsOpen stays true and Closed isn't raised
timePicker.IsOpen = true;   // opens nothing
```

`IsOpen` also stays `false` when the user clicks the picker, and `IsOpen = false` raises `Closed` but leaves the clock open. `DatePicker` does all of this right.

## Run it

On Windows, with the .NET 11.0.100 SDK or a later patch:

```powershell
dotnet workload install maui-windows --version 11.0.100.1
dotnet build -c Release
.\bin\Release\net11.0-windows10.0.19041.0\win-x64\TimePickerRepro.exe
```

The page has a `TimePicker` and a `DatePicker`. Under each one, `IsOpen`, the `Opened` and `Closed` counts and whether its popup is on screen update as you go.

| Do this to each picker | Expected (`DatePicker`) | `TimePicker` |
| --- | --- | --- |
| Click **IsOpen = true**, then press Escape | `IsOpen` false, `Closed` raised | `IsOpen` stays true, `Closed` not raised |
| Then click **IsOpen = true** again | Opens | Nothing opens |
| Click the picker itself | `IsOpen` true, `Opened` raised | `IsOpen` stays false, `Opened` not raised |
| Click **IsOpen = true, then false after 3 seconds** | Closes | `Closed` raised, clock stays open |

Restart the app between rows.

## Workaround

[`TimePickerWorkaround.cs`](Platforms/Windows/TimePickerWorkaround.cs) follows the button that shows the clock and the clock's popup. To see it, set `REPRO_CASE` before starting the app:

```powershell
$env:REPRO_CASE = 'workaround'
.\bin\Release\net11.0-windows10.0.19041.0\win-x64\TimePickerRepro.exe
```

It relies on the control's template (a part named `FlyoutButton`). It doesn't cover Alt+Up and Alt+Down, which open the clock without clicking that button.

## Automated run

[The workflow](.github/workflows/repro.yml) runs on a GitHub `windows-latest` runner, at UTC and `en-US`. It runs four cases for `TimePicker`, `DatePicker` (control) and `TimePicker` with the workaround:

| Case | Steps |
| --- | --- |
| `escape` | `IsOpen = true`, Escape, `IsOpen = true` |
| `outside-click` | `IsOpen = true`, click outside, `IsOpen = true` |
| `click` | Click the picker, Escape |
| `close` | `IsOpen = true`, `IsOpen = false` |

Each case runs in its own app. The script sends the real Escape key and mouse clicks. The run is green only when `TimePicker` shows the bug, `DatePicker` is clean and the workaround makes `TimePicker` behave like `DatePicker`.

It uploads each case's log, pictures of the screen and the package versions.

## Versions

- .NET SDK 11.0.101 in CI (`global.json` asks for 11.0.100 or a later patch), workload set 11.0.100.1
- Microsoft.Maui.Controls 11.0.20
- Microsoft.WindowsAppSDK 2.5.1
