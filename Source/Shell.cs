using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Input;
using System.Management;
using System.Threading.Tasks;
using F=System.Windows.Forms;
using Path=System.IO.Path;
public partial class Prefs{
 public bool Top=true,Running=true,Mono=false,Zoom=true,Peek=true,Speed=false,Left=false;
 public int Radius=22,Timing=176,Boost=54,Palette=0;
 public string Font="Segoe UI",Wallpaper="",Memo="",Reminder="";
 public long When=0;
 public List<string> Extra=new List<string>();
 public bool FloatScene=true;
}
partial class World{
 class Win{public IntPtr id;public int pid;public string name,path,label,app,key;}
 delegate bool Each(IntPtr id,IntPtr param);
 [DllImport("user32.dll")]static extern bool EnumWindows(Each cb,IntPtr param);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr id);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr id);
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr id);
 [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr id,int cmd);
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr id,int n);
 [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr id,int n);
 [DllImport("user32.dll")]static extern int GetWindowThreadProcessId(IntPtr id,out int pid);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr id,System.Text.StringBuilder t,int n);
 [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr id,int n,out int val,int sz);
 [DllImport("dwmapi.dll")]static extern int DwmRegisterThumbnail(IntPtr dst,IntPtr src,out IntPtr th);
 [DllImport("dwmapi.dll")]static extern int DwmUnregisterThumbnail(IntPtr th);
 [DllImport("dwmapi.dll")]static extern int DwmUpdateThumbnailProperties(IntPtr th,ref Thumb t);
 [StructLayout(LayoutKind.Sequential)]struct Thumb{public int flags;public FRect dest,src;public byte opacity;public int visible,client;}
 Window menuBar,fly,peek;TextBlock current,net,stamp;
 IntPtr prior,thumb;int self=Process.GetCurrentProcess().Id;
 List<Win> wins=new List<Win>();string signature="";DateTime netTime;
 long netBytes;string rate="";bool hot;
 Brush paper{get{return theme>=3?B("202330"):B("FAFBF7");}}
 Brush tint{get{return theme>=3?B("1FF2F6FF"):B("2099A6BB");}}

 int ms{get{return p.Motion?p.Timing:0;}}
 void Chord(params byte[] keys){if(poster)return;foreach(var k in keys)keybd_event(k,0,0,UIntPtr.Zero);foreach(var k in keys.Reverse())keybd_event(k,0,2,UIntPtr.Zero);}
 void Sys(string uri){if(poster)return;try{Process.Start(new ProcessStartInfo(uri){UseShellExecute=true});}catch{Notice("Unavailable on this PC");}}

 void SwitchTo(Win a,bool toggle=true){if(a==null)return;if(toggle&&a.id==prior&&!IsIconic(a.id)){ShowWindowAsync(a.id,6);return;}if(IsIconic(a.id))ShowWindowAsync(a.id,9);SetForegroundWindow(a.id);}
 void EndPeek(){if(thumb!=IntPtr.Zero){DwmUnregisterThumbnail(thumb);thumb=IntPtr.Zero;}if(peek!=null){peek.Close();peek=null;}}

 void Pin(string path){if((!Valid(path)&&!IsApp(path))||p.Extra.Contains(path)||p.Links.Contains(path))return;if(p.Extra.Count>=12){Notice("12 additional pins maximum");return;}p.Extra.Add(path);Save();BuildDock();}
 void Swap(int from,int to){var list=p.Links.Concat(p.Extra).ToArray();if(from==to||from<1||to<1||from==6||to==6||to>=list.Length||from>=list.Length)return;var t=list[from];list[from]=list[to];list[to]=t;p.Links=list.Take(7).ToArray();p.Extra=list.Skip(7).ToList();Save();BuildDock();}
 void Menu(Border b,Action<Action<string,Action>> fill){
 var m=new ContextMenu{Background=paper,Foreground=ink,Padding=new Thickness(5),PlacementTarget=b,Placement=PlacementMode.Top};
 fill((s,a)=>{var item=new MenuItem{Header=s,Padding=new Thickness(10,6,12,6)};item.Click+=delegate{a();};m.Items.Add(item);});m.IsOpen=true;}

 System.Windows.Media.Animation.ClockController drift;
 void Scene(int i){
 if(drift!=null){drift.Remove();drift=null;}
 sceneImage=Wallpaper(i);MakeMap();var brush=new ImageBrush(sceneImage){Stretch=Stretch.UniformToFill};
 SceneDetails(i);
 if(Background!=null&&p.Motion&&!poster){var layer=new Border{Background=Background,Width=w,Height=h,IsHitTestVisible=false};canvas.Children.Insert(0,layer);var a=new DoubleAnimation(1,0,TimeSpan.FromMilliseconds(ms*2));a.Completed+=delegate{layer.Background=null;canvas.Children.Remove(layer);};layer.BeginAnimation(OpacityProperty,a);}
 Background=brush;}

 void ShellTick(IntPtr fg,bool full,bool normal){

 if(wins.Any(x=>x.id==fg))prior=fg;else if(fg==handle)prior=IntPtr.Zero;
 var q=wins.Find(x=>x.id==prior);current.Text=q==null?"Arjeet’s World":q.name;
 if(p.Speed&&(DateTime.UtcNow-netTime).TotalSeconds>=2){try{
 long bytes=System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==System.Net.NetworkInformation.OperationalStatus.Up&&n.NetworkInterfaceType!=System.Net.NetworkInformation.NetworkInterfaceType.Loopback).Sum(n=>n.GetIPStatistics().BytesReceived);
 if(netBytes>0)rate="↓ "+Math.Max(0,(bytes-netBytes)/(DateTime.UtcNow-netTime).TotalSeconds/1024).ToString("0")+" KB/s    ";netBytes=bytes;netTime=DateTime.UtcNow;}catch{}}
 UpdateTray();net.Text=(p.Speed&&w>1220?rate+"    ":"")+(w>730?battery:"");
 stamp.Text=DateTime.Now.ToString(w>670?"ddd d MMM    h:mm tt":"h:mm tt");

 LiveTick(full||!normal||IsZoomed(fg)||active||(p.Eco&&q!=null));if(drift!=null){if(full||!normal||IsZoomed(fg)||active)drift.Pause();else drift.Resume();}
 if(p.When>0&&DateTime.UtcNow.Ticks>=p.When){p.When=0;Save();Notice("Reminder  •  "+p.Reminder);if(!privateView&&tray!=null)tray.ShowBalloonTip(4000,NameApp,p.Reminder,F.ToolTipIcon.Info);}
 }
 void Dismiss(){if(fly!=null){var a=fly;fly=null;a.Close();}}
 void Run(Action a){Dismiss();Dispatcher.BeginInvoke(a,DispatcherPriority.ContextIdle);}
 Border Tile(string label,Action a){var b=Btn(label,()=>Run(a),tint,ink,14,12,10);((TextBlock)b.Child).TextTrimming=TextTrimming.CharacterEllipsis;return b;}
 TextBox Field(string text){return new TextBox{Text=text,Background=tint,Foreground=ink,BorderThickness=new Thickness(0),Padding=new Thickness(12,9,12,9),Margin=new Thickness(3),FontSize=16,CaretBrush=ink};}
 void Panel(int page){
 if(page==0||page==6){Spotlight(page==6);return;}
 Dismiss();var a=Float();fly=a;a.ShowActivated=true;a.Width=Math.Min(w-28,420);a.SizeToContent=SizeToContent.Height;
 a.Top=p.Island?46:TopHeight+7;a.Left=page==5?9:w-a.Width-9;
 var stack=new StackPanel();var root=Box(stack,Pane(theme>=3),20,17,16);Rim(root);

 var titleRow=new DockPanel();FrameworkElement close=page==1?(FrameworkElement)ControlClose():Tool("✕",Dismiss);DockPanel.SetDock(close,Dock.Right);titleRow.Children.Add(close);
 if(page==1){var edit=Btn("Edit",()=>Run(()=>Studio(10)),tint,ink,12,10,4);DockPanel.SetDock(edit,Dock.Right);titleRow.Children.Add(edit);}
 titleRow.Children.Add(T(new[]{"Search","Control Centre","Today","Windows","Downloads","Arjeet’s World"}[page],22,ink));stack.Children.Add(titleRow);
 var body=new StackPanel{Margin=new Thickness(0,9,0,0)};stack.Children.Add(new ScrollViewer{Content=body,MaxHeight=h-a.Top-100,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
 Action<string,Action> item=(label,action)=>body.Children.Add(Tile(label,action));
 TextBox focusBox=null;

 if(page==1)ControlsPanel(body);
 if(privateView&&(page==2||page==4)){item("Leave Privacy to view personal items",()=>SetPrivacy(false));}
 else if(page==2){
 body.Children.Add(new Calendar{SelectedDate=DateTime.Today,HorizontalAlignment=HorizontalAlignment.Center});

 var note=Field(p.Memo);note.Height=98;note.AcceptsReturn=true;note.TextWrapping=TextWrapping.Wrap;note.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
 body.Children.Add(T("  Quick note   ·   saved locally",13,ink));body.Children.Add(note);
 a.Closed+=delegate{if(p.Memo!=note.Text){p.Memo=note.Text;Save();}};
 var reminder=Field(p.Reminder);reminder.MaxLength=100;body.Children.Add(T("  Reminder",13,ink));body.Children.Add(reminder);
 var times=Row();foreach(int n in new[]{5,15,30,60})times.Children.Add(Tile(n+"m",()=>{p.Reminder=string.IsNullOrWhiteSpace(reminder.Text)?"Take a break":reminder.Text;p.When=DateTime.UtcNow.AddMinutes(n).Ticks;Save();RefreshWidgets();Notice("Reminder set");}));body.Children.Add(times);
 if(p.When>0)item("Cancel reminder • "+new DateTime(p.When,DateTimeKind.Utc).ToLocalTime().ToString("HH:mm"),()=>{p.When=0;Save();});}
 if(page==3){
 var q=wins.Find(x=>x.id==prior);if(q!=null){var snap=Row();foreach(var pair in new[]{"Left","Right","Maximize","Minimize"})snap.Children.Add(Tile(pair,()=>{if(pair=="Minimize")ShowWindowAsync(q.id,6);else if(pair=="Maximize")ShowWindowAsync(q.id,3);else{SwitchTo(q,false);Chord(91,(byte)(pair=="Left"?37:39));}}));body.Children.Add(snap);}
 var desks=Row();desks.Children.Add(Tile("‹ Desktop",()=>Chord(91,17,37)));desks.Children.Add(Tile("New desktop",()=>Chord(91,17,68)));desks.Children.Add(Tile("Desktop ›",()=>Chord(91,17,39)));body.Children.Add(desks);
 item("Task View  /  Virtual desktops",()=>Chord(91,9));item("Show desktop",Reveal);
 foreach(var v in wins)item((IsIconic(v.id)?"–  ":"●  ")+(privateView?v.name:v.label),()=>SwitchTo(v,false));}
 if(page==4&&!privateView){var d=Downloads();item("Open Downloads",()=>Launch(d));try{foreach(var f in new DirectoryInfo(d).EnumerateFileSystemInfos().OrderByDescending(x=>x.LastWriteTime).Take(15))item(f.Name,()=>Process.Start("explorer.exe","/select,\""+f.FullName+"\""));}catch{}}
 if(page==5){
 item("Modes & Spaces    ·    Ctrl + Alt + J",Modes);
 var target=wins.Find(x=>x.id==prior);
 if(target!=null){
  item("Bring forward    ·    "+target.name,()=>SwitchTo(target,false));
  var commands=Row();
  commands.Children.Add(Tile("Left",()=>SnapTo(target,0)));commands.Children.Add(Tile("Right",()=>SnapTo(target,1)));
  commands.Children.Add(Tile(IsZoomed(target.id)?"Restore":"Maximize",()=>ShowWindowAsync(target.id,IsZoomed(target.id)?9:3)));
  commands.Children.Add(Tile("Minimize",()=>ShowWindowAsync(target.id,6)));body.Children.Add(commands);
 }
 item("Overview",()=>Overview());item("Power",PowerMenu);item("Glass Files",()=>OpenFiles(null));item("Applications",()=>Panel(6));item("Start menu",StartMenu);item("Windows Start",()=>Key(91));item("Windows Search",()=>Chord(91,83));item("Keyboard language",()=>Chord(91,32));item("Open Studio",()=>Studio());item("Personalize desktop",()=>Studio(6));item("Task Manager",()=>Chord(17,16,27));item("Snap layouts   •   Win + Z",()=>Chord(91,90));item("System tray   •   Win + B",()=>Chord(91,66));item("Windows settings",()=>Sys("ms-settings:"));item("Clean desktop",()=>{clean=!clean;Update();});item("Restore desktop and exit",Close);}
 a.Closed+=delegate{if(fly==a)fly=null;};a.Content=root;a.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Escape)Dismiss();};a.Deactivated+=delegate{if(fly==a&&!poster)Dispatcher.BeginInvoke(new Action(()=>{if(fly==a&&!a.IsActive)Dismiss();}));};a.Show();a.Activate();if(focusBox!=null)focusBox.Focus();
 if(p.Motion){root.RenderTransform=new TranslateTransform();root.RenderTransform.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(-9,0,TimeSpan.FromMilliseconds(ms)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});Fade(root);}}
 static string Downloads(){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads");}
 List<string> files=new List<string>();bool indexing;
 Action refreshResults;void Index(){
 if(poster||indexing||files.Count>0)return;indexing=true;Task.Run(delegate{var found=new List<string>();foreach(string folder in new[]{Environment.GetFolderPath(Environment.SpecialFolder.Programs),Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),Environment.GetFolderPath(Environment.SpecialFolder.Recent),Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),Downloads()})
 try{found.AddRange(Directory.EnumerateFileSystemEntries(folder,"*",folder.EndsWith("Programs",StringComparison.OrdinalIgnoreCase)?SearchOption.AllDirectories:SearchOption.TopDirectoryOnly).Where(f=>!f.EndsWith(".ini",StringComparison.OrdinalIgnoreCase)).Take(650));}catch{}
 Dispatcher.BeginInvoke(new Action(()=>{files=found.Distinct().ToList();indexing=false;if(refreshResults!=null)refreshResults();}));});}
 string Calc(string q){if(q.Length>0&&q.Length<=70&&q.All(c=>"0123456789+*/.() -%".Contains(c)))try{return Convert.ToString(new System.Data.DataTable().Compute(q,""));}catch{}return "";}

 void Personal(StackPanel body,Action<string,bool,Action<bool>> check,Action<string,int,int,int,Action<int>> slider,Brush pale,Brush dark){
 check("Slow wallpaper movement",p.FloatScene,v=>{p.FloatScene=v;theme=-1;});check("Top menu bar",p.Top,v=>p.Top=v);check("Network download rate",p.Speed,v=>p.Speed=v);check("Running windows in dock",p.Running,v=>p.Running=v);check("Hover window previews",p.Peek,v=>p.Peek=v);
 check("Monochrome icons",p.Mono,v=>p.Mono=v);check("Magnify dock icons",p.Zoom,v=>p.Zoom=v);check("Align dock to the left",p.Left,v=>p.Left=v);
 slider("Magnification (%)",10,60,p.Boost,v=>p.Boost=v);slider("Corner radius",0,38,p.Radius,v=>p.Radius=v);slider("Animation duration (ms)",80,450,p.Timing,v=>p.Timing=v);
 var fonts=Row();foreach(string font in new[]{"Segoe UI","Georgia","Calibri","Consolas"})fonts.Children.Add(Btn(font,()=>{p.Font=font;p.TimeFont=Array.IndexOf(faceFonts,font);Save();Draw();},pale,dark));body.Children.Add(fonts);
 var colors=Row();foreach(string c in new[]{"Auto","Jade","Sky","Rose","Amber"}){int j=colors.Children.Count;colors.Children.Add(Btn(c,()=>{p.Palette=j;Save();Draw();},pale,dark));}body.Children.Add(colors);
 body.Children.Add(Btn("Choose local wallpaper",delegate{var dlg=new Microsoft.Win32.OpenFileDialog{Filter="Pictures|*.jpg;*.png;*.jpeg;*.bmp"};if(dlg.ShowDialog()==true){p.Wallpaper=dlg.FileName;theme=-1;Save();Draw();}},pale,dark));
 body.Children.Add(Btn("Return to scheduled wallpapers",delegate{p.Wallpaper="";p.Auto=true;theme=-1;Save();Draw();},pale,dark));
 body.Children.Add(T("Profiles include appearance and shortcuts only.",14,dark));
 body.Children.Add(Btn("Export style profile",()=>Profile(true),pale,dark));body.Children.Add(Btn("Load local style profile",()=>Profile(false),pale,dark));}
 void Profile(bool save){try{
 if(save){var d=new Microsoft.Win32.SaveFileDialog{FileName="WorldStyle.xml",Filter="Style|*.xml"};if(d.ShowDialog()==true){var copy=(Prefs)typeof(object).GetMethod("MemberwiseClone",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(p,null);copy.Spaces=new List<SavedSpace>();copy.CalendarSource="";copy.Favorites=new List<string>();copy.Shelf=new List<string>();copy.City=copy.Memo=copy.Reminder="";copy.When=0;using(var f=File.Create(d.FileName))ser.Serialize(f,copy);}}
 else{var d=new Microsoft.Win32.OpenFileDialog{Filter="Style|*.xml"};if(d.ShowDialog()==true){if(new FileInfo(d.FileName).Length>65536)throw new Exception();Prefs q;using(var f=File.OpenRead(d.FileName))q=(Prefs)ser.Deserialize(f);
 if(q.Size<28||q.Size>58||q.Timing<80||q.Timing>450||q.Theme<0||q.Theme>=names.Length||q.Palette<0||q.Palette>4||q.Radius<0||q.Radius>38||q.Boost<10||q.Boost>60||q.Glass<10||q.Glass>100||q.Links.Length!=7||q.Extra.Count>12||q.Links.Concat(q.Extra).Any(x=>string.IsNullOrWhiteSpace(x))||!new[]{"Segoe UI","Georgia","Calibri","Consolas"}.Contains(q.Font))throw new Exception();
 if(MessageBox.Show("Load this profile and its shortcuts? Only use profiles you trust.",NameApp,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 q.CalendarSource=p.CalendarSource;q.Favorites=p.Favorites;q.Spaces=p.Spaces;q.City=p.City;q.Shelf=p.Shelf;q.Hide=p.Hide;q.Memo=p.Memo;q.Reminder=p.Reminder;q.When=p.When;Normalize(q);p=q;theme=-1;Save();Draw();Studio(6);}}}catch{MessageBox.Show("Unable to read or save this style.",NameApp);}}
 ImageSource Wallpaper(int i){if(!string.IsNullOrEmpty(p.Wallpaper)&&File.Exists(p.Wallpaper))try{var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.DecodePixelWidth=(int)Math.Min(Px(w),3840);b.UriSource=new Uri(p.Wallpaper);b.EndInit();b.Freeze();return b;}catch{}if(i>=8)return Vista(i,Math.Min(p.Eco?1480:2560,Math.Max(980,Px(w))));return Photo(i,(int)Math.Min(p.Eco?1440:3200,Math.Max(Px(w),Px(h)*1.6)));}
}
