using System;
using System.Collections.Generic;
using System.Management;
using DriverInfo.Core;

namespace DriverInfo.Sys
{
    /// <summary>Reads Win32_PnPSignedDriver and Win32_PnPEntity with WMI queries (read-only, no admin needed).</summary>
    public sealed class WmiReader : IDriverReader
    {
        private static readonly string[] DriverProps = { "DeviceID", "DeviceName", "DeviceClass", "Manufacturer", "DriverProviderName", "DriverVersion", "DriverDate", "InfName", "IsSigned", "Signer" };

        public IEnumerable<RawDriver> ReadDrivers()
        {
            var result = new List<RawDriver>();
            using (var s = new ManagementObjectSearcher("SELECT " + string.Join(", ", DriverProps) + " FROM Win32_PnPSignedDriver"))
            using (var rows = s.Get())
                foreach (ManagementBaseObject o in rows)
                {
                    using (o)
                    {
                        var r = new RawDriver();
                        foreach (var p in DriverProps)
                        {
                            var v = o[p];
                            if (v != null) r.Values[p] = v;
                        }
                        result.Add(r);
                    }
                }
            return result;
        }

        public IEnumerable<RawDevice> ReadDevices()
        {
            var result = new List<RawDevice>();
            using (var s = new ManagementObjectSearcher("SELECT DeviceID, Name, PNPClass, Manufacturer, ConfigManagerErrorCode FROM Win32_PnPEntity"))
            using (var rows = s.Get())
                foreach (ManagementBaseObject o in rows)
                {
                    using (o)
                    {
                        var code = o["ConfigManagerErrorCode"];
                        result.Add(new RawDevice
                        {
                            DeviceId = Convert.ToString(o["DeviceID"]) ?? "",
                            Name = Convert.ToString(o["Name"]) ?? "",
                            PnpClass = Convert.ToString(o["PNPClass"]) ?? "",
                            Manufacturer = Convert.ToString(o["Manufacturer"]) ?? "",
                            ErrorCode = code == null ? 0 : Convert.ToInt32(code),
                        });
                    }
                }
            return result;
        }
    }
}
