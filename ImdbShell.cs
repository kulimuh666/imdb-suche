using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

// COM-Shell-Erweiterung fuer das Windows-11-Hauptmenue (IExplorerCommand).
// Registrierung erfolgt ueber ImdbSearch.exe --install (HKCU, kein Admin).
// Einstellungen: imdb-settings.json neben der DLL (Separators, cutAtParen, extensions).

[assembly: AssemblyTitle("ImdbShell")]
[assembly: AssemblyVersion("1.1.2")]
[assembly: AssemblyFileVersion("1.1.2")]

// Einstellungen aus imdb-settings.json (neben der DLL). Fehlt die Datei oder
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

[ComImport, Guid("00000122-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IBindCtx { }

[ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IShellItem
{
    [PreserveSig] int BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
    [PreserveSig] int GetParent(out IShellItem ppsi);
    [PreserveSig] int GetDisplayName(uint sigdnName, out IntPtr ppszName);
    [PreserveSig] int GetAttributes(uint sfgaoMask, out uint psfgaoOut);
    [PreserveSig] int Compare(IShellItem psi, uint hint, out int piOrder);
}

[ComImport, Guid("B63EA76D-1F85-456F-A19C-48159EFA858B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IShellItemArray
{
    [PreserveSig] int BindToHandler(IntPtr pbc, ref Guid rbhid, ref Guid riid, out IntPtr ppv);
    [PreserveSig] int GetPropertyStore(uint flags, ref Guid riid, out IntPtr ppv);
    [PreserveSig] int GetPropertyDescriptionList(ref Guid keyType, ref Guid riid, out IntPtr ppv);
    [PreserveSig] int GetAttributes(uint dwAttribFlags, uint sfgaoMask, out uint psfgaoOut);
    [PreserveSig] int GetCount(out uint pCount);
    [PreserveSig] int GetItemAt(uint dwIndex, out IShellItem item);
    [PreserveSig] int EnumItems(out IntPtr ppenum);
}

[ComImport, Guid("A08CE4D0-FA25-44AB-B57C-C7B1C323E0B9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IExplorerCommand
{
    [PreserveSig] int GetTitle(IShellItemArray psiItemArray, out IntPtr ppszName);
    [PreserveSig] int GetIcon(IShellItemArray psiItemArray, out IntPtr ppszIcon);
    [PreserveSig] int GetToolTip(IShellItemArray psiItemArray, out IntPtr ppszInfotip);
    [PreserveSig] int GetCanonicalName(out Guid pguidCommandName);
    [PreserveSig] int GetState(IShellItemArray psiItemArray, [MarshalAs(UnmanagedType.Bool)] bool fOkToBeSlow, out int pCmdState);
    [PreserveSig] int Invoke(IShellItemArray psiItemArray, IntPtr pbc);
    [PreserveSig] int GetFlags(out int pFlags);
    [PreserveSig] int EnumSubCommands(out IntPtr ppEnum);
}

[ComVisible(true)]
[Guid("1E905C8D-FB8A-45C1-AE11-D51B5A91D18F")]
[ClassInterface(ClassInterfaceType.None)]
public class ImdbExplorerCommand : IExplorerCommand
{
    public static readonly Guid CommandGuid = new Guid("1E905C8D-FB8A-45C1-AE11-D51B5A91D18F");

    private static readonly string[] KnownExtensions =
    {
        "mkv","mp4","avi","mov","wmv","flv","webm","m4v","mpg","mpeg","ts","m2ts","vob","divx",
        "srt","sub","ass","idx","nfo","txt","jpg","jpeg","png"
    };

    [DllImport("ole32.dll", PreserveSig = true)]
    private static extern int CoTaskMemFree(IntPtr pv);

    private static IntPtr StrToPtr(string s)
    {
        return Marshal.StringToCoTaskMemUni(s);
    }

    private static void Log(string msg)
    {
        try
        {
            string p = Path.Combine(Path.GetDirectoryName(typeof(ImdbExplorerCommand).Assembly.Location), "ImdbShell.log");
            File.AppendAllText(p, DateTime.Now.ToString("HH:mm:ss.fff") + " " + msg + Environment.NewLine);
        }
        catch { }
    }

    public int GetTitle(IShellItemArray psiItemArray, out IntPtr ppszName)
    {
        Log("GetTitle");
        ppszName = StrToPtr("IMDb-Suche");
        return 0; // S_OK
    }

    public int GetIcon(IShellItemArray psiItemArray, out IntPtr ppszIcon)
    {
        Log("GetIcon");
        string dir = Path.GetDirectoryName(typeof(ImdbExplorerCommand).Assembly.Location);
        string icon = Path.Combine(dir, "imdb.ico");
        if (!File.Exists(icon)) { ppszIcon = IntPtr.Zero; return unchecked((int)0x80004001); } // E_NOTIMPL
        ppszIcon = StrToPtr(icon);
        return 0;
    }

    public int GetToolTip(IShellItemArray psiItemArray, out IntPtr ppszInfotip)
    {
        Log("GetToolTip");
        ppszInfotip = IntPtr.Zero;
        return unchecked((int)0x80004001); // E_NOTIMPL
    }

    public int GetCanonicalName(out Guid pguidCommandName)
    {
        Log("GetCanonicalName");
        pguidCommandName = CommandGuid;
        return 0;
    }

    public int GetState(IShellItemArray psiItemArray, bool fOkToBeSlow, out int pCmdState)
    {
        Log("GetState");
        pCmdState = 0; // ECS_ENABLED
        return 0;
    }

    public int GetFlags(out int pFlags)
    {
        Log("GetFlags");
        pFlags = 0; // ECF_DEFAULT
        return 0;
    }

    public int EnumSubCommands(out IntPtr ppEnum)
    {
        Log("EnumSubCommands");
        ppEnum = IntPtr.Zero;
        return unchecked((int)0x80004001); // E_NOTIMPL
    }

    public int Invoke(IShellItemArray psiItemArray, IntPtr pbc)
    {
        Log("Invoke");
        try
        {
            Settings.Load();
            uint count = 0;
            if (psiItemArray == null || psiItemArray.GetCount(out count) != 0 || count == 0) return unchecked((int)0x80004005);
            IShellItem item = null;
            if (psiItemArray.GetItemAt(0, out item) != 0 || item == null) return unchecked((int)0x80004005);
            IntPtr namePtr = IntPtr.Zero;
            if (item.GetDisplayName(0x80000000 /* SIGDN_FILESYSPATH */, out namePtr) != 0 || namePtr == IntPtr.Zero) return unchecked((int)0x80004005);
            string path = Marshal.PtrToStringUni(namePtr);
            CoTaskMemFree(namePtr);
            string query = ExtractQuery(path);
            if (string.IsNullOrWhiteSpace(query)) return unchecked((int)0x80004005);
            Process.Start(new ProcessStartInfo(BuildUrl(query)) { UseShellExecute = true });
            return 0;
        }
        catch
        {
            return unchecked((int)0x80004005); // E_FAIL
        }
    }

    internal static string ExtractQuery(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return "";
        string name = Path.GetFileName(input);
        if (Settings.CutAtParen)
        {
            int paren = name.IndexOf('(');
            if (paren >= 0) name = name.Substring(0, paren);
        }
        int dot = name.LastIndexOf('.');
        string[] extList = Settings.Extensions ?? KnownExtensions;
        if (dot > 0 && Array.IndexOf(extList, name.Substring(dot + 1).ToLowerInvariant()) >= 0)
            name = name.Substring(0, dot);
        foreach (string sep in Settings.Separators)
            if (!string.IsNullOrEmpty(sep)) name = name.Replace(sep, " ");
        name = Regex.Replace(name, @"\s+", " ").Trim();
        return name;
    }

    internal static string BuildUrl(string query)
    {
        return "https://www.imdb.com/find/?q=" + Uri.EscapeDataString(query) + "&s=tt&ref_=fn_all_titles";
    }
}
