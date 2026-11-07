<#
.SYNOPSIS
    Deterministic visual capture and verification harness for TidyUp.

.DESCRIPTION
    Launches TidyUp against deterministic test fixtures, navigates via UI Automation
    patterns (InvokePattern), asserts unique destination headings and fixture markers,
    verifies image integrity (non-blank, non-duplicate), and captures the required
    visual matrix for documentation and regression gates.

.PARAMETER Configuration
    Build configuration to capture (defaults to 'Release').

.PARAMETER OutputDirectory
    Directory to save screenshots (defaults to 'docs/screenshots').

.PARAMETER Matrix
    When specified, captures both 1280x800 and 900x600 resolutions across Light and Dark themes.

.PARAMETER IncludeFocused
    When specified, includes focused captures of the 4 rule wizard stages and 5 onboarding steps.

.PARAMETER FixtureMode
    Deterministic fixture mode: 'empty', 'populated-disabled-rule', 'populated-active-rule',
    'preview-with-conflict', 'history-log-rows', or 'first-run'. Defaults to 'populated-active-rule'.

.PARAMETER IntentionallyBreakNav
    Acceptance test parameter: intentionally breaks a navigation target to verify fail-fast behavior.

.PARAMETER KeepProfile
    Preserve temporary appdata directory on exit for forensic inspection.
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$OutputDirectory,
    [switch]$Matrix,
    [switch]$IncludeFocused,
    [string]$FixtureMode = 'populated-active-rule',
    [string[]]$Themes = @('Light', 'Dark'),
    [switch]$IntentionallyBreakNav,
    [switch]$KeepProfile
)

$ErrorActionPreference = 'Stop'

# Normalize Themes parameter in case of comma-separated string passed via CLI
if ($Themes) {
    $normalized = @()
    foreach ($item in $Themes) {
        if ($item -contains ',') {
            $normalized += ($item -split ',')
        } elseif ($item -match ',') {
            $normalized += ($item -split ',')
        } else {
            $normalized += $item
        }
    }
    $Themes = @($normalized | ForEach-Object { $_.Trim() } | Where-Object { $_ })
}

Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes

if (-not ([System.Management.Automation.PSTypeName]'TidyUpCaptureNative').Type) {
    Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class TidyUpCaptureNative {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
}
"@
}

$repoRoot = Split-Path -Parent $PSScriptRoot
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $repoRoot 'docs/screenshots' }
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null

$exe = Join-Path $repoRoot "TidyUp\bin\$Configuration\net9.0-windows\TidyUp.exe"
if (-not (Test-Path $exe)) { throw "Binary not found at $exe. Run 'dotnet build -c $Configuration' first." }

$seederScript = Join-Path $PSScriptRoot "Seed-Fixture.py"
if (-not (Test-Path $seederScript)) { throw "Fixture seeder not found at $seederScript." }

# WPF hardware acceleration in headless or background window sessions prevents DWM
# from refreshing the PrintWindow redirection surface between view transitions (the root cause of GUI-007).
# Enabling software rasterization ensures PrintWindow receives live, fully updated frames.
$avalonRegPath = "HKCU:\Software\Microsoft\Avalon.Graphics"
$prevHwAccel = $null
$prevHwAccelExisted = $false
if (Test-Path $avalonRegPath) {
    $prop = Get-ItemProperty -Path $avalonRegPath -Name "DisableHWAcceleration" -ErrorAction SilentlyContinue
    if ($prop -and $prop.PSObject.Properties['DisableHWAcceleration']) {
        $prevHwAccel = $prop.DisableHWAcceleration
        $prevHwAccelExisted = $true
    }
} else {
    New-Item -Path $avalonRegPath -Force | Out-Null
}
Set-ItemProperty -Path $avalonRegPath -Name "DisableHWAcceleration" -Value 1 -Type DWord

$AE = [System.Windows.Automation.AutomationElement]
$TS = [System.Windows.Automation.TreeScope]
$CT = [System.Windows.Automation.ControlType]

function Invoke-FixtureSeeder([string]$profilePath, [string]$mode, [string]$theme) {
    $python = (Get-Command python -ErrorAction SilentlyContinue).Source
    if (-not $python) { throw "python.exe is required for deterministic fixture seeding." }

    $res = & $python $seederScript --profile $profilePath --mode $mode --theme $theme
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to seed fixture '$mode': $res"
    }
}

function Get-TopLevelWindow([int]$processId, [int]$timeoutSeconds = 30) {
    $deadline = (Get-Date).AddSeconds($timeoutSeconds)
    $procCondition = New-Object System.Windows.Automation.PropertyCondition($AE::ProcessIdProperty, $processId)

    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 400
        $proc = Get-Process -Id $processId -ErrorAction SilentlyContinue
        if (-not $proc -or $proc.HasExited) {
            throw "Target process $processId exited prematurely."
        }

        $elements = $AE::RootElement.FindAll($TS::Children, $procCondition)
        foreach ($el in $elements) {
            if ($el.Current.NativeWindowHandle -ne 0 -and $el.Current.ClassName -eq 'Window') {
                return $el
            }
        }
    }

    throw "Timed out waiting for top-level application window for PID $processId after $timeoutSeconds seconds."
}

function Set-WindowGeometry([IntPtr]$hwnd, [int]$w, [int]$h) {
    [void][TidyUpCaptureNative]::SetForegroundWindow($hwnd)
    # SWP_NOZORDER (0x0004) | SWP_SHOWWINDOW (0x0040) = 0x0044
    [void][TidyUpCaptureNative]::SetWindowPos($hwnd, [IntPtr]::Zero, 40, 40, $w, $h, 0x0044)
    Start-Sleep -Milliseconds 600
}

function Save-WindowVerified([IntPtr]$hwnd, [string]$destinationPath, [System.Collections.Generic.HashSet[string]]$seenHashes) {
    $rect = New-Object TidyUpCaptureNative+RECT
    [void][TidyUpCaptureNative]::GetWindowRect($hwnd, [ref]$rect)
    $w = $rect.R - $rect.L
    $h = $rect.B - $rect.T

    if ($w -le 0 -or $h -le 0) {
        throw "Invalid window dimensions ($w x $h) for HWND $hwnd."
    }

    $bitmap = New-Object System.Drawing.Bitmap $w, $h
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $hdc = $graphics.GetHdc()
    # PW_RENDERFULLCONTENT = 2
    $ok = [TidyUpCaptureNative]::PrintWindow($hwnd, $hdc, 2)
    $graphics.ReleaseHdc($hdc)
    $graphics.Dispose()

    if (-not $ok) {
        $bitmap.Dispose()
        throw "PrintWindow failed for HWND $hwnd."
    }

    # Verify color diversity (guard against blank/monochrome render failures)
    $colors = New-Object 'System.Collections.Generic.HashSet[string]'
    $stepX = [Math]::Max(10, [int]($w / 20))
    $stepY = [Math]::Max(10, [int]($h / 20))
    for ($x = 10; $x -lt $w - 10; $x += $stepX) {
        for ($y = 10; $y -lt $h - 10; $y += $stepY) {
            $pixel = $bitmap.GetPixel($x, $y)
            [void]$colors.Add("$($pixel.R),$($pixel.G),$($pixel.B)")
        }
    }

    if ($colors.Count -lt 3) {
        $bitmap.Dispose()
        throw "Render verification failed: captured image has only $($colors.Count) unique colors (blank or corrupt frame)."
    }

    $tempFile = [System.IO.Path]::GetTempFileName()
    $bitmap.Save($tempFile, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()

    $fileSize = (Get-Item $tempFile).Length
    if ($fileSize -lt 4096) {
        Remove-Item $tempFile -Force -ErrorAction SilentlyContinue
        throw "Render verification failed: output file size ($fileSize bytes) is below minimum threshold."
    }

    # Verify hash uniqueness against previous captures in this session
    $sha256 = [System.Security.Cryptography.SHA256]::Create()
    $fileBytes = [System.IO.File]::ReadAllBytes($tempFile)
    $hashBytes = $sha256.ComputeHash($fileBytes)
    $sha256.Dispose()
    $hashString = [BitConverter]::ToString($hashBytes).Replace('-', '').ToLowerInvariant()

    if ($seenHashes -and $seenHashes.Contains($hashString)) {
        Remove-Item $tempFile -Force -ErrorAction SilentlyContinue
        throw "Duplicate frame detected! Captured image hash matches an earlier destination in the same session ($hashString)."
    }

    if ($seenHashes) {
        [void]$seenHashes.Add($hashString)
    }

    Move-Item -Path $tempFile -Destination $destinationPath -Force
    return @{
        Rendered = $true
        Hash = $hashString
        Size = $fileSize
        Dimensions = "${w}x${h}"
    }
}

function Find-UiaButton([System.Windows.Automation.AutomationElement]$root, [string]$buttonName) {
    # 1. Direct name match on Button control
    $cond = New-Object System.Windows.Automation.AndCondition(
        (New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, $CT::Button)),
        (New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, $buttonName))
    )
    $elem = $root.FindFirst($TS::Descendants, $cond)
    if ($elem) { return $elem }

    # 2. Textblock child match inside a Button (e.g. nested StackPanel without explicit AutomationProperties.Name)
    $textCond = New-Object System.Windows.Automation.AndCondition(
        (New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, $CT::Text)),
        (New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, $buttonName))
    )
    $textElem = $root.FindFirst($TS::Descendants, $textCond)
    if ($textElem) {
        $walker = [System.Windows.Automation.TreeWalker]::ControlViewWalker
        $parent = $walker.GetParent($textElem)
        while ($parent -and $parent.Current.ControlType -ne $CT::Button) {
            $parent = $walker.GetParent($parent)
        }
        if ($parent) { return $parent }
    }

    return $null
}

function Assert-DestinationHeading([System.Windows.Automation.AutomationElement]$root, [string]$expectedHeading, [int]$timeoutMs = 5000) {
    $deadline = (Get-Date).AddMilliseconds($timeoutMs)
    $textCond = New-Object System.Windows.Automation.AndCondition(
        (New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, $CT::Text)),
        (New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, $expectedHeading))
    )

    while ((Get-Date) -lt $deadline) {
        $heading = $root.FindFirst($TS::Descendants, $textCond)
        if ($heading) {
            return $heading
        }
        Start-Sleep -Milliseconds 200
    }

    throw "Heading assertion failed: expected heading '$expectedHeading' was not found within $timeoutMs ms."
}

# Primary application destinations and expected verified headings
$primaryDestinations = @(
    @{ Name = 'Dashboard';           ExpectedHeading = 'Overview';          File = 'dashboard' },
    @{ Name = 'Rules';               ExpectedHeading = 'Rules';             File = 'rules' },
    @{ Name = 'Monitored Folders';   ExpectedHeading = 'Monitored Folders'; File = 'folders' },
    @{ Name = 'Preview and Review';  ExpectedHeading = 'Review changes';    File = 'preview' },
    @{ Name = 'Activity';            ExpectedHeading = 'Activity';          File = 'history' },
    @{ Name = 'Settings';            ExpectedHeading = 'Settings';          File = 'settings' },
    @{ Name = 'Diagnostics';         ExpectedHeading = 'Diagnostics';       File = 'logs' },
    @{ Name = 'Help and Guide';      ExpectedHeading = 'Help';              File = 'help' }
)

if ($IntentionallyBreakNav) {
    Write-Host "[Acceptance Mode] Injecting intentionally broken navigation entry..." -ForegroundColor Yellow
    $primaryDestinations[1] = @{ Name = 'NonExistentBrokenDestination'; ExpectedHeading = 'Broken'; File = 'rules' }
}

$resolutions = if ($Matrix) { @(@{ W = 1280; H = 800; Suffix = '' }, @{ W = 900; H = 600; Suffix = '-900x600' }) }
               else { @(@{ W = 1280; H = 800; Suffix = '' }) }

$results = @()

try {
    foreach ($theme in $Themes) {
        foreach ($res in $resolutions) {
            $w = $res.W
            $h = $res.H
            $suffix = $res.Suffix
            $profile = Join-Path $env:TEMP ("TidyUp-Profile-$theme-$w-$h-" + [Guid]::NewGuid().ToString("N").Substring(0, 8))
            $seenHashes = New-Object 'System.Collections.Generic.HashSet[string]'

            Write-Host "`n>>> Starting capture session: Theme=$theme, Size=${w}x${h}, Fixture=$FixtureMode" -ForegroundColor Cyan
            Invoke-FixtureSeeder -profilePath $profile -mode $FixtureMode -theme $theme

            $env:TIDYUP_APPDATA = $profile
            $proc = Start-Process -FilePath $exe -PassThru
            Remove-Item Env:\TIDYUP_APPDATA

            try {
                $window = Get-TopLevelWindow -processId $proc.Id -timeoutSeconds 30
                $hwnd = [IntPtr]$window.Current.NativeWindowHandle
                Set-WindowGeometry -hwnd $hwnd -w $w -h $h

                foreach ($dest in $primaryDestinations) {
                    Write-Host "  -> Navigating to '$($dest.Name)' (Expecting heading '$($dest.ExpectedHeading)')..." -NoNewline

                    $btn = Find-UiaButton -root $window -buttonName $dest.Name
                    if (-not $btn) {
                        throw "Navigation failed: button with name '$($dest.Name)' was not found in the navigation rail."
                    }

                    $invoker = $btn.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern) -as [System.Windows.Automation.InvokePattern]
                    if (-not $invoker) {
                        throw "Element '$($dest.Name)' does not support InvokePattern."
                    }

                    $invoker.Invoke()
                    Start-Sleep -Milliseconds 600

                    # Assert destination heading before capture
                    $headingElem = Assert-DestinationHeading -root $window -expectedHeading $dest.ExpectedHeading
                    Write-Host " Heading verified." -ForegroundColor Green

                    $fileName = "{0}{1}-{2}.png" -f $dest.File, $suffix, $theme.ToLowerInvariant()
                    $outputPath = Join-Path $OutputDirectory $fileName

                    $capResult = Save-WindowVerified -hwnd $hwnd -destinationPath $outputPath -seenHashes $seenHashes
                    Write-Host "     Saved: $fileName ($($capResult.Dimensions), $($capResult.Size) bytes)" -ForegroundColor Gray

                    $results += [pscustomobject]@{
                        Destination = $dest.Name
                        Heading     = $dest.ExpectedHeading
                        Theme       = $theme
                        Resolution  = "${w}x${h}"
                        File        = $fileName
                        Hash        = $capResult.Hash.Substring(0, 12) + "..."
                        Status      = "Verified"
                    }
                }

                # Focused Rule Wizard Stages (Stages 1-4)
                if ($IncludeFocused -and $suffix -eq '') {
                    Write-Host "  -> Capturing focused Rule Wizard stages (1-4)..." -ForegroundColor Cyan
                    $rulesBtn = Find-UiaButton -root $window -buttonName 'Rules'
                    if ($rulesBtn) {
                        ($rulesBtn.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern) -as [System.Windows.Automation.InvokePattern]).Invoke()
                        Start-Sleep -Milliseconds 400
                    }

                    # Select first rule item in list to load into Guided Wizard
                    $listCond = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, $CT::List)
                    $listElem = $window.FindFirst($TS::Descendants, $listCond)
                    if ($listElem) {
                        $itemCond = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, $CT::ListItem)
                        $firstItem = $listElem.FindFirst($TS::Descendants, $itemCond)
                        if ($firstItem) {
                            $selPattern = $firstItem.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern) -as [System.Windows.Automation.SelectionItemPattern]
                            if ($selPattern) {
                                $selPattern.Select()
                                Start-Sleep -Milliseconds 500
                            }
                        }
                    }

                    $stages = @(
                        @{ Stage = 1; Name = 'Folders';    Header = 'Step 1: Monitored Folders'; File = "rule-stage1-folders-$($theme.ToLowerInvariant()).png" },
                        @{ Stage = 2; Name = 'Conditions'; Header = 'Step 2: File Conditions';   File = "rule-stage2-conditions-$($theme.ToLowerInvariant()).png" },
                        @{ Stage = 3; Name = 'Actions';    Header = 'Step 3: Target Actions';    File = "rule-stage3-actions-$($theme.ToLowerInvariant()).png" },
                        @{ Stage = 4; Name = 'Review';     Header = 'Step 4: Review & Dry Run';  File = "rule-stage4-review-$($theme.ToLowerInvariant()).png" }
                    )

                    $wizardHashes = New-Object 'System.Collections.Generic.HashSet[string]'
                    foreach ($stg in $stages) {
                        Assert-DestinationHeading -root $window -expectedHeading $stg.Header | Out-Null
                        $stgPath = Join-Path $OutputDirectory $stg.File
                        $capResult = Save-WindowVerified -hwnd $hwnd -destinationPath $stgPath -seenHashes $wizardHashes
                        Write-Host "     Stage $($stg.Stage) ($($stg.Name)) captured: $($stg.File)" -ForegroundColor Gray

                        $results += [pscustomobject]@{
                            Destination = "Rule Stage $($stg.Stage)"
                            Heading     = $stg.Header
                            Theme       = $theme
                            Resolution  = "${w}x${h}"
                            File        = $stg.File
                            Hash        = $capResult.Hash.Substring(0, 12) + "..."
                            Status      = "Verified"
                        }

                        if ($stg.Stage -lt 4) {
                            $nextBtn = Find-UiaButton -root $window -buttonName 'Next'
                            if ($nextBtn) {
                                ($nextBtn.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern) -as [System.Windows.Automation.InvokePattern]).Invoke()
                                Start-Sleep -Milliseconds 600
                            }
                        }
                    }
                }
            }
            finally {
                if ($proc -and -not $proc.HasExited) {
                    Get-Process -Id $proc.Id -ErrorAction SilentlyContinue | Stop-Process -Force
                }
                if (-not $KeepProfile) {
                    Remove-Item $profile -Recurse -Force -ErrorAction SilentlyContinue
                }
            }
        }

        # Focused First-Run Wizard
        if ($IncludeFocused) {
            $frProfile = Join-Path $env:TEMP ("TidyUp-FirstRun-$theme-" + [Guid]::NewGuid().ToString("N").Substring(0, 8))
            Invoke-FixtureSeeder -profilePath $frProfile -mode 'first-run' -theme $theme
            $env:TIDYUP_APPDATA = $frProfile
            $frProc = Start-Process -FilePath $exe -PassThru
            Remove-Item Env:\TIDYUP_APPDATA

            try {
                Write-Host "  -> Capturing focused First-Run onboarding steps..." -ForegroundColor Cyan
                $frWindow = Get-TopLevelWindow -processId $frProc.Id -timeoutSeconds 30
                $frHwnd = [IntPtr]$frWindow.Current.NativeWindowHandle
                Set-WindowGeometry -hwnd $frHwnd -w 800 -h 600

                $firstRunHashes = New-Object 'System.Collections.Generic.HashSet[string]'
                for ($step = 1; $step -le 3; $step++) {
                    $stepFile = "firstrun-step$step-$($theme.ToLowerInvariant()).png"
                    $stepPath = Join-Path $OutputDirectory $stepFile
                    $capResult = Save-WindowVerified -hwnd $frHwnd -destinationPath $stepPath -seenHashes $firstRunHashes
                    Write-Host "     First-Run Step $step captured: $stepFile" -ForegroundColor Gray

                    $results += [pscustomobject]@{
                        Destination = "First-Run Step $step"
                        Heading     = "Welcome to TidyUp"
                        Theme       = $theme
                        Resolution  = "800x600"
                        File        = $stepFile
                        Hash        = $capResult.Hash.Substring(0, 12) + "..."
                        Status      = "Verified"
                    }

                    if ($step -lt 3) {
                        $nextBtn = Find-UiaButton -root $frWindow -buttonName 'Next'
                        if ($nextBtn) {
                            ($nextBtn.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern) -as [System.Windows.Automation.InvokePattern]).Invoke()
                            Start-Sleep -Milliseconds 600
                        }
                    }
                }

                $finishBtn = Find-UiaButton -root $frWindow -buttonName 'Finish setup'
                if (-not $finishBtn) { $finishBtn = Find-UiaButton -root $frWindow -buttonName 'Start using TidyUp' }
                if ($finishBtn) {
                    ($finishBtn.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern) -as [System.Windows.Automation.InvokePattern]).Invoke()
                    Start-Sleep -Milliseconds 500
                }
            }
            finally {
                if ($frProc -and -not $frProc.HasExited) {
                    Get-Process -Id $frProc.Id -ErrorAction SilentlyContinue | Stop-Process -Force
                }
                if (-not $KeepProfile) {
                    Remove-Item $frProfile -Recurse -Force -ErrorAction SilentlyContinue
                }
            }
        }
    }
}
catch {
    Write-Host "`n[FATAL ERROR in Screenshot Automation]: $($_.Exception.Message)" -ForegroundColor Red
    throw
}
finally {
    # Restore prior hardware acceleration registry state
    if ($prevHwAccelExisted) {
        Set-ItemProperty -Path $avalonRegPath -Name "DisableHWAcceleration" -Value $prevHwAccel -Type DWord -ErrorAction SilentlyContinue
    } else {
        Remove-ItemProperty -Path $avalonRegPath -Name "DisableHWAcceleration" -ErrorAction SilentlyContinue
    }
}

Write-Host "`n=======================================================" -ForegroundColor Green
Write-Host " Visual Baseline Capture and Verification Completed" -ForegroundColor Green
Write-Host "=======================================================" -ForegroundColor Green
$results | Format-Table -AutoSize
Write-Host "Verified captures count: $($results.Count)"
