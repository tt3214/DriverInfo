using System;
using System.Collections.Generic;

namespace DriverInfo.Core
{
    public sealed class DriverEntry
    {
        public string DeviceName = "";
        public string ClassName = "";
        public string Provider = "";
        public string Version = "";
        public DateTime? Date;
        public string InfName = "";
        /// <summary>Null when Windows does not say.</summary>
        public bool? Signed;
        public string Signer = "";
        /// <summary>ConfigManagerErrorCode from Win32_PnPEntity. 0 means no problem.</summary>
        public int ErrorCode;
        /// <summary>True when the device has no signed-driver row at all (shown only because it has a problem).</summary>
        public bool NoDriver;

        public bool HasProblem => ErrorCode != 0;
        public string SignedText => Signed.HasValue ? (Signed.Value ? "Yes" : "No") : "";
        public string StatusText => ErrorCode == 0 ? "OK" : DriverParser.ProblemText(ErrorCode);
    }

    /// <summary>One row of Win32_PnPSignedDriver, as read from WMI (values are strings, ints or bools).</summary>
    public sealed class RawDriver
    {
        public Dictionary<string, object> Values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>One row of Win32_PnPEntity: only what is needed for status.</summary>
    public sealed class RawDevice
    {
        public string DeviceId = "";
        public string Name = "";
        public string PnpClass = "";
        public string Manufacturer = "";
        public int ErrorCode;
    }

    /// <summary>The only thing the parser needs from Windows. Tests supply fake data.</summary>
    public interface IDriverReader
    {
        IEnumerable<RawDriver> ReadDrivers();
        IEnumerable<RawDevice> ReadDevices();
    }
}
