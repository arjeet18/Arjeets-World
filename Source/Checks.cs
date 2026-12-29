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
partial class World{
 int RunningIcons(){
  return cells.Count(c=>{var a=c.apps.FirstOrDefault();if(a==null)return false;
   ImageSource result;return images.TryGetValue(a.key+"#"+a.id+"#"+a.pid,out result)&&result!=null;});
 }
 bool searchRegistered,islandRegistered,studioRegistered,exitRegistered;
 async void VerifyLaunch(){
  try{
   await Task.Delay(5000);
   if(closed||poster)return;
   FRect r;GetWindowRect(handle,out r);
   var screen=System.Windows.Forms.Screen.PrimaryScreen;
   var status=new List<string>{
    "Arjeet's World 7.0   "+DateTime.Now.ToString("s"),
    "Primary screen   "+screen.Bounds,
    "Desktop bounds   "+r.l+","+r.t+"   "+(r.r-r.l)+" x "+(r.b-r.t),
    "Menu top   "+menuBar.Top+"   Bar top   "+isle.Top+"   Bar width   "+islandShell.ActualWidth,
    "Working area   "+screen.WorkingArea,
    "Shortcuts   Studio "+studioRegistered+"   Quit "+exitRegistered+"   Search "+searchRegistered+"   Bar "+islandRegistered,
    "Overview shortcut   "+upKey+"   Desktop shortcut   "+downKey+"   Alternate overview   "+overviewKey,
    "Modes shortcut   "+modeKey+"   Window events   "+(windowHook!=IntPtr.Zero)+"   Audio meter   "+(endpointPeak!=null),
    "Hover   "+p.HoverBar+"   Desktop recovery   "+p.HomeLayer+"   Eco   "+p.Eco+"   Theme   "+names[theme],
    "Living Time   "+p.Living+"   Sky   "+p.LivingSky+"   Clock   "+p.Clock+"   History paused   "+p.PauseTime+"   Browser links   "+p.TimeLinks,
    "Detected windows   "+wins.Count+"   Grouped in dock   "+cells.Sum(c=>c.apps.Count),
    "Running app icons   "+RunningIcons()+" of "+cells.Count(c=>c.apps.Count>0),
    "Visible   Desktop "+IsVisible+"   Dock "+dock.IsVisible+"   Menu "+menuBar.IsVisible+"   Bar "+isle.IsVisible,
    "Dock bounds   "+dock.Left+","+dock.Top+"   "+dock.ActualWidth+" x "+dock.ActualHeight,
    "Media manager   "+(mgr!=null)+"   Audio endpoint   "+(audio!=null),
    "Clipboard enabled   "+collect+"   Weather configured   "+!String.IsNullOrEmpty(p.City)
   };
   File.WriteAllLines(Path.Combine(dir,"startup70.txt"),status);
  }catch{}
 }
 bool previewUnsupportedDisplay;
 static IEnumerable<T> CentreNodes<T>(DependencyObject root) where T:DependencyObject{
  if(root is T)yield return (T)root;
  for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
   foreach(T child in CentreNodes<T>(VisualTreeHelper.GetChild(root,i)))yield return child;
 }
 void CheckCentre(FrameworkElement root,bool compact){
  string view=compact?"Floating controls":"Control Centre";
  var buttons=CentreNodes<Button>(root).Where(b=>b.Tag is Badge).ToList();
  var icons=CentreNodes<Image>(root).Where(i=>i.Tag is Badge).ToList();
  var sliders=CentreNodes<Slider>(root).ToList();
  Check(buttons.Count==(compact?9:15)&&buttons.All(b=>b.IsVisible&&b.Focusable&&b.ActualHeight>=30&&
    System.Windows.Automation.AutomationProperties.GetName(b).Length>0&&CentreNodes<Image>(b).Any(i=>object.Equals(i.Tag,b.Tag))),
    view+" has named keyboard buttons with matching icons");
  Check(icons.Count==(compact?10:17)&&icons.All(i=>i.Source is DrawingImage&&i.Source.IsFrozen&&i.ActualWidth>=23),view+" uses sharp cached vector artwork");
  var captions=buttons.SelectMany(b=>CentreNodes<TextBlock>(b)).Where(t=>t.Text!="›").ToList();
  Check(captions.Count==buttons.Count-1&&captions.All(t=>{
   var test=Label(t.Text,t.FontSize,t.Foreground);test.FontWeight=t.FontWeight;
   test.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));return t.ActualWidth+1>=test.DesiredSize.Width;
  }),view+" button labels fit without truncation");
  Check(sliders.Count==(compact?1:2)&&sliders.All(s=>s.IsVisible&&s.ActualWidth>=140&&
    CentreNodes<Track>(s).Any(track=>track.Thumb!=null&&Math.Abs(track.Value-s.Value)<.01)),view+" slider tracks and thumbs bound");
  sliders[0].Value=37;root.UpdateLayout();
  Check(CentreNodes<TextBlock>(root).Any(t=>t.Text=="37%"),view+" volume readout follows preview slider");
  sliders[0].Value=60;root.UpdateLayout();
 }
 void Check(bool pass,string label){
  if(!pass)throw new Exception("Failed "+label);checks.Add("PASS  "+label);
 }
 List<string> checks=new List<string>();
 async void ExportSuite(string path){
  string dir=Path.GetDirectoryName(path);
  try{
   Sample();measured=DateTime.MinValue;Update();FitBars();await Task.Delay(100);
   Check(Width==w&&Height==h&&menuBar.Top==0,"Screen and menu "+w+" x "+h);
   Check(isle.Top==6&&Math.Abs(isle.Left+isle.Width/2-w/2)<1,"Floating bar centered at 6 px");
   Check(Math.Abs(islandShell.ActualWidth-184)<1&&Math.Abs(islandShell.ActualHeight-33)<1,"Compact pill 184 x 33");
   Check(dockWidth<=w&&dock.Top+dock.Height<=h+1,"Dock bounds");
   Check(widgets!=null&&Canvas.GetTop(widgets)>42&&Canvas.GetTop(widgets)+widgets.ActualHeight<dock.Top+35,"Widget clearance");
   Check(values.All(v=>v>=0&&v<=100),"Live CPU, RAM and disk readings");
   Check(!collect&&clips.Count==0&&p.City=="","Clipboard and weather off by default");
   Check(Classify("#AB7865")=="Colors"&&Classify("https://example.org")=="Links"&&Classify("x=>x")=="Code"&&Classify("test")=="Text","Clipboard categories using synthetic strings");
   Check(Calc("3*(2+4)")=="18","Search calculator");
   Check(cells.Any(c=>c.utility==5)&&cells.Any(c=>c.utility==6),"Start and search items");
   Check(new int[]{0,1,2,3,45,51,61,71,80,85,95}.All(c=>WeatherMark(c,14).Source.IsFrozen&&WeatherMark(c,25).Source.Width>=24),"Weather symbols use scalable drawings without font dependencies");
   ExportDesktop(path);
   islandShell.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonUpEvent});
   Check(expanded&&tab==0,"Click compact pill opens Home");
   await Task.Delay(435);
   Check(expandedBody.Opacity>.99&&group.Opacity<.01&&islandShell.RenderTransform.Value.M11>.99,"Expansion completes and clock fades out");
   Check(islandHost.Children.Count==1,"Expanded bar has a single surface");
   var frame=PresentationSource.FromVisual(isle);
   isle.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,frame,Environment.TickCount,System.Windows.Input.Key.Escape){RoutedEvent=Keyboard.PreviewKeyDownEvent});
   Check(!expanded&&islandHost.Children.Count==3,"Escape starts smooth return to compact bar");
   await Task.Delay(365);
   Check(islandHost.Children.Count==2&&group.Opacity>.99&&islandShell.Opacity>.99,"Collapsed bar and focus ring restored without leftover panel");
   Check(isle.InputHitTest(new Point(328*ratio,15*ratio))!=null,"Compact pill accepts pointer input");
   int middle=Px(w*.5);
   SetTopVisibility(true,middle,260);Check(menuBar.IsVisible&&isle.IsVisible,"Home always shows both upper controls");
   SetTopVisibility(false,middle,15);Check(!menuBar.IsVisible&&!isle.IsVisible,"App opens under the pill without revealing it");
   SetTopVisibility(false,middle,1);Check(!menuBar.IsVisible&&!isle.IsVisible,"One pixel below the edge stays hidden");
   SetTopVisibility(false,-1,0);Check(!menuBar.IsVisible&&!isle.IsVisible,"Adjacent monitor cannot reveal the primary menu");
   SetTopVisibility(false,12,0);Check(menuBar.IsVisible&&isle.IsVisible,"Top edge away from center reveals both controls");
   SetTopVisibility(false,12,Px(17));Check(menuBar.IsVisible&&isle.IsVisible,"Moving down into the menu keeps it visible");
   SetTopVisibility(false,middle,Px(p.BarY+30*ratio));Check(menuBar.IsVisible&&isle.IsVisible,"Pointer can reach the lower part of the floating bar");
   SetTopVisibility(false,middle,260);Check(!menuBar.IsVisible&&!isle.IsVisible,"Leaving hides both upper controls");
   SetTopVisibility(false,middle,15);Check(!menuBar.IsVisible&&!isle.IsVisible,"Returning below the edge leaves app controls accessible");
   cinema=true;SetTopVisibility(false,middle,0);Check(!menuBar.IsVisible&&!isle.IsVisible,"Cinema suppresses top-edge reveal");
   cinema=false;SetTopVisibility(false,middle,0);Check(menuBar.IsVisible&&isle.IsVisible,"Top-center entry reveals the floating bar");
   SetTopVisibility(true,90,260);Check(menuBar.IsVisible&&isle.IsVisible,"Returning Home clears edge mode and restores the menu");
   int last=Px(h)-1,iconY=Px(BaseY()-shelfHeight*.5-7);
   SetDockVisibility(true,middle,260);Check(dock.IsVisible,"Dock stays visible on Home");
   SetDockVisibility(false,middle,iconY);Check(!dock.IsVisible,"Opening an app over the dock hides it");
   for(int y=Px(h-dockHeight);y<last;y++)SetDockVisibility(false,middle,y);
   Check(!dock.IsVisible,"Every row above the bottom pixel stays hidden");
   SetDockVisibility(false,Px(w),last);SetDockVisibility(false,middle,last+1);
   Check(!dock.IsVisible,"Other displays cannot trigger the dock");
   SetDockVisibility(false,2,last);Check(dock.IsVisible,"Last pixel at the side reveals the dock");
   SetDockVisibility(false,middle,last-2);Check(dock.IsVisible,"Crossing the bottom gap keeps the dock open");
   SetDockVisibility(false,middle,iconY);Check(dock.IsVisible,"Moving up to the icons keeps the dock open");
   SetDockVisibility(false,middle,Px(h-dockHeight)-2);Check(!dock.IsVisible,"Leaving the dock hides it");
   SetDockVisibility(false,middle,last-1);Check(!dock.IsVisible,"Second-to-last pixel cannot reopen the dock");
   SetDockVisibility(false,middle,last);Check(dock.IsVisible,"Bottom center reopens the dock");
   SetDockVisibility(true,middle,260);SetDockVisibility(false,middle,iconY);
   Check(!dock.IsVisible,"Returning via Home clears the previous dock reveal");
   cinema=true;SetDockVisibility(false,middle,last);Check(!dock.IsVisible,"Cinema suppresses the bottom edge");
   cinema=false;SetDockVisibility(true,middle,260);Check(dock.IsVisible&&isle.IsVisible&&menuBar.IsVisible,"Home restores both bars after dock checks");
   AdvanceHover(10,124,1,false);AdvanceHover(328,14,10,false);AdvanceHover(328,14,100,false);Check(!expanded,"Hover respects opening delay");
   AdvanceHover(328,14,225,false);Check(expanded&&hoverMode&&tab==0,"Hover opens without click");
   AdvanceHover(635,220,950,false);Check(expanded,"Moving into panel keeps it open");
   AdvanceHover(680,297,1000,false);AdvanceHover(680,297,1200,false);Check(expanded,"Leave grace period");
   held=true;AdvanceHover(680,297,2000,false);Check(expanded,"Pin prevents automatic closure");held=false;
   AdvanceHover(680,297,3000,false);AdvanceHover(680,297,3650,false);Check(!expanded,"Moving off the bar collapses it");
   AdvanceHover(328,14,3700,false);AdvanceHover(328,14,3910,false);OpenBar(-1);AdvanceHover(328,14,4200,false);AdvanceHover(328,14,4520,false);
   Check(!expanded,"Manual collapse waits for pointer to leave");
   Magnify(cells[3]);await Task.Delay(520);
   Check(Math.Abs(cells[3].size.ScaleX-1-p.Boost*.01)<.02,"Dock icon magnification");Magnify(null);
   Toggle();Check(active&&seconds==1500,"Start focus timer");Toggle();Check(!active,"Pause timer");
   for(int i=0;i<8;i++){
    OpenBar(i);await Task.Delay(i==0?420:85);isle.UpdateLayout();
    Check(tab==i&&expanded&&Math.Abs(islandShell.ActualWidth-656)<1&&Math.Abs(islandShell.ActualHeight-248)<1,pages[i]+" view 656 x 248");
    if(i==5)CheckCentre(expandedBody,true);
    ExportDesktop(Path.Combine(dir,pages[i]+".png"));
   }
   AddShelf(new[]{path,path});Check(p.Shelf.Count==1,"Shelf stores one unique path");p.Shelf.Clear();Check(File.Exists(path),"Shelf leaves source file intact");
   for(int i=0;i<10;i++){OpenBar(i%7);OpenBar(-1);}
   Check(!expanded,"Collapse after repeated tab changes");
   OpenBar(5);await Task.Delay(450);isle.UpdateLayout();
   CentreNodes<Button>(expandedBody).First(b=>Badge.Sun.Equals(b.Tag)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   await Task.Delay(350);Check(!expanded&&fly!=null&&fly.IsVisible,"Floating shortcut opens Control Centre");
   fly.UpdateLayout();CheckCentre(fly,false);
   Check(fly.Left>=0&&fly.Top>=0&&fly.Left+fly.ActualWidth<=w&&fly.Top+fly.ActualHeight<=h&&
     CentreNodes<ScrollViewer>(fly).All(v=>v.ScrollableHeight<=1),"Control Centre fits screen without scrolling");
   ExportDesktop(Path.Combine(dir,"ControlCentre.png"));
   CentreNodes<Button>(fly).First(b=>Badge.Close.Equals(b.Tag)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(fly==null,"Control Centre close works");
   bool wasAutomatic=p.Auto;int oldTheme=p.Theme;
   p.Auto=false;p.Theme=1;Draw();Panel(1);await Task.Delay(170);fly.UpdateLayout();
   Check(theme==1&&fly.IsVisible,"Control Centre in light theme");CheckCentre(fly,false);
   ExportDesktop(Path.Combine(dir,"ControlCentreLight.png"));Dismiss();
   previewUnsupportedDisplay=true;Panel(1);await Task.Delay(120);fly.UpdateLayout();
   Check(CentreNodes<Button>(fly).Any(b=>b.IsVisible&&Badge.Sun.Equals(b.Tag)&&
     System.Windows.Automation.AutomationProperties.GetName(b)=="Brightness settings")&&CentreNodes<Slider>(fly).Count()==1,
     "Unsupported monitor has a labelled brightness settings shortcut instead of an inactive slider");
   Dismiss();previewUnsupportedDisplay=false;p.Auto=wasAutomatic;p.Theme=oldTheme;Draw();
   await SixChecks(dir,path);
   StartMenu();await Task.Delay(550);ExportDesktop(Path.Combine(dir,"Start.png"));Dismiss();
   PowerMenu();await Task.Delay(90);Check(fly!=null&&pendingPower<0,"Power menu opens with no pending operation");
   ExportDesktop(Path.Combine(dir,"Power.png"));Dismiss();
   string[] requests={"LockWorkStation","Suspend","Hibernate","/l","/r /t 0","/s /t 0"};
   for(int n=0;n<6;n++){
    ConfirmPower(n);CompletePower(n,false);Check(powerTest==""&&pendingPower<0,powerNames[n]+" cancellation");
    ConfirmPower(n);CompletePower(n,true);Check(powerTest==requests[n]&&pendingPower<0,powerNames[n]+" dispatch intercepted in preview");
   }
   checks.Add("Power APIs report classic suspend "+IsPwrSuspendAllowed()+"   Hibernate "+IsPwrHibernateAllowed());
   Check(ShellSurface("WorkerW")&&ShellSurface("Progman")&&!ShellSurface("Shell_TrayWnd")&&!ShellSurface("Notepad"),"Distinguish Windows desktop surfaces from applications");
   Check(Section(new Rect(0,41,1360,650),5)==new Rect(680,366,680,325),"Quarter window layout in reserved workspace");
   Check(PartialFile("sample.crdownload")&&!PartialFile("sample.txt"),"Recognize active partial download");
   OpenBar(7);chronograph.Start();await Task.Delay(90);chronograph.Stop();Check(chronograph.ElapsedMilliseconds>0,"Stopwatch counts and pauses");chronograph.Reset();OpenBar(-1);
   for(int face=0;face<6;face++){p.Face=face;MakeClock(true);Check(clock.Text.Length>0&&date.Text.Length>0,faces[face]+" clock and day");}p.Face=0;Draw();
   for(int si=8;si<16;si++){var snap=Vista(si,320);Check(snap.Width==320&&snap.Height==180,names[si]+" renderer");}
   QuickLook(new FileInfo(path));Check(fly!=null&&fly.IsVisible,"Quick Look local image");Dismiss();
   Overview();Check(fly!=null&&fly.IsVisible,"Window overview opens");Dismiss();
   Launchpad();Check(fly!=null&&fly.IsVisible,"Launchpad opens");Dismiss();
   foreach(string style in new[]{"Bold","Slim","Soft","Default"}){p.Pointer=style;ApplyPointer();Check(style=="Default"||(arrow!=null&&busyArrow!=null),"Cursor "+style);}
   foreach(int id in new[]{0,1,2,3,4,5,6,7,8,9,10}){Studio(id);studio.UpdateLayout();}studio.Close();Check(studio==null,"Studio navigation and close");
   p.Motion=false;clean=true;Update();Check(widgets.Visibility!=Visibility.Visible,"Clean desktop");
   clean=false;Update();Check(widgets.Visibility==Visibility.Visible,"Restore widgets");
   int resolved=cells.Count(c=>c.utility<0&&images.ContainsKey(c.target)&&images[c.target]!=null);
   checks.Add("Original pin icons resolved  "+resolved+" of "+cells.Count(c=>c.utility<0));
   Scan(false);BuildDock();
   var iconWatch=System.Diagnostics.Stopwatch.StartNew();
   var iconCount=cells.Count(c=>c.apps.Count>0);
   await Task.Delay(400);
   checks.Add("Running icons at first checkpoint  "+RunningIcons()+" of "+iconCount+"   pending image reads "+this.requests.Count);
   while(this.requests.Count>0&&iconWatch.ElapsedMilliseconds<5000)await Task.Delay(50);
   checks.Add("Dock image requests checked after "+iconWatch.ElapsedMilliseconds+" ms");
   Check(wins.All(win=>cells.Count(c=>c.apps.Contains(win))==1),"Every detected running window grouped once ("+wins.Count+")");
   checks.Add("Running app icons resolved  "+RunningIcons()+" of "+iconCount);
   Check(RunningIcons()==iconCount,"All detected dock groups resolved original icons on this machine");
   await TimeChecks(dir);
   File.WriteAllLines(path+".checks.txt",checks);
  }catch(Exception ex){File.WriteAllText(path+".error.txt",ex.ToString());Environment.ExitCode=1;}
  finally{Close();}
 }
}
