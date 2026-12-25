# sc-antiafk.ps1 - nudges the mouse 2 pixels and back every few minutes.
# Stop it with Ctrl+C or by closing the window.

param(
    [int]$IntervalSeconds = 240,   # 4 minutes. Change this if you want (SC Tools passes its own setting).
    [string]$PauseFile = ""        # 2.1.1: while this file exists, SC Tools live telemetry says you're in a menu / loading, so nudges pause.
)
if ($IntervalSeconds -lt 10) { $IntervalSeconds = 10 }

Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class Jiggler {
    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    struct INPUT { public uint type; public MOUSEINPUT mi; }
    [DllImport("user32.dll", SetLastError = true)]
    static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
    public static void Nudge(int dx) {
        INPUT[] inp = new INPUT[1];
        inp[0].type = 0;            // mouse input
        inp[0].mi.dx = dx;          // relative move
        inp[0].mi.dwFlags = 0x0001; // MOUSEEVENTF_MOVE
        SendInput(1, inp, Marshal.SizeOf(typeof(INPUT)));
    }
}
"@

Write-Host "Anti-AFK running. Nudging every $intervalSeconds seconds. Ctrl+C to stop."
if ($PauseFile -ne "") { Write-Host "Smart pause: nudges pause while SC Tools reports a menu or loading screen (live telemetry)." }
$wasPaused = $false
while ($true) {
    Start-Sleep -Seconds $intervalSeconds
    if ($PauseFile -ne "" -and (Test-Path -LiteralPath $PauseFile)) {
        if (-not $wasPaused) { Write-Host ("Paused (in menu / loading) at " + (Get-Date -Format "h:mm:ss tt")) }
        $wasPaused = $true
        continue
    }
    if ($wasPaused) { Write-Host ("Resumed at " + (Get-Date -Format "h:mm:ss tt")) }
    $wasPaused = $false
    [Jiggler]::Nudge(2)
    Start-Sleep -Milliseconds 60
    [Jiggler]::Nudge(-2)
    Write-Host ("Nudged at " + (Get-Date -Format "h:mm:ss tt"))
}
