# Builds dist\Warp.exe with the C# compiler that ships with Windows. No SDK needed.
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force "$PSScriptRoot\dist" | Out-Null
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /target:winexe /platform:x64 "/out:$PSScriptRoot\dist\Warp.exe" "/win32icon:$PSScriptRoot\Warp.ico" "/win32manifest:$PSScriptRoot\Warp.manifest" /r:System.Web.Extensions.dll "$PSScriptRoot\Warp.cs"
if ($LASTEXITCODE) { throw 'Build failed' }
