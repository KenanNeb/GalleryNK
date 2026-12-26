using System; using System.Collections.Generic; using System.Drawing; using System.IO; using System.Reflection; using System.Runtime.InteropServices; using System.Threading; using System.Windows; using System.Windows.Threading; using WF=System.Windows.Forms;
static class Drive {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string c,string t);
 [DllImport("user32.dll")] static extern IntPtr PostMessage(IntPtr h,uint m,IntPtr w,IntPtr l);
 delegate bool EP(IntPtr h,IntPtr l); [DllImport("user32.dll")] static extern bool EnumWindows(EP p,IntPtr l); [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h); [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint p); [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,System.Text.StringBuilder b,int n);
 static void Wins(){ EnumWindows((h,l)=>{ if(IsWindowVisible(h)){ uint p; GetWindowThreadProcessId(h,out p); var n=System.Diagnostics.Process.GetProcessById((int)p).ProcessName; if(n=="Drive"||n=="GalleryNK"){ var b=new System.Text.StringBuilder(200); GetWindowText(h,b,200); Say("  window "+n+" '"+b+"'"); } } return true; },IntPtr.Zero); }
 const BindingFlags F=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
 static int fails; static Window w; static Type T; static string shots;
 static void Say(string s){ Console.WriteLine(s); Console.Out.Flush(); }
 static void Check(bool ok,string s){ if(!ok) fails++; Say((ok?"PASS ":"FAIL ")+s); }
 static object G(string n){ return T.GetField(n,F).GetValue(w); }
 static void Call(string n,object s){ w.Dispatcher.BeginInvoke(new Action(()=>T.GetMethod(n,F).Invoke(w,new object[]{s,EventArgs.Empty}))); }
 static void Pump(int ms){ var f=new DispatcherFrame(); var t=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)}; t.Tick+=(s,e)=>{t.Stop();f.Continue=false;}; t.Start(); Dispatcher.PushFrame(f); }
 static void Shot(string n){ var b=WF.Screen.PrimaryScreen.Bounds; using(var m=new Bitmap(b.Width,b.Height)) using(var g=Graphics.FromImage(m)){ g.CopyFromScreen(0,0,0,0,m.Size); m.Save(Path.Combine(shots,n+".png")); } }
 [STAThread] static int Main(string[] a){
  var su=new AppDomainSetup{ApplicationBase=AppDomain.CurrentDomain.BaseDirectory,ConfigurationFile=AppDomain.CurrentDomain.SetupInformation.ConfigurationFile};
  var d=AppDomain.CreateDomain("t",null,su); d.SetData("a0",a[0]); d.SetData("a1",a[1]); d.DoCallBack(Inner); return 0; }
 static void Inner(){ shots=(string)AppDomain.CurrentDomain.GetData("a0"); string pics=(string)AppDomain.CurrentDomain.GetData("a1");
  AppDomain.CurrentDomain.UnhandledException+=(s,e)=>{ Say("CRASH "+e.ExceptionObject); };
  try{ Run(pics); }catch(Exception e){ Say("FAIL exception "+e); fails++; }
  Say("RESULT failures="+fails); }
 static void Run(string pics){
  var asm=Assembly.Load("GalleryNK"); Application.ResourceAssembly=asm;
  var set=(System.Configuration.ApplicationSettingsBase)asm.GetType("GalleryNK.Properties.Settings").GetProperty("Default",F).GetValue(null,null);
  set["SlideShowFolder"]=pics; set["Randomize"]=false; set["TimerSeconds"]=90;
  var app=(Application)Activator.CreateInstance(asm.GetType("GalleryNK.App")); app.GetType().GetMethod("InitializeComponent").Invoke(app,null); app.ShutdownMode=ShutdownMode.OnExplicitShutdown;
  app.DispatcherUnhandledException+=(s,e)=>{ Say("FAIL program error "+e.Exception); fails++; e.Handled=true; };
  T=asm.GetType("GalleryNK.MainWindow"); w=(Window)Activator.CreateInstance(T); w.Topmost=true; w.Show(); Pump(3000); Shot("start");
  Check(((FileInfo[])G("ImageList")).Length==5,"5 pictures loaded"); Check(((DispatcherTimer)G("dispatcherPlaying")).Interval.TotalSeconds==90,"timer 90 s");
  Func<int> P=()=>Convert.ToInt32(G("ImageIdxListPtr")); int i0=P(); Call("NotifyNextCode",null); Pump(700); int i1=P(); Call("NotifyPrevCode",null); Pump(700); int i2=P(); Check(i1==(i0+1)%5&&i2==i0,"next and previous "+i0+" "+i1+" "+i2);
  var sc=WF.Screen.PrimaryScreen; var mi=new WF.MenuItem(sc.DeviceName){Name=sc.DeviceName};
  Call("NotifyFullScreenPickCode",mi); Pump(900); Say("full "+w.Left+" "+w.Top+" "+w.Width+" "+w.Height+" screen "+sc.Bounds); Check((bool)G("isMaximized")&&w.ActualWidth>=sc.Bounds.Width-1&&w.ActualHeight>=sc.Bounds.Height-1,"full screen on chosen monitor"); Shot("full");
  Call("NotifyNormalPickCode",mi); Pump(900); Say("normal "+w.Left+" "+w.Top+" "+w.Width+" "+w.Height); Check(!(bool)G("isMaximized")&&w.Width<sc.Bounds.Width,"normal window on chosen monitor"); Shot("normal");
  Call("NotifyFullScreenPickCode",new WF.MenuItem("x"){Name="none"}); Pump(300); Check(!(bool)G("isMaximized"),"missing monitor ignored");
  T.GetMethod("SaveSettings",F).Invoke(w,null); Check((int)set["TimerSeconds"]==90&&(string)set["SlideShowFolder"]==pics,"settings saved");
  new Thread(()=>{ for(int i=0;i<100;i++){ Thread.Sleep(100); var h=FindWindow(null,"Wipe Settings and Restart"); if(h!=IntPtr.Zero){ Thread.Sleep(300); Shot("wipe"); PostMessage(h,0x111,(IntPtr)6,IntPtr.Zero); return; } } Say("FAIL no question shown"); }){IsBackground=true}.Start();
  Call("NotifyWipeCode",null); Pump(2500); Check((string)set["SlideShowFolder"]!=pics&&(int)set["TimerSeconds"]!=90,"settings wiped: timer "+set["TimerSeconds"]+" folder '"+set["SlideShowFolder"]+"'");
  Check(!w.IsVisible,"old window closed"); var ps=System.Diagnostics.Process.GetProcessesByName("GalleryNK"); Check(ps.Length==1,"program started again"); Wins(); Shot("restarted"); Pump(5000); Say("5 s later"); Wins(); Shot("later"); foreach(var p in ps){ var dl=FindWindow(null,"Browse For Folder"); PostMessage(dl,0x111,(IntPtr)2,IntPtr.Zero); Pump(1500); p.Refresh(); Say("  after cancel: "); Wins(); IntPtr mw=IntPtr.Zero; EnumWindows((h,l)=>{ uint q; GetWindowThreadProcessId(h,out q); if(q==p.Id&&IsWindowVisible(h)) mw=h; return true; },IntPtr.Zero); PostMessage(mw,0x10,IntPtr.Zero,IntPtr.Zero); Check(p.WaitForExit(6000),"real program closes"); if(!p.HasExited) p.Kill(); }
 }
}
