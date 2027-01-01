using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace AdbDebloater
{
    public partial class MainForm
    {
        static string TierLabel(Tier t)
        {
            switch (t)
            {
                case Tier.Safe: return "Safe";
                case Tier.Optional: return "Optional";
                case Tier.Caution: return "Caution";
                case Tier.Critical: return "Do not remove";
                default: return "Unknown";
            }
        }

        // ---------------- Settings ----------------

        void LoadSettings()
        {
            string selected = null;
            try
            {
                if (File.Exists(settingsFile))
                {
                    foreach (string line in File.ReadAllLines(settingsFile))
                    {
                        if (line.StartsWith("adb=", StringComparison.OrdinalIgnoreCase))
                            selected = line.Substring(4).Trim();
                    }
                }
            }
            catch { }

            if (!string.IsNullOrEmpty(selected) && selected != "adb")
            {
                txtAdb.Text = selected;
                return;
            }
            if (File.Exists(@"C:\adb\adb.exe")) txtAdb.Text = @"C:\adb\adb.exe";
            else txtAdb.Text = "adb";
        }

        void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(settingsFile));
                File.WriteAllText(settingsFile, "adb=" + txtAdb.Text.Trim() + Environment.NewLine);
            }
            catch { }
        }

        void BrowseAdb()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Select adb.exe";
                dlg.Filter = "adb.exe|adb.exe|Executables (*.exe)|*.exe|All files (*.*)|*.*";
                try
                {
                    string cur = txtAdb.Text.Trim();
                    if (cur.Length > 0 && cur != "adb" && File.Exists(cur))
                        dlg.InitialDirectory = Path.GetDirectoryName(cur);
                }
                catch { }
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    txtAdb.Text = dlg.FileName;
                    RefreshDevices();
                }
            }
        }

        // ---------------- Logging ----------------

        void Log(string message)
        {
            string line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message;
            try
            {
                txtLog.AppendText(line + Environment.NewLine);
                txtLog.SelectionStart = txtLog.TextLength;
                txtLog.ScrollToCaret();
            }
            catch { }
            try
            {
                File.AppendAllText(logFile, DateTime.Now.ToString("yyyy-MM-dd ") + line + Environment.NewLine);
            }
            catch { }
        }

        // ---------------- Devices ----------------

        void RefreshDevices()
        {
            if (busy) return;
            string adb = txtAdb.Text.Trim();
            if (adb.Length == 0) adb = "adb";
            Adb.ExePath = adb;
            SaveSettings();

            string prev = null;
            DeviceEntry curEntry = cmbDevice.SelectedItem as DeviceEntry;
            if (curEntry != null) prev = curEntry.D.Serial;

            Cursor = Cursors.WaitCursor;
            try
            {
                List<DeviceInfo> devs = Adb.GetDevices();

                loading = true;
                cmbDevice.Items.Clear();
                int sel = -1;
                for (int i = 0; i < devs.Count; i++)
                {
                    DeviceEntry de = new DeviceEntry();
                    de.D = devs[i];
                    cmbDevice.Items.Add(de);
                    if (de.D.Serial == prev) sel = i;
                }
                if (sel < 0 && devs.Count > 0) sel = 0;
                loading = false;

                if (devs.Count == 0)
                {
                    currentDevice = null;
                    rows.Clear();
                    RebuildList();
                    lblInfo.Text = "No devices found - connect a device with USB debugging enabled.";
                    Log("No ADB devices found. ADB executable: " + adb);
                    return;
                }

                Log("Detected " + devs.Count + " device(s): " +
                    string.Join(", ", devs.Select(x => x.Model + " [" + x.Serial + "] " + x.State).ToArray()));

                cmbDevice.SelectedIndex = sel; // triggers OnDeviceSelected -> LoadPackages
            }
            finally
            {
                loading = false;
                Cursor = Cursors.Default;
            }
        }

        // ---------------- Remove ----------------

        void RemoveChecked()
        {
            if (busy) return;
            DeviceInfo d = currentDevice;
            if (d == null) return;

            List<RowData> sel = rows
                .Where(r => r.Checked && !r.Removed && CanCheck(r))
                .OrderBy(r => TierOrder(r.Info.Tier))
                .ThenBy(r => r.Info.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (sel.Count == 0) return;

            int risky = sel.Count(r => r.Info.Tier != Tier.Safe);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Remove " + sel.Count + " package(s) for user 0 on " + d.Model + " (" + d.Serial + ")?");
            sb.AppendLine();
            if (risky > 0)
            {
                sb.AppendLine("WARNING: " + risky + " of the selected package(s) are Optional / Caution / Unknown.");
                sb.AppendLine("Read the notes in the list before continuing.");
                sb.AppendLine();
            }
            int shown = 0;
            foreach (RowData r in sel)
            {
                if (shown < 30)
                    sb.AppendLine("  - " + r.Info.Package + "   (" + r.Info.Name + ")   [" + TierLabel(r.Info.Tier) + "]");
                shown++;
            }
            if (sel.Count > 30) sb.AppendLine("  ... and " + (sel.Count - 30) + " more");
            sb.AppendLine();
            sb.AppendLine("This uninstalls them for the current user only. They remain on the device");
            sb.AppendLine("and can be restored from this app at any time.");
            sb.AppendLine();
            sb.AppendLine("Continue?");

            DialogResult dr = MessageBox.Show(this, sb.ToString(), "Confirm removal",
                MessageBoxButtons.OKCancel,
                risky > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);
            if (dr != DialogResult.OK)
            {
                Log("Removal cancelled by user.");
                return;
            }

            busy = true;
            UpdateCounts();
            Cursor = Cursors.WaitCursor;
            int ok = 0;
            List<string> failed = new List<string>();
            try
            {
                foreach (RowData r in sel)
                {
                    string pkg = r.Info.Package;
                    if (!Adb.IsValidPackageName(pkg))
                    {
                        failed.Add(pkg);
                        Log("FAILED  " + pkg + " -> invalid package name");
                        continue;
                    }
                    string output;
                    bool success = Adb.Uninstall(d.Serial, pkg, out output);
                    if (success)
                    {
                        ok++;
                        r.Removed = true;
                        r.Checked = false;
                        Log("REMOVED " + pkg + "  (" + r.Info.Name + ")");
                    }
                    else
                    {
                        failed.Add(pkg);
                        Log("FAILED  " + pkg + " -> " + output.Replace("\r", " ").Replace("\n", " "));
                    }
                    Application.DoEvents();
                }
            }
            finally
            {
                busy = false;
                Cursor = Cursors.Default;
            }

            Log("Removal finished: " + ok + " succeeded, " + failed.Count + " failed.");
            string msg = ok + " package(s) removed.";
            if (failed.Count > 0)
                msg += "\n\nFailed (" + failed.Count + "):\n" + string.Join("\n", failed.Take(15).ToArray());
            MessageBox.Show(this, msg, "Removal complete", MessageBoxButtons.OK,
                failed.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);

            LoadPackages(d);
        }

        // ---------------- Restore ----------------

        void RestoreChecked()
        {
            if (busy) return;
            DeviceInfo d = currentDevice;
            if (d == null) return;

            List<RowData> sel = rows
                .Where(r => r.Checked && r.Removed)
                .OrderBy(r => r.Info.Package, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (sel.Count == 0) return;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Restore " + sel.Count + " package(s) for user 0 on " + d.Model + " (" + d.Serial + ")?");
            sb.AppendLine();
            foreach (RowData r in sel.Take(30))
                sb.AppendLine("  - " + r.Info.Package + "   (" + r.Info.Name + ")");
            if (sel.Count > 30) sb.AppendLine("  ... and " + (sel.Count - 30) + " more");
            sb.AppendLine();
            sb.AppendLine("Continue?");

            DialogResult dr = MessageBox.Show(this, sb.ToString(), "Confirm restore",
                MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
            if (dr != DialogResult.OK)
            {
                Log("Restore cancelled by user.");
                return;
            }

            busy = true;
            UpdateCounts();
            Cursor = Cursors.WaitCursor;
            int ok = 0;
            List<string> failed = new List<string>();
            try
            {
                foreach (RowData r in sel)
                {
                    string pkg = r.Info.Package;
                    if (!Adb.IsValidPackageName(pkg))
                    {
                        failed.Add(pkg);
                        Log("FAILED  " + pkg + " -> invalid package name");
                        continue;
                    }
                    string output;
                    bool success = Adb.Restore(d.Serial, pkg, out output);
                    if (success)
                    {
                        ok++;
                        r.Removed = false;
                        r.Checked = false;
                        Log("RESTORED " + pkg + "  (" + r.Info.Name + ")");
                    }
                    else
                    {
                        failed.Add(pkg);
                        Log("FAILED  " + pkg + " -> " + output.Replace("\r", " ").Replace("\n", " "));
                    }
                    Application.DoEvents();
                }
            }
            finally
            {
                busy = false;
                Cursor = Cursors.Default;
            }

            Log("Restore finished: " + ok + " succeeded, " + failed.Count + " failed.");
            string msg = ok + " package(s) restored.";
            if (failed.Count > 0)
                msg += "\n\nFailed (" + failed.Count + "):\n" + string.Join("\n", failed.Take(15).ToArray());
            MessageBox.Show(this, msg, "Restore complete", MessageBoxButtons.OK,
                failed.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);

            LoadPackages(d);
        }

        // ---------------- Export ----------------

        static string CsvEscape(string s)
        {
            if (s == null) return "";
            if (s.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) >= 0)
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        void ExportCsv()
        {
            if (list.Items.Count == 0)
            {
                MessageBox.Show(this, "Nothing to export.", "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Export package list";
                dlg.Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*";
                string model = currentDevice != null ? currentDevice.Model.Replace(' ', '_') : "device";
                dlg.FileName = "packages-" + model + "-" + DateTime.Now.ToString("yyyyMMdd") + ".csv";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Package,App / Component,Category,Status,Notes");
                int count = 0;
                foreach (ListViewItem it in list.Items)
                {
                    RowData r = it.Tag as RowData;
                    if (r == null) continue;
                    sb.AppendLine(
                        CsvEscape(r.Info.Package) + "," +
                        CsvEscape(r.Info.Name) + "," +
                        CsvEscape(r.Removed ? "Removed" : TierLabel(r.Info.Tier)) + "," +
                        CsvEscape(r.Removed ? "Restorable" : "Installed") + "," +
                        CsvEscape(r.Removed ? "Uninstalled for user 0" : r.Info.Note));
                    count++;
                }
                try
                {
                    File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                    Log("Exported " + count + " row(s) to " + dlg.FileName);
                    MessageBox.Show(this, "Exported " + count + " row(s) to:\n" + dlg.FileName, "Export CSV",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    Log("EXPORT FAILED: " + ex.Message);
                    MessageBox.Show(this, "Export failed: " + ex.Message, "Export CSV",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
