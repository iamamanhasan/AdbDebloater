# ADB Debloater

A lightweight Windows desktop app that debloats Android phones over ADB — safely, reversibly and without root.

One standalone `AdbDebloater.exe` (C# WinForms, .NET Framework 4.x). No installer, no dependencies beyond your existing `adb.exe`.

![ADB Debloater screenshot](docs/screenshot.png)

## Why

Debloating a phone usually means copy-pasting `pm uninstall --user 0` commands from random lists, hoping none of them breaks your phone. ADB Debloater gives you:

- a curated catalog that tells you **what is safe, optional or dangerous**;
- a GUI to search, tick and remove packages in batches;
- a one-click **restore** for anything you removed;
- hard blocks on core system packages;
- a log of every action.

It works with any Android device that ADB can see (USB, or Wi-Fi if already connected). It needs **no root** and does **not** require the phone to be rooted or unlocked.

## Features

- **Device detection** — lists connected ADB devices with model, Android version, installed and restorable package counts. ADB path is auto-detected (`C:\adb\adb.exe` or `adb` on `PATH`) and can be changed.
- **Built-in catalog (158 entries)** — Google, Samsung, Verizon/carrier, Facebook, FeliCa/Osaifu-Keitai, AOSP leftovers and more.
  - 🟢 **Safe to remove** — carrier bloat, preloads, telemetry, dead apps
  - 🟡 **Optional** — Google/Samsung feature apps you may not use
  - 🟠 **Caution** — packages tied to carrier provisioning (e.g. APN library, OMA-DM)
  - 🔴 **Do not remove** — core system components; the app refuses to uninstall them
  - ⚪ **Unknown** — not in the catalog; locked unless *Expert mode* is enabled
- **Remove checked** — confirmation dialog listing each package with its tier (extra warning for non-Safe selections), then runs `pm uninstall -k --user 0 <pkg>` package by package with a live log and summary.
- **Restore checked** — shows packages that are uninstalled for user 0 (read from the device, not just the app's history) and restores them with `cmd package install-existing <pkg>`.
- **Search & filters** — filter by category or *Removed (restorable)*; search package, app name or notes.
- **Check all Safe**, **Clear checks**, **Reload packages**, **Export CSV**, double-click to toggle a checkbox.
- **Activity log** — live on-screen and in `logs\log-YYYYMMDD.txt` next to the exe.
- **Settings** — ADB path saved to `%APPDATA%\AdbDebloater\settings.ini`.

## Quick start

1. Download `AdbDebloater.exe` from this repo (or build it — see below).
2. On the phone: enable **Developer options → USB debugging**, connect via USB, and accept the *Allow USB debugging?* prompt.
3. Run `AdbDebloater.exe`, press **Refresh devices** and pick your device.
4. Filter to **Safe to remove**, tick what you want (or press **Check all Safe**), then **Remove checked**.
5. To undo: set **Show** to *Removed (restorable)*, tick packages and press **Restore checked**.

### Requirements

- Windows 10/11 (x64)
- [Android SDK Platform-Tools](https://developer.android.com/tools/releases/platform-tools) (`adb.exe`) on `PATH` or in `C:\adb\`. Newer platform-tools are recommended, especially for Android 11+ wireless debugging pairing.
- .NET Framework 4.x (preinstalled on Windows 10/11)

## How removal works

The app runs:

```
adb -s <serial> shell pm uninstall -k --user 0 <package>
```

This uninstalls the package for the current user only. The APK stays in the system partition, so:

- it is **reversible** at any time (`cmd package install-existing <package>`, or the app's Restore button);
- a **factory reset** or major OTA may bring removed apps back;
- the system partition is never modified and no root is needed.

## Safety model

- Core packages — Play services, Play Store, System UI, Settings, keyboard, launcher, phone/SMS, network stack, Bluetooth/NFC, emergency alerts, OEM core services — are classified **Critical** and cannot be ticked or removed.
- Selecting **Optional**, **Caution** or **Unknown** packages adds an explicit warning to the confirmation dialog.
- Unclassified packages show as **Unknown** and are locked unless **Expert mode** is enabled.
- Package names are validated before being passed to `adb`.
- Every action is appended to the activity log.

> Note: removing carrier-provisioning packages (`com.vzw.apnlib`, `com.android.omadm.service`, `*.sdm.plugins.*`, entitlement/tethering packages) is usually fine but can occasionally affect mobile data, MMS, Wi-Fi calling or hotspot. If something misbehaves, restore those first.

## Catalog coverage

Examples of what is recognised (see [`src/Catalog.cs`](src/Catalog.cs) for the full list):

| Group | Examples |
|---|---|
| Google bloat / dead apps | `com.google.android.music`, `com.google.android.videos`, `com.google.vr.apps.ornament`, `com.google.android.youtube`, `com.google.android.feedback` |
| Pixel / AOSP leftovers | `com.android.egg`, `com.android.traceur`, `com.android.dreams.basic`, `com.android.musicfx` |
| Verizon / carrier bloat | `com.verizon.mips.services`, `com.verizon.obdm`, `com.verizon.services`, `com.google.android.apps.carrier.log`, `com.android.sdm.plugins.*` |
| Samsung bloat | `com.samsung.ecomm.global.in` (Samsung Shop), `com.sec.android.app.samsungapps` (Galaxy Store), `com.mygalaxy`, `com.samsung.android.spaymini` (Samsung Wallet), `com.aura.oobe.samsung`, `com.samsung.discover`, `com.hiya.star` |
| Third-party preloads | `com.facebook.katana` (+ appmanager/services/system), `com.microsoft.skydrive`, `com.opera.max.oem` (Max VPN) |
| Japanese FeliCa / Osaifu-Keitai | `com.felicanetworks.*` (safe to remove outside Japan) |
| Optional Google/Samsung apps | Gmail, Maps, Drive, Photos, Calendar, Android Auto, Gaming Hub, Samsung Cloud, Secure Folder, etc. |
| Critical (blocked) | Play services, Play Store, System UI, Settings, Gboard, launchers, phone/SMS, network stack, Knox core, etc. |

## Build from source

Requires only Windows with the in-box .NET Framework 4.x compiler (`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

Sources live in `src/`:

| File | Purpose |
|---|---|
| `Catalog.cs` | Package catalog, critical-prefix rules, tier lookup |
| `Adb.cs` | ADB command wrapper (devices, package lists, uninstall, restore) |
| `MainForm.cs` | UI layout, list rendering, filters, selection rules |
| `MainForm.Actions.cs` | Device refresh, remove/restore flows, CSV export, logging, settings |
| `SelfTest.cs` | Read-only self-test (`--selftest`) |
| `Program.cs` | Entry point |

## Self-test

```powershell
.\AdbDebloater.exe --selftest report.txt
```

Runs 36 read-only checks (catalog tiers, argument validation, catalog size); if a device is attached it also reports installed/restorable counts. It never uninstalls anything.

## Contributing

Adding a package to the catalog is a one-line change in `src/Catalog.cs`:

```csharp
Add("com.example.bloat", "Example Bloat", Tier.Safe, "short note");
```

Then rebuild and open a pull request. Please include the device/region where the package appears.

## License

[MIT](LICENSE)
