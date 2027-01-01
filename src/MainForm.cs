using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AdbDebloater
{
    public partial class MainForm : Form
    {
        // Controls
        TextBox txtAdb;
        Button btnBrowse;
        Button btnRefreshDev;
        ComboBox cmbDevice;
        Label lblInfo;
        TextBox txtSearch;
        ComboBox cmbFilter;
        Button btnCheckSafe;
        Button btnClear;
        Button btnExport;
        CheckBox chkExpert;
        ListView list;
        Button btnRemove;
        Button btnRestore;
        Button btnReload;
        Label lblSummary;
        TextBox txtLog;

        // State
        List<RowData> rows = new List<RowData>();
        bool loading;
        bool busy;
        DeviceInfo currentDevice;
        string logDir;
        string logFile;
        string appDir;
        string settingsFile;

        public class RowData
        {
            public PkgInfo Info;
            public bool Removed;
            public bool Checked;
        }

        class DeviceEntry
        {
            public DeviceInfo D;
            public override string ToString()
            {
                string tag = D.State == "device" ? "" : "  [" + D.State + "]";
                return D.Model + "  (" + D.Serial + ")" + tag;
            }
        }

        public MainForm()
        {
            appDir = Path.GetDirectoryName(Application.ExecutablePath);
            logDir = Path.Combine(appDir, "logs");
            try { Directory.CreateDirectory(logDir); } catch { }
            logFile = Path.Combine(logDir, "log-" + DateTime.Now.ToString("yyyyMMdd") + ".txt");
            settingsFile = Path.Combine(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AdbDebloater"),
                "settings.ini");

            BuildUi();
            LoadSettings();
            Log("ADB Debloater started. ADB: " + txtAdb.Text);
            Shown += delegate { RefreshDevices(); };
        }

        static Button MakeButton(string text, bool primary)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            b.Padding = new Padding(8, 3, 8, 3);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.BackColor = primary ? Color.FromArgb(37, 99, 235) : Color.White;
            b.ForeColor = primary ? Color.White : Color.FromArgb(31, 41, 55);
            b.FlatAppearance.BorderColor = primary ? Color.FromArgb(37, 99, 235) : Color.FromArgb(203, 213, 225);
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
            return b;
        }

        static Label MakeLabel(string text, bool bold)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.Font = new Font("Segoe UI", 9.5f, bold ? FontStyle.Bold : FontStyle.Regular);
            l.Margin = new Padding(0, 7, 4, 0);
            return l;
        }

        void BuildUi()
        {
            Text = "ADB Debloater - Android Bloatware Manager";
            Font = new Font("Segoe UI", 9.5f);
            BackColor = Color.FromArgb(245, 246, 248);
            ClientSize = new Size(1220, 800);
            MinimumSize = new Size(1000, 640);
            StartPosition = FormStartPosition.CenterScreen;

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 5;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 170f));

            // ---------- Header ----------
            FlowLayoutPanel header = new FlowLayoutPanel();
            header.FlowDirection = FlowDirection.TopDown;
            header.WrapContents = false;
            header.AutoSize = true;
            header.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            header.Dock = DockStyle.Fill;
            header.BackColor = Color.White;
            header.Padding = new Padding(12, 10, 12, 8);

            FlowLayoutPanel rowAdb = new FlowLayoutPanel();
            rowAdb.AutoSize = true;
            rowAdb.WrapContents = false;
            rowAdb.Margin = new Padding(0, 0, 0, 4);
            rowAdb.Controls.Add(MakeLabel("ADB executable:", true));
            txtAdb = new TextBox();
            txtAdb.Width = 420;
            txtAdb.Margin = new Padding(0, 4, 8, 0);
            rowAdb.Controls.Add(txtAdb);
            btnBrowse = MakeButton("Browse...", false);
            btnBrowse.Margin = new Padding(0, 1, 6, 0);
            btnBrowse.Click += delegate { BrowseAdb(); };
            rowAdb.Controls.Add(btnBrowse);
            btnRefreshDev = MakeButton("Refresh devices", true);
            btnRefreshDev.Margin = new Padding(0, 1, 0, 0);
            btnRefreshDev.Click += delegate { RefreshDevices(); };
            rowAdb.Controls.Add(btnRefreshDev);

            FlowLayoutPanel rowDev = new FlowLayoutPanel();
            rowDev.AutoSize = true;
            rowDev.WrapContents = false;
            rowDev.Margin = new Padding(0);
            rowDev.Controls.Add(MakeLabel("Device:", true));
            cmbDevice = new ComboBox();
            cmbDevice.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbDevice.Width = 430;
            cmbDevice.Margin = new Padding(0, 3, 10, 0);
            cmbDevice.SelectedIndexChanged += delegate { OnDeviceSelected(); };
            rowDev.Controls.Add(cmbDevice);
            lblInfo = new Label();
            lblInfo.AutoSize = true;
            lblInfo.ForeColor = Color.FromArgb(75, 85, 99);
            lblInfo.Margin = new Padding(0, 7, 0, 0);
            lblInfo.Text = "No device selected";
            rowDev.Controls.Add(lblInfo);

            header.Controls.Add(rowAdb);
            header.Controls.Add(rowDev);

            // ---------- Toolbar ----------
            FlowLayoutPanel toolbar = new FlowLayoutPanel();
            toolbar.Dock = DockStyle.Fill;
            toolbar.AutoSize = true;
            toolbar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            toolbar.WrapContents = true;
            toolbar.BackColor = Color.FromArgb(245, 246, 248);
            toolbar.Padding = new Padding(10, 8, 10, 4);

            toolbar.Controls.Add(MakeLabel("Search:", false));
            txtSearch = new TextBox();
            txtSearch.Width = 200;
            txtSearch.Margin = new Padding(0, 4, 12, 0);
            txtSearch.TextChanged += delegate { RebuildList(); };
            toolbar.Controls.Add(txtSearch);

            toolbar.Controls.Add(MakeLabel("Show:", false));
            cmbFilter = new ComboBox();
            cmbFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbFilter.Width = 190;
            cmbFilter.Margin = new Padding(0, 3, 12, 0);
            cmbFilter.Items.AddRange(new object[] {
                "All packages", "Safe to remove", "Optional", "Caution",
                "Do not remove", "Unknown / Unclassified", "Removed (restorable)"
            });
            cmbFilter.SelectedIndex = 0;
            cmbFilter.SelectedIndexChanged += delegate { RebuildList(); };
            toolbar.Controls.Add(cmbFilter);

            btnCheckSafe = MakeButton("Check all Safe", false);
            btnCheckSafe.Margin = new Padding(0, 1, 6, 0);
            btnCheckSafe.Click += delegate { CheckAllSafe(); };
            toolbar.Controls.Add(btnCheckSafe);

            btnClear = MakeButton("Clear checks", false);
            btnClear.Margin = new Padding(0, 1, 6, 0);
            btnClear.Click += delegate { ClearChecks(); };
            toolbar.Controls.Add(btnClear);

            btnExport = MakeButton("Export CSV...", false);
            btnExport.Margin = new Padding(0, 1, 12, 0);
            btnExport.Click += delegate { ExportCsv(); };
            toolbar.Controls.Add(btnExport);

            chkExpert = new CheckBox();
            chkExpert.Text = "Expert mode (allow unclassified packages)";
            chkExpert.AutoSize = true;
            chkExpert.ForeColor = Color.FromArgb(146, 64, 14);
            chkExpert.Margin = new Padding(0, 5, 0, 0);
            chkExpert.CheckedChanged += delegate { RebuildList(); };
            toolbar.Controls.Add(chkExpert);

            // ---------- Package list ----------
            list = new ListView();
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.CheckBoxes = true;
            list.FullRowSelect = true;
            list.HideSelection = false;
            list.GridLines = false;
            list.MultiSelect = true;
            list.BorderStyle = BorderStyle.FixedSingle;
            list.BackColor = Color.White;
            list.Font = new Font("Segoe UI", 9f);
            list.Columns.Add("Package", 265);
            list.Columns.Add("App / Component", 215);
            list.Columns.Add("Category", 135);
            list.Columns.Add("Status", 80);
            list.Columns.Add("Notes", 440);
            list.Margin = new Padding(10, 0, 10, 6);
            list.ItemCheck += OnItemCheck;
            list.MouseDoubleClick += OnListDoubleClick;
            list.Resize += delegate { FitColumns(); };

            // ---------- Actions ----------
            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.AutoSize = true;
            actions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            actions.WrapContents = true;
            actions.BackColor = Color.FromArgb(245, 246, 248);
            actions.Padding = new Padding(10, 2, 10, 6);

            btnRemove = MakeButton("Remove checked (0)", true);
            btnRemove.BackColor = Color.FromArgb(185, 28, 28);
            btnRemove.FlatAppearance.BorderColor = Color.FromArgb(185, 28, 28);
            btnRemove.Margin = new Padding(0, 2, 8, 0);
            btnRemove.Click += delegate { RemoveChecked(); };
            actions.Controls.Add(btnRemove);

            btnRestore = MakeButton("Restore checked (0)", true);
            btnRestore.BackColor = Color.FromArgb(21, 128, 61);
            btnRestore.FlatAppearance.BorderColor = Color.FromArgb(21, 128, 61);
            btnRestore.Margin = new Padding(0, 2, 8, 0);
            btnRestore.Click += delegate { RestoreChecked(); };
            actions.Controls.Add(btnRestore);

            btnReload = MakeButton("Reload packages", false);
            btnReload.Margin = new Padding(0, 3, 12, 0);
            btnReload.Click += delegate { ReloadPackages(); };
            actions.Controls.Add(btnReload);

            lblSummary = new Label();
            lblSummary.AutoSize = true;
            lblSummary.ForeColor = Color.FromArgb(75, 85, 99);
            lblSummary.Margin = new Padding(0, 8, 0, 0);
            lblSummary.Text = "";
            actions.Controls.Add(lblSummary);

            // ---------- Log ----------
            GroupBox logBox = new GroupBox();
            logBox.Text = "Activity log";
            logBox.Dock = DockStyle.Fill;
            logBox.Margin = new Padding(10, 0, 10, 10);
            logBox.ForeColor = Color.FromArgb(55, 65, 81);
            txtLog = new TextBox();
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.Dock = DockStyle.Fill;
            txtLog.BackColor = Color.FromArgb(24, 24, 27);
            txtLog.ForeColor = Color.FromArgb(228, 228, 231);
            txtLog.Font = new Font("Consolas", 9f);
            txtLog.BorderStyle = BorderStyle.None;
            logBox.Controls.Add(txtLog);
            logBox.Padding = new Padding(6, 4, 6, 6);

            root.Controls.Add(header, 0, 0);
            root.Controls.Add(toolbar, 0, 1);
            root.Controls.Add(list, 0, 2);
            root.Controls.Add(actions, 0, 3);
            root.Controls.Add(logBox, 0, 4);
            Controls.Add(root);

            UpdateCounts();
        }

        void FitColumns()
        {
            if (list.Columns.Count < 5) return;
            int fixedWidth = 265 + 215 + 135 + 80;
            int notes = Math.Max(180, list.ClientSize.Width - fixedWidth - 26);
            list.Columns[4].Width = notes;
        }

        // ---------------- Device handling ----------------

        void OnDeviceSelected()
        {
            if (loading) return;
            DeviceEntry de = cmbDevice.SelectedItem as DeviceEntry;
            if (de == null) return;
            LoadPackages(de.D);
        }

        void ReloadPackages()
        {
            DeviceEntry de = cmbDevice.SelectedItem as DeviceEntry;
            if (de == null) { RefreshDevices(); return; }
            LoadPackages(de.D);
        }

        void LoadPackages(DeviceInfo d)
        {
            if (busy) return;
            currentDevice = d;
            Cursor = Cursors.WaitCursor;
            try
            {
                if (d.State != "device")
                {
                    rows.Clear();
                    RebuildList();
                    lblInfo.Text = "Device " + d.Serial + " is " + d.State + " - unlock it and accept the USB debugging prompt.";
                    Log("Device " + d.Serial + " state is '" + d.State + "'.");
                    return;
                }

                HashSet<string> installed, removed;
                string error;
                if (!Adb.GetPackages(d.Serial, out installed, out removed, out error))
                {
                    rows.Clear();
                    RebuildList();
                    lblInfo.Text = "Could not read packages: " + error;
                    Log("PACKAGE LIST FAILED for " + d.Serial + ": " + error);
                    return;
                }

                rows.Clear();
                foreach (string p in installed)
                    rows.Add(new RowData { Info = Catalog.Get(p), Removed = false, Checked = false });
                foreach (string p in removed)
                    rows.Add(new RowData { Info = Catalog.Get(p), Removed = true, Checked = false });

                string model = Adb.GetProp(d.Serial, "ro.product.model");
                string release = Adb.GetProp(d.Serial, "ro.build.version.release");
                string sdk = Adb.GetProp(d.Serial, "ro.build.version.sdk");
                if (string.IsNullOrEmpty(model) || model.StartsWith("ERROR")) model = d.Model;

                lblInfo.Text = model + "  -  Android " + release + " (SDK " + sdk + ")  -  " +
                    installed.Count + " installed, " + removed.Count + " removed (restorable)";

                RebuildList();
                Log("Loaded " + installed.Count + " installed and " + removed.Count +
                    " restorable package(s) from " + d.Serial + " (" + model + ", Android " + release + ").");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        // ---------------- List rendering ----------------

        static string CategoryLabel(Tier t)
        {
            switch (t)
            {
                case Tier.Safe: return "\u25CF Safe to remove";
                case Tier.Optional: return "\u25CF Optional";
                case Tier.Caution: return "\u25CF Caution";
                case Tier.Critical: return "\u25CF Do not remove";
                default: return "\u25CF Unknown";
            }
        }

        static Color TierColor(Tier t)
        {
            switch (t)
            {
                case Tier.Safe: return Color.FromArgb(21, 128, 61);
                case Tier.Optional: return Color.FromArgb(161, 98, 7);
                case Tier.Caution: return Color.FromArgb(194, 65, 12);
                case Tier.Critical: return Color.FromArgb(185, 28, 28);
                default: return Color.FromArgb(71, 85, 105);
            }
        }

        bool CanCheck(RowData r)
        {
            if (r.Removed) return true;
            if (r.Info.Tier == Tier.Critical) return false;
            if (r.Info.Tier == Tier.Unknown) return chkExpert.Checked;
            return true;
        }

        bool MatchesFilter(RowData r)
        {
            string f = cmbFilter.SelectedItem as string;
            if (f == null || f == "All packages" || f.Length == 0) return true;
            if (f == "Removed (restorable)") return r.Removed;
            if (r.Removed) return false; // removed rows only shown under All / Removed filters
            if (f == "Safe to remove") return r.Info.Tier == Tier.Safe;
            if (f == "Optional") return r.Info.Tier == Tier.Optional;
            if (f == "Caution") return r.Info.Tier == Tier.Caution;
            if (f == "Do not remove") return r.Info.Tier == Tier.Critical;
            if (f == "Unknown / Unclassified") return r.Info.Tier == Tier.Unknown;
            return true;
        }

        static int TierOrder(Tier t)
        {
            switch (t)
            {
                case Tier.Safe: return 0;
                case Tier.Optional: return 1;
                case Tier.Caution: return 2;
                case Tier.Unknown: return 3;
                default: return 4;
            }
        }

        void RebuildList()
        {
            string q = txtSearch.Text.Trim();

            IEnumerable<RowData> view = rows.Where(MatchesFilter);
            if (q.Length > 0)
            {
                view = view.Where(r =>
                    r.Info.Package.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    r.Info.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    r.Info.Note.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0);
            }
            List<RowData> ordered = view
                .OrderBy(r => r.Removed ? 1 : 0)
                .ThenBy(r => TierOrder(r.Info.Tier))
                .ThenBy(r => r.Info.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            list.BeginUpdate();
            try
            {
                list.Items.Clear();
                foreach (RowData r in ordered)
                {
                    ListViewItem it = new ListViewItem(r.Info.Package);
                    it.SubItems.Add(r.Info.Name);
                    it.SubItems.Add(r.Removed ? "Removed" : CategoryLabel(r.Info.Tier));
                    it.SubItems.Add(r.Removed ? "Restorable" : "Installed");
                    it.SubItems.Add(r.Removed ? "Uninstalled for user 0 - can be restored" : r.Info.Note);
                    it.Tag = r;
                    it.Checked = r.Checked && CanCheck(r);
                    if (r.Removed) it.ForeColor = Color.Gray;
                    else it.ForeColor = TierColor(r.Info.Tier);
                    list.Items.Add(it);
                }
            }
            finally
            {
                list.EndUpdate();
            }
            FitColumns();
            UpdateCounts();
        }

        void OnItemCheck(object sender, ItemCheckEventArgs e)
        {
            RowData r = list.Items[e.Index].Tag as RowData;
            if (r == null) return;
            if (e.NewValue == CheckState.Checked && !CanCheck(r))
            {
                e.NewValue = CheckState.Unchecked;
                return;
            }
            r.Checked = e.NewValue == CheckState.Checked;
            BeginInvoke((MethodInvoker)delegate { UpdateCounts(); });
        }

        void OnListDoubleClick(object sender, MouseEventArgs e)
        {
            ListViewHitTestInfo hit = list.HitTest(e.Location);
            if (hit.Item == null) return;
            RowData r = hit.Item.Tag as RowData;
            if (r == null || !CanCheck(r)) return;
            hit.Item.Checked = !hit.Item.Checked;
        }

        void UpdateCounts()
        {
            int remove = rows.Count(r => r.Checked && !r.Removed);
            int restore = rows.Count(r => r.Checked && r.Removed);
            btnRemove.Text = "Remove checked (" + remove + ")";
            btnRestore.Text = "Restore checked (" + restore + ")";
            btnRemove.Enabled = remove > 0 && !busy;
            btnRestore.Enabled = restore > 0 && !busy;
            StyleAction(btnRemove, btnRemove.Enabled, Color.FromArgb(185, 28, 28));
            StyleAction(btnRestore, btnRestore.Enabled, Color.FromArgb(21, 128, 61));
            int shown = list.Items.Count;
            lblSummary.Text = shown + " shown  \u00B7  " + remove + " checked to remove  \u00B7  " +
                restore + " checked to restore";
        }

        static void StyleAction(Button b, bool enabled, Color accent)
        {
            if (enabled)
            {
                b.BackColor = accent;
                b.ForeColor = Color.White;
                b.FlatAppearance.BorderColor = accent;
            }
            else
            {
                b.BackColor = Color.FromArgb(229, 231, 235);
                b.ForeColor = Color.FromArgb(156, 163, 175);
                b.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219);
            }
        }

        void CheckAllSafe()
        {
            foreach (RowData r in rows)
            {
                if (!r.Removed && r.Info.Tier == Tier.Safe) r.Checked = true;
            }
            RebuildList();
        }

        void ClearChecks()
        {
            foreach (RowData r in rows) r.Checked = false;
            RebuildList();
        }
    }
}
