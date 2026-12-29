using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using UIA=System.Windows.Automation;

public partial class Prefs {
 public bool Living=true,LivingSky=true,PauseTime=false,TimeLinks=false,TimeFolders=true,TimeWelcome=true;
 public List<string> TimeSkip=new List<string>();
}
public class TimeApp {
 public SavedPart Bounds;
 public string Name,Exe,Folder,Link;
}
public class Moment {
 public long Utc;
 public List<TimeApp> Items=new List<TimeApp>();
}
partial class World {
 const int MaxMoments=96;
 readonly List<Moment> history=new List<Moment>();
 string TimelineFile {get{return Path.Combine(dir,"LivingTime.dat");}}
 bool recording,restoring,welcoming,timeReadError;
 int timeEpoch;
 DateTime nextCapture,nextTrim,lastTick,returnAt;
 Moment returnMoment;
 Task lastWrite;
 [StructLayout(LayoutKind.Sequential)]struct TimeInput{public uint Size,When;}
 [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref TimeInput info);
 static uint IdleTime(){
  var i=new TimeInput{Size=8};
  return GetLastInputInfo(ref i)?unchecked((uint)Environment.TickCount-i.When):0;
 }
 bool RecordTime {get{return p.Living&&!privateView&&!p.PauseTime&&!closed;}}
 static byte[] SealTime(List<Moment> items){
  var data=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(items));
  return ProtectedData.Protect(data,null,DataProtectionScope.CurrentUser);
 }
 static List<Moment> OpenTime(byte[] data){
  var json=Encoding.UTF8.GetString(ProtectedData.Unprotect(data,null,DataProtectionScope.CurrentUser));
  return new JavaScriptSerializer().Deserialize<List<Moment>>(json);
 }
 static DateTime LocalMoment(Moment m){return new DateTime(m.Utc,DateTimeKind.Utc).ToLocalTime();}
 static bool TrimTime(List<Moment> items,DateTime utc){
  int before=items.Count;
  items.RemoveAll(m=>m==null||m.Utc<utc.AddDays(-7).Ticks||m.Utc>utc.AddMinutes(1).Ticks||m.Items==null||
    m.Items.Count==0||m.Items.Count>8||m.Items.Any(i=>i==null||i.Bounds==null||String.IsNullOrEmpty(i.Bounds.Key)||String.IsNullOrEmpty(i.Exe)));
  if(items.Count>MaxMoments)items.RemoveRange(0,items.Count-MaxMoments);
  return before!=items.Count;
 }
 static void WriteHistory(string file,List<Moment> items){
  string temp=file+".new";
  if(items.Count==0){File.Delete(temp);File.Delete(file);return;}
  File.WriteAllBytes(temp,SealTime(items));
  if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
 }
 void SaveTime(){
  if(poster)return;
  var snapshot=history.ToList();var file=TimelineFile;
  var before=lastWrite;
  lastWrite=Task.Run(async delegate{
   if(before!=null)await before.ConfigureAwait(false);
   try{WriteHistory(file,snapshot);}
   catch{ReportSaveFailure();}
  });
 }
 void ReportSaveFailure(){Dispatcher.BeginInvoke(new Action(()=>{if(!closed){timeReadError=true;Notice("Could not save Living Time");}}));}
 void LoadTime(){
  if(p.TimeSkip==null)p.TimeSkip=new List<string>();
  if(!File.Exists(TimelineFile))return;
  try{
   if(new FileInfo(TimelineFile).Length>2300000)throw new InvalidDataException();
   history.AddRange(OpenTime(File.ReadAllBytes(TimelineFile)));
   if(TrimTime(history,DateTime.UtcNow))SaveTime();
   WelcomeTime();
  }catch{timeReadError=true;history.Clear();}
 }
 void WelcomeTime(){
  welcoming=RecordTime&&p.TimeWelcome&&history.Count>0;
  returnMoment=welcoming?history.Last():null;returnAt=DateTime.MinValue;
 }
 void TimePrivacy(){
  ++timeEpoch;welcoming=false;returnMoment=null;CloseTime();nextCapture=DateTime.UtcNow.AddSeconds(4);
 }
 void EndTime(){
  ++timeEpoch;
  if(lastWrite!=null)try{lastWrite.Wait(1200);}catch{}
 }
 void RemoveTime(string exe,bool linksOnly=false,bool foldersOnly=false){
  TimePrivacy();
  if(exe==null&&!linksOnly&&!foldersOnly){history.Clear();timeReadError=false;}
  else{
   // Replace records instead of editing a snapshot being written on a worker.
   foreach(var m in history.ToArray()){
    var updated=new Moment{Utc=m.Utc};
    foreach(var i in m.Items){
     if(exe!=null&&String.Equals(exe,i.Exe,StringComparison.OrdinalIgnoreCase))continue;
     updated.Items.Add(new TimeApp{Bounds=i.Bounds,Name=i.Name,Exe=i.Exe,Link=linksOnly?null:i.Link,Folder=foldersOnly?null:i.Folder});
    }
    history[history.IndexOf(m)]=updated;
   }
   TrimTime(history,DateTime.UtcNow);
  }
  SaveTime();
 }
 static bool SameTime(Moment a,Moment b){
  if(a==null||a.Items.Count!=b.Items.Count)return false;
  for(int k=0;k<b.Items.Count;k++){
   var i=a.Items[k];var j=b.Items[k];var s=i.Bounds;var t=j.Bounds;
   if(i.Link!=j.Link||i.Folder!=j.Folder||s.Key!=t.Key||s.Process!=t.Process||s.Window!=t.Window||s.Zoom!=t.Zoom||
      Math.Abs(s.X-t.X)+Math.Abs(s.Y-t.Y)+Math.Abs(s.Width-t.Width)+Math.Abs(s.Height-t.Height)>.016)return false;
  }
  return true;
 }
 static bool StoreMoment(List<Moment> list,Moment m){
  if(m.Items.Count==0)return false;
  var last=list.LastOrDefault();
  if(last!=null){
   var elapsed=TimeSpan.FromTicks(m.Utc-last.Utc);
   if(SameTime(last,m)&&elapsed.TotalMinutes<30&&elapsed.TotalMinutes>=0){
    if(elapsed.TotalMinutes<10)return false;
    list.RemoveAt(list.Count-1);
   }else if(elapsed.TotalSeconds<25&&elapsed.TotalSeconds>=0)list.RemoveAt(list.Count-1);
  }
  list.Add(m);TrimTime(list,new DateTime(m.Utc,DateTimeKind.Utc));return true;
 }
 static bool Sensitive(string title){
  return Regex.IsMatch(title??"","incognito|inprivate|private (browsing|window|tab)|guest mode|password|passkey|one.time code|keepass|bitwarden|1password|lastpass|authenticator",RegexOptions.IgnoreCase);
 }
 bool SkipTime(Win a){
  return a==null||String.IsNullOrWhiteSpace(a.path)||a.path.StartsWith(@"\\")||Sensitive(a.label)||Sensitive(a.name)||Sensitive(Path.GetFileName(a.path))
   ||p.TimeSkip.Contains(a.path,StringComparer.OrdinalIgnoreCase);
 }
 static string SafeLink(string value){
  if(String.IsNullOrWhiteSpace(value)||value.Length>700||value.IndexOfAny(new[]{'?','#','"',(char)92,'@'})>=0||value.Any(Char.IsWhiteSpace))return null;
  if(!value.Contains("://"))value="https://"+value;
  Uri url;
  if(!Uri.TryCreate(value,UriKind.Absolute,out url)||url.Scheme!="https"||url.UserInfo!=""||url.IsLoopback||url.HostNameType!=UriHostNameType.Dns||
    !url.Host.Contains(".")||!url.IsDefaultPort||Sensitive(value)||Regex.IsMatch(value,"token|auth|login|signin|sign-in|reset|account|session|/private|oauth|[a-z0-9_-]{36,}",RegexOptions.IgnoreCase))return null;
  return url.AbsoluteUri;
 }
 static string ReadAddress(IntPtr hwnd){
  // Look only in the browser toolbar. Never read document text or enumerate tab contents.
  try{
   var root=UIA.AutomationElement.FromHandle(hwnd);
   var field=new UIA.PropertyCondition(UIA.AutomationElement.ControlTypeProperty,UIA.ControlType.Edit);
   var walker=UIA.TreeWalker.ControlViewWalker;
   var todo=new Queue<Tuple<UIA.AutomationElement,int>>();todo.Enqueue(Tuple.Create(root,0));
   int visited=0;
   while(todo.Count>0&&visited<100){
    var parent=todo.Dequeue();
    var child=walker.GetFirstChild(parent.Item1);
    while(child!=null&&visited++<100){
     var type=child.Current.ControlType;
     if(type==UIA.ControlType.ToolBar){
      var edit=child.FindFirst(UIA.TreeScope.Descendants,field);
      if(edit!=null&&!edit.Current.IsPassword&&!edit.Current.HasKeyboardFocus&&
        (Regex.IsMatch(edit.Current.Name??"","address|enter url",RegexOptions.IgnoreCase)||edit.Current.AutomationId=="urlbar-input")){
       object v;
       if(edit.TryGetCurrentPattern(UIA.ValuePattern.Pattern,out v))return SafeLink(((UIA.ValuePattern)v).Current.Value);
      }
     }else if(type!=UIA.ControlType.Document&&type!=UIA.ControlType.Tab&&type!=UIA.ControlType.TabItem&&parent.Item2<7)
       todo.Enqueue(Tuple.Create(child,parent.Item2+1));
     child=walker.GetNextSibling(child);
    }
   }
  }catch{}
  return null;
 }
 static bool LocalFolder(string s){
  return !String.IsNullOrWhiteSpace(s)&&s.Length<500&&Regex.IsMatch(s,@"^[A-Za-z]:\\")&&!s.Substring(2).Contains(":")&&!s.Contains("\"")&&!s.Any(Char.IsControl);
 }
 static void ReleaseTimeCom(object value){if(value!=null&&Marshal.IsComObject(value))Marshal.ReleaseComObject(value);}
 static object TimeProperty(object o,string key,params object[] args){
  return o.GetType().InvokeMember(key,System.Reflection.BindingFlags.GetProperty|System.Reflection.BindingFlags.InvokeMethod,null,o,args,CultureInfo.InvariantCulture);
 }
 static Dictionary<long,string> TimePaths(){
  var paths=new Dictionary<long,string>();
  object shell=null,collection=null;
  try{
   shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
   collection=TimeProperty(shell,"Windows");
   int count=Math.Min(32,Convert.ToInt32(TimeProperty(collection,"Count")));
   for(int i=0;i<count;i++){
    object item=null;
    try{
     item=TimeProperty(collection,"Item",i);
     var path=new Uri((string)TimeProperty(item,"LocationURL"));
     if(path.IsFile&&!path.IsUnc&&LocalFolder(path.LocalPath))paths[Convert.ToInt64(TimeProperty(item,"HWND"))]=path.LocalPath;
    }catch{}finally{ReleaseTimeCom(item);}
   }
  }catch{}finally{ReleaseTimeCom(collection);ReleaseTimeCom(shell);}
  return paths;
 }
 static bool IsFolderApp(string exe){return String.Equals(exe,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),StringComparison.OrdinalIgnoreCase);}
 Moment CollectTime(IntPtr fg,DateTime now){
  Moment m=new Moment{Utc=now.Ticks};
  var front=wins.Find(a=>a.id==fg);
  if(SkipTime(front))return m;
  var work=SystemParameters.WorkArea;
  foreach(var a in wins.OrderByDescending(x=>x==front)){
   if(SkipTime(a))continue;
   var bounds=CapturePart(a,work);
   if(bounds==null||bounds.X>=1||bounds.Y>=1||bounds.X+bounds.Width<=0||bounds.Y+bounds.Height<=0)continue;
   var name=a.name==a.label?Path.GetFileNameWithoutExtension(a.path):a.name;
   if(String.IsNullOrWhiteSpace(name)||name.Length>70)name=Path.GetFileNameWithoutExtension(a.path);
   m.Items.Add(new TimeApp{Name=name,Exe=a.path,Bounds=bounds});
   if(m.Items.Count==8)break;
  }
  return m;
 }
 async void CaptureTime(IntPtr fg,DateTime now){
  if(recording||restoring||!RecordTime||poster)return;
  recording=true;int epoch=timeEpoch;
  try{
   var m=CollectTime(fg,now);
   if(m.Items.Count==0)return;
   bool folders=p.TimeFolders&&m.Items.Any(a=>IsFolderApp(a.Exe));
   bool link=p.TimeLinks&&m.Items[0].Bounds.Window==fg.ToInt64()&&IsBrowser(wins.First(a=>a.id==fg));
   if(folders||link)await Task.Run(delegate{
    if(folders){
     var paths=TimePaths();
     foreach(var item in m.Items)if(IsFolderApp(item.Exe))paths.TryGetValue(item.Bounds.Window,out item.Folder);
    }
    if(link&&GetForegroundWindow()==fg)m.Items[0].Link=ReadAddress(fg);
   });
   if(epoch!=timeEpoch||!RecordTime||restoring||timeView!=null||GetForegroundWindow()!=fg)return;
   if(StoreMoment(history,m)){
    SaveTime();if(welcoming&&!history.Contains(returnMoment)){welcoming=false;returnMoment=null;RefreshTimeLink();}
   }
  }catch{}finally{recording=false;}
 }
 void LivingTick(IntPtr fg){
  if(poster||closed)return;
  var now=DateTime.UtcNow;
  if(now>=nextTrim){nextTrim=now.AddMinutes(10);if(TrimTime(history,now)){SaveTime();CloseTime();RefreshTimeLink();}}
  if(!p.Living)return;
  uint idle=IdleTime();
  if(idle>1800000){lastTick=now.AddMinutes(-31);return;}
  bool away=lastTick!=default(DateTime)&&(now-lastTick).TotalMinutes>=30;
  if(away){CloseTime();WelcomeTime();RefreshTimeLink();}
  lastTick=now;
  if(welcoming&&homeBehind&&returnAt==DateTime.MinValue)returnAt=now.AddMinutes(4);
  if(welcoming&&returnAt!=DateTime.MinValue&&now>=returnAt){welcoming=false;returnMoment=null;RefreshTimeLink();}
  if(timeView!=null){if(!homeBehind&&!timeDrag&&wins.Any(a=>a.id==fg))CloseTime();return;}
  if(!RecordTime||idle>90000||homeBehind||now<nextCapture||restoring||recording)return;
  if(welcoming&&returnMoment!=null&&(now.Ticks-returnMoment.Utc)<TimeSpan.FromSeconds(26).Ticks)return;
  nextCapture=now.AddSeconds(p.Eco?12:6);
  CaptureTime(fg,now);
 }

 static bool IsPackagedTime(TimeApp item){
  return item.Exe.IndexOf(@"\WindowsApps\",StringComparison.OrdinalIgnoreCase)>=0&&Regex.IsMatch(item.Bounds.Key,@"^app:[a-zA-Z0-9._-]+_[a-zA-Z0-9]+![a-zA-Z0-9._-]+$");
 }
 static bool TrustedTimeProgram(string exe){
  if(!LocalFolder(exe)||!String.Equals(Path.GetFullPath(exe),exe,StringComparison.OrdinalIgnoreCase)||!exe.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return false;
  string name=Path.GetFileNameWithoutExtension(exe).ToLowerInvariant();
  if(Regex.IsMatch(name,"setup|updat|install|unins|helper|powershell|pwsh|cmd|conhost|script|rundll|mshta|regedit|restart|shutdown|launcher|remov|elevat"))return false;
  foreach(var root in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs")}){
   if(root!=""&&exe.StartsWith(root+@"\",StringComparison.OrdinalIgnoreCase))return true;
  }
  return exe.Equals(Path.Combine(Environment.SystemDirectory,"notepad.exe"),StringComparison.OrdinalIgnoreCase)||
    exe.Equals(Path.Combine(Environment.SystemDirectory,"mspaint.exe"),StringComparison.OrdinalIgnoreCase);
 }
 static void StartTimeProgram(string exe,string args){
  using(var process=Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe)})){}
 }
 static bool StartsTime(TimeApp item,bool folder,string url){
  try{
   if(folder&&IsFolderApp(item.Exe)&&LocalFolder(item.Folder)&&Directory.Exists(item.Folder)){
    StartTimeProgram(item.Exe,"\""+Path.Combine(item.Folder,".")+"\"");return true;
   }
   if(IsPackagedTime(item)){
    StartTimeProgram(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),@"shell:AppsFolder\"+item.Bounds.Key.Substring(4));return true;
   }
   if(TrustedTimeProgram(item.Exe)&&File.Exists(item.Exe)){
    StartTimeProgram(item.Exe,url==null?"":"\""+url+"\"");return true;
   }
  }catch{}
  return false;
 }
 static bool SameExe(Win window,TimeApp item){return window!=null&&String.Equals(window.path,item.Exe,StringComparison.OrdinalIgnoreCase);}
 Win TimeMatch(TimeApp item,Dictionary<long,string> paths){
  if(paths!=null&&IsFolderApp(item.Exe)&&LocalFolder(item.Folder)){
   return wins.FirstOrDefault(a=>SameExe(a,item)&&paths.ContainsKey(a.id.ToInt64())&&String.Equals(paths[a.id.ToInt64()],item.Folder,StringComparison.OrdinalIgnoreCase));
  }
  var win=MatchPart(item.Bounds);
  return SameExe(win,item)?win:null;
 }
 async void ResumeTime(){
  var moment=chosenTime;
  if(moment==null||restoring||!RecordTime||!history.Contains(moment))return;
  CloseTime();await RestoreMoment(moment);
 }
 async Task<int> RestoreMoment(Moment moment){
  if(restoring||!RecordTime)return 0;
  restoring=true;int epoch=++timeEpoch;
  int placed=0,launched=0;
  try{
   if(!poster)Scan(true);
   var used=new HashSet<Win>();
   var targets=new Dictionary<TimeApp,Win>();
   var waiting=new List<TimeApp>();
   var initial=new HashSet<IntPtr>(wins.Select(a=>a.id));
   var launchedExe=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   Dictionary<long,string> paths=null;
   if(!poster&&p.TimeFolders&&moment.Items.Any(a=>LocalFolder(a.Folder)))paths=await Task.Run(()=>TimePaths());
   foreach(var item in moment.Items){
    if(!RecordTime||timeEpoch!=epoch)return placed;
    Win target=TimeMatch(item,paths);
    if(target!=null&&(SkipTime(target)||!used.Add(target)))continue;
    if(target!=null)targets[item]=target;
    if(poster)continue;
    bool folder=p.TimeFolders&&LocalFolder(item.Folder)&&IsFolderApp(item.Exe);
    var url=p.TimeLinks&&IsBrowser(new Win{path=item.Exe})?SafeLink(item.Link):null;
    if(url!=null&&target!=null){
     var existing=await Task.Run(()=>ReadAddress(target.id));
     if(url==existing)url=null;
    }
    if(!RecordTime||timeEpoch!=epoch)return placed;
    if(target!=null&&url==null)continue;
    if(!folder&&(wins.Any(a=>SameExe(a,item))&&target==null||!launchedExe.Add(item.Exe)))continue;
    if(await Task.Run(()=>StartsTime(item,folder,url))){
     launched++;
     if(target==null)waiting.Add(item);
    }
   }
   for(int count=0;waiting.Count>0&&count<13;count++){
    await Task.Delay(275);
    if(!RecordTime||timeEpoch!=epoch)return placed;
    Scan(true);
    if(waiting.Any(i=>LocalFolder(i.Folder))&&count%3==0)paths=await Task.Run(()=>TimePaths());
    foreach(var item in waiting.ToList()){
     var a=TimeMatch(item,paths);
     if(a==null&&!LocalFolder(item.Folder))a=wins.FirstOrDefault(v=>SameExe(v,item)&&!initial.Contains(v.id)&&!used.Contains(v));
     if(a!=null&&!initial.Contains(a.id)&&!SkipTime(a)&&used.Add(a)){targets[item]=a;waiting.Remove(item);}
    }
   }
   Win front=null;
   foreach(var item in moment.Items.AsEnumerable().Reverse()){
    if(!RecordTime||timeEpoch!=epoch)return placed;
    Win target;
    if(targets.TryGetValue(item,out target)&&await PlacePart(target,item.Bounds)){
     placed++;front=target;
     if(!poster)SetWindowPos(target.id,IntPtr.Zero,0,0,0,0,0x0013);
    }
   }
   if(!poster&&RecordTime&&epoch==timeEpoch){
    if(front!=null)SwitchTo(front,false);
    Notice("Living Time   ·   "+placed+" of "+moment.Items.Count+" placed"+(launched>0?"   ·   "+launched+" opened":""));
   }
  }catch{if(!poster)Notice("Some windows could not be restored");}
  finally{restoring=false;nextCapture=DateTime.UtcNow.AddSeconds(15);}
  return placed;
 }
}
