using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Globalization;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Path=System.IO.Path;

using F=System.Windows.Forms;
public partial class Prefs{
 public bool HoverBar=true,BarTint=true,HomeLayer=true,Adaptive=true,ActivityAlerts=true;
 public int BarY=6,BarScale=100,HoverDelay=150,LeaveDelay=460,CornerTL=0,CornerTR=0,CornerBL=0,CornerBR=0;
 public int Face=0,TimeFont=0,DayFont=0,TimeSize=100,DaySize=100,TimeWeight=0,DayWeight=0,TimeAlpha=100,DayAlpha=100,Tracking=1,TimeTone=0,DayTone=0,Spacing=0,CardSize=100;
 public bool Twelve=false,CapDay=true;
 public double CardX=-1,CardY=-1;
}
partial class World {
 bool hoverMode,openingHover,rearm,upKey,downKey,overviewKey;
 long overAt,outsideAt,edgeTime;
 int edge=-1;bool edgeFired;
 readonly Stopwatch uptime=Stopwatch.StartNew(),chronograph=new Stopwatch();
 readonly DispatcherTimer sense=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(73)};
 readonly Queue<string> notices=new Queue<string>();
 readonly string[] corners={"Off","Overview","Show desktop","Launchpad","Spotlight","Controls","Activity","Clean view"};
 void AdvanceHover(double x,double y,long t,bool busy){
  bool target=x>=234&&x<=422&&y>=-10&&y<=36;
  if(!target){overAt=0;rearm=false;}
  if(!expanded){
   outsideAt=0;
   if(!target||busy||!p.HoverBar||rearm){overAt=0;return;}
   if(overAt==0)overAt=t;
   if(t-overAt>=p.HoverDelay){
    openingHover=hoverMode=true;overAt=0;
    try{OpenBar(CatchReady()?7:0);}finally{openingHover=false;}
   }
  }else if(hoverMode){
   if(held||choosing||busy||seeking||(x>=-12&&x<=668&&y>=-30&&y<=261)){outsideAt=0;return;}
   if(outsideAt==0)outsideAt=t;
   if(t-outsideAt>=p.LeaveDelay)OpenBar(-1);
  }
 }
 bool homeBehind=true,topRevealed,dockRevealed,fullScreenApp;
 IntPtr edgeFocus;
 void SyncEdges(IntPtr fg,System.Drawing.Point pt){
  if(!poster&&fg!=IntPtr.Zero&&fg!=edgeFocus){
   edgeFocus=fg;
   // Our menus and dock temporarily take focus. Keep the underlying context.
   int pid;GetWindowThreadProcessId(fg,out pid);
   if(fg==handle||ShellSurface(ClassName(fg)))homeBehind=true;
   else if(pid!=self||(studio!=null&&studio.IsActive)||(browser!=null&&browser.IsActive)){
    homeBehind=false;topRevealed=dockRevealed=false;
    if(expanded&&hoverMode&&!held&&!choosing)OpenBar(-1);
   }
  }
  SetTopVisibility(poster||homeBehind,pt.X,pt.Y);
  SetDockVisibility(poster||homeBehind,pt.X,pt.Y);
 }
 void SetDockVisibility(bool home,int px,int py){
  bool inApp=p.Smart&&!home;
  bool show=p.ShowDock&&!cinema;
  if(!show||!inApp){
   dockRevealed=false;
   // Keep the existing fixed dock and Home layout rules.
   show=show&&!fullScreenApp&&(!(clean||studying||quietLayout)||py>Px(h-p.Size-32)||dock.IsMouseOver);
  }else{
   // Only the last physical row can open the dock. The transparent gap
   // below the glass and the icons themselves can then keep it open.
   int last=Px(h)-1;
   bool inside=px>=0&&px<Px(w)&&py>=0&&py<=last;
   if(inside&&py==last)dockRevealed=true;
   else if(dockRevealed){
    int left=Px(DockX());
    double bottom=BaseY();
    bool withinWidth=px>=left&&px<left+Px(dockWidth);
    bool overIcons=withinWidth&&(py>=Px(bottom-shelfHeight-7)||(py>=Px(bottom-dockHeight)&&dock.IsMouseOver));
    dockRevealed=inside&&(py>=Px(bottom-7)||overIcons||dock.IsMouseCaptureWithin);
   }
   show=dockRevealed;
  }
  ShowFloat(dock,show,false);
 }
 void SetTopVisibility(bool home,int px,int py){
  // Entry requires the physical top pixel. Once revealed, allow travel
  // down through the menu and across the gap above the floating controls.
  int width=Px(w);
  bool inside=px>=0&&px<width&&py>=0;
  bool overMenu=p.Top&&py<Px(TopHeight);
  bool overPill=p.Island&&Math.Abs(px-width*.5)<=Px(96*ratio)&&py<=Px(p.BarY+36*ratio);
  if(home||cinema||!p.AutoHideTop)topRevealed=false;
  else if(inside&&py==0)topRevealed=true;
  else if(!expanded&&fly==null&&(!inside||!(overMenu||overPill)))topRevealed=false;

  bool visible=!cinema&&(home||!p.AutoHideTop||topRevealed);
  bool showMenu=p.Top&&visible,showPill=p.Island&&!cinema&&(visible||expanded);
  if(menuBar.IsVisible==showMenu&&isle.IsVisible==showPill)return;
  if(showMenu&&!menuBar.IsVisible){
   menuBar.Show();Fit(menuBar,0,0,width,Px(TopHeight),false);
  }else if(!showMenu&&menuBar.IsVisible)menuBar.Hide();
  ShowFloat(isle,showPill,true);
  if(showPill)FrontIsland();
 }
 void SensePointer(){
  var pt=F.Cursor.Position;double x=pt.X/scale,y=pt.Y/scale;
  SyncEdges(GetForegroundWindow(),pt);
  bool nearDock=p.Smart&&!homeBehind&&p.ShowDock&&!cinema&&y>=h-dockHeight&&y<h;
  int ms=(hoverMode||y<=85||overAt!=0||nearDock)?25:p.Eco?145:95;
  if(ms!=sense.Interval.TotalMilliseconds)sense.Interval=TimeSpan.FromMilliseconds(ms);
  bool busy=F.Control.MouseButtons!=F.MouseButtons.None||fly!=null||(studio!=null&&studio.IsActive)||Keyboard.FocusedElement is TextBox&&isle.IsActive;
  if(p.Island&&isle.IsVisible&&(p.HoverBar||hoverMode))
   AdvanceHover((x-isle.Left)/ratio,(y-isle.Top)/ratio,uptime.ElapsedMilliseconds,busy);
  else overAt=0;
  if((p.CornerTL|p.CornerTR|p.CornerBL|p.CornerBR)==0)return;
  int spot=x<0||y<0||x>=w||y>=h?-1:(y<4?(x<4?0:x>w-4?1:-1):y>h-4?(x<4?2:x>w-4?3:-1):-1);
  if(spot!=edge||busy){edge=spot;edgeTime=uptime.ElapsedMilliseconds;edgeFired=false;return;}
  if(spot<0||edgeFired||uptime.ElapsedMilliseconds-edgeTime<360)return;
  edgeFired=true;if(FullScreen(GetForegroundWindow()))return;
  switch(new[]{p.CornerTL,p.CornerTR,p.CornerBL,p.CornerBR}[spot]){
   case 1:Overview();break;case 2:Reveal();break;case 3:Launchpad();break;case 4:Panel(0);break;
   case 5:Panel(1);break;case 6:OpenBar(7);break;case 7:clean=!clean;Update();break;
  }
 }
 void StartFive(){
  StartSix();
  upKey=RegisterHotKey(handle,6,0x4003,38);downKey=RegisterHotKey(handle,7,0x4003,40);
  overviewKey=RegisterHotKey(handle,8,0x4003,0x4D);
  sense.Tick+=delegate{if(!closed)SensePointer();};sense.Start();
  try{
   if(Directory.Exists(Downloads())){
    tracker=new FileSystemWatcher(Downloads()){IncludeSubdirectories=false,NotifyFilter=NotifyFilters.FileName|NotifyFilters.Size};
    tracker.Changed+=TransferEvent;tracker.Created+=TransferEvent;tracker.Renamed+=TransferEvent;
    tracker.EnableRaisingEvents=true;
   }
  }catch{}
  Microsoft.Win32.SystemEvents.PowerModeChanged+=Wake;
  Microsoft.Win32.SystemEvents.SessionSwitch+=SessionChange;
 }
 void Wake(object sender,Microsoft.Win32.PowerModeChangedEventArgs e){if(e.Mode==Microsoft.Win32.PowerModes.Resume)WakeDesktop();}
 void SessionChange(object sender,Microsoft.Win32.SessionSwitchEventArgs e){if(e.Reason==Microsoft.Win32.SessionSwitchReason.SessionUnlock)WakeDesktop();}
 void WakeDesktop(){Dispatcher.BeginInvoke(new Action(()=>{if(closed)return;relayout=true;refresh=DateTime.MinValue;audio=null;Media();lastShell=IntPtr.Zero;}));}
 void StopFive(){
  StopSix();
  sense.Stop();if(tracker!=null)tracker.Dispose();
  Microsoft.Win32.SystemEvents.PowerModeChanged-=Wake;
  Microsoft.Win32.SystemEvents.SessionSwitch-=SessionChange;
 }
 void Remember(string s){
  if(notices.Count>0&&(s.StartsWith("Volume")||s.StartsWith("Brightness"))&&notices.Last().EndsWith(s))return;
  notices.Enqueue(DateTime.Now.ToString("HH:mm")+"   "+s);while(notices.Count>30)notices.Dequeue();
 }
 TextBlock activityText,downloadText,historyText;
 FileSystemWatcher tracker;string latest="",pendingFile;DateTime lastFileTime;
 void TransferEvent(object sender,FileSystemEventArgs e){if(p.ActivityAlerts&&!privateView)System.Threading.Interlocked.Exchange(ref pendingFile,e.FullPath);}
 static bool PartialFile(string name){return new[]{".part",".crdownload",".partial",".tmp",".download"}.Contains(Path.GetExtension(name).ToLowerInvariant());}
 void RefreshActivity(){
  if(!p.ActivityAlerts){latest="";pendingFile=null;}
  var path=System.Threading.Interlocked.Exchange(ref pendingFile,null);
  if(path!=null)try{
   var fi=new FileInfo(path);
   if(fi.Exists&&(fi.Attributes&FileAttributes.Hidden)==0){
    latest=fi.Name+"   •   "+(fi.Length/1048576.0).ToString("0.0")+" MB";lastFileTime=DateTime.UtcNow;
    if(PartialFile(path)){if(p.Alerts&&until<DateTime.UtcNow)Notice("↓  "+(fi.Length/1048576.0).ToString("0.0")+" MB");}
    else {
     caughtFile=path;caughtAt=DateTime.UtcNow;
     if(p.Alerts)Notice("Download ready");
     if(expanded&&tab==7&&!privateView)Dispatcher.BeginInvoke(new Action(()=>{if(expanded&&tab==7&&!closed)BuildIsland(false);}));
    }
   }
  }catch{}
  if(activityText!=null){
   activityText.Text=chronograph.Elapsed.ToString(@"hh\:mm\:ss");
   if(downloadText!=null)downloadText.Text=latest==""?"No recent transfers":((DateTime.UtcNow-lastFileTime).TotalSeconds<3?"↓  ":"")+latest;
   historyText.Text=GroupedNotices();
  }
 }
 void ActivityView(Canvas c){
  var timer=Inside(Card(c,0,0,234,187,Blend("342D4C","1C1A2B")));
  At(timer,Label("Stopwatch",14,Lilac,true),15,14);
  activityText=At(timer,Label("",34,White,true),15,51,207);
  At(timer,Btn(chronograph.IsRunning?"Pause":"Start",()=>{if(chronograph.IsRunning)chronograph.Stop();else chronograph.Start();BuildIsland(false);},Lilac,B("231638"),13),11,120,105);
  At(timer,Btn("Reset",()=>{chronograph.Reset();BuildIsland(false);},Dim,White,13),120,120,99);
  var feed=Inside(Card(c,242,0,390,119));
  At(feed,Label("Activity",13,White,true),14,10);
  At(feed,Glyph("\uE74D",13,()=>{notices.Clear();RefreshActivity();},"Clear session history"),354,4);
  At(feed,Btn("Windows alerts",()=>{OpenBar(-1);Chord(91,78);},Dim,White,11,9,3),218,1,131);
  historyText=At(feed,Label("",12,Muted),14,34,360,78);historyText.LineHeight=18;
  if(CatchReady()){CatchCard(c);RefreshActivity();return;}
  var files=Inside(Card(c,242,127,390,60,Blend("243C54","1D293D",60),()=>{OpenBar(-1);DownloadsPanel();},"Downloads"));
  At(files,Label("Downloads",12,Lilac,true),14,7);
  downloadText=At(files,Label("",13,White),14,26,361);RefreshActivity();
 }
}
