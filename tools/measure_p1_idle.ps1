[CmdletBinding()]
param(
    [ValidateRange(1, 3600)][int]$DurationSeconds = 60,
    [ValidateRange(1, 60)][int]$IntervalSeconds = 5,
    [ValidateRange(0, 60)][int]$WarmupSeconds = 5,
    [ValidateSet('DotNet', 'Godot')][string]$Candidate = 'DotNet'
)

$ErrorActionPreference = 'Stop'
if ($DurationSeconds % $IntervalSeconds -ne 0) {
    throw 'DurationSeconds must be a multiple of IntervalSeconds.'
}
$root = Split-Path -Parent $PSScriptRoot
if ($Candidate -eq 'Godot') {
    $exe = Join-Path $root 'output/p1-godot/release/Tuanzi-Godot-P1.exe'
    $buildFiles = @($exe)
    $windowTitle = '团子 Godot · P1'
} else {
    $exe = Join-Path $root 'output/tuanzi-p1/Tuanzi-P1.exe'
    $buildFiles = @($exe, (Join-Path $root 'output/tuanzi-p1/Tuanzi-P1.dll'))
    $windowTitle = '团子桌宠 · P1'
}
$hashes = Get-FileHash -LiteralPath $buildFiles -Algorithm SHA256
$runId = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
$output = Join-Path $root "output/qa/p1-idle/$runId"
New-Item -ItemType Directory -Path $output | Out-Null

Add-Type @'
using System;
using System.Runtime.InteropServices;
using System.Text;

public static class TuanziIdleWindow {
    private delegate bool EnumWindow(IntPtr hwnd, IntPtr state);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindow callback, IntPtr state);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hwnd, StringBuilder title, int max);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] private static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out UIntPtr result);

    public static IntPtr Find(uint pid, string title) {
        IntPtr found = IntPtr.Zero;
        EnumWindows((hwnd, state) => {
            GetWindowThreadProcessId(hwnd, out uint owner);
            if (owner != pid || !IsWindowVisible(hwnd)) return true;
            var caption = new StringBuilder(128);
            GetWindowText(hwnd, caption, caption.Capacity);
            if (caption.ToString() != title) return true;
            found = hwnd;
            return false;
        }, IntPtr.Zero);
        return found;
    }

    public static bool Responds(IntPtr hwnd) {
        // WM_NULL checks the message loop without sending user input.
        return SendMessageTimeout(hwnd, 0, IntPtr.Zero, IntPtr.Zero, 2, 2000, out _) != IntPtr.Zero;
    }
}
'@

function Assert-NoChildProcess([int]$ParentId) {
    if (Get-CimInstance Win32_Process -Filter "ParentProcessId = $ParentId" -Property ProcessId) {
        throw 'Unexpected child process. This probe measures the single-process P1 build.'
    }
}

$os = Get-CimInstance Win32_OperatingSystem | Select-Object Caption, Version, BuildNumber, OSArchitecture
$gpu = @(Get-CimInstance Win32_VideoController | Select-Object Name, DriverVersion)
$window = [IntPtr]::Zero
$process = Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -PassThru
try {
    $launch = [Diagnostics.Stopwatch]::StartNew()
    do {
        if ($process.HasExited) { throw "P1 exited during launch ($($process.ExitCode))." }
        $window = [TuanziIdleWindow]::Find($process.Id, $windowTitle)
        if ($window -ne [IntPtr]::Zero) { break }
        Start-Sleep -Milliseconds 50
    } while ($launch.Elapsed.TotalSeconds -lt 10)
    if ($window -eq [IntPtr]::Zero -or ![TuanziIdleWindow]::Responds($window)) {
        throw 'A responsive P1 window did not appear.'
    }

    $dpi = [TuanziIdleWindow]::GetDpiForWindow($window)
    if ($dpi -eq 0) { throw 'Could not read the P1 window DPI.' }
    $runtime = $process.Modules | Where-Object ModuleName -eq 'coreclr.dll' | Select-Object -First 1
    if ($Candidate -eq 'DotNet' -and !$runtime) { throw 'Could not identify the loaded .NET runtime.' }
    Assert-NoChildProcess $process.Id
    Start-Sleep -Seconds $WarmupSeconds
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $samples = foreach ($index in 0..($DurationSeconds / $IntervalSeconds)) {
        $targetMs = $index * $IntervalSeconds * 1000
        $remainingMs = $targetMs - $clock.ElapsedMilliseconds
        if ($remainingMs -gt 0) { Start-Sleep -Milliseconds $remainingMs }
        $process.Refresh()
        if ($process.HasExited) { throw "P1 exited during sample $index." }
        [pscustomobject]@{
            ElapsedSeconds = [Math]::Round($clock.Elapsed.TotalSeconds, 3)
            CpuMilliseconds = $process.TotalProcessorTime.TotalMilliseconds
            PrivateBytes = $process.PrivateMemorySize64
            WorkingSetBytes = $process.WorkingSet64
            Handles = $process.HandleCount
        }
    }
    $samples | Export-Csv -LiteralPath (Join-Path $output 'samples.csv') -NoTypeInformation -Encoding utf8

    Assert-NoChildProcess $process.Id
    if (![TuanziIdleWindow]::Responds($window)) { throw 'P1 did not respond after sampling.' }
    if (![TuanziIdleWindow]::PostMessage($window, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero) -or
        !$process.WaitForExit(5000) -or $process.ExitCode -ne 0) {
        throw 'P1 did not close normally.'
    }

    $seconds = $samples[-1].ElapsedSeconds - $samples[0].ElapsedSeconds
    $cpuMs = $samples[-1].CpuMilliseconds - $samples[0].CpuMilliseconds
    [ordered]@{
        RunId = $runId
        Candidate = $Candidate
        Pid = $process.Id
        Files = $hashes | Select-Object Path, Hash
        Windows = $os
        Graphics = $gpu
        CoreClr = $runtime.FileName
        MonitorCount = [TuanziIdleWindow]::GetSystemMetrics(80)
        WindowDpi = $dpi
        WarmupSeconds = $WarmupSeconds
        IntervalSeconds = $IntervalSeconds
        SampleCount = $samples.Count
        ObservedSeconds = [Math]::Round($seconds, 3)
        CpuDeltaMilliseconds = $cpuMs
        AverageCpuPercentOfOneCore = [Math]::Round($cpuMs / ($seconds * 10), 3)
        PrivateBytes = $samples.PrivateBytes | Measure-Object -Minimum -Maximum | Select-Object Minimum, Maximum
        WorkingSetBytes = $samples.WorkingSetBytes | Measure-Object -Minimum -Maximum | Select-Object Minimum, Maximum
        Handles = $samples.Handles | Measure-Object -Minimum -Maximum | Select-Object Minimum, Maximum
        ResponsiveBeforeAndAfter = $true
        ExitCode = $process.ExitCode
    } | ConvertTo-Json -Depth 6 | Tee-Object -FilePath (Join-Path $output 'summary.json')
}
finally {
    if (!$process.HasExited -and $window -ne [IntPtr]::Zero) {
        [void][TuanziIdleWindow]::PostMessage($window, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)
        [void]$process.WaitForExit(3000)
    }
    if (!$process.HasExited) { $process.Kill(); $process.WaitForExit() }
    $process.Dispose()
}
