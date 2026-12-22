using System;
using System.Collections.Generic;
using System.Text;

namespace DriverInfo.Core
{
    public static class ReportWriter
    {
        public static readonly string[] Headers = { "Device", "Class", "Provider", "Version", "Date", "INF", "Signed", "Signer", "Status" };

        /// <summary>
        /// Cells that start with = + - @ (or a tab / carriage return) could run as a formula when the CSV is opened
        /// in a spreadsheet, so they get a leading apostrophe.
        /// </summary>
        public static string GuardCell(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var c = s[0];
            return c == '=' || c == '+' || c == '-' || c == '@' || c == '\t' || c == '\r' ? "'" + s : s;
        }

        public static string CsvCell(string s)
        {
            s = GuardCell(s);
            return s.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        }

        public static string Csv(IEnumerable<DriverEntry> rows)
        {
            var sb = new StringBuilder();
            sb.Append(string.Join(",", Headers)).Append("\r\n");
            foreach (var r in rows)
            {
                sb.Append(CsvCell(r.DeviceName)).Append(',')
                  .Append(CsvCell(r.ClassName)).Append(',')
                  .Append(CsvCell(r.Provider)).Append(',')
                  .Append(CsvCell(r.Version)).Append(',')
                  .Append(DriverQuery.FormatDate(r.Date)).Append(',')
                  .Append(CsvCell(r.InfName)).Append(',')
                  .Append(r.SignedText).Append(',')
                  .Append(CsvCell(r.Signer)).Append(',')
                  .Append(CsvCell(r.StatusText)).Append("\r\n");
            }
            return sb.ToString();
        }

        public static string Text(IEnumerable<DriverEntry> rows, DateTime generated)
        {
            var list = new List<DriverEntry>(rows);
            var problems = 0;
            foreach (var r in list) if (r.HasProblem) problems++;
            var sb = new StringBuilder();
            sb.Append("Driver information\r\n").Append(list.Count).Append(list.Count == 1 ? " driver" : " drivers")
              .Append(", ").Append(problems).Append(problems == 1 ? " with a problem" : " with problems")
              .Append(". Created ").Append(generated.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture)).Append(".\r\n\r\n");
            foreach (var r in list)
            {
                sb.Append(r.DeviceName);
                var parts = new List<string>();
                parts.Add(r.ClassName);
                if (r.Provider.Length > 0) parts.Add(r.Provider);
                if (r.Version.Length > 0) parts.Add("version " + r.Version);
                if (r.Date.HasValue) parts.Add("dated " + DriverQuery.FormatDate(r.Date));
                if (r.InfName.Length > 0) parts.Add(r.InfName);
                if (r.Signed.HasValue) parts.Add(r.Signed.Value ? "signed" + (r.Signer.Length > 0 ? " by " + r.Signer : "") : "not signed");
                if (r.HasProblem) parts.Add("PROBLEM: " + r.StatusText + " (code " + r.ErrorCode + ")");
                sb.Append("  (").Append(string.Join("; ", parts)).Append(")\r\n");
            }
            return sb.ToString();
        }
    }
}
