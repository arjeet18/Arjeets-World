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
 const string CalcApp="app:Microsoft.WindowsCalculator_8wekyb3d8bbwe!App",PaintApp="app:Microsoft.Paint_8wekyb3d8bbwe!App",PhotoApp="app:Microsoft.OneDrive.Photos_8wekyb3d8bbwe!OneDrive.App";
 static readonly string[] fixedApps={"explorer","chrome","edge","store","settings",CalcApp,PaintApp,PhotoApp,"app:Microsoft.WindowsNotepad_8wekyb3d8bbwe!App","app:Microsoft.WindowsCamera_8wekyb3d8bbwe!App","app:Microsoft.ScreenSketch_8wekyb3d8bbwe!App","app:Microsoft.WindowsTerminal_8wekyb3d8bbwe!App"};
 static readonly string[] labels={"Files","Chrome","Edge","Store","Settings","Calculator","Paint","Photos","Notepad","Camera","Snipping Tool","Terminal"};
 void NativeDefaults(){
  if(!File.Exists(Executable("chrome")))p.Links[2]="hidden";
  if(!File.Exists(Executable("edge")))p.Links[3]="hidden";
  foreach(var id in new[]{PaintApp,PhotoApp,CalcApp})if(p.Extra.Count<12&&!p.Extra.Contains(id))p.Extra.Add(id);
 }
 TextBlock trayVolume,trayNetwork,trayPower;
 FrameworkElement BuildTray(){
  var line=Row();line.Children.Add(new Border{Width=1,Height=unit*.76,Background=B("55FFFFFF"),Margin=new Thickness(8,0,7,0)});
  trayNetwork=Fluent("\uE701",16,White);trayVolume=Fluent("\uE767",17,White);trayPower=Fluent("\uEBA8",20,White);
  line.Children.Add(TopItem(trayNetwork,"Network and quick settings",()=>Chord(91,65)));
  line.Children.Add(TopItem(trayVolume,"Volume and brightness",()=>Panel(1)));
  line.Children.Add(TopItem(trayPower,"Battery",()=>Sys("ms-settings:powersleep")));
  line.Children.Add(TopItem(Fluent("\uE9E9",17,White),"Control Centre",()=>Panel(1)));
  line.MouseWheel+=(o,e)=>Key((byte)(e.Delta>0?175:174));UpdateTray();return line;
 }
 void UpdateTray(){
  if(trayVolume==null)return;
  trayNetwork.Text=System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable()?"\uE701":"\uF384";
  trayVolume.Text=vol==0?"\uE74F":vol<=33?"\uE993":vol<=66?"\uE994":"\uE995";
  trayPower.ToolTip=battery;trayPower.Text=ac==1?"\uE945":"\uEBA8";
 }
 void Guide(){
  var c=new StackPanel();c.Children.Add(Label("Arjeet’s World",23,ink,true));
  foreach(string line in new[]{"Ctrl + Alt + I      Floating bar  ·  Ctrl + 1 to 8 switches tabs","Ctrl + Alt + Space      Search apps, files and windows","Ctrl + Alt + W      Studio and startup settings","Ctrl + Alt + Q      Restore desktop and exit","Ctrl + Alt + ↑   Overview     •     Ctrl + Alt + ↓   Desktop","Drag an app to the dock to pin it. Right-click for options.","Double-click the wallpaper to hide or reveal widgets."}){
   var label=Label(line,13,ink);label.Margin=new Thickness(1,11,0,0);c.Children.Add(label);
  }
  c.Children.Add(Btn("Open Studio",()=>Run(()=>Studio()),tint,ink,13));PopupPane(c,460,337,120,50,theme<3);
 }
 void ProcessStartPC(){if(!poster)Process.Start("explorer.exe","shell:MyComputerFolder");}
 Border AppIcon(int i,bool compactMode){
  string name=labels[i],id=fixedApps[i];var c=Area(compactMode?99:88,compactMode?84:77);
  double size=compactMode?38:36;
  At(c,IconView(Executable(id),null,size,name),(c.Width-size)/2,8);
  At(c,Label(name,11.5,White),3,size+14,c.Width-6).TextAlignment=TextAlignment.Center;
  var tile=Tap(c,()=>{OpenBar(-1);Run(()=>{if(i==0)OpenFiles(null);else Launch(id);});},name,compactMode?B("191A22"):Brushes.Transparent,14);
  tile.MouseEnter+=delegate{tile.Background=Dim;};tile.MouseLeave+=delegate{tile.Background=compactMode?B("191A22"):Brushes.Transparent;};return tile;
 }
 void AppsPage(Canvas root){
  for(int i=0;i<12;i++)At(root,AppIcon(i,true),i%6*106,3+(i/6)*95,99,84);
 }
 void StartMenu(){
  Dismiss();Index();Applications();double factor=Math.Min(1,Math.Min((h-160)/483,(w-44)/580));
  var root=Area(580,483);var wrap=Box(new Viewbox{Child=root},Blend("EE273650","F5121828",73),25);Rim(wrap);
  var a=Float();fly=a;a.SizeToContent=SizeToContent.Manual;a.ShowActivated=true;a.Width=580*factor+2;a.Height=483*factor+2;
  a.Top=BaseY()-shelfHeight-19-a.Height;a.Left=Clamp(DockX()+26,12,w-a.Width-12);a.Content=wrap;
  var search=At(root,Field(""),22,16,534,47);search.FontSize=15;search.Background=Brushes.Transparent;search.Foreground=search.CaretBrush=White;search.Padding=new Thickness(38,10,8,8);
  var fieldBg=At(root,Box(null,B("19101727"),21),22,17,534,45);fieldBg.IsHitTestVisible=false;fieldBg.BorderBrush=B("32FFFFFF");fieldBg.BorderThickness=new Thickness(1);
  At(root,Fluent("\uE721",16,B("BDCCE2")),39,32).IsHitTestVisible=false;
  var placeholder=At(root,Label("Search applications",15,B("BCC5DD")),65,29);placeholder.IsHitTestVisible=false;
  var normal=At(root,Area(580,344),0,71);At(normal,Label("Pinned",15,White,true),33,6);
  At(normal,Btn("All apps   ›",()=>Run(()=>Panel(6)),Dim,White,12,12,5),448,-1,99);
  for(int i=0;i<12;i++)At(normal,AppIcon(i,false),22+i%6*90,35+i/6*80);
  int section=0;Action paintRecent=null;
  var sectionTitles=new[]{"Recent files","Recent apps","Frequent files"};
  for(int z=0;z<3;z++){int sec=z;At(normal,Btn(sectionTitles[z],()=>{section=sec;if(paintRecent!=null)paintRecent();},Dim,White,12,9,5),27+124*z,201,120);}
  At(normal,Btn("Files   ›",()=>Run(()=>OpenFiles(null)),Dim,White,12,14,5),448,201,99);
  var recents=At(normal,Area(528,98),25,240);
  var hits=At(root,new StackPanel(),28,75,523,332);hits.Visibility=Visibility.Collapsed;Action first=null;
  Action repaint=delegate{
   if(fly!=a)return;var q=search.Text.Trim();bool plain=q=="";
   normal.Visibility=placeholder.Visibility=plain?Visibility.Visible:Visibility.Collapsed;hits.Visibility=plain?Visibility.Collapsed:Visibility.Visible;
   hits.Children.Clear();recents.Children.Clear();first=null;
   if(plain){
    string recent=Environment.GetFolderPath(Environment.SpecialFolder.Recent)+@"\";
    var list=poster?new string[0]:files.Where(f=>f.StartsWith(recent,StringComparison.OrdinalIgnoreCase)&&f.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)).OrderByDescending(f=>File.GetLastWriteTimeUtc(f)).Take(4).ToArray();
    if(section==1)list=recentLaunches.Take(4).ToArray();if(section==2)list=frequent.OrderByDescending(v=>v.Value).Select(v=>v.Key).Where(File.Exists).Take(4).ToArray();
    if(privateView){At(recents,Label("Recent items hidden in Privacy",13,Muted),8,21);return;}
    if(list.Length==0){At(recents,Label(sectionTitles[section]+" will appear here as you open items.",13,Muted),8,21);return;}
    int k=0;foreach(string path in list){
     var row=Row();row.Children.Add(IconView(section==1?Executable(path):path,null,27,"File"));var name=Label("   "+(section==1?DisplayName(path):Path.GetFileNameWithoutExtension(path)),12);name.Width=207;row.Children.Add(name);
     At(recents,Tap(row,()=>Run(()=>Launch(path)),Path.GetFileNameWithoutExtension(path)),8+264*(k%2),6+46*(k/2),248,38);k++;
    }
   }else{
    var matches=catalogue.Where(m=>m.name.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0).OrderBy(m=>!m.name.StartsWith(q,StringComparison.OrdinalIgnoreCase)).Take(7);
    foreach(var result in matches){
     var row=Row();row.Children.Add(IconView(result.path,null,29,result.name));row.Children.Add(Label("    "+result.name,14));
     var item=Tap(row,()=>Run(result.action),result.name,first==null?Dim:null);item.Height=46;item.Padding=new Thickness(10,0,0,0);hits.Children.Add(item);if(first==null)first=result.action;
    }
    if(first==null)hits.Children.Add(Label(loading?"Loading applications…":"No applications found",14,Muted));
   }
  };
  At(root,Box(null,B("2CFFFFFF"),1),24,418,532,1);
  At(root,Fluent("\uE77B",18,White),34,441);At(root,Label("Arjeet",14,White,true),65,440);
  At(root,Btn("Studio",()=>Run(()=>Studio()),Dim,White,12,13,6),408,430,90);
  var power=At(root,Glyph("\uE7E8",17,()=>PowerMenu(),"Power options",White,Dim,33),516,434);
  a.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Escape)Dismiss();else if(e.Key==System.Windows.Input.Key.Return&&first!=null)Run(first);};
  a.Deactivated+=delegate{Dispatcher.BeginInvoke(new Action(()=>{if(fly==a&&!a.IsActive&&!poster)Dismiss();}));};
  a.Closed+=delegate{if(fly==a)fly=null;if(refreshResults==repaint)refreshResults=null;};
  paintRecent=repaint;refreshResults=repaint;search.TextChanged+=delegate{repaint();};repaint();a.Show();a.Activate();search.Focus();Fade(wrap);
  if(p.Motion&&!poster){var move=new TranslateTransform();wrap.RenderTransform=move;move.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(23,0,TimeSpan.FromMilliseconds(250)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});}
 }
 [DllImport("user32.dll")]static extern bool LockWorkStation();
 Window browser;
 FrameworkElement Lights(Window win){
  var row=Row();row.Margin=new Thickness(6,0,5,0);
  Action[] act={win.Close,()=>win.WindowState=WindowState.Minimized,()=>{win.WindowState=win.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;}};
  string[] names={"Close","Minimize","Zoom"};
  for(int i=0;i<3;i++){
   var light=Tap(null,act[i],names[i],B(new[]{"FF6159","FFBD45","28C840"}[i]),7);light.Width=light.Height=13;light.Margin=new Thickness(4);row.Children.Add(light);
  }return row;
 }
 void OpenFiles(string folder){
  if(privateView){Modes();return;}
  if(browser!=null){if(!string.IsNullOrEmpty(folder)&&openTab!=null)openTab(folder);browser.WindowState=WindowState.Normal;browser.Activate();return;}
  var a=new Window{Title="Files   •   "+NameApp,Width=Math.Min(866,w-48),Height=Math.Min(h-152,555),WindowStartupLocation=WindowStartupLocation.CenterScreen,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.CanResizeWithGrip};
  browser=a;a.MinWidth=560;a.MinHeight=345;a.Closed+=delegate{browser=null;};
  string place=folder??Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
  var body=new DockPanel();var frame=Box(body,Blend("F3202B40","F2111726",55),22,14,14);Rim(frame);frame.VerticalAlignment=VerticalAlignment.Stretch;a.Content=frame;
  var head=new DockPanel{Height=48,Background=Brushes.Transparent};DockPanel.SetDock(head,Dock.Top);body.Children.Add(head);head.Children.Add(Lights(a));
  var filter=Field("");filter.Foreground=filter.CaretBrush=White;filter.FontSize=13;filter.Width=154;filter.Height=35;filter.ToolTip="Filter this folder";DockPanel.SetDock(filter,Dock.Right);head.Children.Add(filter);
  var open=Glyph("\uE8A7",16,()=>Launch(place),"Open in Explorer");DockPanel.SetDock(open,Dock.Right);head.Children.Add(open);
  var pathLabel=Label("",15,White,true);pathLabel.Margin=new Thickness(14,0,0,0);head.Children.Add(pathLabel);
  head.MouseLeftButtonDown+=(o,e)=>{if(e.GetPosition(head).X>90&&e.GetPosition(head).X<head.ActualWidth-215)a.DragMove();};
  var strip=Row();var tabScroll=new ScrollViewer{Content=strip,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=54};
  DockPanel.SetDock(tabScroll,Dock.Top);body.Children.Add(tabScroll);
  var side=new StackPanel{Width=139,Margin=new Thickness(0,13,8,0)};var favorites=new StackPanel();
  var nav=new ScrollViewer{Content=side,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Width=161};DockPanel.SetDock(nav,Dock.Left);body.Children.Add(nav);
  FileSystemInfo selected=null; a.PreviewKeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Space&&!filter.IsKeyboardFocusWithin&&selected!=null){e.Handled=true;QuickLook(selected);}};
  var grid=new WrapPanel{Margin=new Thickness(8)};
  var scroll=new ScrollViewer{Content=grid,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};body.Children.Add(scroll);
  var entries=new FileSystemInfo[0];int serial=0;Action<string> visit=null;
  Action populate=delegate{
   selected=null;grid.Children.Clear();
   foreach(var f in entries.Where(v=>v.Name.IndexOf(filter.Text,StringComparison.CurrentCultureIgnoreCase)>=0).Take(250)){
    bool isDir=f is DirectoryInfo;var tile=Area(108,98);
    if(isDir){
     At(tile,Box(null,B("5D93D9"),3),27,15,25,14);
     var front=At(tile,Box(null,Blend("74BEFA","2376C4"),6),26,21,56,34);Rim(front);
    }else At(tile,IconView(f.FullName,null,43,f.Name),32,11);
    var caption=At(tile,Label(f.Name,11.5),6,61,96,33);caption.TextWrapping=TextWrapping.Wrap;caption.TextAlignment=TextAlignment.Center;
    var button=Tap(tile,()=>{if(isDir)visit(f.FullName);else Launch(f.FullName);},f.Name);
    button.ToolTip=f.Name+"   ·   Space to preview";button.MouseEnter+=delegate{selected=f;button.Background=Dim;};button.MouseRightButtonUp+=delegate{QuickLook(f);};button.MouseLeave+=delegate{button.Background=Brushes.Transparent;};grid.Children.Add(button);
   }
   if(grid.Children.Count==0)grid.Children.Add(Label("No matching items",14,Muted));
   scroll.ScrollToTop();
  };
  Action<string> changed;FileTabs(a,strip,favorites,place,path=>visit(path),out changed);side.Children.Add(favorites);
  visit=async path=>{
   a.Cursor=busyArrow??Cursors.AppStarting;changed(path);
   int ticket=++serial;place=path;filter.Text="";pathLabel.Text=path;pathLabel.ToolTip=path;grid.Children.Clear();
   try{
    var list=await Task.Run(()=>new DirectoryInfo(path).EnumerateFileSystemInfos().Where(f=>(f.Attributes&(FileAttributes.Hidden|FileAttributes.System))==0).Take(4000).OrderBy(f=>!(f is DirectoryInfo)).ThenBy(f=>f.Name).ToArray());
    if(browser!=a||ticket!=serial)return;entries=list;populate();if(entries.Length>250)pathLabel.Text=path+"    ·    250 shown, filter or open Explorer";
   }catch{if(ticket==serial){entries=new FileSystemInfo[0];grid.Children.Add(Label("Cannot read this folder",14,Muted));}}finally{if(ticket==serial)a.Cursor=arrow;}
  };
  side.Children.Add(Btn("↑   Up",()=>{var parent=Directory.GetParent(place);if(parent!=null)visit(parent.FullName);},Dim,White,13));
  foreach(var id in new[]{Environment.SpecialFolder.UserProfile,Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.MyDocuments,Environment.SpecialFolder.MyPictures,Environment.SpecialFolder.MyMusic}){
   string path=Environment.GetFolderPath(id);if(path!="")side.Children.Add(Btn(id==Environment.SpecialFolder.UserProfile?"Home":Path.GetFileName(path),()=>visit(path),Brushes.Transparent,White,13));
  }
  side.Children.Add(Btn("Downloads",()=>visit(Downloads()),Brushes.Transparent,White,13));side.Children.Add(Btn("This PC",ProcessStartPC,Brushes.Transparent,White,13));
  filter.TextChanged+=delegate{populate();};
  a.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Escape)a.Close();};
  a.Show();visit(place);Fade(frame);
 }
 Cursor arrow,busyArrow;MemoryStream cursorFile,busyStream;
 void ApplyPointer(){
  if(browser!=null)browser.Cursor=null;
  if(busyArrow!=null){busyArrow.Dispose();busyArrow=null;busyStream.Dispose();}
  if(arrow!=null){canvas.Cursor=null;arrow.Dispose();arrow=null;cursorFile.Dispose();}
  if(p.Pointer=="Default")return;
  try{
   arrow=BuildArrow(false,out cursorFile);busyArrow=BuildArrow(true,out busyStream);
   canvas.Cursor=arrow;if(browser!=null)browser.Cursor=arrow;
  }catch{canvas.Cursor=null;}
 }
 Cursor BuildArrow(bool busy,out MemoryStream stream){
   var v=new DrawingVisual();
   using(var dc=v.RenderOpen()){
    var geo=Geometry.Parse(p.Pointer=="Slim"?"M 3,2 L 3,26 L 8,20 L 13,30 L 16,28 L 11,18 L 19,18 Z":"M 3,2 L 3,26 L 9,21 L 14,30 L 19,27 L 14,18 L 24,18 Z");
    dc.DrawGeometry(p.Pointer=="Soft"?Lilac:White,new Pen(B("171926"),1.5){LineJoin=PenLineJoin.Round},geo);
    if(busy){dc.DrawEllipse(B("151A35"),new Pen(White,1),new Point(24,8),6,6);dc.DrawEllipse(null,new Pen(Lilac,2),new Point(24,8),3.7,3.7);dc.DrawLine(new Pen(White,2),new Point(24,3.5),new Point(24,6));}
   }
   var bmp=new RenderTargetBitmap(32,32,96,96,PixelFormats.Pbgra32);bmp.Render(v);
   var e=new PngBitmapEncoder();e.Frames.Add(BitmapFrame.Create(bmp));using(var data=new MemoryStream()){
    e.Save(data);stream=new MemoryStream();var writer=new BinaryWriter(stream);
    writer.Write(new byte[]{0,0,2,0,1,0,32,32,0,0,3,0,2,0});writer.Write((int)data.Length);writer.Write(22);writer.Write(data.ToArray());stream.Position=0;
    return new Cursor(stream);
   }
 }
 void PointerOptions(StackPanel body){
  var row=Row();row.Children.Add(Label("Desktop pointer   ",13));
  foreach(var style in new[]{"Default","Bold","Slim","Soft"})row.Children.Add(Btn(style,()=>{p.Pointer=style;Save();ApplyPointer();Studio();},p.Pointer==style?B("5074A6F8"):Dim,White,13,11,6));body.Children.Add(row);
 }
 static string LoginFile(){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Arjeet's World 7.0.lnk");}
 void StartupSwitch(StackPanel body){
  var link=LoginFile();
  body.Children.Add(Switch("Open Arjeet’s World at sign-in",File.Exists(link),enabled=>{
   if(poster)return;
   try{
    dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));dynamic shortcut=shell.CreateShortcut(link);
    string own=Process.GetCurrentProcess().MainModule.FileName;
    if(File.Exists(link)&&!own.Equals((string)shortcut.TargetPath,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException();
    if(enabled){shortcut.TargetPath=own;shortcut.Arguments="--login";shortcut.WorkingDirectory=Path.GetDirectoryName(own);shortcut.Description="Arjeet’s World 7.0";shortcut.Save();}
    else if(File.Exists(link))File.Delete(link);
   }catch{MessageBox.Show("Could not update the sign-in shortcut. Check the Startup folder.",NameApp);Studio(5);}
  }));
 }
}
