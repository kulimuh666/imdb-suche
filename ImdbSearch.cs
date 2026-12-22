using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Win32;

[assembly: AssemblyTitle("ImdbSearch")]
[assembly: AssemblyVersion("1.1.2")]
[assembly: AssemblyFileVersion("1.1.2")]

// Einstellungen aus imdb-settings.json (neben der EXE). Fehlt die Datei oder
// ist sie fehlerhaft, gelten die eingebauten Standardwerte.
internal static class Settings
{
    internal static string[] Separators = { ".", "_", "(" };
    internal static bool CutAtParen = true;
    internal static string[] Extensions = null; // null = eingebaute Liste

    internal static void Load()
    {
        try
        {
            string path = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "imdb-settings.json");
            if (!File.Exists(path)) return;
            string json = File.ReadAllText(path);
            string[] seps = ExtractStringArray(json, "separators");
            if (seps != null && seps.Length > 0) Separators = seps;
            CutAtParen = ExtractBool(json, "cutAtParen", CutAtParen);
            string[] exts = ExtractStringArray(json, "extensions");
            if (exts != null && exts.Length > 0) Extensions = exts;
        }
        catch { /* Standardwerte behalten */ }
    }

    private static string[] ExtractStringArray(string json, string key)
    {
        Match m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\\[([^\\]]*)\\]", RegexOptions.IgnoreCase);
        if (!m.Success) return null;
        MatchCollection items = Regex.Matches(m.Groups[1].Value, "\"([^\"]*)\"");
        string[] result = new string[items.Count];
        for (int i = 0; i < items.Count; i++) result[i] = items[i].Groups[1].Value;
        return result;
    }

    private static bool ExtractBool(string json, string key, bool fallback)
    {
        Match m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*(true|false)", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value.Equals("true", StringComparison.OrdinalIgnoreCase) : fallback;
    }
}

internal static class ImdbSearch
{
    private static readonly string[] KnownExtensions =
    {
        "mkv","mp4","avi","mov","wmv","flv","webm","m4v","mpg","mpeg","ts","m2ts","vob","divx",
        "srt","sub","ass","idx","nfo","txt","jpg","jpeg","png"
    };

    private static int Main(string[] args)
    {
        Settings.Load();
        if (args.Length == 0) { PrintHelp(); return 0; }

        bool quiet = args.Length > 1 && args[1].ToLowerInvariant() == "--quiet";
        switch (args[0].ToLowerInvariant())
        {
            case "--install":
                Install();
                if (!quiet) Console.WriteLine("Installiert: Rechtsklick > Weitere Optionen anzeigen > IMDb-Suche");
                return 0;
            case "--uninstall":
                Uninstall();
                SetAutostart(false);
                if (!quiet) Console.WriteLine("Deinstalliert (inkl. Autostart).");
                return 0;
            case "--autostart":
                Install();
                SetAutostart(true);
                if (!quiet) Console.WriteLine("Autostart aktiv: Registrierung wird bei jedem Anmelden erneuert.");
                return 0;
            case "--no-autostart":
                SetAutostart(false);
                if (!quiet) Console.WriteLine("Autostart entfernt. Kontextmenü-Eintrag bleibt bestehen.");
                return 0;
            case "--help":
            case "-h":
            case "/?":          PrintHelp(); return 0;
            case "--dry-run":
                if (args.Length < 2) { Console.WriteLine("Fehlt: --dry-run \"<Dateiname oder Text>\""); return 1; }
                Show(args[1]); return 0;
        }

        // Normaler Aufruf aus dem Kontextmenue: %1 = markierte Datei (oder Text)
        string query = ExtractQuery(args[0]);
        if (string.IsNullOrWhiteSpace(query))
        {
            Console.WriteLine("Kein Suchbegriff ableitbar.");
            return 1;
        }
        string url = BuildUrl(query);
        Console.WriteLine(query);
        Console.WriteLine(url);
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Console.WriteLine("Browser konnte nicht geöffnet werden: " + ex.Message);
            return 1;
        }
        return 0;
    }

    private static void Show(string input)
    {
        string query = ExtractQuery(input);
        Console.WriteLine("Eingabe:  " + input);
        Console.WriteLine("Query:    " + query);
        Console.WriteLine("URL:      " + BuildUrl(query));
    }

    // Datei -> Dateiname bis zum ersten '('; sonst Eingabe als reiner Text
    internal static string ExtractQuery(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return "";
        string name = input;
        if (File.Exists(input) || Directory.Exists(input) || input.IndexOfAny(new[] { '\\', '/' }) >= 0)
            name = Path.GetFileName(input);
        // 1) alles ab der ersten Klammer abschneiden (abschaltbar in den Einstellungen)
        if (Settings.CutAtParen)
        {
            int paren = name.IndexOf('(');
            if (paren >= 0) name = name.Substring(0, paren);
        }
        // 2) bekannte Dateiendung entfernen (nur wenn sie am Ende steht)
        int dot = name.LastIndexOf('.');
        string[] extList = Settings.Extensions ?? KnownExtensions;
        if (dot > 0 && Array.IndexOf(extList, name.Substring(dot + 1).ToLowerInvariant()) >= 0)
            name = name.Substring(0, dot);
        // 3) konfigurierte Trennzeichen in Leerzeichen, Whitespace normalisieren
        foreach (string sep in Settings.Separators)
            if (!string.IsNullOrEmpty(sep)) name = name.Replace(sep, " ");
        name = Regex.Replace(name, @"\s+", " ").Trim();
        return name;
    }

    internal static string BuildUrl(string query)
    {
        return "https://www.imdb.com/find/?q=" + Uri.EscapeDataString(query) + "&s=tt&ref_=fn_all_titles";
    }

    private static void PrintHelp()
    {
        Console.WriteLine("ImdbSearch.exe [Datei|Text]        IMDb-Suche im Browser öffnen");
        Console.WriteLine("ImdbSearch.exe --dry-run \"...\"     Nur Query + URL anzeigen (Test)");
        Console.WriteLine("ImdbSearch.exe --install           Kontextmenü-Eintrag registrieren");
        Console.WriteLine("ImdbSearch.exe --uninstall         Kontextmenü-Eintrag + Autostart entfernen");
        Console.WriteLine("ImdbSearch.exe --autostart         Eintrag + Autostart-Wächter (HKCU\\...\\Run)");
        Console.WriteLine("ImdbSearch.exe --no-autostart      Nur Autostart entfernen");
    }

    private const string Clsid = "{1E905C8D-FB8A-45C1-AE11-D51B5A91D18F}";

    private static void Install()
    {
        string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
        string dir = Path.GetDirectoryName(exePath);
        // COM-Server (IExplorerCommand) unter HKCU registrieren -> Hauptmenue, kein Admin
        string dllPath = Path.Combine(dir, "ImdbShell.dll");
        if (File.Exists(dllPath)) RegisterComServer(dllPath);
        string iconPath = Path.Combine(dir, "imdb.ico");
        string icon = File.Exists(iconPath) ? "\"" + iconPath + "\"" : "\"" + exePath + "\",0";
        foreach (string root in new[] { @"*\", @"Directory\", @"AllFilesystemObjects\" })
        {
            string baseKey = @"Software\Classes\" + root + @"shell\ImdbSearch";
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(baseKey))
            {
                key.SetValue("", "IMDb-Suche");
                key.SetValue("MUIVerb", "IMDb-Suche");
                key.SetValue("ExplorerCommandHandler", Clsid);
                key.SetValue("NeverDefault", "");
                key.SetValue("Icon", icon);
            }
            // alten Legacy-Verb (command) entfernen, falls vorhanden
            try { Registry.CurrentUser.DeleteSubKey(baseKey + @"\command", false); } catch (ArgumentException) { }
        }
    }

    private static void RegisterComServer(string dllPath)
    {
        string baseKey = @"Software\Classes\CLSID\" + Clsid;
        string codeBase = "file:///" + dllPath.Replace('\\', '/');
        const string assembly = "ImdbShell, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null";
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(baseKey))
        {
            key.SetValue("", "ImdbExplorerCommand");
        }
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(baseKey + @"\InprocServer32"))
        {
            key.SetValue("", "mscoree.dll");
            key.SetValue("ThreadingModel", "Both");
            key.SetValue("Class", "ImdbExplorerCommand");
            key.SetValue("Assembly", assembly);
            key.SetValue("RuntimeVersion", "v4.0.30319");
            key.SetValue("CodeBase", codeBase);
        }
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(baseKey + @"\InprocServer32\0.0.0.0"))
        {
            key.SetValue("Class", "ImdbExplorerCommand");
            key.SetValue("Assembly", assembly);
            key.SetValue("RuntimeVersion", "v4.0.30319");
            key.SetValue("CodeBase", codeBase);
        }
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(baseKey + @"\ProgId"))
        {
            key.SetValue("", "ImdbExplorerCommand");
        }
        Registry.CurrentUser.CreateSubKey(baseKey + @"\Implemented Categories\{62C8FE65-4EBB-45E7-B440-6E39B2CDBF29}");
    }

    private static void Uninstall()
    {
        foreach (string root in new[] { @"*\", @"Directory\", @"AllFilesystemObjects\" })
        {
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\" + root + @"shell\ImdbSearch", false); }
            catch (ArgumentException) { /* nicht vorhanden */ }
        }
        try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\CLSID\" + Clsid, false); }
        catch (ArgumentException) { /* nicht vorhanden */ }
    }

    // Autostart-Wächter: bei jedem Anmelden nur --install --quiet erneut ausführen
    // (idempotent, kein permanenter Prozess, kein Service nötig).
    private static void SetAutostart(bool enable)
    {
        const string runKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(runKey, true))
        {
            if (key == null) return;
            if (enable)
            {
                string exe = "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\"";
                key.SetValue("ImdbSearch", exe + " --install --quiet");
            }
            else
            {
                try { key.DeleteValue("ImdbSearch", false); } catch (ArgumentException) { }
            }
        }
    }
}
