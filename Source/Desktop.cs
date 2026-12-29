using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Threading;
using F=System.Windows.Forms;
using Path=System.IO.Path;
partial class World {
 const int TopHeight=25;
 const string Instance="ArjeetsWorldDesktop";
 double scale=1,dockWidth,dockHeight,shelfHeight;
 bool footSlot,relayout; int bottomPixels,reservedWidth,screenBottom;
 readonly DispatcherTimer pulse=new DispatcherTimer();
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int RegisterWindowMessage(string name);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr id,System.Text.StringBuilder name,int size);
 [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")]static extern int FrameBounds(IntPtr id,int n,out FRect rect,int bytes);
 static readonly int taskbarCreated=RegisterWindowMessage("TaskbarCreated");
 int Px(double v){return (int)Math.Round(v*scale);}
 static string ClassName(IntPtr id){var s=new System.Text.StringBuilder(160);GetClassName(id,s,s.Capacity);return s.ToString();}
 bool FullScreen(IntPtr id){
  int pid;GetWindowThreadProcessId(id,out pid);
  if(id==IntPtr.Zero||pid==self||IsIconic(id))return false;
  FRect r;if(FrameBounds(id,9,out r,16)!=0&&!GetWindowRect(id,out r))return false;
  var s=F.Screen.PrimaryScreen.Bounds;
  if(r.l>0||r.t>0||r.r<s.Width||r.b<s.Height)return false;
  var n=ClassName(id);
  return n!="Progman"&&n!="WorkerW"&&n!="Shell_TrayWnd"&&n!="Windows.UI.Core.CoreWindow"&&(!IsZoomed(id)||(GetWindowLong(id,-16)&0xc00000)==0);
 }
 // Only a fixed dock reserves space. The upper controls always overlay
 // the work area so even a window maximized from Home starts at row zero.
 void Reserve(bool on){
  if(poster)return;
  int wide=Px(w);
  bool resize=wide!=reservedWidth;reservedWidth=wide;
  int height=on&&p.ShowDock&&!p.Smart&&p.Hide?Px(shelfHeight+12):0;
  if(!footSlot&&height==0)return;
  var id=new WindowInteropHelper(dock).EnsureHandle();
  var d=new AppBar{size=Marshal.SizeOf(typeof(AppBar)),hwnd=id,callback=0x8001u,edge=3u};
  if(height==0){
   SHAppBarMessage(1,ref d);
   footSlot=false;bottomPixels=0;return;
  }
  if(!footSlot)footSlot=SHAppBarMessage(0,ref d)!=UIntPtr.Zero;
  if(!footSlot||(!resize&&bottomPixels==height))return;
  bottomPixels=height;
  var screen=F.Screen.PrimaryScreen.Bounds;
  d.l=0;d.r=screen.Width;d.t=screen.Height-height;d.b=screen.Height;
  SHAppBarMessage(2,ref d);
  d.t=d.b-height;
  SHAppBarMessage(3,ref d);
  screenBottom=d.b;
 }
 double BaseY(){return p.Hide?(screenBottom>0&&footSlot?screenBottom/scale:h):Math.Min(h,SystemParameters.WorkArea.Bottom);}
 double DockX(){return p.Left?0:Math.Round((w-dockWidth)*scale*.5)/scale;}
 void Fit(Window win,int x,int y,int cx,int cy,bool bottom){
  if(!win.IsVisible||cx<1||cy<1)return;
  var id=new WindowInteropHelper(win).Handle;FRect r;
  if(GetWindowRect(id,out r)&&r.l==x&&r.t==y&&r.r==x+cx&&r.b==y+cy)return;
  SetWindowPos(id,bottom?new IntPtr(1):IntPtr.Zero,x,y,cx,cy,bottom?16u:20u);
 }
 void FitBars(){
  var s=F.Screen.PrimaryScreen.Bounds;
  Fit(this,0,0,s.Width,s.Height,false);
  Fit(menuBar,0,0,s.Width,Px(TopHeight),false);
  if(isle.IsVisible)PlaceIsland();
  Fit(dock,Px(DockX()),Px(BaseY()-dockHeight),Px(dockWidth),Px(dockHeight),false);
 }
 EventWaitHandle homeRequest,gestureRequest;
 const string HomeEvent=Instance+"6.Home",GestureEvent=Instance+"6.Gestures";
 static void RequestWorld(bool gestures){
  try{using(var signal=EventWaitHandle.OpenExisting(gestures?GestureEvent:HomeEvent))signal.Set();}
  catch(WaitHandleCannotBeOpenedException){MessageBox.Show("Arjeet’s World is starting. Press Ctrl + Alt + W for Studio.",NameApp);}
 }
 void BeginDesktop(){
  homeRequest=new EventWaitHandle(false,EventResetMode.AutoReset,HomeEvent);
  gestureRequest=new EventWaitHandle(false,EventResetMode.AutoReset,GestureEvent);
  Activate();FitBars();StartFive();
  tick.Interval=TimeSpan.FromSeconds(1);tick.Tick+=delegate{
   if(closed)return;
   if(relayout||w!=SystemParameters.PrimaryScreenWidth||h!=SystemParameters.PrimaryScreenHeight){
    relayout=false;Reserve(false);screenBottom=reservedWidth=0;
    scale=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;
    if(p.Hide)Taskbar(true);theme=-1;Draw();
   }else Update();
   FitBars();
  };tick.Start();
  pulse.Interval=TimeSpan.FromMilliseconds(300);
  pulse.Tick+=delegate{
   if(closed)return;
   var fg=GetForegroundWindow();
   if(gestureRequest.WaitOne(0)){Studio(8);return;}
   if(homeRequest.WaitOne(0)){
    BringHome();
    if(studio!=null&&studio.WindowState==WindowState.Minimized){studio.WindowState=WindowState.Normal;studio.Activate();}
    return;
   }
   MaintainHome(fg);
   if(fg!=lastFocus||dirtyWindows||DateTime.UtcNow>=nextScan){dirtyWindows=false;Scan(true);nextScan=DateTime.UtcNow.AddSeconds(windowHook==IntPtr.Zero?1:p.Eco?8:5);}
   if(fg!=lastFocus){lastFocus=fg;Update();}
   if(tomorrow<=DateTime.Today){BuildDock();}
  };pulse.Start();
 }
 IntPtr lastFocus; DateTime tomorrow,nextScan;
 void StopDesktop(){if(homeRequest!=null)homeRequest.Dispose();if(gestureRequest!=null)gestureRequest.Dispose();StopFive();pulse.Stop();peekWait.Stop();ReleaseMotion();if(stopFlow!=null)stopFlow();}
 void Reveal(){if(p.HomeLayer)BringHome();else if(!poster)Chord(91,68);}
 void ReadPreferences(){
  try{
   if(File.Exists(config)){
    using(var f=File.OpenRead(config))p=(Prefs)ser.Deserialize(f);
    if(p.Links==null||p.Links.Length!=7||p.Theme<0||p.Theme>=names.Length||p.Size<28||p.Size>58||p.Glass<10||p.Glass>100||p.Palette<0||p.Palette>4||p.Radius<0||p.Radius>38||p.Extra==null)p=new Prefs();
   }else{
    var prev=Path.Combine(dir,"glass60.xml");
    if(File.Exists(prev)){using(var f=File.OpenRead(prev))p=(Prefs)ser.Deserialize(f);}
    else NativeDefaults();
   }
  }catch{p=new Prefs();}
  Normalize(p);if(SystemParameters.HighContrast){p.Glass=100;p.Motion=false;}
 }
 static void StartGuard(){
  try{using(var owner=Process.GetCurrentProcess()){
   var info=new ProcessStartInfo(owner.MainModule.FileName,"--watch "+owner.Id){UseShellExecute=false,CreateNoWindow=true};
   using(var guard=Process.Start(info)){}
  }}catch{}
 }
 static void Watch(int id){
  try{using(var owner=Process.GetProcessById(id))owner.WaitForExit();}catch{}
  if(!File.Exists(recover))return;
  try{using(var gate=new Mutex(false,Instance)){
   bool own=false;try{own=gate.WaitOne(900);}catch(AbandonedMutexException){own=true;}
   if(own){try{SetAutoHide(false);}finally{gate.ReleaseMutex();}}
  }}catch{}
 }
 [STAThread]static void Main(string[] args){
  bool export=args.Length==2&&args[0]=="--export";
  int pid;if(args.Length==2&&args[0]=="--watch"&&int.TryParse(args[1],out pid)){Watch(pid);return;}
  try{
   bool owns;
   using(var mutex=new Mutex(true,export?Instance+"Preview":Instance,out owns)){
    if(!owns){if(!export&&!args.Contains("--login")&&!args.Contains("--restore"))RequestWorld(args.Contains("--gestures"));return;}
    if(args.Contains("--restore")){SetAutoHide(false);return;}
    try{
     var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
     var world=new World(export?Path.GetFullPath(args[1]):null);
     app.MainWindow=world;app.Run(world);
    }finally{if(!export)SetAutoHide(false);mutex.ReleaseMutex();}
   }
  }catch(Exception ex){
   Environment.ExitCode=1;
   if(export)File.WriteAllText(Path.GetFullPath(args[1])+".error.txt",ex.ToString());else MessageBox.Show(ex.Message+"\nReopen the app to try again.",NameApp);
  }
 }
}
