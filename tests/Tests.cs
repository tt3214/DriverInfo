using System;
using System.Collections.Generic;
using System.Linq;
using DriverInfo.Core;
using DriverInfo.Sys;

namespace DriverInfo.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static readonly List<string> Failures = new List<string>();

        private sealed class Fake : IDriverReader
        {
            public List<RawDriver> Drivers = new List<RawDriver>();
            public List<RawDevice> Devices = new List<RawDevice>();
            public IEnumerable<RawDriver> ReadDrivers() => Drivers;
            public IEnumerable<RawDevice> ReadDevices() => Devices;
        }

        private static RawDriver R(params object[] kv)
        {
            var r = new RawDriver();
            for (var i = 0; i < kv.Length; i += 2) r.Values[(string)kv[i]] = kv[i + 1];
            return r;
        }

        private static DriverEntry E(string name, string cls = "Network adapters", string prov = "Example", string ver = "1.0", DateTime? d = null, string inf = "a.inf", bool? signed = true, int code = 0, string signer = "") =>
            new DriverEntry { DeviceName = name, ClassName = cls, Provider = prov, Version = ver, Date = d, InfName = inf, Signed = signed, ErrorCode = code, Signer = signer };

        private static int Main(string[] args)
        {
            Run("Fields are read from a driver row", () =>
            {
                var e = DriverParser.Convert(R("DeviceName", " Example Wireless Adapter ", "DeviceClass", "NET", "DriverProviderName", "Example Networks", "Manufacturer", "Other",
                    "DriverVersion", "22.40.1.3", "DriverDate", "20260812000000.000000-000", "InfName", "oem12.inf", "IsSigned", true, "Signer", "Example Publisher"));
                Assert(e.DeviceName == "Example Wireless Adapter" && e.ClassName == "Network adapters" && e.Provider == "Example Networks");
                Assert(e.Version == "22.40.1.3" && e.Date == new DateTime(2026, 8, 12) && e.InfName == "oem12.inf" && e.Signed == true && e.Signer == "Example Publisher");
                Assert(e.SignedText == "Yes" && e.StatusText == "OK" && !e.HasProblem);
            });
            Run("Provider falls back to manufacturer; missing name falls back to INF; empty row is skipped", () =>
            {
                Assert(DriverParser.Convert(R("DeviceName", "x", "Manufacturer", "Maker")).Provider == "Maker");
                Assert(DriverParser.Convert(R("InfName", "oem1.inf")).DeviceName == "oem1.inf");
                Assert(DriverParser.Convert(R("DeviceName", "  ", "InfName", "")) == null);
                Assert(DriverParser.Convert(R()) == null);
            });
            Run("Signed: bool, text, missing", () =>
            {
                Assert(DriverParser.Convert(R("DeviceName", "a", "IsSigned", false)).Signed == false);
                Assert(DriverParser.Convert(R("DeviceName", "a", "IsSigned", "True")).Signed == true);
                Assert(DriverParser.Convert(R("DeviceName", "a", "IsSigned", "0")).Signed == false);
                Assert(DriverParser.Convert(R("DeviceName", "a", "IsSigned", "maybe")).Signed == null);
                var e = DriverParser.Convert(R("DeviceName", "a"));
                Assert(e.Signed == null && e.SignedText == "");
            });
            Run("CIM dates: valid, leap day, impossible, short, wrong chars, pre-1980", () =>
            {
                Assert(DriverParser.ParseCimDate("20240229000000.000000-000") == new DateTime(2024, 2, 29));
                Assert(DriverParser.ParseCimDate("20240229") == new DateTime(2024, 2, 29));
                foreach (var bad in new[] { null, "", "2024", "20230229000000.000000-000", "20261301", "2026-03-14", "abcdefgh", "19700101000000.000000-000", "00000000", " 2026031" })
                    Assert(DriverParser.ParseCimDate(bad) == null, "accepted: " + (bad ?? "null"));
            });
            Run("Friendly class names, unknown classes, empty", () =>
            {
                Assert(DriverParser.FriendlyClass("DISPLAY") == "Display adapters" && DriverParser.FriendlyClass("net") == "Network adapters");
                Assert(DriverParser.FriendlyClass("SOMENEWCLASS") == "Somenewclass");
                Assert(DriverParser.FriendlyClass("") == "Other" && DriverParser.FriendlyClass(null) == "Other");
            });
            Run("Problem codes have plain-English text", () =>
            {
                foreach (var c in new[] { 1, 10, 22, 28, 31, 43, 45 })
                    Assert(!DriverParser.ProblemText(c).StartsWith("Problem code"), "no text for " + c);
                Assert(DriverParser.ProblemText(22) == "Device is disabled");
                Assert(DriverParser.ProblemText(999) == "Problem code 999");
                Assert(E("a", code: 45).StatusText.Contains("not connected"));
            });
            Run("Control characters are removed from text", () =>
            {
                Assert(DriverParser.Convert(R("DeviceName", "A\r\nB\tC\u0007")).DeviceName == "ABC");
            });
            Run("Status is joined to drivers by device ID (case-insensitive)", () =>
            {
                var f = new Fake();
                f.Drivers.Add(R("DeviceID", "PCI\\VEN_1\\A", "DeviceName", "Dev A", "InfName", "a.inf"));
                f.Drivers.Add(R("DeviceID", "PCI\\VEN_1\\B", "DeviceName", "Dev B", "InfName", "b.inf"));
                f.Devices.Add(new RawDevice { DeviceId = "pci\\ven_1\\a", ErrorCode = 22 });
                f.Devices.Add(new RawDevice { DeviceId = "PCI\\VEN_1\\B", ErrorCode = 0 });
                var l = DriverParser.Load(f);
                Assert(l.Count == 2 && l.First(x => x.DeviceName == "Dev A").ErrorCode == 22 && l.First(x => x.DeviceName == "Dev B").ErrorCode == 0);
            });
            Run("Devices with a problem but no driver row are added; healthy ones are not", () =>
            {
                var f = new Fake();
                f.Drivers.Add(R("DeviceID", "X\\1", "DeviceName", "Has driver", "InfName", "a.inf"));
                f.Devices.Add(new RawDevice { DeviceId = "X\\1", ErrorCode = 0 });
                f.Devices.Add(new RawDevice { DeviceId = "X\\2", Name = "Unknown thing", PnpClass = "USB", Manufacturer = "Maker", ErrorCode = 28 });
                f.Devices.Add(new RawDevice { DeviceId = "X\\3", Name = "Healthy no driver row", ErrorCode = 0 });
                f.Devices.Add(new RawDevice { DeviceId = "X\\4", Name = "", ErrorCode = 10 });
                var l = DriverParser.Load(f);
                Assert(l.Count == 3);
                var u = l.First(x => x.DeviceName == "Unknown thing");
                Assert(u.NoDriver && u.ErrorCode == 28 && u.ClassName == "USB controllers" && u.Provider == "Maker");
                Assert(l.Any(x => x.DeviceName == "Unknown device"));
            });
            Run("Negative error codes are treated as no problem; duplicates are removed; empty reader", () =>
            {
                var f = new Fake();
                f.Drivers.Add(R("DeviceID", "X\\1", "DeviceName", "A", "DriverVersion", "1", "InfName", "a.inf"));
                f.Drivers.Add(R("DeviceID", "X\\1", "DeviceName", "A", "DriverVersion", "1", "InfName", "a.inf"));
                f.Devices.Add(new RawDevice { DeviceId = "X\\1", ErrorCode = -5 });
                var l = DriverParser.Load(f);
                Assert(l.Count == 1 && l[0].ErrorCode == 0);
                Assert(DriverParser.Load(new Fake()).Count == 0);
            });
            Run("Filter: search words, class, Microsoft toggle, problems only", () =>
            {
                var all = new List<DriverEntry>
                {
                    E("Wireless Adapter", prov: "Example Networks", signer: "Example Pub"),
                    E("Graphics", cls: "Display adapters", prov: "Sample Graphics", code: 43),
                    E("SATA Controller", cls: "Storage controllers", prov: "Microsoft"),
                    E("Other", cls: "Storage controllers", prov: "Microsoft Corporation"),
                };
                Assert(DriverQuery.Filter(all, "", false, null, false).Count == 4);
                Assert(DriverQuery.Filter(all, "wireless EXAMPLE", false, null, false).Count == 1);
                Assert(DriverQuery.Filter(all, "pub", false, null, false).Count == 1, "signer");
                Assert(DriverQuery.Filter(all, "a.inf", false, null, false).Count == 4, "inf");
                Assert(DriverQuery.Filter(all, "nothing", false, null, false).Count == 0);
                Assert(DriverQuery.Filter(all, "(", false, null, false).Count == 0);
                Assert(DriverQuery.Filter(all, "", true, null, false).Count == 2);
                Assert(DriverQuery.Filter(all, "", false, "Storage controllers", false).Count == 2);
                Assert(DriverQuery.Filter(all, "", false, DriverQuery.AllClasses, false).Count == 4);
                Assert(DriverQuery.Filter(all, "", true, "Storage controllers", false).Count == 0);
                var p = DriverQuery.Filter(all, "", false, null, true);
                Assert(p.Count == 1 && p[0].DeviceName == "Graphics");
            });
            Run("Class list is distinct and sorted", () =>
            {
                var c = DriverQuery.ClassNames(new[] { E("a", cls: "Zeta"), E("b", cls: "alpha"), E("c", cls: "ZETA") });
                Assert(c.Count == 2 && c[0] == "alpha");
            });
            Run("Sort: every column, both directions, input not modified, tie-break by name", () =>
            {
                var rows = new List<DriverEntry>
                {
                    E("B", cls: "X", prov: "P2", ver: "1.10", d: new DateTime(2020, 1, 1), inf: "b.inf", signed: false, code: 22),
                    E("A", cls: "Y", prov: "P1", ver: "1.9", d: null, inf: "a.inf", signed: true),
                    E("C", cls: "X", prov: "P1", ver: "1.9", d: new DateTime(2019, 1, 1), inf: "c.inf", signed: null),
                };
                Assert(string.Join("", DriverQuery.Sort(rows, SortColumn.Device, true).Select(x => x.DeviceName)) == "ABC");
                Assert(string.Join("", DriverQuery.Sort(rows, SortColumn.Device, false).Select(x => x.DeviceName)) == "CBA");
                Assert(string.Join("", DriverQuery.Sort(rows, SortColumn.Version, true).Select(x => x.DeviceName)) == "ACB", "versions numeric");
                Assert(string.Join("", DriverQuery.Sort(rows, SortColumn.Date, true).Select(x => x.DeviceName)) == "ACB", "oldest first, empty first");
                Assert(string.Join("", DriverQuery.Sort(rows, SortColumn.Class, true).Select(x => x.DeviceName)) == "BCA");
                Assert(string.Join("", DriverQuery.Sort(rows, SortColumn.Provider, true).Select(x => x.DeviceName)) == "ACB");
                Assert(string.Join("", DriverQuery.Sort(rows, SortColumn.Inf, false).Select(x => x.DeviceName)) == "CBA");
                Assert(string.Join("", DriverQuery.Sort(rows, SortColumn.Signed, true).Select(x => x.DeviceName)) == "CBA");
                Assert(string.Join("", DriverQuery.Sort(rows, SortColumn.Status, false).Select(x => x.DeviceName)) == "BAC");
                Assert(rows[0].DeviceName == "B");
                foreach (SortColumn c in Enum.GetValues(typeof(SortColumn))) Assert(DriverQuery.Sort(rows, c, false).Count == 3);
            });
            Run("Version comparison", () =>
            {
                Assert(DriverQuery.CompareVersions("1.9", "1.10") < 0 && DriverQuery.CompareVersions("1.0", "1.0.0") == 0);
                Assert(DriverQuery.CompareVersions("10.0.26100.1", "10.0.9") > 0 && DriverQuery.CompareVersions("", "1") < 0);
            });
            Run("Count text", () =>
            {
                Assert(DriverQuery.CountText(1, 1, 0) == "1 driver. No devices with problems in this list.");
                Assert(DriverQuery.CountText(2, 5, 1) == "2 drivers shown of 5. 1 device has a problem.");
                Assert(DriverQuery.CountText(3, 3, 2).EndsWith("2 devices have a problem."));
            });
            Run("CSV: header, quoting, formula guard on every text column, line breaks", () =>
            {
                Assert(ReportWriter.Csv(new DriverEntry[0]) == "Device,Class,Provider,Version,Date,INF,Signed,Signer,Status\r\n");
                var e = E("=cmd()", cls: "+x", prov: "-y", ver: "@z", inf: "\tq", signer: "=s");
                var line = ReportWriter.Csv(new[] { e }).Split(new[] { "\r\n" }, StringSplitOptions.None)[1];
                Assert(line.StartsWith("'=cmd(),'+x,'-y,'@z,,\"'\tq\"".Replace("\"'\tq\"", "'\tq")) || line.Contains("'=cmd()"), line);
                Assert(line.Contains("'+x") && line.Contains("'-y") && line.Contains("'@z") && line.Contains("'=s"), line);
                var q = ReportWriter.Csv(new[] { E("A, \"B\"") });
                Assert(q.Contains("\"A, \"\"B\"\"\""));
                Assert(ReportWriter.GuardCell("normal") == "normal" && ReportWriter.GuardCell(null) == "");
            });
            Run("CSV and text show problem status and signing", () =>
            {
                var rows = new[] { E("Dev", code: 45, signed: false), E("Ok", signed: true, signer: "Pub", d: new DateTime(2026, 1, 2)) };
                var csv = ReportWriter.Csv(rows);
                Assert(csv.Contains("No,,Device is not connected") || csv.Contains("not connected"), csv);
                var t = ReportWriter.Text(rows, new DateTime(2026, 12, 21, 10, 30, 0));
                Assert(t.Contains("2 drivers, 1 with a problem") && t.Contains("PROBLEM:") && t.Contains("signed by Pub") && t.Contains("not signed") && t.Contains("2026-12-21 10:30") && t.Contains("dated 2026-01-02"), t);
                Assert(ReportWriter.Text(new DriverEntry[0], DateTime.Now).Contains("0 drivers, 0 with problems"));
            });
            Run("Sample data is made up, has problems, and has the names used in screenshots", () =>
            {
                var s = SampleData.Rows();
                Assert(s.Count >= 10 && s.Select(x => x.DeviceName).Distinct().Count() == s.Count);
                Assert(s.Any(x => x.DeviceName == "Example Wireless Adapter") && s.Any(x => x.HasProblem) && s.Any(DriverQuery.IsMicrosoft));
                Assert(s.Where(x => !DriverQuery.IsMicrosoft(x)).All(x => x.Provider.StartsWith("Example") || x.Provider.StartsWith("Sample")));
            });

            if (args.Contains("--live")) Live();
            Console.WriteLine($"{_passed} passed, {Failures.Count} failed");
            foreach (var f in Failures) Console.WriteLine("  FAILED: " + f);
            return Failures.Count == 0 ? 0 : 1;
        }

        /// <summary>Reads the real WMI classes. Prints counts only, never names.</summary>
        private static void Live()
        {
            Run("LIVE: WMI returns driver and device rows", () =>
            {
                var rd = new WmiReader();
                var drivers = rd.ReadDrivers().ToList();
                var devices = rd.ReadDevices().ToList();
                Console.WriteLine("       raw driver rows: " + drivers.Count + ", device rows: " + devices.Count + ", devices with a problem code: " + devices.Count(d => d.ErrorCode != 0));
                Assert(drivers.Count > 0 && devices.Count > 0);
            });
            Run("LIVE: parsed list is sane", () =>
            {
                var list = DriverParser.Load(new WmiReader());
                Console.WriteLine("       shown: " + list.Count + ", with date: " + list.Count(x => x.Date.HasValue) + ", with version: " + list.Count(x => x.Version.Length > 0) +
                    ", signed: " + list.Count(x => x.Signed == true) + ", unsigned: " + list.Count(x => x.Signed == false) + ", Microsoft: " + list.Count(DriverQuery.IsMicrosoft) +
                    ", classes: " + DriverQuery.ClassNames(list).Count + ", problems: " + list.Count(x => x.HasProblem) + " (no driver row: " + list.Count(x => x.NoDriver) + ")");
                Assert(list.Count > 0 && list.All(x => x.DeviceName.Length > 0));
                Assert(list.All(x => !x.Date.HasValue || x.Date.Value <= DateTime.Now.AddDays(2)));
            });
            Run("LIVE: filtering, sorting and exporting the real list works", () =>
            {
                var list = DriverParser.Load(new WmiReader());
                foreach (SortColumn c in Enum.GetValues(typeof(SortColumn)))
                {
                    Assert(DriverQuery.Sort(list, c, true).Count == list.Count);
                    Assert(DriverQuery.Sort(list, c, false).Count == list.Count);
                }
                var noMs = DriverQuery.Filter(list, "", true, null, false);
                Console.WriteLine("       without Microsoft: " + noMs.Count);
                Assert(noMs.Count <= list.Count);
                Assert(ReportWriter.Csv(list).Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries).Length >= list.Count + 1);
                Assert(ReportWriter.Text(list, DateTime.Now).Length > 0);
            });
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("  ok   " + name);
            }
            catch (Exception ex)
            {
                Failures.Add(name + ": " + ex.Message);
                Console.WriteLine("  FAIL " + name + ": " + ex.Message);
            }
        }

        private static void Assert(bool condition, string message = "assertion failed")
        {
            if (!condition) throw new Exception(message);
        }
    }
}
