using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace DriverInfo.Core
{
    public static class DriverParser
    {
        public static List<DriverEntry> Load(IDriverReader reader)
        {
            var devices = new Dictionary<string, RawDevice>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in reader.ReadDevices())
                if (!string.IsNullOrWhiteSpace(d.DeviceId)) devices[d.DeviceId.Trim()] = d;

            var result = new List<DriverEntry>();
            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var raw in reader.ReadDrivers())
            {
                var e = Convert(raw);
                if (e == null) continue;
                var id = Str(raw, "DeviceID");
                RawDevice dev;
                if (id.Length > 0 && devices.TryGetValue(id, out dev)) e.ErrorCode = Math.Max(0, dev.ErrorCode);
                if (id.Length > 0) seenIds.Add(id);
                var key = string.Join("\u0001", id, e.DeviceName, e.Version, e.InfName);
                if (seen.Add(key)) result.Add(e);
            }
            // Devices with a problem but no driver (for example "no driver installed") have no driver row. Show them too.
            foreach (var d in devices.Values)
            {
                if (d.ErrorCode <= 0 || seenIds.Contains(d.DeviceId.Trim())) continue;
                var name = Clean(d.Name);
                if (name.Length == 0) name = "Unknown device";
                result.Add(new DriverEntry
                {
                    DeviceName = name,
                    ClassName = FriendlyClass(d.PnpClass),
                    Provider = Clean(d.Manufacturer),
                    ErrorCode = d.ErrorCode,
                    NoDriver = true,
                });
            }
            return result;
        }

        /// <summary>Returns null when the row has no device name and no INF (nothing useful to show).</summary>
        public static DriverEntry Convert(RawDriver raw)
        {
            var name = Str(raw, "DeviceName");
            var inf = Str(raw, "InfName");
            if (name.Length == 0 && inf.Length == 0) return null;
            var provider = Str(raw, "DriverProviderName");
            if (provider.Length == 0) provider = Str(raw, "Manufacturer");
            return new DriverEntry
            {
                DeviceName = name.Length > 0 ? name : inf,
                ClassName = FriendlyClass(Str(raw, "DeviceClass")),
                Provider = provider,
                Version = Str(raw, "DriverVersion"),
                Date = ParseCimDate(Str(raw, "DriverDate")),
                InfName = inf,
                Signed = ParseBool(raw, "IsSigned"),
                Signer = Str(raw, "Signer"),
            };
        }

        public static string Clean(string s)
        {
            if (s == null) return "";
            var chars = s.Where(c => !char.IsControl(c)).ToArray();
            return new string(chars).Trim();
        }

        private static string Str(RawDriver r, string key)
        {
            object v;
            return r.Values.TryGetValue(key, out v) && v != null ? Clean(System.Convert.ToString(v, CultureInfo.InvariantCulture)) : "";
        }

        private static bool? ParseBool(RawDriver r, string key)
        {
            object v;
            if (!r.Values.TryGetValue(key, out v) || v == null) return null;
            if (v is bool) return (bool)v;
            var s = System.Convert.ToString(v, CultureInfo.InvariantCulture).Trim();
            if (s.Equals("true", StringComparison.OrdinalIgnoreCase) || s == "1") return true;
            if (s.Equals("false", StringComparison.OrdinalIgnoreCase) || s == "0") return false;
            return null;
        }

        /// <summary>CIM datetime such as 20230615000000.000000-000. Only the date part is used. Invalid or pre-1980 gives null.</summary>
        public static DateTime? ParseCimDate(string s)
        {
            if (s == null || s.Length < 8) return null;
            for (var i = 0; i < 8; i++) if (s[i] < '0' || s[i] > '9') return null;
            DateTime d;
            if (!DateTime.TryParseExact(s.Substring(0, 8), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return null;
            return d.Year < 1980 ? (DateTime?)null : d;
        }

        private static readonly Dictionary<string, string> Classes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "NET", "Network adapters" }, { "DISPLAY", "Display adapters" }, { "MEDIA", "Sound, video and game controllers" },
            { "AUDIOENDPOINT", "Audio inputs and outputs" }, { "USB", "USB controllers" }, { "HIDCLASS", "Human interface devices" },
            { "SYSTEM", "System devices" }, { "DISKDRIVE", "Disk drives" }, { "BLUETOOTH", "Bluetooth" }, { "CAMERA", "Cameras" },
            { "IMAGE", "Imaging devices" }, { "PRINTQUEUE", "Print queues" }, { "PRINTER", "Printers" }, { "MONITOR", "Monitors" },
            { "KEYBOARD", "Keyboards" }, { "MOUSE", "Mice and pointing devices" }, { "PROCESSOR", "Processors" },
            { "SCSIADAPTER", "Storage controllers" }, { "HDC", "IDE/ATA controllers" }, { "FIRMWARE", "Firmware" },
            { "SOFTWAREDEVICE", "Software devices" }, { "SOFTWARECOMPONENT", "Software components" }, { "EXTENSION", "Extensions" },
            { "BATTERY", "Batteries" }, { "BIOMETRIC", "Biometric devices" }, { "PORTS", "Ports (COM and LPT)" },
            { "VOLUME", "Storage volumes" }, { "CDROM", "DVD/CD-ROM drives" }, { "NETCLIENT", "Network clients" },
            { "NETSERVICE", "Network services" }, { "NETTRANS", "Network protocols" }, { "SMARTCARDREADER", "Smart card readers" },
            { "SENSOR", "Sensors" }, { "COMPUTER", "Computer" }, { "DOT4", "IEEE 1284.4 devices" }, { "1394", "IEEE 1394 controllers" },
            { "WPD", "Portable devices" }, { "MTD", "Memory technology devices" }, { "PCMCIA", "PCMCIA adapters" },
            { "HOSTCONTROLLER", "Host controllers" }, { "SECURITYDEVICES", "Security devices" }, { "XNACOMPOSITE", "Xbox accessories" },
            { "SYSTEMCOMPONENT", "System components" }, { "PROCESSORS", "Processors" }, { "MEMORY", "Memory" },
        };

        public static string FriendlyClass(string raw)
        {
            raw = Clean(raw);
            if (raw.Length == 0) return "Other";
            string f;
            if (Classes.TryGetValue(raw, out f)) return f;
            return char.ToUpperInvariant(raw[0]) + raw.Substring(1).ToLowerInvariant();
        }

        public static string ProblemText(int code)
        {
            switch (code)
            {
                case 0: return "Working properly";
                case 1: return "Not configured correctly";
                case 3: return "Driver may be corrupted or the PC is low on memory";
                case 10: return "Device cannot start";
                case 12: return "Cannot find enough free resources to use";
                case 14: return "Needs a restart to work properly";
                case 18: return "Driver needs to be reinstalled";
                case 19: return "Registry entry for the device is damaged";
                case 21: return "Windows is removing the device";
                case 22: return "Device is disabled";
                case 24: return "Device is missing, not working or has no drivers installed";
                case 28: return "Drivers are not installed";
                case 29: return "Disabled by the firmware (BIOS)";
                case 31: return "Device is not working properly: Windows cannot load the driver";
                case 32: return "A driver service is disabled";
                case 33: return "Windows cannot determine which resources the device needs";
                case 34: return "Resource settings must be set manually";
                case 35: return "The firmware (BIOS) lacks the settings needed";
                case 36: return "An interrupt (IRQ) conflict was found";
                case 37: return "Windows cannot initialize the driver";
                case 38: return "Windows cannot load the driver (a previous instance is still in memory)";
                case 39: return "Driver is corrupted or missing";
                case 40: return "Registry information for the driver is missing or damaged";
                case 41: return "Windows loaded the driver but cannot find the device";
                case 42: return "A duplicate device is already running";
                case 43: return "Windows stopped the device because it reported problems";
                case 44: return "An application or service shut the device down";
                case 45: return "Device is not connected";
                case 46: return "Windows cannot use the device because the system is shutting down";
                case 47: return "Prepared for safe removal";
                case 48: return "Driver is blocked because of known problems";
                case 49: return "Registry is too large to start new devices";
                case 50: return "Windows cannot apply all of the device's properties";
                case 51: return "Waiting for another device to start";
                case 52: return "Windows cannot verify the driver's digital signature";
                case 53: return "Reserved for use by the Windows hypervisor";
                case 54: return "Device failed during a reset";
                default: return "Problem code " + code;
            }
        }
    }
}
