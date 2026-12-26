. ./_chk/ui.ps1
$pics="$env:TEMP\pics"; mkdir -Force $pics|Out-Null; 1..5|%{ $m=New-Object Drawing.Bitmap 400,300; $g=[Drawing.Graphics]::FromImage($m); $g.Clear([Drawing.Color]::FromArgb(40*$_,100,200)); $g.DrawString("$_",(New-Object Drawing.Font 'Arial',90),[Drawing.Brushes]::White,120,60); $m.Save("$pics\$_.png") }
$exe=(gi GalleryNK/bin/Release/GalleryNK.exe).FullName; $p=Start-App $exe; Start-Sleep 3; Shot start; "windows: "+((PWins $p|%{$_.Current.Name+'/'+$_.Current.ClassName}) -join '; ')
Check (!$p.HasExited) 'still running'; Done
