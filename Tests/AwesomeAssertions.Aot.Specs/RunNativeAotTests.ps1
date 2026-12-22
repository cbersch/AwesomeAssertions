$ErrorActionPreference = "Stop"

$project = Join-Path $PSScriptRoot "AwesomeAssertions.Aot.Specs.csproj"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$vswhere = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"

if (!(Test-Path $vswhere)) {
    throw "Unable to find vswhere.exe at '$vswhere'."
}

$vsInstallPath = & $vswhere -latest -prerelease -products "*" -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($vsInstallPath)) {
    throw "Unable to find a Visual Studio installation with the C++ x64 tools."
}

$vcvars = Join-Path $vsInstallPath "VC\Auxiliary\Build\vcvars64.bat"
if (!(Test-Path $vcvars)) {
    throw "Unable to find vcvars64.bat at '$vcvars'."
}

foreach ($framework in @("net10.0", "net11.0")) {
    $publishCommand = "set `"PATH=$(Split-Path $vswhere);%PATH%`" && call `"$vcvars`" >nul && cd /d `"$repoRoot`" && dotnet publish `"$project`" -f $framework -r win-x64 -c Release -p:IlcUseEnvironmentalTools=true -p:IlcTreatWarningsAsErrors=true -v minimal"
    & $env:ComSpec /c $publishCommand
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }

    $executable = Join-Path $PSScriptRoot "bin\x64\Release\$framework\win-x64\publish\AwesomeAssertions.Aot.Specs.exe"
    & $executable
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}
