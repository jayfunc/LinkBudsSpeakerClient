param(
    [Parameter(Mandatory = $true)][int]$ProcessId
)

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes

$proc = Get-Process -Id $ProcessId -ErrorAction Stop
$root = [System.Windows.Automation.AutomationElement]::FromHandle($proc.MainWindowHandle)
if ($null -eq $root) { throw "no automation root" }

function Get-All($controlType) {
    $cond = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ControlTypeProperty, $controlType)
    return $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $cond)
}

function Get-Button([string]$name) {
    foreach ($b in (Get-All ([System.Windows.Automation.ControlType]::Button))) {
        if ($b.Current.Name -eq $name) { return $b }
    }
    return $null
}

function Invoke-Button([string]$name) {
    $b = Get-Button $name
    if ($null -eq $b) { throw "button '$name' not found" }
    $b.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
}

function Get-EqValues {
    $values = @()
    foreach ($s in (Get-All ([System.Windows.Automation.ControlType]::Slider))) {
        $values += $s.GetCurrentPattern([System.Windows.Automation.RangeValuePattern]::Pattern).Current.Value
    }
    return $values
}

$sliders = Get-All ([System.Windows.Automation.ControlType]::Slider)
"sliders found: $($sliders.Count)"
"eq initial:     " + ((Get-EqValues) -join ', ')

# raise Clear Bass by 2 dB and apply
$sliders[0].GetCurrentPattern([System.Windows.Automation.RangeValuePattern]::Pattern).SetValue(2)
Invoke-Button '应用'
Start-Sleep -Seconds 3
"eq after apply: " + ((Get-EqValues) -join ', ')

# toggle DSEE off and back on
$dsee = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants,
    (New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::AutomationIdProperty, 'DseeSwitch')))
if ($null -ne $dsee) {
    $toggle = $dsee.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern)
    "dsee before: " + $toggle.Current.ToggleState
    $toggle.Toggle()
    Start-Sleep -Seconds 2
    "dsee after toggle: " + $toggle.Current.ToggleState
    $toggle.Toggle()
    Start-Sleep -Seconds 2
    "dsee restored: " + $toggle.Current.ToggleState
}

# reset EQ
Invoke-Button '全部归零'
Start-Sleep -Seconds 3
"eq after reset: " + ((Get-EqValues) -join ', ')
