# Changelog

## 1.0.0 - 2026-12-21
- First release: list device drivers (device, class, provider, version, date, INF, signed, signer) read from Windows with WMI.
- Devices with a problem show what the Windows error code means; Problems only filter.
- Search, class drop-down, Hide Microsoft drivers, sort by any column, Oldest first.
- Save as CSV (formula-safe, UTF-8 with BOM) or a text report. Open Device Manager and Refresh buttons.
- Loads on a background thread so the window never freezes. Read-only: no driver install, update or removal.
- Follows the Windows light or dark mode setting.
