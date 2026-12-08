[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'Nodify.WinUI.ContractClient/Nodify.WinUI.ContractClient.csproj'
$properties = @('-p:Configuration=Release', '-p:Platform=x64')
dotnet build $project @properties --verbosity quiet
if ($LASTEXITCODE -ne 0) { throw 'WinUI contract client build failed.' }

$assembly = dotnet msbuild $project @properties -getProperty:TargetPath
if ($LASTEXITCODE -ne 0) { throw 'Unable to resolve the contract client output.' }
$client = (Resolve-Path -LiteralPath ([IO.Path]::ChangeExtension($assembly.Trim(), '.exe'))).Path

# These scenarios share the foreground mouse and keyboard on the interactive Windows desktop.
foreach ($scenario in 'calculator', 'calculator-gif', 'shapes', 'playground', 'state-machine', 'workflow') {
    Write-Host "Running $scenario"
    & $client "--$scenario"
    if ($LASTEXITCODE -ne 0) { throw "WinUI scenario $scenario exited with code $LASTEXITCODE." }
}
