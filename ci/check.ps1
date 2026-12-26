# Passes only when the bug shows, the DatePicker control is clean and the workaround works
# usage: check.ps1 -Results <folder with the logs of run.ps1>
param([string]$Results)

$script:failed = $false

# Each state is: stage, popupOnScreen, IsOpen, Opened count, Closed count
function Test-Case($description, $case, [string[]]$states) {
    $log = "$Results/$case.log"
    $lines = if (Test-Path $log) { @(Get-Content $log) } else { @() }
    $expected = foreach ($state in $states) {
        $stage, $popup, $isOpen, $opened, $closed = $state -split ' '
        "REPRO $case stage=$stage popupOnScreen=$popup IsOpen=$isOpen Opened=$opened Closed=$closed"
    }
    $missing = @($expected | Where-Object { $lines -cnotcontains $_ })
    $inputMissedApp = @($lines -match 'app in front: False')
    if ($missing.Count -eq 0 -and $inputMissedApp.Count -eq 0 -and $lines -ccontains "REPRO $case DONE") { "OK   $description" }
    else {
        "FAIL $description"
        $missing | ForEach-Object { "     not logged: $_" }
        $script:failed = $true
    }
}

foreach ($dismiss in 'escape', 'outside-click') {
    Test-Case "BUG: after $dismiss, TimePicker.IsOpen stays True, Closed is not raised and IsOpen = true opens nothing" "time-$dismiss" `
        'opened-from-code True True 1 0', 'after-dismiss False True 1 0', 'opened-again False True 1 0'
}
Test-Case 'BUG: after a click on TimePicker, the clock is open, IsOpen is False and Opened is not raised' 'time-click' `
    'after-click True False 0 0', 'after-dismiss False False 0 0'
Test-Case 'BUG: TimePicker.IsOpen = false raises Closed, but the clock stays open' 'time-close' `
    'opened-from-code True True 1 0', 'after-close True False 1 1'

# DatePicker is the control and the workaround must make TimePicker behave the same
foreach ($kind in @{ Prefix = 'date'; Title = 'CONTROL: DatePicker' }, @{ Prefix = 'workaround'; Title = 'FIX: TimePicker with the workaround' }) {
    foreach ($dismiss in 'escape', 'outside-click') {
        Test-Case "$($kind.Title) follows $dismiss and opens again" "$($kind.Prefix)-$dismiss" `
            'opened-from-code True True 1 0', 'after-dismiss False False 1 1', 'opened-again True True 2 1'
    }
    Test-Case "$($kind.Title) follows a click" "$($kind.Prefix)-click" 'after-click True True 1 0', 'after-dismiss False False 1 1'
    Test-Case "$($kind.Title) closes on IsOpen = false" "$($kind.Prefix)-close" 'opened-from-code True True 1 0', 'after-close False False 1 1'
}

if ($script:failed) { exit 1 }
