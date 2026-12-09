[CmdletBinding()]
param(
    [string]$EditorPath,
    [switch]$WaitForEditor,
    [int]$InstallerProcessId = 0,
    [int]$WaitMinutes = 60,
    [switch]$SkipBuild,
    [switch]$Graphics
)
$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$resultsRoot = Join-Path $projectRoot 'Documentation/test-results'
New-Item -ItemType Directory -Path $resultsRoot -Force | Out-Null
$versionLine = Get-Content -LiteralPath (Join-Path $projectRoot 'ProjectSettings/ProjectVersion.txt') | Where-Object { $_ -match '^m_EditorVersion:' }
$version = ($versionLine -split ':',2)[1].Trim()
if (-not $EditorPath) { $EditorPath = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$version/Editor/Unity.exe" }
$deadline = (Get-Date).AddMinutes($WaitMinutes)
while ($true) {
    $installerRunning = $InstallerProcessId -gt 0 -and $null -ne (Get-Process -Id $InstallerProcessId -ErrorAction SilentlyContinue)
    $editorReady = Test-Path -LiteralPath $EditorPath -PathType Leaf
    if ($editorReady -and -not $installerRunning) { break }
    if (-not $WaitForEditor -or (Get-Date) -ge $deadline -or ($InstallerProcessId -gt 0 -and -not $installerRunning)) {
        $message = "Unity Editor $version absent : $EditorPath. Les tests Unity n'ont pas été exécutés."
        @{ status='blocked'; reason=$message; updatedAt=(Get-Date).ToUniversalTime().ToString('O') } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $resultsRoot 'verification-status.json') -Encoding utf8
        throw $message
    }
    @{ status='waiting-for-editor'; version=$version; installerProcessId=$InstallerProcessId; updatedAt=(Get-Date).ToUniversalTime().ToString('O') } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $resultsRoot 'verification-status.json') -Encoding utf8
    Write-Host "En attente de Unity Editor $version..."
    Start-Sleep -Seconds 30
}
function Invoke-UnityPhase {
    param([string]$Name,[string[]]$ExtraArguments)
    $log = Join-Path $resultsRoot "$Name.log"
    Write-Host "Unity : $Name"
    @{ status='running'; phase=$Name; updatedAt=(Get-Date).ToUniversalTime().ToString('O') } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $resultsRoot 'verification-status.json') -Encoding utf8
    $startInfo = [Diagnostics.ProcessStartInfo]::new()
    $startInfo.FileName = $EditorPath
    $startInfo.WorkingDirectory = $projectRoot
    $startInfo.UseShellExecute = $false
    $startInfo.CreateNoWindow = $true
    foreach ($argument in @('-batchmode','-buildTarget','Win64','-projectPath',$projectRoot,'-logFile',$log,'-fireReadyDesktop')) { $startInfo.ArgumentList.Add($argument) }
    if (-not $Graphics) { $startInfo.ArgumentList.Add('-nographics') }
    foreach ($argument in $ExtraArguments) { $startInfo.ArgumentList.Add($argument) }
    $process = [Diagnostics.Process]::Start($startInfo)
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) { throw "Phase $Name échouée (code $($process.ExitCode)). Voir $log" }
}
function Assert-UnityTestResults {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) { throw "Résultats de tests absents : $Path" }
    [xml]$report = Get-Content -LiteralPath $Path -Raw
    $run = $report.SelectSingleNode('/test-run')
    if (-not $run -or $run.GetAttribute('result') -ne 'Passed' -or [int]$run.GetAttribute('total') -le 0) { throw "Tests Unity non réussis : $Path" }
    Write-Host "PASS : $($run.GetAttribute('passed')) tests dans $Path"
}
try {
    Invoke-UnityPhase 'generate-and-validate' @('-quit','-executeMethod','EvacuationSceneBuilder.Complete')
    foreach ($platform in @('EditMode','PlayMode')) {
        $xmlPath = Join-Path $resultsRoot "$platform.xml"
        # Éviter qu'un ancien résultat soit pris pour celui de cette exécution.
        if (Test-Path -LiteralPath $xmlPath) { Remove-Item -LiteralPath $xmlPath -Force }
        Invoke-UnityPhase $platform @('-runTests','-testPlatform',$platform,'-testResults',$xmlPath)
        Assert-UnityTestResults $xmlPath
    }
    if (-not $SkipBuild) { Invoke-UnityPhase 'windows-build' @('-quit','-executeMethod','EvacuationBuild.Windows') }
    @{ status='passed'; scope='Generation, validation et tests automatises PC Unity'; headsetValidated=$false; updatedAt=(Get-Date).ToUniversalTime().ToString('O') } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $resultsRoot 'verification-status.json') -Encoding utf8
    Write-Host 'Vérification automatisée Unity réussie. La recette au casque reste distincte.'
} catch {
    @{ status='failed'; reason=$_.Exception.Message; updatedAt=(Get-Date).ToUniversalTime().ToString('O') } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $resultsRoot 'verification-status.json') -Encoding utf8
    throw
}
