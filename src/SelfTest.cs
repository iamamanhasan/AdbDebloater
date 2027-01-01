using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AdbDebloater
{
    // Read-only self test (never uninstalls anything). Run with:
    //   AdbDebloater.exe --selftest report.txt
    public static class SelfTest
    {
        static int pass = 0;
        static int fail = 0;
        static StringBuilder sb = new StringBuilder();

        static void Check(string what, bool condition)
        {
            if (condition) { pass++; sb.AppendLine("PASS  " + what); }
            else { fail++; sb.AppendLine("FAIL  " + what); }
        }

        static void ExpectTier(string pkg, Tier expected)
        {
            PkgInfo info = Catalog.Get(pkg);
            Check(pkg + " -> " + expected + " (got " + info.Tier + " \"" + info.Name + "\")", info.Tier == expected);
        }

        public static string Run()
        {
            pass = 0; fail = 0; sb.Length = 0;
            sb.AppendLine("ADB Debloater self-test - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine();

            // Catalog classification
            ExpectTier("com.google.android.music", Tier.Safe);
            ExpectTier("com.google.android.videos", Tier.Safe);
            ExpectTier("com.google.vr.apps.ornament", Tier.Safe);
            ExpectTier("com.felicanetworks.mfc", Tier.Safe);
            ExpectTier("com.verizon.mips.services", Tier.Safe);
            ExpectTier("com.google.android.apps.carrier.carrierwifi", Tier.Safe);
            ExpectTier("com.samsung.ecomm.global.in", Tier.Safe);
            ExpectTier("com.sec.android.app.samsungapps", Tier.Safe);
            ExpectTier("com.microsoft.skydrive", Tier.Safe);
            ExpectTier("com.facebook.katana", Tier.Safe);
            ExpectTier("com.opera.max.oem", Tier.Safe);
            ExpectTier("com.mygalaxy", Tier.Safe);
            ExpectTier("com.samsung.android.spaymini", Tier.Safe);
            ExpectTier("com.samsung.android.storyservice", Tier.Safe);
            ExpectTier("com.samsung.android.knox.securefolder", Tier.Optional);
            ExpectTier("com.android.sdm.plugins.connmo", Tier.Safe);
            ExpectTier("com.android.stk", Tier.Optional);
            ExpectTier("com.google.android.apps.messaging", Tier.Optional);
            ExpectTier("com.google.android.apps.maps", Tier.Optional);
            ExpectTier("com.vzw.apnlib", Tier.Caution);
            ExpectTier("com.android.omadm.service", Tier.Caution);
            ExpectTier("com.google.android.gms", Tier.Critical);
            ExpectTier("com.android.vending", Tier.Critical);
            ExpectTier("com.android.systemui", Tier.Critical);
            ExpectTier("com.google.android.as", Tier.Critical);
            ExpectTier("com.google.android.googlequicksearchbox", Tier.Critical);
            ExpectTier("com.sec.android.app.launcher", Tier.Critical);
            ExpectTier("com.sec.ims", Tier.Critical);
            ExpectTier("com.sec.unknown.thing", Tier.Unknown);
            ExpectTier("com.totally.unknown.package", Tier.Unknown);

            // Catalog sanity
            int safe = Catalog.All.Count(p => p.Tier == Tier.Safe);
            int opt = Catalog.All.Count(p => p.Tier == Tier.Optional);
            int cau = Catalog.All.Count(p => p.Tier == Tier.Caution);
            int crit = Catalog.All.Count(p => p.Tier == Tier.Critical);
            sb.AppendLine();
            sb.AppendLine("Catalog size: " + Catalog.All.Count() + " entries (Safe " + safe + ", Optional " + opt +
                ", Caution " + cau + ", Critical " + crit + ")");
            Check("catalog has safe entries", safe > 50);
            Check("catalog has optional entries", opt > 30);
            Check("catalog has caution entries", cau >= 3);

            // Package name validation
            Check("valid package name accepted", Adb.IsValidPackageName("com.example.app_2"));
            Check("shell metacharacters rejected", !Adb.IsValidPackageName("com.example; rm -rf /"));
            Check("empty name rejected", !Adb.IsValidPackageName(""));

            // ADB device enumeration (read-only)
            sb.AppendLine();
            Adb.ExePath = System.IO.File.Exists(@"C:\adb\adb.exe") ? @"C:\adb\adb.exe" : "adb";
            List<DeviceInfo> devs = Adb.GetDevices();
            sb.AppendLine("ADB: " + Adb.ExePath + " - devices found: " + devs.Count);
            foreach (DeviceInfo d in devs)
            {
                sb.AppendLine("  device: " + d.Model + " serial=" + d.Serial + " state=" + d.State);
                if (d.State == "device")
                {
                    HashSet<string> installed, removed;
                    string error;
                    if (Adb.GetPackages(d.Serial, out installed, out removed, out error))
                    {
                        sb.AppendLine("    packages: " + installed.Count + " installed, " + removed.Count + " restorable");
                        int unknown = 0, safeInst = 0;
                        foreach (string p in installed)
                        {
                            Tier t = Catalog.Get(p).Tier;
                            if (t == Tier.Unknown) unknown++;
                            if (t == Tier.Safe) safeInst++;
                        }
                        sb.AppendLine("    classification of installed: " + safeInst + " safe, " + unknown + " unclassified");
                    }
                    else
                    {
                        sb.AppendLine("    package list FAILED: " + error);
                    }
                }
            }

            sb.AppendLine();
            sb.AppendLine("RESULT: " + pass + " passed, " + fail + " failed");
            return sb.ToString();
        }
    }
}
