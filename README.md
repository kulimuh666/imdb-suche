# IMDb-Suche im Explorer-Kontextmenü

Rechtsklick auf eine Datei → **IMDb-Suche** (im Windows-11-Hauptmenü, auf Ebene von WinRAR). Der Dateiname wird in einen Suchbegriff verwandelt und der Standardbrowser öffnet die vorbefüllte IMDb-Suche.

```
The.Matrix.1999 (1080p BluRay).mkv   →   https://www.imdb.com/find/?q=The%20Matrix%201999&s=tt&ref_=fn_all_titles
```

## Installation

**`ImdbSetup.exe` doppelklicken** — eine Datei, keine Admin-Rechte nötig. Sie entpackt nach `%LOCALAPPDATA%\ImdbSearch\` und registriert den Kontextmenü-Eintrag (HKCU). Optional: Autostart-Wächter, der die Registrierung bei jedem Anmelden still erneuert.

Deinstallieren: `ImdbSetup.exe --uninstall` (entfernt Eintrag, Autostart und Ordner).

Alternativ ohne Setup: `Installieren.bat` / `Deinstallieren.bat` im Quellordner (EXE + DLL müssen an Ort und Stelle bleiben).

## Wie es funktioniert

`ImdbShell.dll` implementiert `IExplorerCommand` (COM, CLSID `{1E905C8D-FB8A-45C1-AE11-D51B5A91D18F}`) und wird per `ExplorerCommandHandler` registriert — dadurch erscheint der Eintrag im Windows-11-Hauptmenü statt nur unter „Weitere Optionen anzeigen“. Die Registrierung läuft komplett unter `HKCU` (kein Admin nötig); nach Änderungen ggf. Explorer neu starten.

## Einstellungen — Trennzeichen usw.

Neben der EXE/DLL liegt **`imdb-settings.json`**. Sie wird bei jeder Suche neu gelesen — einfach die Datei bearbeiten, kein Neustart nötig. Fehlt sie oder ist sie fehlerhaft, gelten die Standardwerte.

```json
{
  "separators": [".", "_", "("],
  "cutAtParen": true,
  "extensions": ["mkv", "mp4", "avi", "mov", "wmv", "flv", "webm", "m4v", "mpg", "mpeg", "ts", "m2ts", "vob", "divx", "srt", "sub", "ass", "idx", "nfo", "txt", "jpg", "jpeg", "png"]
}
```

| Schlüssel | Bedeutung |
|---|---|
| `separators` | Zeichenfolgen, die im Dateinamen zu Leerzeichen werden (Standard: `.`, `_` und `(`) |
| `cutAtParen` | `true`: alles ab der ersten `(` wird abgeschnitten (`(1080p BluRay)` etc.) |
| `extensions` | Endungen, die als Dateiendung erkannt und entfernt werden |

Verarbeitung: 1) optional Klammer-Abschnitt, 2) Endung entfernen, 3) Trennzeichen → Leerzeichen, Whitespace normalisiert.

Test ohne Browser:

```
ImdbSearch.exe --dry-run "The.Matrix.1999 (1080p).mkv"
```

## Dateien

| Datei | Zweck |
|---|---|
| `ImdbSetup.exe` | Single-File-Installer (Payload eingebettet) |
| `ImdbSearch.exe` | Installer/CLI (Install/Uninstall, Autostart, `--dry-run`) |
| `ImdbShell.dll` | COM-Erweiterung (`IExplorerCommand`) für das Hauptmenü |
| `imdb-settings.json` | Einstellungen (Trennzeichen, Klammer-Abschnitt, Endungen) |
| `imdb.ico` | IMDb-Icon für den Menüeintrag |
| `ImdbSetup.cs`, `ImdbSearch.cs`, `ImdbShell.cs` | Quellcode (kompiliert mit .NET Framework `csc.exe`) |
| `bauen.bat` | Baut EXE/DLL/Setup neu |
| `Installieren.bat`, `Deinstallieren.bat` | Kurz-Installer ohne Setup-EXE |

## Autostart / Service

Kein Service nötig: Der Kontextmenü-Eintrag ist ein Registry-Verb und bleibt nach Neustart bestehen, ohne dass ein Prozess läuft. Ein Windows-Service wäre hier falsch (Admin-Rechte, läuft als SYSTEM, kann den interaktiven Browser des angemeldeten Benutzers nicht öffnen).

`--autostart` setzt einen Wächter in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`: bei jedem Anmelden wird nur still `ImdbSearch.exe --install --quiet` erneut ausgeführt (idempotent, kein Dauerprozess). Entfernen: `ImdbSearch.exe --no-autostart` (Eintrag bleibt) oder `ImdbSetup.exe --uninstall` (alles entfernen).

## Anforderungen

Windows 10/11, .NET Framework 4.x (für den Build; zur Laufzeit wird nur `mscoree.dll` benötigt).
