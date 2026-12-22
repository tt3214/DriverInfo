using System;
using System.Collections.Generic;

namespace DriverInfo.Core
{
    /// <summary>Made-up drivers for screenshots (WUH_SAMPLE=1), so a real PC's device list is never shown.</summary>
    public static class SampleData
    {
        public static List<DriverEntry> Rows()
        {
            DriverEntry E(string name, string cls, string prov, string ver, int y, int m, int d, string inf, bool? signed, string signer, int code = 0) =>
                new DriverEntry { DeviceName = name, ClassName = cls, Provider = prov, Version = ver, Date = y == 0 ? (DateTime?)null : new DateTime(y, m, d), InfName = inf, Signed = signed, Signer = signer, ErrorCode = code };
            return new List<DriverEntry>
            {
                E("Example Wireless Adapter", "Network adapters", "Example Networks", "22.40.1.3", 2026, 8, 12, "oem12.inf", true, "Example Networks Publisher"),
                E("Example Ethernet Controller", "Network adapters", "Example Networks", "10.62.4.1", 2025, 3, 5, "oem7.inf", true, "Example Networks Publisher"),
                E("Example Graphics Card", "Display adapters", "Sample Graphics Inc", "31.0.15.4", 2026, 10, 2, "oem41.inf", true, "Sample Graphics Inc"),
                E("Example HD Audio Device", "Sound, video and game controllers", "Sample Audio Ltd", "6.0.9500.1", 2024, 6, 21, "oem22.inf", true, "Sample Audio Ltd"),
                E("Example USB Host Controller", "USB controllers", "Sample Chipsets", "1.16.60.1", 2023, 11, 9, "oem3.inf", true, "Sample Chipsets"),
                E("Example Bluetooth Radio", "Bluetooth", "Example Networks", "23.20.0.4", 2026, 5, 18, "oem15.inf", true, "Example Networks Publisher"),
                E("Example Touchpad", "Mice and pointing devices", "Sample Input Co", "19.5.34.2", 2022, 2, 14, "oem9.inf", true, "Sample Input Co"),
                E("Example NVMe Storage Controller", "Storage controllers", "Sample Storage", "3.0.2.1", 2025, 9, 30, "oem18.inf", true, "Sample Storage"),
                E("Example Card Reader", "System devices", "Sample Chipsets", "10.0.2.4", 2021, 7, 7, "oem5.inf", true, "Sample Chipsets"),
                E("Example Fingerprint Sensor", "Biometric devices", "Sample Secure Ltd", "4.2.1.0", 2024, 1, 25, "oem27.inf", false, "", 52),
                E("Example Webcam", "Cameras", "Sample Vision", "10.0.1.2", 2020, 4, 3, "oem30.inf", true, "Sample Vision"),
                E("Example Serial Adapter", "Ports (COM and LPT)", "Sample Devices GmbH", "2.12.36", 2019, 10, 16, "oem11.inf", true, "Sample Devices GmbH", 10),
                E("Example Smart Dock", "Human interface devices", "Example Peripherals", "1.4.0.7", 0, 0, 0, "oem33.inf", null, "", 45),
                E("Example Monitor", "Monitors", "Sample Display Co", "1.0.0.0", 2018, 6, 21, "oem2.inf", true, "Sample Display Co"),
                E("Standard SATA AHCI Controller", "Storage controllers", "Microsoft", "10.0.26100.1", 2026, 6, 21, "mshdc.inf", true, "Microsoft Windows"),
                E("Microsoft Basic Display Adapter", "Display adapters", "Microsoft", "10.0.26100.1", 2026, 6, 21, "display.inf", true, "Microsoft Windows"),
            };
        }
    }
}
