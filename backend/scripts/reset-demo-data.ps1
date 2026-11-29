$ErrorActionPreference = 'Stop'
$apiProject = Join-Path $PSScriptRoot '..\src\TaskManager.Api'
$apiIsRunning = [bool](Get-Process -Name 'TaskManager.Api' -ErrorAction SilentlyContinue)

$dotnetRunArguments = @('run', '--project', $apiProject, '--launch-profile', 'http')
if ($apiIsRunning) {
    $dotnetRunArguments += '--no-build'
}

dotnet @dotnetRunArguments -- --reset-demo-data
exit $LASTEXITCODE
