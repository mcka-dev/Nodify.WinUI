[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $WpfNodifyRoot,

    [switch] $ExpectParity = $true,
    [switch] $RightClick,
    [switch] $Playground,
    [switch] $Calculator
)

$ErrorActionPreference = 'Stop'
if (@($RightClick, $Playground, $Calculator).Where({ $_ }).Count -gt 1) { throw 'Select only one contract mode.' }
$contractClient = $Playground -or $Calculator
$wpfProject = Join-Path $PSScriptRoot 'WpfReference\Nodify.Scenario.Wpf.Reference.csproj'
$winuiProject = if ($contractClient) {
    Join-Path $PSScriptRoot '..\Nodify.WinUI.ContractClient\Nodify.WinUI.ContractClient.csproj'
} else {
    Join-Path $PSScriptRoot 'WinUI\Nodify.Scenario.WinUI.Client.csproj'
}
[string[]] $winuiArguments = if ($contractClient) { @('-p:Platform=x64') } else { @() }
$wpfNodify = (Resolve-Path -LiteralPath $WpfNodifyRoot).Path
$wpfArguments = @("-p:WpfNodifyRoot=$wpfNodify", '-p:GeneratePackageOnBuild=false', '-p:GenerateDocumentationFile=false')


dotnet build $wpfProject -c Release @wpfArguments
if ($LASTEXITCODE -ne 0) { throw 'WPF reference build failed.' }
dotnet build $winuiProject -c Release @winuiArguments
if ($LASTEXITCODE -ne 0) { throw 'WinUI client build failed.' }

function Invoke-Scenario([string] $Executable, [string[]] $Arguments, [string] $Label) {
    $stdout = Join-Path ([IO.Path]::GetTempPath()) "nodify-$Label-$([Guid]::NewGuid()).out"
    $stderr = [IO.Path]::ChangeExtension($stdout, '.err')
    try {
        $options = @{
            FilePath = (Resolve-Path -LiteralPath $Executable).Path
            WindowStyle = 'Normal'
            RedirectStandardOutput = $stdout
            RedirectStandardError = $stderr
            PassThru = $true
        }
        if ($Arguments) { $options.ArgumentList = $Arguments }
        $process = Start-Process @options
        $null = $process.Handle
        $timeoutMs = if ($contractClient) { 55000 } else { 30000 }
        if (!$process.WaitForExit($timeoutMs)) {
            $process.Kill()
            throw "$Label timed out."
        }
        $output = @(Get-Content -LiteralPath $stdout)
        if ($process.ExitCode -ne 0) {
            $diagnostics = @($output) + @(Get-Content -LiteralPath $stderr)
            throw "$Label exited with code $($process.ExitCode).$([Environment]::NewLine)$($diagnostics -join [Environment]::NewLine)"
        }
        $measurements = @{}
        foreach ($line in $output) {
            Write-Verbose "$Label $line"
            if ($line -match '^SCENARIO ([a-z0-9.-]+)=(.+)$') {
                if ($measurements.ContainsKey($Matches[1])) { throw "$Label produced duplicate key $($Matches[1])." }
                $measurements.Add($Matches[1], $Matches[2])
            }
        }
        if ($measurements.Count -eq 0) { throw "$Label produced no measurements." }
        return $measurements
    } finally {
        [IO.File]::Delete($stdout)
        [IO.File]::Delete($stderr)
    }
}

# Run the two desktop clients sequentially so each window can receive focus.
$wpfMode = if ($Calculator) { '--verify-calculator-gif' } elseif ($Playground) { '--verify-playground' } elseif ($RightClick) { '--verify-right-click' }
$winuiMode = if ($Calculator) { '--calculator-gif' } elseif ($Playground) { '--playground' } elseif ($RightClick) { '--verify-right-click' } else { '--verify' }
$winuiExecutable = if ($contractClient) {
    Join-Path $PSScriptRoot '..\Nodify.WinUI.ContractClient\bin\x64\Release\net10.0-windows10.0.26100.0\win-x64\Nodify.WinUI.ContractClient.exe'
} else {
    Join-Path $PSScriptRoot 'WinUI\bin\Release\net10.0-windows10.0.26100.0\win-x64\Nodify.Scenario.WinUI.Client.exe'
}
$wpf = Invoke-Scenario -Executable (Join-Path $PSScriptRoot 'WpfReference\bin\Release\net10.0-windows\Nodify.Scenario.Wpf.Reference.exe') -Arguments $wpfMode -Label WPF
$winui = Invoke-Scenario -Executable $winuiExecutable -Arguments $winuiMode -Label WinUI


$keys = @($wpf.Keys) + @($winui.Keys) | Sort-Object -Unique
$matchesCount = 0

$unexpected = @()
foreach ($key in $keys) {
    if (!$wpf.ContainsKey($key) -or !$winui.ContainsKey($key)) {
        $unexpected += "$key is missing from one client."
    } elseif ($wpf[$key] -ceq $winui[$key]) {
        $matchesCount++
    } else {
        $unexpected += "$key (WPF $($wpf[$key]), WinUI $($winui[$key]))"
    }
}

Write-Host "$matchesCount matching measurements, $($unexpected.Count) differences."
if ($unexpected.Count) {
    $details = $unexpected -join [Environment]::NewLine
    if ($ExpectParity) { throw $details }
    Write-Warning $details
}
