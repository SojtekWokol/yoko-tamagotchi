# Buduje aplikację, wtyczkę i paczkę YokoTamagotchi.lplug4 (potrzebne: .NET 10 SDK i LogiPluginTool)
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\JokoPet\build.ps1"
if ($LASTEXITCODE) { throw 'Aplikacja się nie zbudowała' }
Set-Location "$PSScriptRoot\YokoPlugin"
dotnet build src\YokoPlugin.csproj -c Release -v q
if ($LASTEXITCODE) { throw 'Wtyczka się nie zbudowała' }
$tool = "$env:USERPROFILE\.dotnet\tools\logiplugintool.exe"
if (Test-Path $tool) { & $tool pack .\bin\Release\ "$PSScriptRoot\YokoTamagotchi.lplug4" }
else { 'Brak LogiPluginTool: dotnet tool install --global LogiPluginTool' }
