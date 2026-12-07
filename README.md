# War Thunder alt tab mouse guard

A Windows tray utility for players whose cursor jumps when they Alt+Tab back into War Thunder. It remembers the last cursor position before the game gains focus and briefly holds the pointer there.

## VirusTotal detections

Several antivirus engines on VirusTotal flagged the v1.0.0 executable. These detections appear to be false positives, though the cause is unconfirmed. [VirusTotal report for v1.0.0](https://www.virustotal.com/gui/file/d8e2416b0feff96d4d5c885cb554c4fd4f3cc292e9ee82be1b1a8a1d69a41555/detection)

For your own safety, download the source for this release and review `src/alt tab mouse guard.cs` and `build.cmd` with an AI assistant. Ask what mouse data the app reads and whether it saves or sends that data. Check the explanation against the code, then compile your own executable from the files you reviewed. [Download v1.0.0 source (ZIP)](https://github.com/Yuri-Dudygin/alt-tab-mouse-guard/archive/refs/tags/v1.0.0.zip) · [Build from source](#build-from-source)

## Run

1. Open **Releases** on the repository page and download the Windows executable under **Assets**.
2. Run the executable before switching back to War Thunder. A shield icon appears in the notification area, sometimes under **Show hidden icons**.
3. Hover over the shield to see how many cursor jumps the app has corrected in this session. Right-click it and choose **Exit** to stop the guard.

The app runs on Windows with .NET Framework 4.x. It processes mouse movement in memory and keeps the counter until you exit.

## How it works

When the War Thunder process (`aces.exe`) gains focus, the guard uses the Windows `ClipCursor` API to hold the cursor at its previous screen position for up to 250 milliseconds. After the first 120 milliseconds, mouse movement can release it early. The guard restores the previous cursor bounds if its own restriction is still in effect.

The counter increases at most once per focus change, when the guard confirms that a displaced cursor has returned to the saved position. If Windows prevents the displacement entirely, the counter can stay at zero.

## Build from source

On Windows, run this command in PowerShell from the repository root. The script uses the C# compiler included with .NET Framework 4.x and creates the output directory.

```powershell
.\build.cmd
```

The output is `build\alt tab mouse guard.exe`. To test startup and shutdown, run the following command. The app closes itself after about two seconds.

```powershell
Start-Process -FilePath '.\build\alt tab mouse guard.exe' -ArgumentList '--smoke' -Wait
```
