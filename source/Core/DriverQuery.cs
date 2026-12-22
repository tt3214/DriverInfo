using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace DriverInfo.Core
{
    public enum SortColumn { Device, Class, Provider, Version, Date, Inf, Signed, Status }

    public static class DriverQuery
    {
        public const string AllClasses = "All classes";

        public static bool IsMicrosoft(DriverEntry e) => e.Provider.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase);

        /// <summary>Case-insensitive match of every word against device, class, provider, version, INF and signer.</summary>
        public static List<DriverEntry> Filter(IEnumerable<DriverEntry> all, string search, bool hideMicrosoft, string className, bool problemsOnly)
        {
            var words = (search ?? "").Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            var useClass = !string.IsNullOrEmpty(className) && className != AllClasses;
            return all.Where(e =>
                (!hideMicrosoft || !IsMicrosoft(e)) &&
                (!problemsOnly || e.HasProblem) &&
                (!useClass || string.Equals(e.ClassName, className, StringComparison.OrdinalIgnoreCase)) &&
                words.All(w => Has(e.DeviceName, w) || Has(e.ClassName, w) || Has(e.Provider, w) || Has(e.Version, w) || Has(e.InfName, w) || Has(e.Signer, w))).ToList();
        }

        private static bool Has(string s, string w) => s.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0;

        public static List<string> ClassNames(IEnumerable<DriverEntry> all) =>
            all.Select(e => e.ClassName).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(c => c, StringComparer.CurrentCultureIgnoreCase).ToList();

        /// <summary>Stable sort. Ties (and empty values) fall back to the device name. Empty dates sort as oldest.</summary>
        public static List<DriverEntry> Sort(IEnumerable<DriverEntry> rows, SortColumn column, bool ascending)
        {
            Comparison<DriverEntry> primary;
            switch (column)
            {
                case SortColumn.Class: primary = (a, b) => Cmp(a.ClassName, b.ClassName); break;
                case SortColumn.Provider: primary = (a, b) => Cmp(a.Provider, b.Provider); break;
                case SortColumn.Version: primary = (a, b) => CompareVersions(a.Version, b.Version); break;
                case SortColumn.Date: primary = (a, b) => Nullable.Compare(a.Date, b.Date); break;
                case SortColumn.Inf: primary = (a, b) => Cmp(a.InfName, b.InfName); break;
                case SortColumn.Signed: primary = (a, b) => Nullable.Compare(a.Signed, b.Signed); break;
                case SortColumn.Status: primary = (a, b) => a.ErrorCode.CompareTo(b.ErrorCode); break;
                default: primary = (a, b) => Cmp(a.DeviceName, b.DeviceName); break;
            }
            var list = rows.Select((e, i) => new { e, i }).ToList();
            list.Sort((x, y) =>
            {
                var c = primary(x.e, y.e);
                if (!ascending) c = -c;
                if (c == 0) c = Cmp(x.e.DeviceName, y.e.DeviceName);
                return c != 0 ? c : x.i.CompareTo(y.i);
            });
            return list.Select(x => x.e).ToList();
        }

        private static int Cmp(string a, string b) => string.Compare(a, b, StringComparison.CurrentCultureIgnoreCase);

        /// <summary>Compares dotted versions number by number (1.9 before 1.10); non-numeric parts compare as text.</summary>
        public static int CompareVersions(string a, string b)
        {
            var pa = (a ?? "").Split('.', '-', '_', ' ');
            var pb = (b ?? "").Split('.', '-', '_', ' ');
            for (var i = 0; i < Math.Max(pa.Length, pb.Length); i++)
            {
                var x = i < pa.Length ? pa[i] : "";
                var y = i < pb.Length ? pb[i] : "";
                long vx, vy;
                var nx = long.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out vx);
                var ny = long.TryParse(y, NumberStyles.None, CultureInfo.InvariantCulture, out vy);
                int c;
                if (nx && ny) c = vx.CompareTo(vy);
                else if (x.Length == 0 && ny) c = vy == 0 ? 0 : -1;
                else if (y.Length == 0 && nx) c = vx == 0 ? 0 : 1;
                else c = string.Compare(x, y, StringComparison.OrdinalIgnoreCase);
                if (c != 0) return c;
            }
            return 0;
        }

        public static string FormatDate(DateTime? d) => d.HasValue ? d.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "";

        public static string CountText(int shown, int total, int problems)
        {
            var s = shown + (shown == 1 ? " driver" : " drivers");
            if (shown != total) s += " shown of " + total;
            s += ". ";
            s += problems == 0 ? "No devices with problems in this list." : problems + (problems == 1 ? " device has a problem." : " devices have a problem.");
            return s;
        }
    }
}
