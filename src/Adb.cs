using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace AdbDebloater
{
    public class DeviceInfo
    {
        public string Serial;
        public string State;
        public string Model;
    }

    // Thin wrapper around the adb command line tool.
    public static class Adb
    {
        public static string ExePath = "adb";

        public static string Run(string args, int timeoutMs)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(ExePath, args);
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.CreateNoWindow = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                psi.StandardErrorEncoding = Encoding.UTF8;

                using (Process p = new Process())
                {
                    p.StartInfo = psi;
                    StringBuilder so = new StringBuilder();
                    StringBuilder se = new StringBuilder();
                    p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
                    {
                        if (e.Data != null) so.AppendLine(e.Data);
                    };
                    p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
                    {
                        if (e.Data != null) se.AppendLine(e.Data);
                    };
                    p.Start();
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    if (!p.WaitForExit(timeoutMs))
                    {
                        try { p.Kill(); } catch { }
                        return "ERROR: adb command timed out";
                    }
                    p.WaitForExit();
                    string outp = so.ToString().Trim();
                    string err = se.ToString().Trim();
                    if (outp.Length > 0) return outp;
                    return err;
                }
            }
            catch (Exception ex)
            {
                return "ERROR: " + ex.Message;
            }
        }

        public static List<DeviceInfo> GetDevices()
        {
            List<DeviceInfo> result = new List<DeviceInfo>();
            string outp = Run("devices -l", 15000);
            if (outp.StartsWith("ERROR:")) return result;

            foreach (string raw in outp.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                if (line.StartsWith("List of devices")) continue;
                if (line.StartsWith("*")) continue;
                if (line.StartsWith("adb ")) continue;
                if (line.StartsWith("Android Debug Bridge")) continue;

                Match m = Regex.Match(line, @"^(\S+)\s+(device|offline|unauthorized|recovery|sideload|bootloader|host)\b(.*)$");
                if (!m.Success) continue;

                DeviceInfo d = new DeviceInfo();
                d.Serial = m.Groups[1].Value;
                d.State = m.Groups[2].Value;
                string rest = m.Groups[3].Value;
                Match mm = Regex.Match(rest, @"model:(\S+)");
                d.Model = mm.Success ? mm.Groups[1].Value.Replace('_', ' ') : d.Serial;
                result.Add(d);
            }
            return result;
        }

        static HashSet<string> ParsePackageList(string output)
        {
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in output.Split('\n'))
            {
                string line = raw.Trim();
                if (line.StartsWith("package:"))
                {
                    string pkg = line.Substring(8).Trim();
                    if (pkg.Length > 0) set.Add(pkg);
                }
            }
            return set;
        }

        // Returns packages installed for user 0, and packages that exist on the
        // device but are currently uninstalled for user 0 (i.e. restorable).
        public static bool GetPackages(string serial, out HashSet<string> installed, out HashSet<string> removed, out string error)
        {
            installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            removed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            error = null;

            string cur = Run("-s " + serial + " shell pm list packages --user 0", 30000);
            if (cur.StartsWith("ERROR:")) { error = cur; return false; }
            string all = Run("-s " + serial + " shell pm list packages -u", 30000);
            if (all.StartsWith("ERROR:")) { error = all; return false; }

            installed = ParsePackageList(cur);
            HashSet<string> every = ParsePackageList(all);
            foreach (string p in every)
                if (!installed.Contains(p)) removed.Add(p);

            if (installed.Count == 0)
            {
                error = "No packages returned. Is the device unlocked and authorized for ADB?";
                return false;
            }
            return true;
        }

        public static string GetProp(string serial, string prop)
        {
            return Run("-s " + serial + " shell getprop " + prop, 8000).Trim();
        }

        public static bool IsValidPackageName(string pkg)
        {
            return !string.IsNullOrEmpty(pkg) && Regex.IsMatch(pkg, @"^[A-Za-z0-9_\.]+$");
        }

        public static bool Uninstall(string serial, string pkg, out string output)
        {
            output = Run("-s " + serial + " shell pm uninstall -k --user 0 " + pkg, 40000);
            return output.IndexOf("Success", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool Restore(string serial, string pkg, out string output)
        {
            output = Run("-s " + serial + " shell cmd package install-existing " + pkg, 40000);
            string low = output.ToLowerInvariant();
            if (low.StartsWith("error:")) return false;
            if (low.Contains("failure") || low.Contains("unknown package") || low.Contains("exception")) return false;
            return low.Contains("installed") || low.Contains("success");
        }
    }
}
