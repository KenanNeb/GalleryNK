. ./_chk/ui.ps1
$pics="C:\pics"; mkdir -Force $pics|Out-Null; 1..5|%{ $m=New-Object Drawing.Bitmap 400,300; $g=[Drawing.Graphics]::FromImage($m); $g.Clear([Drawing.Color]::FromArgb(40*$_,100,200)); $g.DrawString("$_",(New-Object Drawing.Font 'Arial',90),[Drawing.Brushes]::White,120,60); $m.Save("$pics\$_.png"); $g.Dispose(); $m.Dispose() }
$fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $o="$pwd\GalleryNK\bin\Release"
& "$fx\csc.exe" /nologo "/out:$o\Drive.exe" "/lib:$fx\WPF" /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Configuration.dll _chk\Drive.cs
Copy-Item "$o\GalleryNK.exe.config" "$o\Drive.exe.config" -ErrorAction SilentlyContinue
$ErrorActionPreference='Continue'; & "$o\Drive.exe" "$pwd\_shots" $pics; "exit code $LASTEXITCODE"; $global:LASTEXITCODE=0
