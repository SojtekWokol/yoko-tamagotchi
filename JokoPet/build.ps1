# Buduje JokoPet.exe (obrazki są w środku)
param($Out = 'JokoPet.exe')
Set-Location $PSScriptRoot
$res = Get-ChildItem frames\*.png | % { "/resource:frames\$($_.Name),$($_.Name)" }
$res += "/resource:frames\heads.txt,heads.txt"
& C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /target:winexe /optimize+ "/out:$Out" /win32icon:pet.ico @res /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /recurse:src\*.cs
