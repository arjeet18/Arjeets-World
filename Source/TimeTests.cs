using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Media;

partial class World {
 bool IsTestWindow(Win win){
  return poster&&String.Equals(win.path,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"Validation\DockFixture.exe"),StringComparison.OrdinalIgnoreCase)
   &&win.label.StartsWith("Arjeet's World dock check ");
 }
 async Task TestRestorePosition(List<Win> samples){
  if(!poster||samples.Count!=2||!samples.All(IsTestWindow))return;
  var keep=wins;wins=samples;
  try{
   var first=samples[0];
   var m=CollectTime(first.id,DateTime.UtcNow);
   Check(m.Items.Count==2&&m.Items[0].Bounds.Window==first.id.ToInt64(),"Living Time captures both test windows with the foreground one first");
   var work=SystemParameters.WorkArea;
   var old=FitPart(m.Items[0].Bounds,work);
   SetWindowPos(first.id,IntPtr.Zero,Px(old.X+74),Px(old.Y+120),0,0,0x15);
   await Task.Delay(90);
   FRect r;GetWindowRect(first.id,out r);
   Check(Math.Abs(r.l-Px(old.X))>30,"Only a temporary test window was moved for the restore check");
   int placed=await RestoreMoment(m);
   await Task.Delay(150);
   GetWindowRect(first.id,out r);
   Check(placed==2&&Math.Abs(r.l-Px(old.X))<=3&&Math.Abs(r.t-Px(old.Y))<=3,"Resume restored both disposable windows and verified screen coordinates");
   p.TimeSkip.Add(first.path);Check(CollectTime(first.id,DateTime.UtcNow).Items.Count==0,"Excluded app is never captured");p.TimeSkip.Clear();
  }finally{wins=keep;}
 }
 static Moment TimeSample(DateTime utc,int index){
  var m=new Moment{Utc=utc.Ticks};
  var a=new TimeApp{Name="Visual Studio Code",Exe=@"C:\Program Files\VS Code\Code.exe",Bounds=new SavedPart{Key="fixture1",Process=index,Window=140,Count=1,X=0,Y=0,Width=.61,Height=1}};
  var b=new TimeApp{Name="Microsoft Edge",Exe=@"C:\Program Files\Microsoft\Edge\msedge.exe",Link="https://example.org/guide",Bounds=new SavedPart{Key="fixture2",Process=index,Window=141,Count=1,X=.625,Y=0,Width=.375,Height=.55}};
  var c=new TimeApp{Name="File Explorer",Folder=@"C:\Projects",Exe=@"C:\Windows\explorer.exe",Bounds=new SavedPart{Key="fixture3",Process=index,Window=142,Count=1,X=.625,Y=.57,Width=.375,Height=.43}};
  m.Items.Add(a);m.Items.Add(b);m.Items.Add(c);return m;
 }
 async Task TimeChecks(string folder){
  Check(poster&&p.Living&&p.LivingSky&&!p.TimeLinks,"Living Time enabled with optional links off");
  var utc=DateTime.UtcNow;
  var set=new List<Moment>();
  var first=TimeSample(utc.AddHours(-1),20);
  Check(StoreMoment(set,first)&&!StoreMoment(set,TimeSample(utc.AddHours(-1).AddSeconds(10),20)),"Duplicate layout is skipped");
  Check(StoreMoment(set,TimeSample(utc.AddHours(-1).AddSeconds(15),21))&&set.Count==1,"Rapid changes are combined");
  for(int k=0;k<105;k++)StoreMoment(set,TimeSample(utc.AddMinutes(k-105),k));
  Check(set.Count==96,"History stays bounded to 96 moments");
  var path=Path.Combine(folder,"FixtureHistory.dat");
  WriteHistory(path,set);
  var data=File.ReadAllBytes(path);var again=OpenTime(data);
  Check(again.Count==96&&again.Last().Items[1].Link=="https://example.org/guide"&&again[0].Items[2].Folder==@"C:\Projects","Windows account protection round trip");
  Check(!System.Text.Encoding.UTF8.GetString(data).Contains("example.org"),"History is not plaintext");
  checks.Add("96 sample moments with three windows each   "+data.Length+" bytes on disk");
  data[data.Length-4]^=1;bool corrupt=false;try{OpenTime(data);}catch{corrupt=true;}
  Check(corrupt,"Corrupt protected data rejected");
  Check(TrimTime(again,utc.AddDays(8))&&again.Count==0,"Seven-day expiry");
  WriteHistory(path,again);Check(!File.Exists(path),"Clear removes the history file");
  Check(SafeLink("example.org/reference")=="https://example.org/reference"&&SafeLink("file:///C:/a")==null&&SafeLink("javascript:alert(1)")==null&&SafeLink("https://example.org/?token=secret")==null&&SafeLink("https://a@b.com/")==null,"Only supported HTTPS addresses accepted");
  Check(!LocalFolder(@"\\server\files")&&LocalFolder(@"C:\Work")&&!LocalFolder(@"C:\Test:metadata"),"Reject nonlocal and invalid paths");
  Check(!TrustedTimeProgram(@"C:\Users\Downloads\update.exe")&&!TrustedTimeProgram(@"C:\Temp\sample.exe")&&!TrustedTimeProgram(Environment.SystemDirectory+@"\cmd.exe"),"Reject arbitrary program and script targets");
  Check(Sensitive("InPrivate")&&Sensitive("Incognito")&&Sensitive("Private Browsing")&&Sensitive("Password vault"),"Sensitive window filters");
  wins.Clear();p.Clock=true;p.Theme=11;p.Face=4;p.X=33;p.Y=58;p.Auto=false;p.Cards=true;p.Focus=false;theme=-1;
  Draw();Update();
  var gradient=new HashSet<Color>();
  foreach(int hr in new[]{2,6,10,16,19,22}){
   var at=DateTime.Today.AddHours(hr);double t;int i=SkyPhase(at,out t);gradient.Add(LightAt(i,t,0));
   Sunlight(at);
  }
  Check(gradient.Count==6,"Six different local-time lighting phases");
  var same=sunLayer.Background;Sunlight(DateTime.Today.AddHours(22).AddSeconds(1));
  Check(same==sunLayer.Background,"Within-minute lighting updates reuse the same frozen brush");
  OpenTimeView();Check(timeResume.Visibility==Visibility.Collapsed&&chosenTime==null,"No placeholder restore on first use");
  ScrubTime(0);Check((timeNow-timeShown).TotalHours==24,"Full day of lighting available with no history");
  CloseTime();Check(timeView==null&&group.Opacity==1&&widgets.Opacity==1,"Cancel restores clock and widgets");
  var toolbar=new ToolBar();
  var edit=new TextBox{Text="https://example.org/design",Width=221,Focusable=false};
  System.Windows.Automation.AutomationProperties.SetName(edit,"Address and search bar");
  toolbar.Items.Add(edit);
  var demo=new Window{Title="Living Time toolbar test",Content=toolbar,Width=310,Height=85,WindowStartupLocation=WindowStartupLocation.CenterScreen,ShowInTaskbar=false,ShowActivated=false};
  try{
   demo.Show();demo.UpdateLayout();var hwnd=new System.Windows.Interop.WindowInteropHelper(demo).Handle;
   var read=await Task.Run(()=>ReadAddress(hwnd));
   Check(read=="https://example.org/design","Read a sample address via a Windows accessibility toolbar");
  }finally{demo.Close();}
  bool shellTest=await Task.Run(delegate{
   object shell=null,collection=null;
   try{
    shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));collection=TimeProperty(shell,"Windows");
    return Convert.ToInt32(TimeProperty(collection,"Count"))>=0;
   }catch{return false;}finally{ReleaseTimeCom(collection);ReleaseTimeCom(shell);}
  });
  Check(shellTest,"File Explorer window collection available");
  DateTime example=DateTime.Today.AddHours(19).AddMinutes(24);
  if(example>DateTime.Now)example=example.AddDays(-1);
  history.Add(TimeSample(example.AddHours(-5).ToUniversalTime(),1));history.Add(TimeSample(example.ToUniversalTime(),2));
  WelcomeTime();RefreshTimeLink();ClockText(DateTime.Now);Sunlight(DateTime.Now);
  await Task.Delay(90);
  Check(welcoming&&timePill!=null&&timePill.ActualHeight>40,"Welcome back link appears below the clock");
  ExportDesktop(Path.Combine(folder,"Welcome.png"));
  var remembered=history.Last();history.Add(TimeSample(utc.AddMinutes(-2),3));
  OpenTimeView();await Task.Delay(110);
  Check(chosenTime==remembered,"Welcome retains the previous workspace while other apps start");
  history.RemoveAt(history.Count-1);
  Check(timeView!=null&&chosenTime==history.Last()&&timeResume.IsVisible&&timeCards.Children.Count==4,"Preview opens latest moment with three windows");
  var start=timeResume.TranslatePoint(new Point(0,0),canvas);
  Check(start.Y>60&&start.Y<h-p.Size-55,"Resume control clears both bars");
  ExportDesktop(Path.Combine(folder,"LivingTime.png"));
  StepTime(-1);Check(chosenTime==history[0],"Previous moment selection");
  StepTime(1);Check(chosenTime==history[1],"Next moment selection");
  var beforeTime=Stopwatch.StartNew();
  for(int i=0;i<240;i++)ScrubTime(i/239.0);
  beforeTime.Stop();checks.Add("240 timeline changes, UI logic only   "+beforeTime.ElapsedMilliseconds+" ms");
  Check(!restoring&&history.Count==2,"Scrubbing neither launches nor overwrites");
  SetPrivacy(true);OpenTimeView();Check(!RecordTime&&timeView==null&&timePill==null,"Privacy closes and hides Living Time");
  SetPrivacy(false);p.PauseTime=true;TimePrivacy();OpenTimeView();Check(chosenTime==null&&!RecordTime&&timeResume.Visibility==Visibility.Collapsed,"Pause hides captured history");
  p.PauseTime=false;CloseTime();RemoveTime(null,true,false);Check(history.All(m=>m.Items[1].Link==null),"Opting out deletes saved web links");
  RemoveTime(null,false,true);Check(history.All(m=>m.Items[2].Folder==null),"Opting out deletes saved paths");
  RemoveTime(history[0].Items[0].Exe);Check(history.All(m=>m.Items.Count==2),"Excluding an app also removes its old entries");
  Check(await RestoreMoment(history[0])==0,"Preview never launches absent programs");
  RemoveTime(null);Check(history.Count==0,"Clear all moments");
  Studio(11);await Task.Delay(140);Check(studio.IsVisible,"Living Time preferences and privacy switches open");ExportDesktop(Path.Combine(folder,"TimeSettings.png"));studio.Close();
  p.Living=false;Draw();OpenTimeView();Check(timeView==null&&timePill==null,"Switch off Living Time and retain the original clock");
 }
}
