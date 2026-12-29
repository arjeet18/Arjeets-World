using System;
using System.IO;
using System.Linq;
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
using System.Xml.Serialization;
using Windows.Media.Control;
using F=System.Windows.Forms;
using Path=System.IO.Path;
[assembly:System.Reflection.AssemblyTitle("Arjeet’s World")]
[assembly:System.Reflection.AssemblyProduct("Arjeet’s World")]
[assembly:System.Reflection.AssemblyVersion("7.0.0.0")]
public partial class Prefs{
 public bool Auto=false,Eco=true,Motion=true,Hide=true,Focus=false,Clock=true,Island=true,Smart=true,Music=true,Alerts=true,AutoHideTop=true,ShowDock=true;
 public int Theme=14,Glass=26,Size=44;
 public double X=-1,Y=80;
 public string[] Links={"start","explorer","chrome","edge","store","settings","studio"};

}
partial class World:Window{
 const string NameApp="Arjeet’s World";
 static string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ArjeetsWorld"),config=Path.Combine(dir,"glass70.xml"),recover=Path.Combine(dir,"taskbar.restore");
 static string[] names={"Mist","Serenity","Golden Hour","Afterglow","Midnight","Paper Tide","Blue Hour","Solar Flare","Midnight Ocean","Aurora","Rainy Window","Japanese Zen","Liquid Titanium","Cosmic","Sunset Valley","Monochrome"};

 static XmlSerializer ser {get{return new XmlSerializer(typeof(Prefs));}}
 Prefs p=new Prefs();
 bool poster,closed,clean,expanded,active,dragging;
 int theme=-1,seconds=1500,length=1500,vol=-1,ac=-1;
 DateTime due,until,refresh;
 string alert="",title="",battery="";
 Canvas canvas=new Canvas();StackPanel group=new StackPanel();TextBlock clock,date,remaining,info;
 Border focus,bar;Window dock,isle,studio;
 DispatcherTimer tick=new DispatcherTimer();F.NotifyIcon tray;GlobalSystemMediaTransportControlsSessionManager mgr;
 Brush ink,accent,glass;double w,h;IntPtr handle;
 [StructLayout(LayoutKind.Sequential)]struct AppBar{public int size;public IntPtr hwnd;public uint callback,edge;public int l,t,r,b;public IntPtr data;}
 [DllImport("shell32.dll")]static extern UIntPtr SHAppBarMessage(uint msg,ref AppBar data);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr h);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out FRect r);
 struct FRect{public int l,t,r,b;}
 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")]static extern void keybd_event(byte vk,byte scan,uint flags,UIntPtr data);
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int cx,int cy,uint flags);
 static void Key(byte k){keybd_event(k,0,0,UIntPtr.Zero);keybd_event(k,0,2,UIntPtr.Zero);}
 void Taskbar(bool on){if(!poster)SetAutoHide(on);}
 static void SetAutoHide(bool on){

 try{var d=new AppBar{size=Marshal.SizeOf(typeof(AppBar))};long state=(long)SHAppBarMessage(4,ref d).ToUInt64();
 if(on&&(state&1)==0){Directory.CreateDirectory(dir);File.WriteAllText(recover,"0");d.data=new IntPtr(state|1);SHAppBarMessage(10,ref d);}
 if(!on&&File.Exists(recover)){d.data=new IntPtr(state&~1L);SHAppBarMessage(10,ref d);if((SHAppBarMessage(4,ref d).ToUInt64()&1)==0)File.Delete(recover);}
 }catch{}}
 static SolidColorBrush B(string hex){return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex));}
 static TextBlock T(string s,double n,Brush c){return new TextBlock{Text=s,FontSize=n,Foreground=c,VerticalAlignment=VerticalAlignment.Center,FontFamily=new FontFamily("Segoe UI Variable Text, Segoe UI")};}
 static StackPanel Row(){return new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};}
 static Border Box(UIElement child,Brush b,double r,double x=0,double y=0){return new Border{Child=child,Background=b,CornerRadius=new CornerRadius(r),Padding=new Thickness(x,y,x,y),VerticalAlignment=VerticalAlignment.Center};}
 Border Btn(string s,Action click,Brush bg,Brush fg,int size=15,double x=14,double y=8){
 var a=Box(T(s,size,fg),bg,18,x,y);a.Cursor=Cursors.Hand;a.Margin=new Thickness(3);
 a.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;click();};a.MouseEnter+=delegate{a.Opacity=.76;};a.MouseLeave+=delegate{a.Opacity=1;};return a;}
 static BitmapImage Photo(int i,int width){
 using(var stream=typeof(World).Assembly.GetManifestResourceStream("Scene"+i)){
 var b=new BitmapImage();b.BeginInit();b.DecodePixelWidth=width;b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=stream;b.EndInit();b.Freeze();return b;}}
 void Save(){if(poster)return;try{Directory.CreateDirectory(dir);using(var f=File.Create(config+".tmp"))ser.Serialize(f,p);if(File.Exists(config))File.Replace(config+".tmp",config,null);else File.Move(config+".tmp",config);}catch{Notice("Could not save settings");}}
 static int ThemeAt(int hour){return hour<5?4:hour<10?0:hour<17?1:hour<19?2:3;}
 Window Float(){return new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=Brushes.Transparent,SizeToContent=SizeToContent.WidthAndHeight,ShowActivated=false,ShowInTaskbar=false,Topmost=true,Title=NameApp};}
 void Align(Window a,bool top){a.UpdateLayout();if(!top){FitBars();return;}PlaceIsland();}
 void Fade(UIElement a){if(p.Motion&&!poster)a.BeginAnimation(OpacityProperty,new DoubleAnimation(.3,1,TimeSpan.FromMilliseconds(ms)));}
 void Draw(){
 CloseTime();
 int i=p.Auto?ThemeAt(DateTime.Now.Hour):p.Theme;
 w=SystemParameters.PrimaryScreenWidth;h=SystemParameters.PrimaryScreenHeight;Width=w;Height=h;
 if(theme!=i){theme=i;Scene(i);}
 bool dark=i>=3;ink=dark?Brushes.White:B("18231E");accent=B(new[]{"628969","62832A","B55A20","BEA1FF","9BBEFF","9DE6FD","85CAFF","FFCF8F","8BCDF4","62E8D1","ACCCFA","FFB9A5","CCE3FD","D8BBFF","FBC1AA","CCCCCC"}[i]);

 glass=B(((int)(p.Glass*2.55)).ToString("X2")+(dark?"28283D":"FFFEF7"));
 foreach(var node in canvas.Children.Cast<UIElement>().Where(x=>!(x is Border)).ToList())canvas.Children.Remove(node);group.Children.Clear();if(p.Palette>0)accent=B(new[]{"FFFFFF","319D76","509EE8","DE6881","D59334"}[p.Palette]);canvas.Children.Add(group);
 ApplyLight();MakeClock(dark);
 if(p.Clock){group.Children.Add(date);group.Children.Add(clock);TimeLink();}
 var row=Row();remaining=T("",23,ink);
 var text=new StackPanel{Margin=new Thickness(10,0,25,0)};text.Children.Add(T("Focus",15,ink));text.Children.Add(remaining);
 row.Children.Add(Btn("◷",delegate{length=length==1500?300:length==300?3000:1500;seconds=length;active=false;FinishSession();Draw();},Brushes.Transparent,accent,32,5,0));row.Children[0].SetValue(ToolTipProperty,"Switch between 25, 5 and 50 minutes");
 row.Children.Add(text);row.Children.Add(Btn(active?"Ⅱ":"▶",Toggle,accent,dark?B("211834"):Brushes.White,16,12,8));
 focus=Box(row,glass,23,13,10);focus.Margin=new Thickness(0,26,0,0);focus.HorizontalAlignment=HorizontalAlignment.Left;
 focus.MouseRightButtonUp+=delegate{seconds=length;active=false;Draw();};if(p.Focus)group.Children.Add(focus);
 info=T("",15,ink);canvas.Children.Add(info);Canvas.SetRight(info,30);Canvas.SetTop(info,18);Place();Header();BuildDock();BuildWidgets();BuildIsland(false);Update();Reserve(true);FitBars();}
 void Place(){group.Measure(new Size(w,h));Canvas.SetLeft(group,Math.Max(0,Math.Min(w-group.DesiredSize.Width,p.X<0?(w-group.DesiredSize.Width)/2:p.X)));Canvas.SetTop(group,Math.Max(0,Math.Min(h-group.DesiredSize.Height,p.Y<0?88:p.Y)));}
 void Toggle(){if(seconds<=0)seconds=length;active=!active;quietLayout=p.QuietFocus&&active;if(active)due=DateTime.UtcNow.AddSeconds(seconds);if(p.Focus||p.QuietFocus)Draw();else RefreshIsland();}
 void Notice(string s){if(privateView)s="Activity hidden";Remember(s);alert=s;until=DateTime.UtcNow.AddSeconds(3);if(!p.Island&&tray!=null)tray.ShowBalloonTip(2300,NameApp,s,F.ToolTipIcon.Info);}
 void Launch(string target){
 try{RememberOpen(target);if(LaunchNative(target))return;switch(target){case "studio":Studio();break;case "start":StartMenu();break;case "explorer":Process.Start("explorer.exe");break;case "code":var code=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\Microsoft VS Code\Code.exe");Process.Start(File.Exists(code)?code:"Code.exe");break;
 default:if(!Valid(target))throw new IOException();Process.Start(new ProcessStartInfo(target){UseShellExecute=true});break;}}
 catch{MessageBox.Show("This shortcut is unavailable. Choose a new destination in Studio → Dock.",NameApp);}}
 bool Valid(string target){Uri uri;return File.Exists(target)||Directory.Exists(target)||(Uri.TryCreate(target,UriKind.Absolute,out uri)&&uri.Scheme=="https");}

 void ExportDesktop(string fileName){
 var scene=new DrawingVisual();
 using(var dc=scene.RenderOpen()){
 foreach(Window a in new Window[]{this,dock,menuBar,isle,fly,studio}){
 if(a==null||!a.IsVisible)continue;
 a.UpdateLayout();
 var root=(FrameworkElement)a.Content;
 var bounds=new Rect(a.Left,a.Top,a.ActualWidth,a.ActualHeight);
 if(a==this)dc.DrawRectangle(Background,null,bounds);
 dc.DrawRectangle(new VisualBrush(root){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,bounds.Width,bounds.Height),Stretch=Stretch.Fill},null,bounds);
 }}
 var bitmap=new RenderTargetBitmap(Px(w),Px(h),96*scale,96*scale,PixelFormats.Pbgra32);bitmap.Render(scene);
 var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var file=File.Create(fileName))png.Save(file);}

 void Media(){
 try{var req=GlobalSystemMediaTransportControlsSessionManager.RequestAsync();req.Completed=(o,s)=>{try{var m=o.GetResults();Dispatcher.BeginInvoke(new Action(()=>mgr=m));}catch{}};}catch{}}
 void Update(){
 var now=DateTime.Now;
 if(timeView==null)Sunlight(now);CheckOutput();
 if(p.Auto&&theme!=ThemeAt(now.Hour)){Draw();return;}
 if(active){seconds=Math.Max(0,(int)Math.Ceiling((due-DateTime.UtcNow).TotalSeconds));if(seconds==0){active=false;FinishSession();Notice("Time for a break");if(!poster){System.Media.SystemSounds.Asterisk.Play();if(p.Alerts&&tray!=null)tray.ShowBalloonTip(3000,NameApp,"Focus session complete",F.ToolTipIcon.Info);}Draw();return;}}
 if(!active&&seconds==0)remaining.ToolTip="Session complete";var timerText=TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss");if(remaining.Text!=timerText)remaining.Text=timerText;ClockText(now);
 if(DateTime.UtcNow>=refresh){refresh=DateTime.UtcNow.AddSeconds(p.Eco?8:4);
 var b=F.SystemInformation.PowerStatus;int a=(int)b.PowerLineStatus;battery=b.BatteryLifePercent>1||b.BatteryLifePercent<0?"":b.BatteryLifePercent.ToString("P0")+(a==1?"   ⚡":"");
 if(audio==null&&!poster)InitAudio();
 if(ac>=0&&a!=ac&&p.Alerts)Notice(battery+(a==1?"  Charging":"  On battery"));ac=a;
 info.Text=(System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable()?"Online     ":"Offline     ")+battery;
 }
 if(audio!=null){try{float v;audio.GetMasterVolumeLevelScalar(out v);int value=(int)Math.Round(v*100);if(p.Alerts&&vol>=0&&value!=vol)Notice("Volume    "+value+"%");vol=value;}catch{audio=null;}}
 var fg=GetForegroundWindow();
 fullScreenApp=FullScreen(fg);
 bool full=cinema||fullScreenApp;
 bool normal=true;
 SyncEdges(fg,F.Cursor.Position);

 group.Visibility=(clean||cinema||studying||quietLayout||timeView!=null&&!timeDrag)?Visibility.Collapsed:Visibility.Visible;info.Visibility=p.Top?Visibility.Collapsed:group.Visibility;ShellTick(fg,full,normal);
 RefreshWidgets();RefreshIsland();LivingTick(fg);}
 void ShowFloat(Window a,bool visible,bool top){if(visible&&!a.IsVisible){a.Show();Align(a,top);Fade(a);}else if(!visible&&a.IsVisible){if(a==dock)EndPeek();a.Hide();}}
 [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]class Enumerator{}
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Devices{void Skip();void GetDefaultAudioEndpoint(int flow,int role,out Device d);}
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Device{void Activate(ref Guid id,uint ctx,IntPtr param,[MarshalAs(UnmanagedType.IUnknown)]out object obj);void SkipStore();void GetId([MarshalAs(UnmanagedType.LPWStr)]out string id);}
 [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Audio{void A();void B();void C();void D();void E();void SetMasterVolumeLevelScalar(float level,IntPtr context);void GetMasterVolumeLevelScalar(out float v);}
 Audio audio;
 void InitAudio(){try{Device d;((Devices)new Enumerator()).GetDefaultAudioEndpoint(0,1,out d);object obj;Guid id=typeof(Audio).GUID;d.Activate(ref id,23,IntPtr.Zero,out obj);audio=(Audio)obj;SetupPeak(d);}catch{}}
 void Studio(int page=0){
 if(page!=11)confirmTime=false;
 if(studio==null){studio=new Window{Title=NameApp+"    /    Studio",Width=Math.Min(w-32,915),Height=Math.Min(h-126,596),WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=Brushes.Transparent,WindowStartupLocation=WindowStartupLocation.CenterScreen,Topmost=true};
 studio.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Escape)studio.Close();};studio.Closed+=delegate{studio=null;confirmTime=false;};}
 var root=new DockPanel{Margin=new Thickness(20)};var side=new StackPanel{Width=185,Margin=new Thickness(0,0,16,0)};DockPanel.SetDock(side,Dock.Left);var tabsScroll=new ScrollViewer{Content=side,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};DockPanel.SetDock(tabsScroll,Dock.Left);root.Children.Add(tabsScroll);
 Brush dark=Brushes.White,green=B("B6CDED"),pale=B("24C6DCFF");
 side.Children.Add(T("  Arjeet’s World",22,dark));side.Children.Add(T("    STUDIO    /    7.0\n",12,green));

 string[] tabs={"Appearance","Dock","Floating bar","Widgets","Performance","Restore","Personalize","Clock & date","Gestures & corners","World 7.0","Control Centre","Living Time"};
 for(int i=0;i<tabs.Length;i++){int j=i;var choice=Btn(tabs[i],()=>Studio(j),page==i?B("5074A6F8"):Brushes.Transparent,dark,14,13,6);choice.CornerRadius=new CornerRadius(11);side.Children.Add(choice);}
 var body=new StackPanel{Margin=new Thickness(8,0,14,0)};root.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
 var head=new DockPanel{Margin=new Thickness(0,0,0,12)};
 var xButton=Lights(studio);DockPanel.SetDock(xButton,Dock.Right);head.Children.Add(xButton);head.Children.Add(T(tabs[page],26,dark));body.Children.Add(head);
 Action<string,bool,Action<bool>> check=(label,val,set)=>body.Children.Add(Switch(label,val,v=>{set(v);Save();Draw();}));
 Action<string,int,int,int,Action<int>> slider=(label,min,max,val,set)=>{var t=T(label+"    "+val,14,dark);body.Children.Add(t);var a=new Slider{Minimum=min,Maximum=max,Value=val,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,Margin=new Thickness(4,9,4,14)};
 var delay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(65)};delay.Tick+=delegate{delay.Stop();if(!closed){Save();Draw();}};
 a.ValueChanged+=delegate{set((int)a.Value);t.Text=label+"    "+(int)a.Value;delay.Stop();delay.Start();};body.Children.Add(a);};
 if(page==11)TimeStudio(body,check,pale,dark);else if(page==9)StudioSix(body,check,pale,dark);else if(page==10)EditControls(body,pale,dark);else if(page>=7)DesignPage(page,body,check,slider,pale,dark);if(page==6)Personal(body,check,slider,pale,dark);if(page==0){
 var tiles=new UniformGrid{Rows=4,Columns=4,Margin=new Thickness(0,0,0,14)};
 foreach(int i in new[]{14,9,11,13,8,10,12,15,5,6,7,4,1,0,2,3}){int j=i;var stack=new StackPanel();
 stack.Children.Add(Box(null,new ImageBrush(i>=8?Vista(i,240):(ImageSource)Photo(i,240)){Stretch=Stretch.UniformToFill},9));((Border)stack.Children[0]).Height=Math.Min(77,h*.099);
 var caption=T(names[i],13,dark);caption.Margin=new Thickness(5,3,0,1);stack.Children.Add(caption);
 var card=Box(stack,i==theme&&string.IsNullOrEmpty(p.Wallpaper)?B("68478BF6"):pale,14,5,5);card.Margin=new Thickness(3);card.Cursor=Cursors.Hand;card.MouseLeftButtonUp+=delegate{p.Wallpaper="";p.Auto=false;p.Theme=j;theme=-1;Save();Draw();Studio();};tiles.Children.Add(card);}

 body.Children.Add(tiles);check("Live details on illustrated scenes",p.FloatScene,v=>{p.FloatScene=v;theme=-1;});check("Automatic themes",p.Auto,v=>p.Auto=v);
 slider("Glass tint (%)",10,100,p.Glass,v=>p.Glass=v);check("Reduce motion",!p.Motion,v=>{p.Motion=!v;theme=-1;});PointerOptions(body);}
 if(page==1){body.Children.Add(T("Drag files onto the dock to pin them. Drag pinned icons to reorder.\n",14,green));check("Show floating dock",p.ShowDock,v=>p.ShowDock=v);check("Auto-hide Windows taskbar until exit",p.Hide,v=>{p.Hide=v;Taskbar(v);});

 check("Auto-hide dock in apps",p.Smart,v=>p.Smart=v);slider("Icon size",28,58,p.Size,v=>p.Size=v);
 body.Children.Add(T("Edit a shortcut with an HTTPS URL or full file or folder path.",14,dark));
 for(int i=1;i<6;i++){int j=i;var row=Row();var tb=new TextBox{Text=p.Links[i],Width=Math.Max(125,Math.Min(304,w-520)),Padding=new Thickness(6),FontSize=14,Background=pale,Foreground=dark,BorderThickness=new Thickness(0),CaretBrush=dark};row.Children.Add(tb);
 row.Children.Add(Btn("Save",delegate{if(Valid(tb.Text.Trim())){p.Links[j]=tb.Text.Trim();Save();Draw();}else MessageBox.Show("Enter an existing path or HTTPS address.");},pale,dark));row.Children.Add(Btn("Reset",delegate{tb.Text=p.Links[j]=new Prefs().Links[j];Save();Draw();},pale,dark));body.Children.Add(row);}}
 if(page==2){BarDesigner(body,check,slider);check("Show Floating bar",p.Island,v=>p.Island=v);check("Connect Windows media sessions",p.Music,v=>p.Music=v);check("Charging and volume alerts",p.Alerts,v=>p.Alerts=v);body.Children.Add(T("\nCtrl + Alt + I opens the bar. Esc collapses it.\nScroll on the capsule to change volume. Right-click for Studio.",15,dark));}
 if(page==3){slider("Widget size (%)",65,130,p.CardSize,v=>p.CardSize=v);check("Sound, system, calendar and weather",p.Cards,v=>p.Cards=v);body.Children.Add(Btn("Weather location",WeatherSetup,pale,dark));check("Clock and date",p.Clock,v=>p.Clock=v);check("Focus timer",p.Focus,v=>p.Focus=v);body.Children.Add(T("\nShift + drag the cards to move them. Shift + drag the clock to move it.\nClick ◷ for 5, 25 or 50 minutes. Right-click the timer to reset.\nDouble-click the wallpaper to toggle clean mode.",15,dark));body.Children.Add(Btn("Reset position",delegate{p.CardX=p.CardY=p.X=-1;p.Y=80;Save();Draw();},pale,dark));}
 if(page==4){body.Children.Add(T(hot?"Search   Alt + Space or Ctrl + Alt + Space":"Search   Ctrl + Alt + Space or the dock",14,dark));check("Pause motion on battery",p.Adaptive,v=>p.Adaptive=v);check("Eco mode • smaller wallpaper buffer",p.Eco,v=>{p.Eco=v;theme=-1;});check("Reduce motion",!p.Motion,v=>{p.Motion=!v;theme=-1;});check("Auto-hide the top bar in apps",p.AutoHideTop,v=>p.AutoHideTop=v);body.Children.Add(T("\nMemory in use now    "+(Process.GetCurrentProcess().WorkingSet64/1048576)+" MB\n\nLocal artwork • Pauses behind maximized apps",15,dark));}
 if(page==5){StartupSwitch(body);body.Children.Add(T("Exit to return to your desktop and restore taskbar behavior.\nYour original wallpaper and files stay in place.\n",15,dark));body.Children.Add(Btn("Reset preferences",delegate{p=new Prefs{Memo=p.Memo,Reminder=p.Reminder,When=p.When,Shelf=p.Shelf,Favorites=p.Favorites,CalendarSource=p.CalendarSource,Spaces=p.Spaces,TimeSkip=p.TimeSkip,PauseTime=p.PauseTime,TimeFolders=p.TimeFolders,TimeLinks=p.TimeLinks,Living=p.Living};NativeDefaults();clean=false;theme=-1;Taskbar(true);Save();Draw();Studio();},pale,dark));body.Children.Add(Btn("Restore desktop and exit",Close,B("B24A51"),Brushes.White));}
 var shell=Box(root,Pane(true),24);Rim(shell);shell.MouseLeftButtonDown+=(s,e)=>{if(e.LeftButton==MouseButtonState.Pressed&&e.GetPosition(shell).Y<65&&e.GetPosition(shell).X<shell.ActualWidth-105&&!(e.OriginalSource is TextBox))studio.DragMove();};
 studio.Content=shell;if(!studio.IsVisible){studio.Show();Fade(shell);}studio.WindowState=WindowState.Normal;studio.Activate();}

 World(string export){
 bool setupGesture=export==null&&Environment.GetCommandLineArgs().Contains("--gestures");
 poster=export!=null;Title=NameApp;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;Left=Top=0;Content=canvas;canvas.Background=Brushes.Transparent;ShowInTaskbar=false;UseLayoutRounding=true;
 Width=SystemParameters.PrimaryScreenWidth;Height=SystemParameters.PrimaryScreenHeight;
 if(!poster)ReadPreferences();else NativeDefaults();
 if(p.Shelf==null)p.Shelf=new System.Collections.Generic.List<string>();

 menuBar=Float();dock=Float();isle=Float();InitIsland();
 foreach(var overlay in new Window[]{menuBar,dock,isle})overlay.Closing+=(o,e)=>{if(!closed){e.Cancel=true;Dispatcher.BeginInvoke(new Action(()=>{if(!closed)Close();}));}};
 Point start=new Point();
 group.MouseLeftButtonDown+=(o,e)=>{if(e.OriginalSource==clock&&TimePress(e))return;if(e.OriginalSource==clock||e.OriginalSource==date){dragging=true;start=e.GetPosition(group);group.CaptureMouse();}};
 group.MouseMove+=(o,e)=>{if(timeDrag){DragTime(e);return;}if(dragging){var q=e.GetPosition(canvas);p.X=q.X-start.X;p.Y=q.Y-start.Y;Place();}};
 group.LostMouseCapture+=delegate{timeDrag=false;};
 group.MouseLeftButtonUp+=delegate{if(timeDrag){group.ReleaseMouseCapture();timeDrag=false;}if(dragging){dragging=false;group.ReleaseMouseCapture();Save();}};
 canvas.MouseLeftButtonDown+=(o,e)=>{if(e.OriginalSource==canvas&&e.ClickCount==2){clean=!clean;Update();}};
 canvas.MouseRightButtonUp+=(o,e)=>{if(e.OriginalSource==canvas)DesktopMenu();};
 PreviewKeyDown+=TimeKey;
 KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Space||e.Key==System.Windows.Input.Key.OemQuestion)Panel(0);};
 Loaded+=delegate{
 handle=new WindowInteropHelper(this).Handle;scale=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;
 if(!poster){
 Save();Taskbar(false);StartGuard();if(p.Hide)Taskbar(true);

 tray=new F.NotifyIcon{Text=NameApp,Icon=System.Drawing.Icon.ExtractAssociatedIcon(Process.GetCurrentProcess().MainModule.FileName),Visible=true};
 var menu=new F.ContextMenuStrip();menu.Items.Add("Open Studio",null,delegate{Studio();});menu.Items.Add("Show desktop layer",null,delegate{Reveal();});menu.Items.Add("Restore and exit",null,delegate{Close();});tray.ContextMenuStrip=menu;tray.DoubleClick+=delegate{Studio();};
 HwndSource.FromHwnd(handle).AddHook(Hook);studioRegistered=RegisterHotKey(handle,1,3,0x57);exitRegistered=RegisterHotKey(handle,2,3,0x51);hot=RegisterHotKey(handle,3,1,32);searchRegistered=RegisterHotKey(handle,4,3,32);islandRegistered=RegisterHotKey(handle,5,3,0x49);
 InitAudio();Media();Scan(false);LoadTime();}
 Draw();
 if(poster){
 InitAudio();Media();RefreshWidgets();
 var settle=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1.8)};settle.Tick+=delegate{settle.Stop();ExportSuite(export);};settle.Start();return;}
 BeginDesktop();VerifyLaunch();if(setupGesture)Studio(8);
 };
 Closed+=delegate{closed=true;tick.Stop();EndTime();StopDesktop();EndIsland();EndPeek();Dismiss();Reserve(false);Taskbar(false);if(tray!=null)tray.Dispose();if(studio!=null)studio.Close();if(browser!=null)browser.Close();menuBar.Close();dock.Close();isle.Close();};}
 IntPtr Hook(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled){
 if(msg==0x031D&&collect)Dispatcher.BeginInvoke(new Action(CaptureClip));
 if(msg==786){if(wp.ToInt32()==9)Modes();else if(wp.ToInt32()==6||wp.ToInt32()==8)Overview();else if(wp.ToInt32()==7)BringHome();else if(wp.ToInt32()==1)Studio();else if(wp.ToInt32()==2)Close();else if(wp.ToInt32()==5)OpenBar(expanded?-1:0);else Panel(0);handled=true;}
 if(msg==0x21&&!IsActive){handled=true;return new IntPtr(3);}
 if(msg==0x7e||msg==0x2e0||msg==taskbarCreated)relayout=true;
 return IntPtr.Zero;}
}
