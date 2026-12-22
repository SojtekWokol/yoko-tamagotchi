# Testy logiki więzi i zapisu
Set-Location $PSScriptRoot; $o = "$env:TEMP\yoko_tests.exe"
& C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 "/out:$o" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll tests\BondTests.cs src\Core\*.cs
if ($?) { & $o }
