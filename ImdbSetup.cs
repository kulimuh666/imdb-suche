using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;

// ImdbSetup.exe - Single-File-Installer.
// Entpackt die eingebetteten Dateien nach %LOCALAPPDATA%\ImdbSearch\,
// startet dort ImdbSearch.exe --autostart und bietet --uninstall an.
internal static class ImdbSetup
{
    private const string AppName = "ImdbSearch";

    private static int Main(string[] args)
    {
        bool uninstall = args.Length > 0 && args[0].ToLowerInvariant() == "--uninstall";
        bool quiet = args.Length > 1 && args[1].ToLowerInvariant() == "--quiet";

        string targetDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName);
        string exePath = Path.Combine(targetDir, "ImdbSearch.exe");

        if (uninstall)
        {
            if (File.Exists(exePath))
            {
                try
                {
                    Process.Start(new ProcessStartInfo(exePath) { Arguments = "--uninstall", UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden }).WaitForExit();
                }
                catch (Exception ex) { Console.WriteLine("Deinstallation fehlgeschlagen: " + ex.Message); return 1; }
            }
            try { if (Directory.Exists(targetDir)) Directory.Delete(targetDir, true); } catch { }
            if (!quiet) Console.WriteLine("IMDb-Suche deinstalliert.");
            return 0;
        }

        try
        {
            Directory.CreateDirectory(targetDir);
            Extract("payload.ImdbSearch.exe", Path.Combine(targetDir, "ImdbSearch.exe"));
            Extract("payload.ImdbShell.dll", Path.Combine(targetDir, "ImdbShell.dll"));
            Extract("payload.imdb.ico", Path.Combine(targetDir, "imdb.ico"));
            string settingsPath = Path.Combine(targetDir, "imdb-settings.json");
            if (!File.Exists(settingsPath)) Extract("payload.imdb-settings.json", settingsPath);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Entpacken fehlgeschlagen: " + ex.Message);
            return 1;
        }

        try
        {
            Process.Start(new ProcessStartInfo(exePath) { Arguments = "--autostart", UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden }).WaitForExit();
        }
        catch (Exception ex)
        {
            Console.WriteLine("Registrierung fehlgeschlagen: " + ex.Message);
            return 1;
        }

        if (!quiet)
        {
            Console.WriteLine("IMDb-Suche installiert in: " + targetDir);
            Console.WriteLine("Rechtsklick auf eine Datei > IMDb-Suche (Explorer neu starten, falls der Eintrag fehlt).");
            Console.WriteLine("Deinstallieren: ImdbSetup.exe --uninstall");
        }
        return 0;
    }

    private static void Extract(string resourceName, string destination)
    {
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
        {
            if (s == null) throw new InvalidOperationException("Ressource fehlt: " + resourceName);
            using (FileStream fs = new FileStream(destination, FileMode.Create, FileAccess.Write))
                s.CopyTo(fs);
        }
    }
}
