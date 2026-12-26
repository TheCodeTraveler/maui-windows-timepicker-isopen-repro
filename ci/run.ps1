# Runs every case in its own app, at UTC and en-US, sends the keys and clicks the app asks for and takes pictures
# usage: run.ps1 -Exe <TimePickerRepro.exe> -Output <folder>
param([string]$Exe, [string]$Output)

$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force $Output | Out-Null
$Output = (Resolve-Path $Output).Path
$Exe = (Resolve-Path $Exe).Path
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class Native {
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, int x, int y, int data, IntPtr extra);
}
'@
[Native]::SetProcessDPIAware() | Out-Null
try { Set-DisplayResolution -Width 1920 -Height 1080 -Force } catch { Write-Host "Set-DisplayResolution failed: $_" }
Start-Sleep 3

function Save-Screen($name) {
    try {
        $bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
        $bitmap = [System.Drawing.Bitmap]::new($bounds.Width, $bounds.Height)
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
        $graphics.CopyFromScreen(0, 0, 0, 0, $bitmap.Size)
        $bitmap.Save("$Output/$name.png", [System.Drawing.Imaging.ImageFormat]::Png)
        $graphics.Dispose()
        $bitmap.Dispose()
    }
    catch { Write-Host "No picture for $name`: $_" }
}

function Test-AppForeground($process) {
    $foregroundProcess = [uint32]0
    [Native]::GetWindowThreadProcessId([Native]::GetForegroundWindow(), [ref]$foregroundProcess) | Out-Null
    $foregroundProcess -eq $process.Id
}

# Activating a window that is already in front could close the open popup before the key or click does
function Set-AppForeground($process) {
    if (-not (Test-AppForeground $process)) {
        $process.Refresh()
        if ($process.MainWindowHandle -ne 0) { [Native]::SetForegroundWindow($process.MainWindowHandle) | Out-Null }
        Start-Sleep -Milliseconds 300
    }
}

$sendKeysNames = @{ 'ESC' = '{ESC}'; 'DOWN' = '{DOWN}'; 'ENTER' = '{ENTER}'; 'ALT+DOWN' = '%{DOWN}' }

function Send-Keys($process, $log, $case, $keys) {
    Set-AppForeground $process
    Add-Content $log "REPRO $case SCRIPT sends $keys, app in front: $(Test-AppForeground $process)"
    foreach ($key in $keys -split ',') {
        [System.Windows.Forms.SendKeys]::SendWait($sendKeysNames[$key])
        # The clock scrolls to the next number before it is selected
        Start-Sleep -Milliseconds 700
    }
}

function Send-Click($process, $log, $case, $x, $y) {
    Set-AppForeground $process
    Add-Content $log "REPRO $case SCRIPT clicks $x $y, app in front: $(Test-AppForeground $process)"
    [Native]::SetCursorPos($x, $y) | Out-Null
    Start-Sleep -Milliseconds 300
    [Native]::mouse_event(0x0002, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep -Milliseconds 80
    [Native]::mouse_event(0x0004, 0, 0, 0, [IntPtr]::Zero)
    # Keeps the pointer from hovering over the popup
    [Native]::SetCursorPos(1900, 500) | Out-Null
}

function Invoke-Case($case) {
    $log = "$Output/$case.log"
    Set-Content $log $null
    $env:REPRO_CASE = $case
    $env:REPRO_LOG = $log
    $process = Start-Process $Exe -PassThru
    $handle = $process.Handle # without it, ExitCode stays empty
    $read = 0
    $deadline = (Get-Date).AddSeconds(90)
    while (-not $process.HasExited -and (Get-Date) -lt $deadline) {
        $lines = @(Get-Content $log)
        for (; $read -lt $lines.Count; $read++) {
            if ($lines[$read] -match '^REPRO \S+ PICTURE (\S+)') { Start-Sleep -Milliseconds 500; Save-Screen "$case-$($Matches[1])" }
            elseif ($lines[$read] -match '^REPRO \S+ WINDOW') { Set-AppForeground $process }
            elseif ($lines[$read] -match '^REPRO \S+ KEYS (\S+)') { Send-Keys $process $log $case $Matches[1] }
            elseif ($lines[$read] -match '^REPRO \S+ CLICK (-?\d+) (-?\d+)') { Send-Click $process $log $case ([int]$Matches[1]) ([int]$Matches[2]) }
        }
        Start-Sleep -Milliseconds 200
    }
    if (-not $process.HasExited) {
        Save-Screen "$case-timeout"
        Stop-Process -Id $process.Id -Force
        Add-Content $log "REPRO $case TIMEOUT"
    }
    $process.WaitForExit()
    Add-Content $log ('REPRO {0} EXIT 0x{1:X8}' -f $case, $process.ExitCode)
    Get-Content $log | Write-Host
}

$originalTimeZone = tzutil /g
$originalCulture = (Get-Culture).Name
try {
    tzutil /s 'UTC'
    Set-Culture 'en-US'
    foreach ($picker in 'time', 'date', 'workaround') {
        foreach ($scenario in 'escape', 'outside-click', 'click', 'close') {
            Invoke-Case "$picker-$scenario"
        }
    }
    foreach ($case in 'time-choose', 'time-open-at-start', 'workaround-choose', 'workaround-open-at-start', 'workaround-alt-down', 'workaround-next-on-selected', 'workaround-next-on-closed') {
        Invoke-Case $case
    }
}
finally {
    tzutil /s $originalTimeZone
    Set-Culture $originalCulture
    Remove-Item Env:REPRO_CASE, Env:REPRO_LOG -ErrorAction SilentlyContinue
}
