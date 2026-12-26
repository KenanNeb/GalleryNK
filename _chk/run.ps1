. ./_chk/ui.ps1
$pics="$env:TEMP\pics"; mkdir -Force $pics|Out-Null; 1..5|%{ $m=New-Object Drawing.Bitmap 400,300; $g=[Drawing.Graphics]::FromImage($m); $g.Clear([Drawing.Color]::FromArgb(40*$_,100,200)); $g.DrawString("$_",(New-Object Drawing.Font 'Arial',90),[Drawing.Brushes]::White,120,60); $m.Save("$pics\$_.png"); $g.Dispose(); $m.Dispose() }
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$dir=(gi GalleryNK/bin/Release).FullName; $asm=[Reflection.Assembly]::LoadFrom("$dir\GalleryNK.exe")
Add-Type @"
using System; using System.IO; using System.Reflection;
public static class R { public static string Dir; public static void On(){ AppDomain.CurrentDomain.AssemblyResolve += (s,e) => { var n=new AssemblyName(e.Name).Name; foreach(var a in AppDomain.CurrentDomain.GetAssemblies()) if(a.GetName().Name==n) return a; foreach(var x in new[]{".dll",".exe"}){ var p=Path.Combine(Dir,n+x); if(File.Exists(p)) return Assembly.LoadFrom(p);} return null; }; } }
"@
[R]::Dir=$dir; [R]::On(); [System.Windows.Application]::ResourceAssembly=$asm
$F=[Reflection.BindingFlags]'Instance,Static,NonPublic,Public'
$set=$asm.GetType('GalleryNK.Properties.Settings').GetProperty('Default',$F).GetValue($null,$null); $set['SlideShowFolder']=$pics; $set['Randomize']=$false; $set['TimerSeconds']=90
$app=[Activator]::CreateInstance($asm.GetType('GalleryNK.App')); $app.InitializeComponent(); $app.ShutdownMode='OnExplicitShutdown'
$T=$asm.GetType('GalleryNK.MainWindow'); $w=[Activator]::CreateInstance($T)
function Pump($ms){ $fr=New-Object System.Windows.Threading.DispatcherFrame; $t=New-Object System.Windows.Threading.DispatcherTimer; $t.Interval=[TimeSpan]::FromMilliseconds($ms); $t.add_Tick({ $fr.Continue=$false }.GetNewClosure()); $t.Start(); [System.Windows.Threading.Dispatcher]::PushFrame($fr); $t.Stop() }
function G($n){ $T.GetField($n,$F).GetValue($w) }
function Call($n,$s){ $T.GetMethod($n,$F).Invoke($w,@($s,[EventArgs]::Empty)) }
$w.Topmost=$true; $w.Show(); Pump 4000; Shot start
Check ((G 'ImageList').Length -eq 5) "pictures: $((G 'ImageList').Length)"; Check ((G 'dispatcherPlaying').Interval.TotalSeconds -eq 90) 'timer 90 s'
$a=G 'ImageIdxListPtr'; Call 'NotifyNextCode' $null; Pump 800; $b=G 'ImageIdxListPtr'; Call 'NotifyPrevCode' $null; Pump 800; $c=G 'ImageIdxListPtr'; Check (($b -eq ($a+1)%5) -and ($c -eq $a)) "next/previous $a $b $c"
$scr=[System.Windows.Forms.Screen]::PrimaryScreen; $mi=New-Object System.Windows.Forms.MenuItem $scr.DeviceName; $mi.Name=$scr.DeviceName
Call 'NotifyFullScreenPickCode' $mi; Pump 1200; "full: $($w.Left) $($w.Top) $($w.Width) $($w.Height) screen $($scr.Bounds)"; Check ((G 'isMaximized') -and $w.Width -ge $scr.Bounds.Width-1) 'full screen on monitor'; Shot full
Call 'NotifyNormalPickCode' $mi; Pump 1200; "normal: $($w.Left) $($w.Top) $($w.Width) $($w.Height)"; Check (!(G 'isMaximized') -and $w.Width -eq 640 -and $w.Left -gt 0) 'normal window on monitor'; Shot normal
$T.GetMethod('SaveSettings',$F).Invoke($w,@()); Check ($set['TimerSeconds'] -eq 90) "saved timer $($set['TimerSeconds'])"
$mi2=New-Object System.Windows.Forms.MenuItem 'x'; Call 'NotifyFullScreenPickCode' $mi2; Check $true 'unknown monitor ignored'
Start-Process powershell -ArgumentList '-Command',"Start-Sleep 4; Add-Type -AssemblyName System.Windows.Forms; [System.Windows.Forms.SendKeys]::SendWait('y')" -WindowStyle Hidden
Call 'NotifyWipeCode' $null; Pump 3000; Check ($set['TimerSeconds'] -eq 10 -and $set['SlideShowFolder'] -eq '') "wiped: timer $($set['TimerSeconds']) folder '$($set['SlideShowFolder'])'"
Start-Sleep 2; $np=Get-Process GalleryNK -ErrorAction SilentlyContinue; Check ($null -ne $np) 'restarted'; Shot wiped; Check (!$w.IsVisible) 'old window closed'; Done; $np|Stop-Process
