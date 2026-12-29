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

partial class World {
 readonly List<string> recentLaunches=new List<string>();
 readonly Dictionary<string,int> frequent=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
 void RememberOpen(string target){
  if(poster||string.IsNullOrEmpty(target))return;
  if(File.Exists(target)&&!target.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)){
   int score;frequent.TryGetValue(target,out score);frequent[target]=score+1;
   if(frequent.Count>80)frequent.Remove(frequent.OrderBy(v=>v.Value).First().Key);return;
  }
  string path=Executable(target);if(!IsApp(path)&&!File.Exists(path))return;
  recentLaunches.Remove(target);recentLaunches.Insert(0,target);if(recentLaunches.Count>8)recentLaunches.RemoveAt(8);
 }
 IntPtr lastShell;
 static bool ShellSurface(string name){return name=="Progman"||name=="WorkerW"||name=="SHELLDLL_DefView";}
 void MaintainHome(IntPtr fg){
  if(!p.HomeLayer)return;
  bool minimized=IsIconic(handle);
  if(minimized)ShowWindowAsync(handle,4);
  if(!minimized&&lastShell==fg)return;
  lastShell=fg;
  if(ShellSurface(ClassName(fg))){
   SetWindowPos(handle,IntPtr.Zero,0,0,Px(w),Px(h),16);
  }else if(minimized||fg!=handle&&wins.Any(v=>v.id==fg)){
   SetWindowPos(handle,new IntPtr(1),0,0,Px(w),Px(h),16);
  }
 }
 void BringHome(){
  cinema=false;
  if(poster)return;Dismiss();OpenBar(-1);
  if(IsIconic(handle))ShowWindowAsync(handle,4);
  SetWindowPos(handle,IntPtr.Zero,0,0,Px(w),Px(h),16);
  SetForegroundWindow(handle);lastShell=IntPtr.Zero;
 }
 void Launchpad(){Spotlight(true);}
 readonly List<Win> staged=new List<Win>();
 void RestoreStage(){
  foreach(var item in staged.Where(v=>wins.Contains(v)&&IsIconic(v.id)))ShowWindowAsync(item.id,9);
  staged.Clear();
 }
 void Stage(Win selected){
  if(poster)return;RestoreStage();
  foreach(var item in wins.Where(v=>v.pid!=selected.pid&&!IsIconic(v.id))){staged.Add(item);ShowWindowAsync(item.id,6);}
  SwitchTo(selected,false);Notice("Solo   ·   ↑ to restore in Overview");
 }
 static Rect Section(Rect area,int slot){
  double x=area.Left+(slot%2==0?0:area.Width*.5),y=area.Top+(slot<4?0:area.Height*.5);
  return new Rect(x,y,area.Width*.5,slot<2?area.Height:area.Height*.5);
 }
 async void SnapTo(Win a,int slot){
  if(poster)return;
  ShowWindowAsync(a.id,9);await Task.Delay(95);if(!wins.Contains(a))return;
  var r=Section(SystemParameters.WorkArea,slot);
  SetWindowPos(a.id,IntPtr.Zero,Px(r.X+3),Px(r.Y+3),Px(r.Width-6),Px(r.Height-6),0x4000);
  SetForegroundWindow(a.id);
 }
 void Overview(int page=0){
  Dismiss();OpenBar(-1);EndPeek();if(!poster)Scan(true);
  double width=Math.Min(1110,w-42),height=Math.Min(622,h-(p.ShowDock?152:72));
  int cols=width<810?2:3,rows=height<444?1:2;
  int count=cols*rows;
  var sorted=wins.OrderByDescending(x=>x.id==prior).ToList();
  int last=Math.Max(0,(sorted.Count-1)/count);page=Math.Min(last,Math.Max(0,page));
  var a=new Window{ShowInTaskbar=false,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Width=width,Height=height,Topmost=true,Background=B("131B2F"),Left=(w-width)/2,Top=42+Math.Max(0,(h-height-142)*.5),Title="Overview   •   "+NameApp};
  var root=Area(width,height);a.Content=root;fly=a;
  root.Background=Blend("243450","0F1425",63);
  At(root,Label("Overview",25,White,true),26,16);
  At(root,Label(sorted.Count+" windows",13,Muted),161,27);
  if(staged.Count>0)At(root,Btn("Restore group",()=>Run(RestoreStage),Dim,White,12),248,12);
  if(width>=1060)At(root,Btn("Spaces",()=>Run(Modes),Dim,White,12),width-545,13);
  if(width>=810)At(root,Btn("Virtual desktops",()=>Run(()=>Panel(3)),Dim,White,12),width-450,13);
  At(root,Btn("Desktop",()=>Run(BringHome),Dim,White,12),width-295,13);
  At(root,Glyph("\uE76B",14,()=>Overview(page-1),"Previous page"),width-190,17);
  At(root,Label((page+1)+" / "+(last+1),12,Muted),width-150,22);
  At(root,Glyph("\uE76C",14,()=>Overview(page+1),"Next page"),width-99,17);
  At(root,Glyph("\uE711",14,Dismiss,"Close",White,Dim),width-51,17);
  double cw=(width-40)/cols,ch=(height-84)/rows;
  var cleanup=new List<IntPtr>();var attach=new List<Action>();
  int k=0;
  foreach(var app in sorted.Skip(page*count).Take(count)){
   double x=22+k%cols*cw,y=65+k/cols*ch,ww=cw-8,hh=ch-9;k++;
   var frame=Inside(Card(root,x,y,ww,hh,B("16ECF2FF")));
   At(frame,IconView(app.path,app,22,app.name),13,10);
   At(frame,Label((privateView?app.name:app.label),12,White,true),44,12,ww-65);
   var visual=At(frame,IconView(app.path,app,48,app.name),ww/2-24,hh/2-24);
   At(frame,Tap(null,()=>Run(()=>SwitchTo(app,false)),(privateView?app.name:app.label)),0,0,ww,hh-42);
   string[] places={"Left half","Right half","Top left","Top right","Bottom left","Bottom right"};
   for(int j=0;j<6;j++){
    int slot=j;
    var tile=Tap(Label(new[]{"◧","◨","◰","◳","◱","◲"}[slot],18,White),()=>Run(()=>SnapTo(app,slot)),places[slot],Dim,8);
    ((TextBlock)tile.Child).TextAlignment=TextAlignment.Center;
    At(frame,tile,10+j*30,hh-36,27,26);
   }
   At(frame,Btn("Solo",()=>Run(()=>Stage(app)),Dim,White,11,7,3),ww-69,hh-39,65);
   attach.Add(()=>{
    if(privateView)return;
    IntPtr id;if(DwmRegisterThumbnail(new WindowInteropHelper(a).Handle,app.id,out id)!=0)return;
    cleanup.Add(id);IconSize sz;if(DwmQueryThumbnailSourceSize(id,out sz)!=0||sz.x<=0||sz.y<=0)return;
    double z=Math.Min((ww-32)/sz.x,(hh-88)/sz.y);
    if(z<=0)return;
    var props=new Thumb{flags=13,opacity=255,visible=1,dest=new FRect{l=Px(x+ww/2-sz.x*z/2),r=Px(x+ww/2+sz.x*z/2),t=Px(y+hh/2-sz.y*z/2),b=Px(y+hh/2+sz.y*z/2)}};
    if(DwmUpdateThumbnailProperties(id,ref props)==0)visual.Visibility=Visibility.Hidden;
   });
  }
  if(k==0){At(root,Label("Your open windows will appear here.",18,Muted),width*.5-150,height*.43);
   At(root,Btn("Open Launchpad",()=>Run(Launchpad),Dim,White),width*.5-81,height*.54);}
  a.Closed+=delegate{foreach(var t in cleanup)DwmUnregisterThumbnail(t);if(fly==a)fly=null;};
  a.Deactivated+=delegate{Dispatcher.BeginInvoke(new Action(()=>{if(fly==a&&!poster&&!a.IsActive)Dismiss();}));};
  a.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Escape)Dismiss();else if(e.Key==System.Windows.Input.Key.Right)Overview(page+1);else if(e.Key==System.Windows.Input.Key.Left)Overview(page-1);};
  a.Show();int corner=2;DwmSetWindowAttribute(new WindowInteropHelper(a).Handle,33,ref corner,4);
  foreach(var render in attach)render();a.Activate();Fade(root);
 }
 void DesktopMenu(){
  var m=new ContextMenu();Action<string,Action> entry=(str,go)=>{var i=new MenuItem{Header=str};i.Click+=delegate{go();};m.Items.Add(i);};
  entry("Overview     Ctrl + Alt + ↑",()=>Overview());entry("Launchpad",Launchpad);entry("Search",()=>Panel(0));
  entry("Files",()=>OpenFiles(null));entry("Control Centre",()=>Panel(1));entry("Activity",()=>OpenBar(7));m.Items.Add(new Separator());
  entry("Wallpaper",()=>Studio());entry("Clock & date",()=>Studio(7));entry("Gestures & corners",()=>Studio(8));
  entry(clean?"Show widgets":"Clean desktop",()=>{clean=!clean;Update();});entry("Power",PowerMenu);m.IsOpen=true;
 }
 void QuickLook(FileSystemInfo f){
  if(f==null||privateView)return;
  var root=new DockPanel();
  var head=Label(f.Name,18,ink,true);DockPanel.SetDock(head,Dock.Top);root.Children.Add(head);
  var foot=Row();DockPanel.SetDock(foot,Dock.Bottom);root.Children.Add(foot);
  foot.Children.Add(Tile("Open",()=>Launch(f.FullName)));foot.Children.Add(Tile("Close",Dismiss));
  UIElement view=null;
  try{
   string ext=f.Extension.ToLowerInvariant();var file=f as FileInfo;
   if(f is DirectoryInfo){
    var list=new StackPanel{Margin=new Thickness(4,15,4,10)};
    var children=((DirectoryInfo)f).EnumerateFileSystemInfos().Where(x=>(x.Attributes&(FileAttributes.Hidden|FileAttributes.System))==0).Take(81).ToList();
    list.Children.Add(Label((children.Count>80?"80+":children.Count.ToString())+" items   ·   Modified "+f.LastWriteTime.ToString("g"),13,ink,true));
    foreach(var child in children.Take(80)){
     var row=Row();row.Margin=new Thickness(0,3,0,3);
     row.Children.Add(Fluent(child is DirectoryInfo?"\uE8B7":"\uE8A5",14,ink));row.Children.Add(Label("    "+child.Name,14,ink));list.Children.Add(row);
    }
    view=new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
   }else if(file!=null&&file.Length<25000000&&new[]{".jpg",".png",".jpeg",".bmp",".gif"}.Contains(ext)){
    var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.DecodePixelWidth=720;image.UriSource=new Uri(f.FullName);image.EndInit();
    view=new Image{Source=image,Stretch=Stretch.Uniform,Margin=new Thickness(6)};
   }else if(file!=null&&new[]{".txt",".md",".csv",".log",".json",".xml",".cs",".js",".css",".html"}.Contains(ext)){
    var data=new char[12000];string value;using(var reader=File.OpenText(f.FullName))value=new string(data,0,reader.ReadBlock(data,0,data.Length));
    var t=Field(value);t.TextWrapping=TextWrapping.Wrap;t.IsReadOnly=true;t.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;view=t;
   }else if(file!=null)foot.Children.Add(Label("    "+(file.Length/1024.0).ToString("N1")+" KB",13,ink));
  }catch{}
  root.Children.Add(view??IconView(f.FullName,null,90,f.Name));
  double ww=Math.Min(726,w-50),hh=Math.Min(481,h-140);
  var win=PopupPane(root,ww,hh,(w-ww)/2,(h-hh)/2,theme<3);
  win.PreviewKeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Space){e.Handled=true;Dismiss();}};
 }
}
