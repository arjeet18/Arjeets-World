using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using Path=System.IO.Path;

partial class World{
 static long ResidentPrivate(){
  try{
   using(var process=Process.GetCurrentProcess()){
    foreach(var name in new PerformanceCounterCategory("Process").GetInstanceNames().Where(x=>x.StartsWith(process.ProcessName,StringComparison.OrdinalIgnoreCase))){
     using(var id=new PerformanceCounter("Process","ID Process",name,true)){
      if(id.RawValue!=process.Id)continue;
      using(var counter=new PerformanceCounter("Process","Working Set - Private",name,true))return counter.RawValue;
     }
    }
   }
  }catch{}
  return 0;
 }
 async Task SixChecks(string dir,string path){
  Scan(false);
  var samples=wins.Where(v=>Path.GetFileName(v.path).Equals("DockFixture.exe",StringComparison.OrdinalIgnoreCase)).ToList();
  if(samples.Count>0){
   var sample=CapturePart(samples[0],SystemParameters.WorkArea);
   Check(samples.Count==2&&sample!=null&&MatchPart(sample)==samples[0],"Two fixture windows identified and captured individually");
   await TestRestorePosition(samples);
  }
  wins.Clear();Modes();await Task.Delay(280);fly.UpdateLayout();
  Check(fly.IsVisible&&fly.Width<=w&&fly.Height<=h,"Modes screen fits the desktop");
  ExportDesktop(Path.Combine(dir,"Modes.png"));
  ShowSpaces("Study");Check(fly!=null&&fly.IsVisible,"Space selection opens");Dismiss();
  var mock=new SavedPart{X=-.4,Y=.91,Width=.5,Height=.75};
  Check(FitPart(mock,new Rect(0,40,1200,600))==new Rect(0,190,600,450),"Saved layout clamps into resized work area");
  var one=new Win{id=new IntPtr(91),pid=6,key="fixture"};var two=new Win{id=new IntPtr(93),pid=7,key="fixture"};
  mock.Key="fixture";mock.Count=1;
  wins.Add(one);Check(MatchPart(mock)==one,"Single app match after restart");
  wins.Add(two);Check(MatchPart(mock)==null,"Skip ambiguous windows");mock.Window=93;mock.Process=7;
  Check(MatchPart(mock)==two,"Match exact selected window");wins.Remove(two);wins.Remove(one);
  p.Spaces.Add(new SavedSpace{Name="Study",Parts=new List<SavedPart>{mock}});
  using(var mem=new MemoryStream()){
   ser.Serialize(mem,p);mem.Position=0;
   var copy=(Prefs)ser.Deserialize(mem);Check(copy.Spaces.Count==1&&copy.Spaces[0].Parts[0].Process==7,"Layout serialization and restore");
  }p.Spaces.Clear();
  Study();Check(studying&&active&&seconds>1495&&widgets.Visibility!=Visibility.Visible,"Study timer and hidden widgets");
  due=DateTime.UtcNow.AddSeconds(-1);Update();Check(!studying&&!active&&widgets.Visibility==Visibility.Visible,"Study restores widgets on timer completion");
  ResetTimer(1500);p.QuietFocus=true;Toggle();Check(quietLayout&&active,"Focus enters quiet layout");Toggle();Check(!quietLayout,"Focus pause restores layout");p.QuietFocus=false;
  cinema=true;Update();Check(!isle.IsVisible&&!menuBar.IsVisible&&!dock.IsVisible,"Cinema hides bars");
  cinema=false;Update();Check(isle.IsVisible&&menuBar.IsVisible,"Exit Cinema restores bars");
  SetPrivacy(true);Check(privateView&&miniCover==null&&widgets.Visibility!=Visibility.Visible,"Privacy hides art and widgets");
  for(int n=0;n<8;n++){
   OpenBar(n);if(n==5||n==6)continue;
   Check(CentreNodes<TextBlock>(expandedBody).Any(t=>t.Text=="Personal content is hidden"),"Privacy covers "+pages[n]);
  }
  Notice("synthetic private subject");Check(!alert.Contains("synthetic"),"Privacy redacts alert");
  OpenBar(-1);SetPrivacy(false);Check(miniCover!=null,"Leave Privacy restores art");
  var cal=ParseCalendar("BEGIN:VCALENDAR\nBEGIN:VEVENT\nDTSTART:20310101T081500\nSUMMARY:Design\n  review\nEND:VEVENT\nBEGIN:VEVENT\nDTSTART:20310101T083000Z\nSTATUS:CANCELLED\nSUMMARY:Hidden\nEND:VEVENT\nEND:VCALENDAR");
  Check(cal.Count==1&&cal[0].Value=="Design review"&&cal[0].Key.Hour==8,"Local calendar handles folded lines and cancellation");
  p.Daylight=true;Draw();Sunlight(new DateTime(2026,12,27,7,0,0));var morning=sunLayer.Background;
  Sunlight(new DateTime(2026,12,27,22,0,0));Check(sunLayer.Background!=morning,"Daylight changes with local time");p.Daylight=false;Draw();
  p.TileOrder="Record,Wifi,Wifi,UNKNOWN";p.HiddenTiles="Bluetooth";p.RoomyTiles=true;
  Panel(1);await Task.Delay(100);fly.UpdateLayout();
  var custom=CentreNodes<Button>(fly).Where(b=>b.Tag is Badge&&!Badge.Close.Equals(b.Tag)).ToList();
  Check(custom.Count==13&&custom.First().Height==60&&Badge.Record.Equals(custom[0].Tag)&&!custom.Any(b=>Badge.Bluetooth.Equals(b.Tag)),"Control size, order, hide and duplicate protection");
  Dismiss();p.TileOrder=p.HiddenTiles="";p.RoomyTiles=false;
  Check(OrderedTiles().Count==10,"Reset Control Centre layout");
  bool oldAlerts=p.ActivityAlerts;p.ActivityAlerts=true;caughtFile=path;caughtAt=DateTime.UtcNow;
  Check(CatchReady(),"Ready file card");OpenBar(7);await Task.Delay(390);isle.UpdateLayout();
  Check(CentreNodes<TextBlock>(expandedBody).Any(t=>t.Text=="+ Shelf"),"Download card offers Shelf");
  ExportDesktop(Path.Combine(dir,"Catch.png"));PreviewCatch();Check(fly!=null&&!expanded,"Caught item opens Quick Look");Dismiss();
  caughtAt=DateTime.UtcNow.AddMinutes(-4);Check(!CatchReady(),"Download card expires");caughtFile=null;p.ActivityAlerts=oldAlerts;
  notices.Clear();Remember("Same");Remember("Same");Check(GroupedNotices().Contains("×2"),"Group duplicate alerts");notices.Clear();
  QuickLook(new DirectoryInfo(dir));Check(fly!=null&&fly.IsVisible,"Quick Look folder");Dismiss();
  OpenFiles(dir);await Task.Delay(220);Check(browser!=null&&fileTabCount==1,"Glass Files opens first folder");
  openTab(dir);await Task.Delay(135);Check(fileTabCount==2,"New folder tab");browser.Close();Check(browser==null&&fileTabCount==0,"Glass Files releases tabs");
  Studio(9);await Task.Delay(180);Check(studio.IsVisible,"Theme collections and switches");ExportDesktop(Path.Combine(dir,"Studio6.png"));studio.Close();
  Studio(10);await Task.Delay(180);Check(studio.IsVisible,"Control Centre editor");ExportDesktop(Path.Combine(dir,"Editor.png"));studio.Close();
  OpenBar(0);await Task.Delay(380);var shell=islandShell;OpenBar(0);Check(islandShell==shell,"Unchanged tab reuses content");
  OpenBar(-1);await Task.Delay(118);var partial=collapsing==null?null:collapsing.RenderTransform as ScaleTransform;
  double before=partial==null?0:partial.ScaleX;
  OpenBar(0);var start=(ScaleTransform)islandShell.RenderTransform;
  Check(partial!=null&&Math.Abs(before-start.ScaleX)<.08,"Animation reverses from current width");
  OpenBar(-1);await Task.Delay(450);
  var frames=new List<double>();Stopwatch clock=Stopwatch.StartNew();double last=0;
  EventHandler render=(o,e)=>{double now=clock.Elapsed.TotalMilliseconds;if(last>0&&now-last>2)frames.Add(now-last);last=now;};
  CompositionTarget.Rendering+=render;
  for(int i=0;i<8;i++){Magnify(cells[i%4]);await Task.Delay(150);}Magnify(null);await Task.Delay(220);CompositionTarget.Rendering-=render;
  if(frames.Count>0)checks.Add("Dock rendering "+frames.Count+" frame intervals, "+(100.0*frames.Count(x=>x<20)/frames.Count).ToString("F1")+"% below 20 ms (WPF preview)");
  var times=new List<double>();long initial=0,after=0,residentStart=ResidentPrivate();
  for(int i=-16;i<100;i++){
   if(i==0){await Task.Delay(1100);GC.Collect();GC.WaitForPendingFinalizers();initial=GC.GetTotalMemory(true);residentStart=ResidentPrivate();}
   clock.Restart();OpenBar(i<0?-i%8:i%8);isle.UpdateLayout();times.Add(clock.Elapsed.TotalMilliseconds);
   if(!expanded||islandHost.Children.Count!=1)throw new Exception("Multiple floating surfaces");
   await Task.Delay(16);OpenBar(-1);await Task.Delay(12);
  }
  await Task.Delay(1100);GC.Collect();GC.WaitForPendingFinalizers();after=GC.GetTotalMemory(true);
  Check(!expanded&&collapsing==null&&islandHost.Children.Count==2,"100 open-close cycles across eight tabs, no missed opens or extra panels");
  long residentEnd=ResidentPrivate();
  if(residentStart>0&&residentEnd>0)checks.Add("Private resident warm "+(residentStart/1048576.0).ToString("F1")+" MiB, settled "+(residentEnd/1048576.0).ToString("F1")+" MiB");
  times=times.Skip(16).OrderBy(x=>x).ToList();
  checks.Add("100 opens, construction + layout median "+times[49].ToString("F1")+" ms, p95 "+times[94].ToString("F1")+" ms. Managed heap after settling "+(initial/1048576.0).ToString("F1")+" to "+(after/1048576.0).ToString("F1")+" MiB");
 }
}
