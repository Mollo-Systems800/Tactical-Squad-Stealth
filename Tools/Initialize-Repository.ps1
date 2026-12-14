[CmdletBinding()]
param(
    [string]$UnityEditorDirectory = 'C:\Program Files\Unity\Hub\Editor\6000.5.6f1\Editor'
)

$ErrorActionPreference = 'Stop'
$projectDirectory = Split-Path -Parent $PSScriptRoot
$mergeExecutable = Join-Path $UnityEditorDirectory 'Data\Tools\UnityYAMLMerge.exe'
if (-not (Test-Path -LiteralPath $mergeExecutable -PathType Leaf)) {
    throw "UnityYAMLMerge was not found: $mergeExecutable"
}
Push-Location -LiteralPath $projectDirectory
try {
    & git lfs install --local
    if ($LASTEXITCODE -ne 0) { throw 'Git LFS setup failed. Existing hooks were preserved.' }
    & git config --local merge.unityyamlmerge.name 'Unity SmartMerge'
    if ($LASTEXITCODE -ne 0) { throw 'Could not configure the merge driver name.' }
    $mergeDriver = '"' + $mergeExecutable.Replace('\', '/') + '" merge -p %O %B %A %A'
    & git config --local merge.unityyamlmerge.driver $mergeDriver
    if ($LASTEXITCODE -ne 0) { throw 'Could not configure the Unity YAML merge driver.' }
    Write-Output 'Git LFS and Unity SmartMerge are configured for this repository.'
}
finally {
    Pop-Location
}
