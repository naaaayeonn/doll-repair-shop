param(
    [Parameter(Mandatory = $true)]
    [string]$UnityPath,
    [ValidateSet('EditMode', 'PlayMode')]
    [string]$Platform = 'EditMode'
)

$ErrorActionPreference = 'Stop'
$projectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$logDirectory = Join-Path $projectRoot 'Logs'
New-Item -ItemType Directory -Force -Path $logDirectory | Out-Null
if (-not (Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
    throw "Unity executable not found: $UnityPath"
}
$testArguments = @(
    '-batchmode',
    '-projectPath', ('"' + $projectRoot + '"'),
    '-runTests', '-testPlatform', $Platform,
    '-testResults', ('"' + (Join-Path $logDirectory "w3-$Platform.xml") + '"'),
    '-logFile', ('"' + (Join-Path $logDirectory "w3-$Platform.log") + '"')
)
if ($Platform -eq 'EditMode') { $testArguments += '-nographics' }
else { $testArguments += '-force-d3d11' }

# The editor must be closed for this project. WaitForExit waits for Unity itself,
# rather than the licensing service that can remain alive after Unity exits.
$testProcess = Start-Process -FilePath $UnityPath -ArgumentList $testArguments -WindowStyle Hidden -PassThru
$testProcess.WaitForExit()
if ($testProcess.ExitCode -ne 0) { throw "Unity test run failed ($($testProcess.ExitCode)). See $logDirectory." }
$resultFile = Join-Path $logDirectory "w3-$Platform.xml"
if (-not (Test-Path -LiteralPath $resultFile)) { throw "Unity did not produce a test result: $resultFile" }
[xml]$result = Get-Content -Raw -LiteralPath $resultFile
$run = $result.'test-run'
Write-Output "$Platform : $($run.result), passed=$($run.passed), failed=$($run.failed), skipped=$($run.skipped)"
if ($run.result -ne 'Passed') { exit 1 }
exit 0
