[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).Path
$buildId = [Guid]::NewGuid().ToString('N').Substring(0, 12)
$version = "0.1.0-local.build$buildId"
$feed = Join-Path $repository "artifacts\nuget\$version"
$work = Join-Path ([IO.Path]::GetTempPath()) "nodify-package-check-$buildId"
$packageCache = Join-Path $work 'packages'
$client = Join-Path $work 'Client'
[IO.Directory]::CreateDirectory($feed) | Out-Null
[IO.Directory]::CreateDirectory($client) | Out-Null
Write-Host "FEED=$feed"
Write-Host "CLIENT=$client"

$libraryProject = Join-Path $repository 'Nodify.WinUI\Nodify.WinUI.csproj'
dotnet pack $libraryProject -c Release -o $feed "-p:PackageVersion=$version"
if ($LASTEXITCODE -ne 0) { throw 'NuGet candidate pack failed.' }

# Stage the actual test client outside the repository. Convert linked test sources to local files.
$clientSource = Join-Path $PSScriptRoot 'WinUI'
$projectName = 'Nodify.Scenario.WinUI.Client.csproj'
$clientProject = Join-Path $client $projectName
$sourceProject = Join-Path $clientSource $projectName
foreach ($file in Get-ChildItem -LiteralPath $clientSource -File) {
    if ($file.Extension -in '.cs', '.xaml', '.manifest') {
        Copy-Item -LiteralPath $file.FullName -Destination $client
    }
}
[xml]$project = Get-Content -LiteralPath $sourceProject -Raw
foreach ($item in $project.SelectNodes('/Project/ItemGroup/Compile[@Link] | /Project/ItemGroup/AdditionalFiles[@Link]')) {
    $source = Join-Path $clientSource $item.Include
    Copy-Item -LiteralPath $source -Destination (Join-Path $client $item.Link)
    if ($item.LocalName -eq 'Compile') {
        $null = $item.ParentNode.RemoveChild($item)
    } else {
        $item.SetAttribute('Include', $item.Link)
        $item.RemoveAttribute('Link')
    }
}
foreach ($reference in $project.SelectNodes('/Project/ItemGroup/ProjectReference')) {
    $null = $reference.ParentNode.RemoveChild($reference)
}
$packageReference = $project.CreateElement('PackageReference')
$packageReference.SetAttribute('Include', 'Nodify.WinUI')
$packageGroup = $project.SelectSingleNode('/Project/ItemGroup[PackageReference]')
$null = $packageGroup.AppendChild($packageReference)
$project.Save($clientProject)

[xml]$versions = Get-Content -LiteralPath (Join-Path $repository 'Directory.Packages.props') -Raw
$packageVersion = $versions.CreateElement('PackageVersion')
$packageVersion.SetAttribute('Include', 'Nodify.WinUI')
$packageVersion.SetAttribute('Version', $version)
$null = $versions.SelectSingleNode('/Project/ItemGroup[PackageVersion]').AppendChild($packageVersion)
$versions.Save((Join-Path $work 'Directory.Packages.props'))

# Use a fresh restore cache and map the candidate ID exclusively to the local feed.
[xml]$configuration = @"
<configuration>
  <packageSources>
    <clear />
    <add key="candidate" value="" />
    <add key="cached-dependencies" value="" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="candidate"><package pattern="Nodify.WinUI" /></packageSource>
    <packageSource key="cached-dependencies"><package pattern="*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
"@
$cacheLocation = dotnet nuget locals global-packages --list --force-english-output
if ($LASTEXITCODE -ne 0 -or $cacheLocation -notmatch '^global-packages:\s+(.+)$') {
    throw 'Unable to locate the SDK NuGet package cache.'
}
$configuration.SelectSingleNode("/configuration/packageSources/add[@key='candidate']").SetAttribute('value', $feed)
$configuration.SelectSingleNode("/configuration/packageSources/add[@key='cached-dependencies']").SetAttribute('value', $Matches[1].Trim())
$configFile = Join-Path $work 'NuGet.Config'
$configuration.Save($configFile)

dotnet restore $clientProject --configfile $configFile --packages $packageCache
if ($LASTEXITCODE -ne 0) { throw 'Independent client restore failed.' }

$assetsPath = Join-Path $client 'obj\project.assets.json'
$assets = Get-Content -LiteralPath $assetsPath -Raw | ConvertFrom-Json
$library = $assets.libraries.PSObject.Properties["Nodify.WinUI/$version"].Value
if ($library.type -ne 'package' -or ($assets.libraries.PSObject.Properties.Value.type -contains 'project')) {
    throw 'The client must resolve Nodify as a package and have no project dependencies.'
}
$package = Join-Path $feed "Nodify.WinUI.$version.nupkg"
$installed = Join-Path (Join-Path $packageCache $library.path) "nodify.winui.$version.nupkg"
$hash = (Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash
if ($hash -ne (Get-FileHash -LiteralPath $installed -Algorithm SHA256).Hash) {
    throw 'The restored package differs from the local candidate.'
}
Write-Host "PACKAGE=$package"
Write-Host "SHA256=$hash"
Write-Host 'PASS PackageReference restored the exact local candidate in a fresh cache'

dotnet build $clientProject -c Release --no-restore
if ($LASTEXITCODE -ne 0) { throw 'Independent client build failed.' }

$bin = Join-Path $client 'bin\Release\net10.0-windows10.0.26100.0\win-x64'
$executable = Join-Path $bin 'Nodify.Scenario.WinUI.Client.exe'
$stdout = Join-Path $work 'client.stdout.log'
$stderr = Join-Path $work 'client.stderr.log'
$launch = @{
    FilePath = $executable
    ArgumentList = '--verify-native'
    WindowStyle = 'Normal'
    PassThru = $true
    RedirectStandardOutput = $stdout
    RedirectStandardError = $stderr
}
$process = Start-Process @launch
$null = $process.Handle
if (!$process.WaitForExit(700)) {
    $shell = New-Object -ComObject WScript.Shell
    $null = $shell.AppActivate($process.Id)
}
if (!$process.WaitForExit(45000)) {
    $process.Kill()
    throw "Independent WinUI client timed out. Logs: $work"
}
Get-Content -LiteralPath $stdout,$stderr
if ($process.ExitCode -ne 0) { throw "Independent WinUI client failed. Logs: $work" }
Write-Host "PASS independent WinUI client launched with the NuGet candidate. Logs: $work"
