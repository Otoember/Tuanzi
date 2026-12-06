[CmdletBinding()]
param(
    [ValidateRange(0, 300)][int]$ObserveSeconds = 65,
    [string]$SeedSave,
    [string]$ReleaseDirectory = 'output/Tuanzi',
    [string]$InstallerDirectory = 'output/Tuanzi-installer',
    [string]$UpgradeFromInstaller,
    [string]$SeedDesktopSettings,
    [switch]$VerifyCrashRecovery,
    [switch]$VerifyOnlineSave
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$installer = Join-Path ([IO.Path]::GetFullPath($InstallerDirectory, $root)) 'Tuanzi-Setup-x64.msi'
$portable = Join-Path ([IO.Path]::GetFullPath($ReleaseDirectory, $root)) 'Tuanzi.exe'
$registry = 'HKCU:/Software/Tuanzi/Desktop'
$shortcut = Join-Path ([Environment]::GetFolderPath('Programs')) '团子桌宠/团子桌宠.lnk'
if ((Test-Path -LiteralPath $registry) -or (Test-Path -LiteralPath $shortcut)) {
    throw 'An existing Tuanzi installation was found. Use a clean Windows account for installer QA.'
}
$log = Join-Path $root ('output/qa/v1-installed-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
$target = Join-Path $log 'installed'
$data = Join-Path $log 'app-data'
New-Item -ItemType Directory -Path $data | Out-Null
$msiexec = Join-Path $env:WINDIR 'System32/msiexec.exe'
if ($VerifyOnlineSave -and (!$UpgradeFromInstaller -or !$SeedSave -or $ObserveSeconds -lt 1 -or $VerifyCrashRecovery)) {
    throw 'Online save verification requires a prior installer, a seed save, and an observation period. Run crash recovery separately.'
}

Add-Type @'
using System;
using System.Text;
using System.Runtime.InteropServices;

public static class ReleaseWindow {
    private delegate bool WindowCallback(IntPtr hwnd, IntPtr state);
    [DllImport("user32.dll")] private static extern bool EnumWindows(WindowCallback callback, IntPtr state);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hwnd, StringBuilder title, int max);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out UIntPtr result);

    public static IntPtr Find(uint pid, string title) {
        IntPtr result = IntPtr.Zero;
        EnumWindows((hwnd, state) => {
            GetWindowThreadProcessId(hwnd, out uint owner);
            if (owner != pid || !IsWindowVisible(hwnd)) return true;
            var caption = new StringBuilder(128);
            GetWindowText(hwnd, caption, caption.Capacity);
            if (caption.ToString() != title) return true;
            result = hwnd;
            return false;
        }, IntPtr.Zero);
        return result;
    }

    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    public static extern int MsiQueryProductState(string productCode);

    public static bool Responds(IntPtr window) {
        return SendMessageTimeout(window, 0, IntPtr.Zero, IntPtr.Zero, 2, 2000, out _) != IntPtr.Zero;
    }
}
'@

function Start-ExactProcess([string]$Executable, [string[]]$Arguments) {
    $info = [Diagnostics.ProcessStartInfo]::new($Executable)
    $info.UseShellExecute = $false
    foreach ($argument in $Arguments) { $info.ArgumentList.Add($argument) }
    [Diagnostics.Process]::Start($info)
}

function Invoke-Msi([string[]]$Arguments) {
    $process = Start-ExactProcess $msiexec $Arguments
    try {
        if (!$process.WaitForExit(180000)) { throw 'Waiting for Windows Installer reached its timeout.' }
        if ($process.ExitCode -ne 0) { throw "Windows Installer exit code $($process.ExitCode). Logs: $log" }
    }
    finally { $process.Dispose() }
}

function Wait-Window([Diagnostics.Process]$Process, [string]$Title) {
    $timeout = [Diagnostics.Stopwatch]::StartNew()
    do {
        if ($Process.HasExited) { throw "Tuanzi exited before showing $Title ($($Process.ExitCode))." }
        $window = [ReleaseWindow]::Find($Process.Id, $Title)
        if ($window -ne [IntPtr]::Zero -and [ReleaseWindow]::Responds($window)) { return $window }
        Start-Sleep -Milliseconds 100
    } while ($timeout.Elapsed.TotalSeconds -lt 20)
    throw "Tuanzi did not show a responsive $Title window."
}

function Test-Launch([string]$Executable, [int]$Seconds, [bool]$Welcome) {
    $arguments = @('--data-dir', $data)
    if (!$Welcome) { $arguments += '--quiet-start' }
    $process = Start-ExactProcess $Executable $arguments
    $pet = [IntPtr]::Zero
    try {
        $pet = Wait-Window $process '团子桌宠'
        $process.Refresh()
        $runtime = $process.Modules | Where-Object ModuleName -eq 'coreclr.dll' | Select-Object -First 1
        $runtimeVersion = if ($runtime) { $runtime.FileVersionInfo.ProductVersion } else { 'bundled' }
        if ($Welcome) {
            $dashboard = Wait-Window $process '团子的小窝'
            [void][ReleaseWindow]::PostMessage($dashboard, 0x10, [IntPtr]::Zero, [IntPtr]::Zero)
            Start-Sleep -Milliseconds 250
            if ($process.HasExited) { throw 'Closing the companion dashboard closed the pet.' }
        }
        if ($Seconds -gt 0) {
            Start-Sleep -Seconds 5
            $clock = [Diagnostics.Stopwatch]::StartNew()
            $samplePath = Join-Path $log 'samples.csv'
            $samples = foreach ($step in 0..[int][math]::Ceiling($Seconds / 5)) {
                $wait = [math]::Min($Seconds * 1000, $step * 5000) - $clock.ElapsedMilliseconds
                if ($wait -gt 0) { Start-Sleep -Milliseconds $wait }
                $process.Refresh()
                if ($process.HasExited) {
                    throw "Observed process exited at $($clock.Elapsed.TotalSeconds) s (code $($process.ExitCode)). Evidence: $log"
                }
                if (![ReleaseWindow]::Responds($pet)) { throw "Observed window stopped responding. Evidence: $log" }
                $sample = [pscustomobject]@{
                    Seconds = $clock.Elapsed.TotalSeconds
                    CpuMilliseconds = $process.TotalProcessorTime.TotalMilliseconds
                    PrivateBytes = $process.PrivateMemorySize64
                    WorkingSetBytes = $process.WorkingSet64
                    Handles = $process.HandleCount
                }
                $sample | Export-Csv -LiteralPath $samplePath -Append -NoTypeInformation
                $sample
            }
            $cpuMs = $samples[-1].CpuMilliseconds - $samples[0].CpuMilliseconds
            $wallSeconds = $samples[-1].Seconds - $samples[0].Seconds
            "Observed $([math]::Round($wallSeconds,3)) seconds at DPI $([ReleaseWindow]::GetDpiForWindow($pet)). CPU time: $cpuMs ms."
        }
        if (![ReleaseWindow]::Responds($pet) -or ![ReleaseWindow]::PostMessage($pet, 0x10, [IntPtr]::Zero, [IntPtr]::Zero) -or
            !$process.WaitForExit(8000) -or $process.ExitCode -ne 0) {
            throw 'The desktop pet did not exit normally.'
        }
        "PASS: launched and closed $Executable (CoreCLR $runtimeVersion)"
    }
    finally {
        if (!$process.HasExited -and $pet -ne [IntPtr]::Zero) {
            [void][ReleaseWindow]::PostMessage($pet, 0x10, [IntPtr]::Zero, [IntPtr]::Zero)
            [void]$process.WaitForExit(2000)
        }
        if (!$process.HasExited) { $process.Kill(); $process.WaitForExit() }
        $process.Dispose()
    }
}

function Get-PackageCode([string]$Package) {
    $com = New-Object -ComObject WindowsInstaller.Installer
    $flags = [Reflection.BindingFlags]::InvokeMethod
    $property = [Reflection.BindingFlags]::GetProperty
    $database = $com.GetType().InvokeMember('OpenDatabase', $flags, $null, $com, @($Package, 0))
    $sql = 'SELECT `Value` FROM `Property` WHERE `Property`.`Property` = ''ProductCode'''
    $view = $database.GetType().InvokeMember('OpenView', $flags, $null, $database, @($sql))
    $null = $view.GetType().InvokeMember('Execute', $flags, $null, $view, $null)
    $result = $view.GetType().InvokeMember('Fetch', $flags, $null, $view, $null)
    $result.GetType().InvokeMember('StringData', $property, $null, $result, @(1))
}

function Confirm-Data([hashtable]$Hashes) {
    foreach ($file in $Hashes.Keys) {
        if ($Hashes[$file] -ne (Get-FileHash -LiteralPath $file).Hash) { throw "Test data changed: $file" }
    }
}

function Test-AbnormalExit([string]$Executable, [string]$Folder) {
    # Only terminate the testing process created here, using a dedicated data directory.
    $process = Start-ExactProcess $Executable @('--data-dir', $Folder, '--quiet-start')
    try {
        $null = Wait-Window $process '团子桌宠'
        $process.Kill()
        if (!$process.WaitForExit(8000)) { throw 'Terminated test process did not exit.' }
    }
    finally {
        if (!$process.HasExited) { $process.Kill(); $null = $process.WaitForExit(8000) }
        $process.Dispose()
    }
    Test-Launch $Executable 0 $false
    "PASS: an interrupted process releases its instance lock and the same test profile can relaunch"
}

$installedExe = Join-Path $target 'Tuanzi.exe'
$expectedExe = (Get-FileHash -LiteralPath $portable).Hash
$stored = Join-Path $data 'tuanzi-save.json'
$settings = Join-Path $data 'desktop-settings.json'
$hashes = @{}
$prior = $null
$product = Get-PackageCode $installer
if ($UpgradeFromInstaller) {
    if (!$SeedSave -or !$SeedDesktopSettings) { throw 'Upgrade verification requires both fixtures.' }
    $prior = [IO.Path]::GetFullPath($UpgradeFromInstaller, $root)
    $oldProduct = Get-PackageCode $prior
    if ($oldProduct -eq $product) { throw 'Old and new installers have the same product code.' }
}
Test-Launch $portable 0 $false

try {
    if ($prior) {
        Invoke-Msi @('/i', $prior, "INSTALLFOLDER=$target", '/qn', '/norestart', '/L*V', (Join-Path $log 'install-old.log'))
        if ([ReleaseWindow]::MsiQueryProductState($oldProduct) -ne 5) { throw 'Old package did not register.' }
        Copy-Item -LiteralPath $SeedSave -Destination $stored
        Copy-Item -LiteralPath $SeedSave -Destination "$stored.bak"
        Copy-Item -LiteralPath $SeedDesktopSettings -Destination $settings
        foreach ($file in @($stored, "$stored.bak", $settings)) { $hashes[$file] = (Get-FileHash -LiteralPath $file).Hash }
        Test-Launch $installedExe 0 $false
        Confirm-Data $hashes
        # Deliberately omit INSTALLFOLDER to verify the new package detects the old path.
        Invoke-Msi @('/i', $installer, '/qn', '/norestart', '/L*V', (Join-Path $log 'upgrade.log'))
        if ([ReleaseWindow]::MsiQueryProductState($oldProduct) -ne -1) { throw 'Old product remains registered after upgrade.' }
        Confirm-Data $hashes
        "PASS: upgrade replaced the old product and preserved save, backup and desktop settings"
    }
    else {
        Invoke-Msi @('/i', $installer, "INSTALLFOLDER=$target", '/qn', '/norestart', '/L*V', (Join-Path $log 'install.log'))
    }
    if ([ReleaseWindow]::MsiQueryProductState($product) -ne 5) { throw 'New package is not registered.' }
    if ((Get-FileHash -LiteralPath $installedExe).Hash -ne $expectedExe) { throw 'Installed program differs from the portable executable.' }
    if (!(Test-Path -LiteralPath $shortcut)) { throw 'Start menu shortcut not found.' }
    $wsh = New-Object -ComObject WScript.Shell
    if ($wsh.CreateShortcut($shortcut).TargetPath -ne $installedExe) { throw 'Start menu points to the wrong executable.' }
    "PASS: per-user installation produced the exact portable executable and Start menu shortcut"
    Test-Launch $installedExe $ObserveSeconds (!$prior)
    if ($VerifyOnlineSave) {
        $before = Get-Content -LiteralPath $SeedSave -Raw | ConvertFrom-Json -AsHashtable
        $after = Get-Content -LiteralPath $stored -Raw | ConvertFrom-Json -AsHashtable
        if ($before.schemaVersion -ne 3 -or $after.schemaVersion -ne 4 -or $after.onlineSeconds -le 0) {
            throw 'The first online save did not migrate the v3 profile and record uptime.'
        }
        foreach ($key in @('coins', 'affection', 'joy', 'energy', 'inventory', 'claimedAchievements', 'unlockedAchievements', 'claimedFestivals', 'diary', 'activePlaceId')) {
            if ((ConvertTo-Json -InputObject $before[$key] -Depth 12 -Compress) -cne
                (ConvertTo-Json -InputObject $after[$key] -Depth 12 -Compress)) { throw "Online save changed existing profile field $key." }
        }
        foreach ($key in $before.progress.Keys) {
            if ($before.progress[$key] -ne $after.progress[$key]) { throw "Online save changed existing progress for $key." }
        }
        $archives = @(Get-ChildItem -LiteralPath $data -File -Filter 'tuanzi-save.json.*.previous')
        if ($archives.Count -ne 1 -or (Get-FileHash -LiteralPath $archives[0].FullName).Hash -ne $hashes[$stored]) {
            throw 'The original v3 save was not archived byte for byte.'
        }
        foreach ($file in @($stored, "$stored.bak")) { $hashes[$file] = (Get-FileHash -LiteralPath $file).Hash }
        $hashes[$archives[0].FullName] = (Get-FileHash -LiteralPath $archives[0].FullName).Hash
        'PASS: online autosave preserved legacy progress and archived the original v3 profile'
    }
    if (!$prior) {
        if ($SeedSave) {
            Copy-Item -LiteralPath $SeedSave -Destination $stored
            Test-Launch $installedExe 0 $false
        }
        else { '{"schemaVersion": 2, "marker": "uninstall preservation test"}' | Set-Content -LiteralPath $stored -Encoding utf8 }
        $hashes[$stored] = (Get-FileHash -LiteralPath $stored).Hash
    }
    Confirm-Data $hashes
    if ($VerifyCrashRecovery) {
        if (!$SeedSave) { throw 'Crash recovery requires a valid test save.' }
        Test-AbnormalExit $installedExe $data
        Confirm-Data $hashes
    }
}
finally {
    if ([ReleaseWindow]::MsiQueryProductState($product) -eq 5) {
        Invoke-Msi @('/x', $installer, '/qn', '/norestart', '/L*V', (Join-Path $log 'uninstall.log'))
    }
    if ($prior -and [ReleaseWindow]::MsiQueryProductState($oldProduct) -eq 5) {
        Invoke-Msi @('/x', $prior, '/qn', '/norestart', '/L*V', (Join-Path $log 'uninstall-old.log'))
    }
}
if ((Test-Path -LiteralPath $installedExe) -or (Test-Path -LiteralPath $shortcut) -or (Test-Path -LiteralPath $registry)) {
    throw 'Uninstall cleanup failed.'
}
Confirm-Data $hashes
"PASS: uninstall removed program and shortcut and kept test data unchanged"
"Evidence: $log"
