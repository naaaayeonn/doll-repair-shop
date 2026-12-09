param(
    [Parameter(Mandatory = $true)][string]$UnityPath,
    [ValidateSet('EditMode','PlayMode','Both')][string]$Platform = 'Both',
    [string]$ValidationProject
)

$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$logDirectory = Join-Path $projectRoot 'Logs'
if (-not $ValidationProject) {
    $ValidationProject = Join-Path $logDirectory ('W5Validation-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
}
$ValidationProject = [IO.Path]::GetFullPath($ValidationProject)
if (-not $ValidationProject.StartsWith($logDirectory + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'The disposable validation project must be inside this project Logs directory.'
}
New-Item -ItemType Directory -Force -Path $ValidationProject | Out-Null
foreach ($directory in @('Assets','Packages','ProjectSettings')) {
    Copy-Item -LiteralPath (Join-Path $projectRoot $directory) -Destination $ValidationProject -Recurse -Force
}
# Keep validation separate from the user's open editor. Reuse only the package cache.
$cacheTarget = Join-Path $ValidationProject 'Library/PackageCache'
New-Item -ItemType Directory -Force -Path (Join-Path $ValidationProject 'Library') | Out-Null
& robocopy (Join-Path $projectRoot 'Library/PackageCache') $cacheTarget /E /MT:16 /NFL /NDL /NJH /NJS /NP /R:1 /W:1
if ($LASTEXITCODE -ge 8) { throw 'Could not copy the Unity package cache.' }
$platforms = if ($Platform -eq 'Both') { @('EditMode','PlayMode') } else { @($Platform) }
foreach ($testPlatform in $platforms) {
    $resultFile = Join-Path $logDirectory "w5-$testPlatform.xml"
    $arguments = @('-batchmode','-projectPath',('"'+$ValidationProject+'"'),'-runTests','-testPlatform',$testPlatform,
        '-testResults',('"'+$resultFile+'"'),'-logFile',('"'+(Join-Path $logDirectory "w5-$testPlatform.log")+'"'))
    if ($testPlatform -eq 'EditMode') { $arguments += '-nographics' } else { $arguments += '-force-d3d11' }
    $testProcess = Start-Process -FilePath $UnityPath -ArgumentList $arguments -WindowStyle Hidden -PassThru
    $testProcess.WaitForExit()
    if ($testProcess.ExitCode -ne 0) { throw "Unity $testPlatform failed. See Logs/w5-$testPlatform.log" }
    [xml]$result = Get-Content -Raw -LiteralPath $resultFile
    $run = $result.'test-run'
    Write-Output "$testPlatform : $($run.result), passed=$($run.passed), failed=$($run.failed), skipped=$($run.skipped)"
    if ($run.result -ne 'Passed') { throw 'Unity tests failed.' }
}
$screens = Join-Path $ValidationProject 'Logs/W5Screens'
if (Test-Path -LiteralPath $screens) { Copy-Item -LiteralPath $screens -Destination $logDirectory -Recurse -Force }
Write-Output "Validation project: $ValidationProject"
