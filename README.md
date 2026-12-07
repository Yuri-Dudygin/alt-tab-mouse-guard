# War Thunder alt tab mouse guard

A Windows tray utility for players whose cursor jumps when they Alt+Tab back into War Thunder. It remembers the last cursor position before the game gains focus and briefly holds the pointer there.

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
