# Driver Information: testing record

Only results that were actually observed are recorded here.

## Environment
| | |
|---|---|
| OS | Windows 11 Home 26H2 (build 26300) |
| Date | 2026-12-21 |
| Rights | Standard (not elevated) process |

## Automated tests
`cd tests; dotnet run -c Release -- --live`: 21 passed, 0 failed (18 unit, 3 live).
- Unit tests, using fake WMI data through the `IDriverReader` interface: field parsing, CIM dates (leap day, impossible, short, pre-1980), signed flag variants,
  provider fallback, friendly class names, problem-code text, control characters, joining status by device ID, problem devices without a driver row,
  negative codes, duplicates, empty reader, filters (search words, class, Microsoft toggle, problems only), sorting (all columns, both directions, numeric versions,
  tie-break, input not modified), count text, CSV (formula guard, quoting, header), text report, sample data.
- Live tests, querying real WMI and printing counts only: driver and device rows are returned, the parsed list is sane (names, no future dates), every sort works,
  the Microsoft filter works, and CSV/text export of the real list succeeds.

## Manual checks
- [x] The release exe was started on this PC in normal (real) mode and polled for 12 seconds with no input: the window never reported "not responding" (loading runs on a background thread).
- [x] Found and fixed a busy loop in the column-width code (infinite resize) that froze the window; the sample and real runs stay responsive after the fix.
- [x] Sample data renders in light and dark mode; columns were widened after the first capture clipped dates and status.
- [x] Release exe: 92672 bytes, Microsoft Defender found no threats. The real device list was not captured or stored.

## Not tested
- [ ] The Save as CSV and Save report dialogs in the real window (the text they write is unit tested; the dialog and file write were not clicked).
- [ ] Opening the exported CSV in Excel or another spreadsheet.
- [ ] The Open Device Manager and Refresh buttons (not clicked; no mouse or keyboard automation was used).
- [ ] Typing in the search box, the class drop-down, the filter check boxes and column-heading clicks in the real window (the logic is unit tested).
- [ ] A PC that actually has devices with problems: this PC reported none, so the red problem rows and problem-only view were only checked with sample data and unit tests.
- [ ] Very slow WMI (minutes), WMI service stopped or damaged, a failure message shown in the window.
- [ ] 32-bit Windows, Windows 10, high DPI (150 % and above), screen readers.
