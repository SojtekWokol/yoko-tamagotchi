# Buduje JokoPet.exe (obrazki i dźwięki są w środku)
param($Out = 'JokoPet.exe')
Set-Location $PSScriptRoot
$res = Get-ChildItem frames\*.png, sounds\*.wav | % { "/resource:$($_.Directory.Name)\$($_.Name),$($_.Name)" }
$res += "/resource:frames\heads.txt,heads.txt"
$rsp = [IO.Path]::GetTempFileName(); $res | Set-Content $rsp -Encoding ASCII   # lista jest za długa na wiersz polecenia
& C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /target:winexe /optimize+ "/out:$Out" /win32icon:pet.ico "@$rsp" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /recurse:src\*.cs
Remove-Item $rsp
