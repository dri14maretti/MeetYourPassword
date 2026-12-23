<#
.SYNOPSIS
    Tests the solution and builds the Windows installer into artifacts\installer.
.PARAMETER Install
    Also installs it for the current user. No administrator rights are needed.
#>
param([switch] $Install)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$publishDir = Join-Path $root 'artifacts\publish'
$installerDir = Join-Path $root 'artifacts\installer'

# The .NET version shipped inside the application. The SDK's own default can be older and miss security
# fixes, so raise this together with the Microsoft packages.
$runtimeVersion = '10.0.16'

function Invoke-Step([string] $name, [scriptblock] $step) {
    Write-Host "== $name"
    & $step
    if ($LASTEXITCODE -ne 0) { throw "$name failed with exit code $LASTEXITCODE." }
}

foreach ($directory in $publishDir, $installerDir) {
    if (Test-Path $directory) { Remove-Item $directory -Recurse -Force }
}

Invoke-Step 'Build' { dotnet build "$root\MeetYourPassword.slnx" -c Release -warnaserror --nologo -v quiet }
Invoke-Step 'Test' { dotnet test "$root\MeetYourPassword.slnx" -c Release --no-build --nologo -v quiet }
Invoke-Step 'Publish' {
    dotnet publish "$root\src\MeetYourPassword.Desktop" -c Release -r win-x64 --self-contained true `
        -p:RuntimeFrameworkVersion=$runtimeVersion -p:PublishReadyToRun=true -p:DebugType=none -o $publishDir --nologo -v quiet
}
Invoke-Step 'Installer' {
    dotnet build "$root\installer" -c Release "-p:AppPublishDir=$publishDir" -o $installerDir --nologo -v quiet
}

$msi = Get-ChildItem $installerDir -Filter *.msi | Select-Object -First 1
Write-Host "Installer: $($msi.FullName) ($([math]::Round($msi.Length / 1MB)) MB)"

if ($Install) {
    $process = Start-Process msiexec.exe -ArgumentList '/i', "`"$($msi.FullName)`"", '/qn', '/norestart' -Wait -PassThru
    if ($process.ExitCode -ne 0) { throw "Installation failed with exit code $($process.ExitCode)." }
    Write-Host 'Installed. Search for "Meet Your Password" in the Start menu.'
}
