using System;
using System.Collections.Generic;

namespace AdbDebloater
{
    public enum Tier { Safe, Optional, Caution, Critical, Unknown }

    public class PkgInfo
    {
        public string Package;
        public string Name;
        public Tier Tier;
        public string Note;

        public PkgInfo(string package, string name, Tier tier, string note)
        {
            Package = package;
            Name = name;
            Tier = tier;
            Note = note ?? "";
        }
    }

    // Built-in knowledge base of Android packages and their removal risk.
    // Exact catalog entries always win over the heuristic critical-prefix
    // rules, so it is safe to mark e.g. com.android.stk as Optional.
    public static class Catalog
    {
        static readonly Dictionary<string, PkgInfo> map =
            new Dictionary<string, PkgInfo>(StringComparer.OrdinalIgnoreCase);

        static readonly string[] criticalPrefixes = new string[]
        {
            "android",
            "com.android.",
            "com.google.android.gms",
            "com.google.android.gsf",
            "com.android.vending",
            "com.google.android.permissioncontroller",
            "com.google.android.networkstack",
            "com.google.android.ext.",
            "com.google.android.modulemetadata",
            "com.google.android.webview",
            "com.google.android.setupwizard",
            "com.google.android.onetimeinitializer",
            "com.google.android.partnersetup",
            "com.google.android.overlay",
            "com.google.android.connectivity.resources",
            "com.google.android.wifi.resources",
            "com.google.android.captiveportallogin",
            "com.google.android.documentsui",
            "com.google.android.providers.",
            "com.google.android.packageinstaller",
            "com.google.android.sdksandbox",
            "com.google.android.server.deviceconfig",
            "com.google.android.safetycenter",
            "com.google.android.photopicker",
            "com.google.android.cellbroadcast",
            "com.google.android.ims",
            "com.google.android.inputmethod",
            "com.google.android.tts",
            "com.google.android.apps.nexuslauncher",
            "com.google.android.googlequicksearchbox",
            "com.google.android.as",
            "com.google.android.gcs",
            "com.google.android.ondevicepersonalization",
            "com.google.android.federatedcompute",
            "com.google.android.adservices",
            "com.google.mainline.adservices",
            "com.samsung.android.knox",
            "com.samsung.klmsagent",
            "com.skms.android.agent",
            "com.samsung.SMT",
            "com.samsung.ims",
            "com.sec.ims",
            "com.sec.epdg",
            "com.sec.unifiedwfc",
            "com.sec.phone",
            "com.sec.android.Ril",
            "com.sec.app.Ril",
            "com.sec.android.app.factory",
            "com.sec.android.app.hwmoduletest",
            "com.sec.android.app.servicemodeapp",
            "com.sec.android.app.SecSetupWizard",
            "com.samsung.android.honeyboard",
            "com.sec.android.app.launcher",
            "com.samsung.android.dialer",
            "com.samsung.android.messaging",
            "com.samsung.android.incallui",
            "com.samsung.android.app.contacts",
            "com.samsung.android.providers.",
            "com.sec.android.gallery3d",
            "com.sec.android.app.camera",
            "com.sec.android.app.myfiles",
            "com.samsung.android.mtp",
            "com.samsung.android.networkstack",
            "com.samsung.android.wifi",
            "com.samsung.android.Connectivity",
            "com.samsung.android.location",
            "com.samsung.android.samsungpositioning",
            "com.samsung.android.mapsagent",
            "com.samsung.android.fmm",
            "com.osp.app.signin",
            "com.wsomacp",
            "com.wssyncmldm",
            "com.samsung.android.calendar",
            "com.samsung.android.emergency",
            "com.samsung.android.app.telephonyui",
            "com.sec.android.emergencylauncher",
            "com.samsung.android.dynamiclock",
            "com.samsung.android.privacydashboard",
            "com.samsung.android.settingshelper",
            "com.samsung.android.app.omcagent",
            "com.samsung.sec.android.application.csc",
            "com.samsung.android.setupindiaservicestnc",
            "com.sec.android.app.setupwizardlegalprovider",
            "com.samsung.android.biometrics",
            "com.samsung.android.smartface",
            "com.samsung.android.bluelightfilter",
            "com.samsung.android.app.clockpack",
            "com.samsung.safetyinformation",
            "com.qualcomm",
            "com.qti",
            "com.quicinc",
            "org.codeaurora",
            "com.sec.modem",
            "com.sec.automation",
            "com.sec.bcservice",
            "com.sec.usbsettings",
            "com.sec.vsim",
            "com.sec.sve",
            "com.sec.facatfunction"
        };

        static Catalog()
        {
            // ---------------- Critical (named entries for readability only; removal is always blocked) ----------------
            AddCritical("com.google.android.gms", "Google Play services");
            AddCritical("com.google.android.gsf", "Google Services Framework");
            AddCritical("com.android.vending", "Google Play Store");
            AddCritical("com.google.android.permissioncontroller", "Permission Controller");
            AddCritical("com.google.android.webview", "Android System WebView");
            AddCritical("com.google.android.inputmethod.latin", "Gboard");
            AddCritical("com.google.android.apps.nexuslauncher", "Pixel Launcher");
            AddCritical("com.google.android.googlequicksearchbox", "Google app / Assistant");
            AddCritical("com.google.android.as", "Android System Intelligence");
            AddCritical("com.google.android.as.oss", "Android System Intelligence (OSS)");
            AddCritical("com.google.android.gcs", "Google Connectivity Services");
            AddCritical("com.android.systemui", "System UI");
            AddCritical("com.android.settings", "Settings");
            AddCritical("com.android.phone", "Phone services");
            AddCritical("com.android.shell", "Shell");
            AddCritical("com.android.bluetooth", "Bluetooth");
            AddCritical("com.android.nfc", "NFC");
            AddCritical("com.android.providers.telephony", "Telephony provider");
            AddCritical("com.android.mms.service", "MMS service");
            AddCritical("com.android.server.telecom", "Telecom service");
            AddCritical("com.android.providers.contacts", "Contacts provider");
            AddCritical("com.android.providers.media", "Media provider");
            AddCritical("com.android.externalstorage", "External storage provider");
            AddCritical("com.android.documentsui", "Files / Documents UI");
            AddCritical("com.android.cellbroadcastreceiver", "Wireless emergency alerts");
            AddCritical("com.google.android.cellbroadcastreceiver", "Wireless emergency alerts");
            AddCritical("com.samsung.android.honeyboard", "Samsung Keyboard");
            AddCritical("com.sec.android.app.launcher", "One UI Home");
            AddCritical("com.samsung.android.dialer", "Samsung Phone");
            AddCritical("com.samsung.android.messaging", "Samsung Messages");
            AddCritical("com.samsung.android.app.contacts", "Samsung Contacts");
            AddCritical("com.sec.android.gallery3d", "Samsung Gallery");
            AddCritical("com.sec.android.app.camera", "Samsung Camera");
            AddCritical("com.sec.android.app.myfiles", "My Files");
            AddCritical("com.samsung.android.fmm", "Find My Mobile");
            AddCritical("com.osp.app.signin", "Samsung Account");
            AddCritical("com.samsung.android.mtp", "Samsung MTP");
            AddCritical("com.samsung.android.networkstack", "Network Stack");
            AddCritical("com.wsomacp", "Samsung OMA Client Provisioning");
            AddCritical("com.wssyncmldm", "Software Update (DM)");
            AddCritical("com.skms.android.agent", "SKMS Agent");
            AddCritical("com.samsung.klmsagent", "KLMS Agent");
            AddCritical("com.samsung.android.mapsagent", "Maps Agent");
            AddCritical("com.samsung.android.samsungpositioning", "Samsung Positioning");
            AddCritical("com.samsung.android.location", "Samsung Location");
            AddCritical("com.samsung.android.calendar", "Samsung Calendar");
            AddCritical("com.android.providers.settings", "Settings provider");
            AddCritical("com.android.keychain", "Key Chain");
            AddCritical("com.android.localtransport", "Backup transport");

            // ---------------- Pixel / AOSP / Verizon ----------------
            Add("com.verizon.mips.services", "Verizon MIPS services", Tier.Safe, "Verizon bloat");
            Add("com.verizon.obdm", "Verizon OBDM", Tier.Safe, "Verizon bloat");
            Add("com.verizon.obdm_permissions", "Verizon OBDM permissions", Tier.Safe, "Verizon bloat");
            Add("com.verizon.services", "Verizon Services", Tier.Safe, "Verizon bloat");
            Add("com.vzw.apnlib", "Verizon APN library", Tier.Caution, "Can break mobile data / MMS");
            Add("com.google.android.apps.carrier.log", "Carrier logging", Tier.Safe, "Telemetry");
            Add("com.google.android.apps.carrier.carrierwifi", "Carrier Wi-Fi", Tier.Safe, "Carrier Wi-Fi offload");
            Add("com.google.android.wfcactivation", "Wi-Fi Calling activation", Tier.Safe, "Keep if you use carrier Wi-Fi calling");
            Add("com.android.sdm.plugins.connmo", "Sprint DM plugin (ConnMo)", Tier.Safe, "Legacy carrier plugin");
            Add("com.android.sdm.plugins.dcmo", "Sprint DM plugin (DCMO)", Tier.Safe, "Legacy carrier plugin");
            Add("com.android.sdm.plugins.sprintdm", "Sprint DM plugin", Tier.Safe, "Legacy carrier plugin");
            Add("com.android.sdm.plugins.usccdm", "US Cellular DM plugin", Tier.Safe, "Legacy carrier plugin");
            Add("com.android.sdm.plugins.diagmon", "Carrier DM diagnostics", Tier.Safe, "Legacy carrier plugin");
            Add("com.android.omadm.service", "Carrier OMA-DM service", Tier.Caution, "Carrier provisioning - restore if carrier features break");
            Add("com.google.omadm.trigger", "Carrier OMA-DM trigger", Tier.Caution, "Carrier provisioning - restore if carrier features break");
            Add("com.google.android.tetheringentitlement", "Hotspot entitlement check", Tier.Caution, "May be tied to carrier hotspot provisioning");
            Add("com.google.android.music", "Play Music (discontinued)", Tier.Safe, "Dead product");
            Add("com.google.android.videos", "Google TV / Play Movies", Tier.Safe, "Preinstalled video store");
            Add("com.google.android.youtube", "YouTube", Tier.Safe, "Reinstall from Play Store if wanted");
            Add("com.google.vr.apps.ornament", "Google VR / Daydream", Tier.Safe, "Discontinued VR app");
            Add("com.google.android.feedback", "Google Feedback", Tier.Safe, "Telemetry");
            Add("com.google.android.apps.diagnosticstool", "Device Diagnostics", Tier.Safe, "Diagnostics tool");
            Add("com.google.android.apps.internal.betterbug", "BetterBug bug reporter", Tier.Safe, "Internal bug reporter");
            Add("com.google.android.apps.tips", "Tips", Tier.Safe, "Preinstalled tips app");
            Add("com.google.android.hardwareinfo", "Hardware info", Tier.Safe, "Diagnostic utility");
            Add("com.google.android.hiddenmenu", "Hidden menu (dialer codes)", Tier.Safe, "Diagnostic menus");
            Add("com.google.android.apps.restore", "Restore", Tier.Safe, "Setup helper");
            Add("com.google.android.apps.work.oobconfig", "Work setup config", Tier.Safe, "Work profile setup helper");
            Add("com.android.egg", "Android Easter egg", Tier.Safe, "Junk");
            Add("com.android.traceur", "System Tracing", Tier.Safe, "Developer tracing");
            Add("com.android.dreams.basic", "Basic screensaver", Tier.Safe, "Screen saver");
            Add("com.android.musicfx", "Legacy audio effects", Tier.Safe, "Legacy component");
            Add("com.android.htmlviewer", "HTML viewer", Tier.Optional, "Rarely needed by some apps");
            Add("com.android.bookmarkprovider", "Legacy browser bookmarks", Tier.Safe, "Legacy component");
            Add("com.android.providers.partnerbookmarks", "Partner bookmarks", Tier.Safe, "Browser preload bookmarks");
            Add("com.google.android.gms.supervision", "Family Link supervision", Tier.Safe, "Parental supervision stub");
            Add("com.google.mainline.telemetry", "Google Mainline Telemetry", Tier.Safe, "Telemetry");

            // ---------------- FeliCa / Osaifu-Keitai (Japanese wallets) ----------------
            Add("com.felicanetworks.mfc", "Mobile FeliCa client (Osaifu-Keitai)", Tier.Safe, "Only remove outside Japan / if you do not use FeliCa wallets");
            Add("com.felicanetworks.mfm.main", "Mobile FeliCa menu", Tier.Safe, "Osaifu-Keitai related");
            Add("com.felicanetworks.mfs", "Mobile FeliCa settings", Tier.Safe, "Osaifu-Keitai related");
            Add("com.felicanetworks.mfw.a.boot", "FeliCa web plugin boot", Tier.Safe, "Osaifu-Keitai related");
            Add("com.felicanetworks.mfw.a.main", "FeliCa web plugin", Tier.Safe, "Osaifu-Keitai related");

            // ---------------- Samsung bloat (safe) ----------------
            Add("com.samsung.ecomm.global.in", "Samsung Shop (India)", Tier.Safe, "Samsung store bloat");
            Add("com.samsung.ecomm.global", "Samsung Shop", Tier.Safe, "Samsung store bloat");
            Add("com.sec.android.app.samsungapps", "Galaxy Store", Tier.Safe, "App store bloat");
            Add("com.microsoft.skydrive", "OneDrive", Tier.Safe, "Preinstalled Microsoft cloud");
            Add("com.facebook.katana", "Facebook", Tier.Safe, "Preinstalled social app");
            Add("com.facebook.appmanager", "Facebook App Manager", Tier.Safe, "Facebook background updater");
            Add("com.facebook.services", "Facebook Services", Tier.Safe, "Facebook background service");
            Add("com.facebook.system", "Facebook System", Tier.Safe, "Facebook preload stub");
            Add("com.opera.max.oem", "Max VPN (Opera Max)", Tier.Safe, "Preinstalled VPN bloat");
            Add("com.mygalaxy", "My Galaxy", Tier.Safe, "Samsung bloat");
            Add("com.samsung.android.spaymini", "Samsung Wallet", Tier.Safe, "Loses Samsung tap-to-pay");
            Add("com.aura.oobe.samsung", "AppCloud (OOBE app installer)", Tier.Safe, "Ad-like recommended app installer");
            Add("com.samsung.discover", "Samsung Discover", Tier.Safe, "Content / offers feed");
            Add("com.samsung.discover.sep", "Samsung Discover (SEP)", Tier.Safe, "Content / offers feed");
            Add("com.hiya.star", "Hiya caller ID / spam protection", Tier.Safe, "Loses spam caller ID");
            Add("com.snap.camerakit.plugin.v1", "Snapchat Camera Kit plugin", Tier.Safe, "Leftover plugin");
            Add("com.samsung.android.themestore", "Galaxy Themes store", Tier.Safe, "Theme purchases only");
            Add("com.sec.android.app.billing", "Samsung in-app billing", Tier.Safe, "Mainly used by Galaxy Store");
            Add("com.samsung.android.kidsinstaller", "Samsung Kids", Tier.Safe, "Kids mode preload");
            Add("com.samsung.android.app.parentalcare", "Parental Care", Tier.Safe, "Kids / parental service");
            Add("com.samsung.android.aremoji", "AR Emoji", Tier.Safe, "AR Emoji stickers");
            Add("com.samsung.android.app.watchmanagerstub", "Galaxy Wearable stub", Tier.Safe, "Keep if you use a Galaxy Watch");
            Add("com.samsung.android.storyservice", "Gallery Stories", Tier.Safe, "Auto-generated stories");
            Add("com.samsung.android.app.reminder", "Samsung Reminder", Tier.Safe, "Reminder app");

            // ---------------- Google apps (optional) ----------------
            Add("com.google.android.gm", "Gmail", Tier.Optional, "");
            Add("com.google.android.apps.maps", "Maps", Tier.Optional, "");
            Add("com.google.android.apps.docs", "Drive", Tier.Optional, "");
            Add("com.google.android.apps.photos", "Photos", Tier.Optional, "");
            Add("com.google.android.calendar", "Calendar", Tier.Optional, "");
            Add("com.google.android.deskclock", "Clock", Tier.Optional, "");
            Add("com.google.android.calculator", "Calculator", Tier.Optional, "");
            Add("com.google.android.apps.messaging", "Google Messages", Tier.Optional, "Do not remove if it is your default SMS app");
            Add("com.google.android.dialer", "Google Phone", Tier.Optional, "Keep a dialer installed for calls");
            Add("com.google.android.contacts", "Google Contacts", Tier.Optional, "");
            Add("com.google.android.GoogleCamera", "Pixel Camera", Tier.Optional, "Camera app - keep unless you use another camera");
            Add("com.google.android.apps.wellbeing", "Digital Wellbeing", Tier.Optional, "");
            Add("com.google.android.projection.gearhead", "Android Auto", Tier.Optional, "");
            Add("com.google.android.marvin.talkback", "TalkBack", Tier.Optional, "Accessibility screen reader");
            Add("com.google.android.accessibility.soundamplifier", "Sound Amplifier", Tier.Optional, "Accessibility");
            Add("com.google.audio.hearing.visualization.accessibility.scribe", "Live Transcribe", Tier.Optional, "Accessibility");
            Add("com.google.android.apps.accessibility.voiceaccess", "Voice Access", Tier.Optional, "Accessibility");
            Add("com.google.android.apps.safetyhub", "Personal Safety", Tier.Optional, "Emergency SOS features");
            Add("com.google.android.apps.wearables.maestro.companion", "Pixel Buds companion", Tier.Optional, "");
            Add("com.google.android.apps.wallpaper", "Wallpaper picker", Tier.Optional, "Loses built-in wallpapers");
            Add("com.google.ar.core", "ARCore", Tier.Optional, "Needed by AR apps");
            Add("com.google.android.apps.enterprise.dmagent", "Android Device Policy", Tier.Optional, "Work profile management");
            Add("com.google.android.apps.turbo", "Device Health / adaptive battery", Tier.Optional, "Battery optimization helper");
            Add("com.google.android.apps.bard", "Gemini", Tier.Optional, "");
            Add("com.google.android.apps.tachyon", "Google Meet", Tier.Optional, "");
            Add("com.android.printspooler", "Print spooler", Tier.Optional, "Keep if you print");
            Add("com.android.bips", "Built-in Print Service", Tier.Optional, "Keep if you print");
            Add("com.google.android.printservice.recommendation", "Print service recommendation", Tier.Optional, "Keep if you print");
            Add("com.android.stk", "SIM Toolkit", Tier.Optional, "Carrier SIM menu");
            Add("com.android.simappdialog", "SIM app dialog", Tier.Optional, "");
            Add("com.android.wallpaper.livepicker", "Live wallpaper picker", Tier.Optional, "Keep if you use live wallpapers");

            // ---------------- Samsung apps (optional) ----------------
            Add("com.samsung.android.game.gamehome", "Gaming Hub", Tier.Optional, "");
            Add("com.samsung.android.game.gametools", "Game Booster", Tier.Optional, "");
            Add("com.samsung.android.game.gos", "Game Optimizing Service", Tier.Optional, "May affect game performance / battery tuning");
            Add("com.samsung.android.forest", "Digital Wellbeing (Samsung)", Tier.Optional, "");
            Add("com.samsung.android.scloud", "Samsung Cloud", Tier.Optional, "Cloud backup / sync");
            Add("com.samsung.android.app.dressroom", "Wallpaper & style", Tier.Optional, "Theme / wallpaper customization");
            Add("com.samsung.android.themecenter", "Galaxy Themes", Tier.Optional, "");
            Add("com.samsung.android.app.routines", "Modes and Routines", Tier.Optional, "");
            Add("com.samsung.android.video", "Samsung Video", Tier.Optional, "");
            Add("com.samsung.android.knox.securefolder", "Secure Folder", Tier.Optional, "Knox secured folder feature");
            Add("com.samsung.android.sm.devicesecurity", "Device Security", Tier.Optional, "Malware scanner");
            Add("com.sec.android.app.fm", "FM Radio", Tier.Optional, "Uses wired headphones as antenna");
        }

        static void Add(string package, string name, Tier tier, string note)
        {
            map[package] = new PkgInfo(package, name, tier, note);
        }

        static void AddCritical(string package, string name)
        {
            map[package] = new PkgInfo(package, name, Tier.Critical, "Core system component - removal blocked");
        }

        public static IEnumerable<PkgInfo> All { get { return map.Values; } }

        public static PkgInfo Get(string pkg)
        {
            PkgInfo info;
            if (map.TryGetValue(pkg, out info)) return info;

            foreach (string pre in criticalPrefixes)
            {
                if (pkg.StartsWith(pre, StringComparison.OrdinalIgnoreCase))
                    return new PkgInfo(pkg, ShortName(pkg), Tier.Critical, "Core system package - removal blocked");
            }
            return new PkgInfo(pkg, ShortName(pkg), Tier.Unknown, "Not in catalog - review manually before removing");
        }

        static string ShortName(string pkg)
        {
            int i = pkg.LastIndexOf('.');
            return i >= 0 && i < pkg.Length - 1 ? pkg.Substring(i + 1) : pkg;
        }
    }
}
