# Driver Information

See which device drivers are on this PC, which devices have problems, and save the list as CSV or a report.
Part of Windows Utility Hub. One small `.exe`, no installer, no administrator rights.

## Features
| Action | Notes |
|---|---|
| List | Device, class, provider, driver version, driver date, INF name, signed (yes/no) and signer. |
| Problems | Devices Windows reports as having a problem show a plain-English meaning for the error code (for example 10, 22, 28, 31, 43, 45, 52). Devices with no driver at all are included. |
| Filters | Search (several words must all match), device class, Hide Microsoft drivers, Problems only. |
| Sort | Click any column heading, or Oldest first for the driver date. Versions sort by number. |
| Save as CSV | UTF-8 with BOM. Cells starting with `=`, `+`, `-` or `@` get a leading apostrophe so a spreadsheet cannot run them as formulas. |
| Save report | A text file (.txt). |
| Open Device Manager | Starts `devmgmt.msc`. |
| Refresh | Reads the drivers again. |

Exports contain what is currently shown, and are only written when you choose a file.
**This tool cannot install, update or remove drivers.** Use Device Manager or Windows Update for that.

## How it works
- Reads `Win32_PnPSignedDriver` and `Win32_PnPEntity` through WMI (read-only). Status comes from `ConfigManagerErrorCode`.
- Querying can take several seconds, so it runs on a background thread and the window stays responsive.
- "Microsoft drivers" means the driver provider name starts with "Microsoft".

## Security
- Read-only local queries. No network requests, no telemetry, nothing stored.

## Build and test
```powershell
cd source; dotnet build -c Release            # bin\Release\net48\DriverInfo.exe
cd ..\tests; dotnet run -c Release            # unit tests with fake WMI data
dotnet run -c Release -- --live               # also queries real WMI; prints counts only
```

## Screenshots
`WUH_SAMPLE=1` shows made-up drivers so screenshots never reveal a real PC's devices.

## Download and verify
- Download `DriverInfo.exe` and `SHA256.txt` from the [latest release](https://github.com/tt3214/DriverInfo/releases/latest).
- Check the file before running it: `(Get-FileHash .\DriverInfo.exe -Algorithm SHA256).Hash` must equal the value in `SHA256.txt`.
- Or build it yourself from this source with the .NET SDK: `dotnet build source -c Release`, and run the tests with `dotnet run -c Release --project tests`.
- The exe is not code-signed yet, so Windows SmartScreen may warn on first run.

## Repository layout
- `source/`: the app. `tests/`: dependency-free test runner. `docs/`: testing notes. `assets/`: icon and screenshots.
- `shared/`: the window, theme and button code that every NeatExe tool compiles into its exe (an identical copy is in each tool's repository).

## More free Windows tools
Part of **[NeatExe](https://neatexe.com)**, a collection of free, portable Windows tools. See the [full list of tools](https://github.com/tt3214/windows-utility-hub), each open source with checksummed releases.

Tool page with download and checksum: https://neatexe.com/tools/driver-info

## Licence
[MIT](LICENSE).
