[CmdletBinding()]
param(
    [string]$BuildDirectory = (Join-Path $PSScriptRoot '../Builds/Day19QA'),
    [string]$OutputDirectory = (Join-Path $PSScriptRoot '../Logs/Day19/Captures'),
    [switch]$Profile,
    [ValidateSet('Default', 'D3D11', 'D3D12')][string]$GraphicsApi = 'Default',
    [ValidateSet('Default', 'Flip', 'BitBlt')][string]$Swapchain = 'Default',
    [ValidateSet('Windowed', 'Borderless')][string]$WindowMode = 'Windowed',
    [ValidateRange(20, 120)][int]$PhaseSeconds = 20,
    [ValidateSet(0, 60)][int]$FrameRate = 0,
    [ValidateRange(30, 8192)][int]$ProfileFrames = 180
)
$ErrorActionPreference = 'Stop'
if ($Swapchain -ne 'Default' -and $GraphicsApi -ne 'D3D11') { throw 'Swapchain override requires explicit D3D11.' }
if (-not $Profile -and $PSBoundParameters.ContainsKey('ProfileFrames')) { throw 'ProfileFrames requires Profile.' }
$benchmarkBuild = [IO.Path]::GetFullPath($BuildDirectory)
$benchmarkOutput = [IO.Path]::GetFullPath($OutputDirectory)
$manifest = Get-Content -LiteralPath (Join-Path $benchmarkBuild 'BenchmarkBuild.json') -Raw | ConvertFrom-Json
$expectedOptions = if ($Profile) { 1 } else { 0 }
if ($manifest.result -ne 'Succeeded' -or $manifest.errors -ne 0 -or $manifest.options -ne $expectedOptions -or $manifest.define -ne 'BLACKOUT_BENCHMARK') {
    throw 'This launcher requires an accepted BLACKOUT_BENCHMARK build with matching Release/Development mode.'
}
$benchmarkExecutable = Join-Path $benchmarkBuild 'BlackoutProtocol.exe'
if (-not (Test-Path -LiteralPath (Join-Path $benchmarkBuild 'BlackoutProtocol_Data/Managed/Game.Diagnostics.dll'))) {
    throw 'Missing diagnostic assembly. Do not use the public Day18 build for this capture.'
}
[IO.Directory]::CreateDirectory($benchmarkOutput) | Out-Null
$benchmarkLog = Join-Path $benchmarkOutput ('Player-' + [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfff') + '.log')
$fullscreen = if ($WindowMode -eq 'Borderless') { '1' } else { '0' }
$playerArguments = @('-blackout-benchmark', '-blackout-benchmark-output', $benchmarkOutput,
    '-screen-width', '1920', '-screen-height', '1080', '-screen-fullscreen', $fullscreen, '-logFile', $benchmarkLog)
if ($WindowMode -eq 'Borderless') { $playerArguments += @('-window-mode', 'borderless') }
if ($Profile) { $playerArguments += '-blackout-profile' }
if ($PSBoundParameters.ContainsKey('PhaseSeconds') -or $PSBoundParameters.ContainsKey('FrameRate') -or $PSBoundParameters.ContainsKey('ProfileFrames')) {
    if ($manifest.diagnosticProtocol -ne 2) { throw 'Configurable captures require a diagnosticProtocol 2 build (Day21 or later).' }
    $playerArguments += @('-blackout-phase-seconds', [string]$PhaseSeconds, '-blackout-frame-rate', [string]$FrameRate)
    if ($Profile) { $playerArguments += @('-blackout-profile-frames', [string]$ProfileFrames) }
}
if ($GraphicsApi -eq 'D3D11') { $playerArguments += '-force-d3d11' }
if ($GraphicsApi -eq 'D3D12') { $playerArguments += '-force-d3d12' }
if ($Swapchain -eq 'Flip') { $playerArguments += '-force-d3d11-flip-model' }
if ($Swapchain -eq 'BitBlt') { $playerArguments += '-force-d3d11-bitblt-model' }
$invocation = [ordered]@{ utc = [DateTime]::UtcNow.ToString('o'); buildLabel = $manifest.label;
    executableSHA256 = (Get-FileHash -LiteralPath $benchmarkExecutable -Algorithm SHA256).Hash;
    profile = [bool]$Profile; graphicsApi = $GraphicsApi; swapchain = $Swapchain; windowMode = $WindowMode;
    width = 1920; height = 1080; phaseSeconds = $PhaseSeconds; frameRate = $FrameRate; profileFrames = $ProfileFrames;
    playerLog = [IO.Path]::GetFileName($benchmarkLog) }
$invocation | ConvertTo-Json | Set-Content -LiteralPath ($benchmarkLog + '.invocation.json') -Encoding utf8
Write-Output 'Starting automated 1080p QA. Keep the game focused; do not pause or interact. It closes after exporting report.json and frames.csv.'
Write-Output ('Output: ' + $benchmarkOutput)
& $benchmarkExecutable @playerArguments
