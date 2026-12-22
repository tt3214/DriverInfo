using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using DriverInfo.Core;
using DriverInfo.Sys;
using WUH.Shared;

namespace DriverInfo.UI
{
    public sealed class MainForm : UtilityForm
    {
        private const string AppName = "Driver Information";
        private static readonly string[] ColumnNames = { "Device", "Class", "Provider", "Version", "Date", "INF", "Signed", "Status" };
        private readonly StatusPanel _status;
        private readonly TextBox _search;
        private readonly ComboBox _class;
        private readonly CheckBox _hideMs;
        private readonly CheckBox _problems;
        private readonly ThemedListView _list;
        private readonly Label _count;
        private readonly Button _csv;
        private readonly Button _report;
        private readonly Button _refresh;
        private List<DriverEntry> _all = new List<DriverEntry>();
        private List<DriverEntry> _shown = new List<DriverEntry>();
        private SortColumn _sort = SortColumn.Device;
        private bool _ascending = true;
        private bool _loading;

        public MainForm() : base(AppName, "See the device drivers on this PC and which devices have problems.", 1100)
        {
            _status = NewStatusPanel();
            _status.Visible = false;
            Root.Controls.Add(_status);

            Root.Controls.Add(FieldLabel("Search"));
            _search = new TextBox
            {
                Width = ContentWidth,
                Font = new Font("Segoe UI", 11f),
                BackColor = Theme.InputBackground,
                ForeColor = Theme.Text,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, S(4), 0, S(4)),
                AccessibleName = "Search drivers",
            };
            Root.Controls.Add(_search);

            var filters = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, S(4)) };
            _class = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Width = S(240),
                BackColor = Theme.InputBackground,
                ForeColor = Theme.Text,
                Margin = new Padding(0, S(2), S(16), 0),
                AccessibleName = "Device class",
            };
            _class.Items.Add(DriverQuery.AllClasses);
            _class.SelectedIndex = 0;
            _hideMs = Option("Hide Microsoft drivers");
            _hideMs.Margin = new Padding(0, S(4), S(16), 0);
            _problems = Option("Problems only");
            _problems.Margin = new Padding(0, S(4), S(16), 0);
            var oldest = SecondaryButton("Oldest first", 110);
            oldest.Margin = new Padding(0);
            filters.Controls.AddRange(new Control[] { _class, _hideMs, _problems, oldest });
            Root.Controls.Add(filters);
            Root.Controls.Add(HintLabel("Click a column heading to sort. Problem devices show what the Windows error code means."));

            _list = new ThemedListView(Theme)
            {
                Size = new Size(ContentWidth, S(310)),
                Margin = new Padding(0, S(2), 0, S(6)),
                AccessibleName = "Drivers",
                ShowItemToolTips = true,
            };
            var widths = new[] { 220, 190, 140, 100, 90, 80, 70 };
            for (var i = 0; i < ColumnNames.Length; i++) _list.Columns.Add(ColumnNames[i], S(i < widths.Length ? widths[i] : 100));
            _list.ClientSizeChanged += (s, e) => FitLastColumn();
            _list.ColumnClick += (s, e) => SortBy((SortColumn)e.Column);
            Root.Controls.Add(_list);

            _count = new Label { AutoSize = true, MaximumSize = new Size(ContentWidth, 0), ForeColor = Theme.MutedText, Font = new Font("Segoe UI", 8.75f), Margin = new Padding(0, 0, 0, S(12)), UseMnemonic = false };
            Root.Controls.Add(_count);

            _csv = SecondaryButton("Save as CSV\u2026", 120);
            _report = SecondaryButton("Save report\u2026", 120);
            _refresh = SecondaryButton("Refresh", 90);
            var devmgr = PrimaryButton("Open Device Manager", 180);
            var close = SecondaryButton("Close");
            Root.Controls.Add(ButtonRow(close, devmgr, _refresh, _report, _csv));
            Root.Controls.Add(FooterLabel(
                "Version " + Version + "  \u00B7  Read-only: this tool cannot install, update or remove drivers. Use Open Device Manager for that. " +
                "Nothing is installed or sent over the internet."));

            _search.TextChanged += (s, e) => Apply();
            _class.SelectedIndexChanged += (s, e) => Apply();
            _hideMs.CheckedChanged += (s, e) => Apply();
            _problems.CheckedChanged += (s, e) => Apply();
            oldest.Click += (s, e) => { _sort = SortColumn.Date; _ascending = true; Apply(); };
            _refresh.Click += (s, e) => Reload();
            devmgr.Click += (s, e) => OpenDeviceManager();
            _csv.Click += (s, e) => Export(false);
            _report.Click += (s, e) => Export(true);
            close.Click += (s, e) => Close();
            CancelButton = close;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Reload();
            _search.Focus();
        }

        private bool _busy;

        /// <summary>Reads the drivers on a background thread so the window stays responsive (WMI can take many seconds).</summary>
        private void Reload()
        {
            if (_busy) return;
            SetBusy(true);
            ShowStatus(StatusKind.Info, "Reading drivers from Windows\u2026 this can take a few seconds.");
            var sample = Environment.GetEnvironmentVariable("WUH_SAMPLE") != null;
            System.Threading.Tasks.Task.Run(() =>
            {
                List<DriverEntry> rows = null;
                Exception error = null;
                try { rows = sample ? SampleData.Rows() : DriverParser.Load(new WmiReader()); }
                catch (Exception ex) { error = ex; }
                try { BeginInvoke((Action)(() => LoadDone(rows, error))); }
                catch (InvalidOperationException) { } // window closed while loading
            });
        }

        private void LoadDone(List<DriverEntry> rows, Exception error)
        {
            SetBusy(false);
            if (error != null)
            {
                ShowStatus(StatusKind.Error, "Windows would not let this tool read the list of drivers.", error.Message);
                return;
            }
            _all = rows;
            var keep = (string)_class.SelectedItem;
            _loading = true;
            _class.Items.Clear();
            _class.Items.Add(DriverQuery.AllClasses);
            foreach (var c in DriverQuery.ClassNames(_all)) _class.Items.Add(c);
            var idx = keep == null ? 0 : _class.Items.IndexOf(keep);
            _class.SelectedIndex = idx < 0 ? 0 : idx;
            _loading = false;
            Apply();
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            _refresh.Enabled = !busy;
            if (busy) _csv.Enabled = _report.Enabled = false;
            UseWaitCursor = false;
        }
        /// <summary>Gives the last column exactly the space left, so no horizontal scroll bar appears.</summary>
        private void FitLastColumn()
        {
            if (!_list.IsHandleCreated || _fitting) return;
            _fitting = true;
            try { FitLastColumnCore(); } finally { _fitting = false; }
        }

        private bool _fitting;

        private void FitLastColumnCore()
        {
            var used = 0;
            for (var i = 0; i < _list.Columns.Count - 1; i++) used += _list.Columns[i].Width;
            var w = Math.Max(S(60), _list.ClientSize.Width - used);
            if (_list.Columns[_list.Columns.Count - 1].Width != w) _list.Columns[_list.Columns.Count - 1].Width = w;
        }

        private void ShowStatus(StatusKind kind, string message, string detail = null)
        {
            _status.Show(kind, message, detail);
            _status.Visible = true;
        }

        private void SortBy(SortColumn column)
        {
            if (_sort == column) _ascending = !_ascending;
            else { _sort = column; _ascending = true; }
            Apply();
        }

        private void Apply()
        {
            if (_loading) return;
            _shown = DriverQuery.Sort(DriverQuery.Filter(_all, _search.Text, _hideMs.Checked, (string)_class.SelectedItem, _problems.Checked), _sort, _ascending);
            _list.BeginUpdate();
            _list.Items.Clear();
            var problems = 0;
            foreach (var r in _shown)
            {
                var tip = r.DeviceName + (r.Signer.Length > 0 ? "\r\nSigner: " + r.Signer : "") + (r.HasProblem ? "\r\nProblem code " + r.ErrorCode + ": " + r.StatusText : "");
                var item = new ListViewItem(r.DeviceName) { ToolTipText = tip };
                item.SubItems.Add(r.ClassName);
                item.SubItems.Add(r.Provider);
                item.SubItems.Add(r.Version);
                item.SubItems.Add(DriverQuery.FormatDate(r.Date));
                item.SubItems.Add(r.InfName);
                item.SubItems.Add(r.SignedText);
                item.SubItems.Add(r.HasProblem ? r.StatusText + " (code " + r.ErrorCode + ")" : r.NoDriver ? "No driver" : "OK");
                if (r.HasProblem) { item.ForeColor = Theme.Error; problems++; }
                _list.Items.Add(item);
            }
            for (var i = 0; i < _list.Columns.Count; i++)
                _list.Columns[i].Text = ColumnNames[i] + (i == (int)_sort ? (_ascending ? " \u25B2" : " \u25BC") : "");
            _list.EndUpdate();
            FitLastColumn();
            _count.Text = DriverQuery.CountText(_shown.Count, _all.Count, problems);
            _csv.Enabled = _report.Enabled = _shown.Count > 0 && !_busy;
            if (_all.Count == 0) ShowStatus(StatusKind.Info, "No drivers were found.");
            else if (_shown.Count == 0) ShowStatus(StatusKind.Info, "No driver matches your search and filters.");
            else _status.Visible = false;
        }

        private void OpenDeviceManager()
        {
            try { Process.Start(new ProcessStartInfo("devmgmt.msc") { UseShellExecute = true }); }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException)
            {
                ShowStatus(StatusKind.Error, "Windows could not open Device Manager.", "Right-click Start and choose Device Manager.");
            }
        }

        /// <summary>Saves what is currently shown (after search, filters and sort). Only runs when the user clicks and picks a file.</summary>
        private void Export(bool report)
        {
            using (var dlg = new SaveFileDialog
            {
                Title = report ? "Save report" : "Save as CSV",
                Filter = report ? "Text file (*.txt)|*.txt" : "CSV file (*.csv)|*.csv",
                FileName = "drivers",
                OverwritePrompt = true,
                AddExtension = true,
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var text = report ? ReportWriter.Text(_shown, DateTime.Now) : ReportWriter.Csv(_shown);
                    File.WriteAllText(dlg.FileName, text, new UTF8Encoding(true));
                    ShowStatus(StatusKind.Success, "Saved " + _shown.Count + (_shown.Count == 1 ? " driver" : " drivers") + ".", dlg.FileName);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    ShowStatus(StatusKind.Error, "The file could not be saved.", ex.Message);
                }
            }
        }
    }
}


