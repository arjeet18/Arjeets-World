using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Text;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Path=System.IO.Path;
partial class World {
 const string StoreId="Microsoft.WindowsStore_8wekyb3d8bbwe!App",SettingsId="windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel";
 static bool IsApp(string target){return target!=null&&target.StartsWith("app:",StringComparison.OrdinalIgnoreCase)&&target.Length>4&&target.Substring(4).All(c=>char.IsLetterOrDigit(c)||"_-!.".Contains(c));}
 static string Executable(string tag){
  switch(tag){
   case "explorer":return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");
   case "store":return "app:"+StoreId;
   case "settings":return "app:"+SettingsId;
   case "chrome":case "edge":case "code":
    var rel=tag=="edge"?@"Microsoft\Edge\Application\msedge.exe":tag=="code"?@"Programs\Microsoft VS Code\Code.exe":@"Google\Chrome\Application\chrome.exe";
    foreach(var f in new[]{Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.LocalApplicationData}){
     var path=Path.Combine(Environment.GetFolderPath(f),rel);if(File.Exists(path))return path;
    }
    break;
  }
  return tag;
 }
 bool LaunchNative(string target){
  if(target=="store"){Sys("ms-windows-store:");return true;}
  if(target=="settings"){Sys("ms-settings:");return true;}
  if(IsApp(target)){Process.Start("explorer.exe",@"shell:AppsFolder\"+target.Substring(4));return true;}
  if(target=="chrome"||target=="edge"){var path=Executable(target);if(!File.Exists(path))throw new FileNotFoundException();Process.Start(path);return true;}
  return false;
 }
 static string DisplayName(string tag){
  switch(tag){case "store":return "Microsoft Store";case "explorer":return "File Explorer";case "settings":return "Settings";case "chrome":return "Google Chrome";case "edge":return "Microsoft Edge";case "code":return "Visual Studio Code";}
  if(Array.IndexOf(fixedApps,tag)>=0)return labels[Array.IndexOf(fixedApps,tag)];
  if(IsApp(tag))return tag.Substring(4).Split('_')[0];
  if(tag.StartsWith("https://"))return new Uri(tag).Host;
  return Path.GetFileNameWithoutExtension(tag);
 }
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr SendMessageTimeout(IntPtr hwnd,uint msg,IntPtr type,IntPtr dpi,uint flags,uint timeout,out IntPtr result);
 [DllImport("user32.dll",EntryPoint="GetClassLongPtrW")]static extern IntPtr ClassIcon(IntPtr hwnd,int n);
 [DllImport("user32.dll")]static extern bool EnumChildWindows(IntPtr parent,Each cb,IntPtr arg);
 [DllImport("kernel32.dll")]static extern IntPtr OpenProcess(int access,bool inherit,int id);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool QueryFullProcessImageName(IntPtr process,int flags,StringBuilder buf,ref int count);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]static extern int GetApplicationUserModelId(IntPtr process,ref int size,StringBuilder buf);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr id);
 [StructLayout(LayoutKind.Sequential)]struct PKey{public Guid fmt;public uint id;}
 [StructLayout(LayoutKind.Explicit,Size=24)]struct Variant{
  [FieldOffset(0)] public ushort kind;
  [FieldOffset(8)] public IntPtr ptr;
 }
 [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Props{void Count();void At();void GetValue(ref PKey key,out Variant value);}
 [DllImport("shell32.dll")]static extern int SHGetPropertyStoreForWindow(IntPtr hwnd,ref Guid iid,out Props props);
 [DllImport("ole32.dll")]static extern int PropVariantClear(ref Variant v);
 static string WindowAppId(IntPtr id){
  Props store=null;
  try{var iid=typeof(Props).GUID;if(SHGetPropertyStoreForWindow(id,ref iid,out store)!=0||store==null)return "";
   var key=new PKey{fmt=new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"),id=5};
   Variant value;store.GetValue(ref key,out value);
   try{return value.kind==31?(Marshal.PtrToStringUni(value.ptr)??""):"";}finally{PropVariantClear(ref value);}
  }catch{return "";}finally{if(store!=null)Marshal.ReleaseComObject(store);}
 }
 static string ProcessPath(int pid,out string app){
  app="";var handle=OpenProcess(0x1000,false,pid);if(handle==IntPtr.Zero)return "";
  try{
   int n=1024;var buf=new StringBuilder(n);if(GetApplicationUserModelId(handle,ref n,buf)==0)app=buf.ToString();
   n=4096;buf=new StringBuilder(n);
   return QueryFullProcessImageName(handle,0,buf,ref n)?buf.ToString():"";
  }finally{CloseHandle(handle);}
 }
 Win Identify(IntPtr id,int pid,string label){
  string app,path=ProcessPath(pid,out app);
  if(path.EndsWith(@"\ApplicationFrameHost.exe",StringComparison.OrdinalIgnoreCase)){
   EnumChildWindows(id,delegate(IntPtr child,IntPtr arg){
    int dp;GetWindowThreadProcessId(child,out dp);if(dp==pid||dp==0)return true;
    string aid,file=ProcessPath(dp,out aid);
    if(aid=="")return true;app=aid;path=file;return false;
   },IntPtr.Zero);
  }
  string wid=WindowAppId(id);if(wid!="")app=wid;
  var name=Path.GetFileNameWithoutExtension(path);
  try{
   if(name.Equals("explorer",StringComparison.OrdinalIgnoreCase))name="File Explorer";
   else if(name.Equals("SystemSettings",StringComparison.OrdinalIgnoreCase))name="Settings";
   else if(path!=""){
    var desc=FileVersionInfo.GetVersionInfo(path).FileDescription;if(!string.IsNullOrWhiteSpace(desc))name=desc;
   }
  }catch{}
  if(string.IsNullOrWhiteSpace(name)||name=="Application Frame Host")name=label;
  string key=app!=""?"app:"+app:path!=""?path:"pid:"+pid;
  return new Win{id=id,pid=pid,name=name,label=label,path=path,app=app,key=key};
 }
 void Scan(bool redraw){
  var next=new List<Win>();var buf=new StringBuilder(512);
  EnumWindows(delegate(IntPtr id,IntPtr arg){
   try{
    if(!IsWindowVisible(id))return true;
    int flags=GetWindowLong(id,-20);bool app=(flags&0x40000)!=0;
    if(!app&&((flags&0x08000080)!=0||GetWindow(id,4)!=IntPtr.Zero))return true;
    int pid,cloaked;GetWindowThreadProcessId(id,out pid);
    if(pid==self||pid==0)return true;
    if(DwmGetWindowAttribute(id,14,out cloaked,4)==0&&cloaked!=0)return true;
    int chars=GetWindowText(id,buf,buf.Capacity);if(chars==0&&!app&&(GetWindowLong(id,-16)&0x20000)==0)return true;
    string cls=ClassName(id);if(cls=="Progman"||cls=="WorkerW"||cls=="Shell_TrayWnd"||cls=="Shell_SecondaryTrayWnd"||cls=="Windows.UI.Core.CoreWindow"||cls=="XamlExplorerHostIslandWindow")return true;
    string label=chars>0?buf.ToString():"";
    var a=wins.Find(v=>v.id==id&&v.pid==pid);
    if(a==null)a=Identify(id,pid,label);
    a.label=label!=""?label:a.name;
    if(a.name!=""||a.label!="")next.Add(a);
   }catch{}
   return true;
  },IntPtr.Zero);
  // Preserve the left-to-right order when the user changes focus.
  foreach(var old in wins.Where(v=>!next.Contains(v))){images.Remove(old.key+"#"+old.id+"#"+old.pid);dockRects.Remove(old);}
  wins=wins.Where(v=>next.Contains(v)).Concat(next.Where(v=>!wins.Contains(v))).ToList();
  var key=string.Join("|",wins.Select(a=>a.pid+"."+a.id));
  if(key!=signature){
   signature=key;
   if(redraw&&p.ShowDock)BuildDock();
  }
 }
 static bool IsMatch(Win a,string target,string path){
  if(a.path!=""&&a.path.Equals(path,StringComparison.OrdinalIgnoreCase)){
   if((target=="chrome"||target=="edge")&&a.app.IndexOf("_crx_",StringComparison.OrdinalIgnoreCase)>=0)return false;
   return true;
  }
  if(a.key.Equals(path,StringComparison.OrdinalIgnoreCase))return true;
  if(target=="settings"&&a.path.EndsWith("SystemSettings.exe",StringComparison.OrdinalIgnoreCase))return true;
  if(target=="store"&&a.app.StartsWith("Microsoft.WindowsStore_",StringComparison.OrdinalIgnoreCase))return true;
  return false;
 }
 [StructLayout(LayoutKind.Sequential)]struct IconSize{public int x,y;}
 [ComImport,Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface ImageFactory{[PreserveSig]int GetImage(IconSize sz,uint flags,out IntPtr bmp);}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]static extern int SHCreateItemFromParsingName(string name,IntPtr ctx,ref Guid iid,out ImageFactory item);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr bmp);
 [DllImport("user32.dll",CharSet=CharSet.Unicode,EntryPoint="PrivateExtractIconsW",ExactSpelling=true)]
 static extern uint ExtractFileIcons(string path,int index,int width,int height,out IntPtr icon,out uint resource,int count,uint flags);
 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
 static BitmapSource FileIcon(string path){
  if(string.IsNullOrEmpty(path)||!path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||!File.Exists(path))return null;
  IntPtr icon=IntPtr.Zero;
  try{
   uint resource;
   if(ExtractFileIcons(path,0,96,96,out icon,out resource,1,0)==1&&icon!=IntPtr.Zero){
    var src=Imaging.CreateBitmapSourceFromHIcon(icon,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());src.Freeze();return src;
   }
   using(var ico=System.Drawing.Icon.ExtractAssociatedIcon(path)){
    if(ico==null)return null;
    var src=Imaging.CreateBitmapSourceFromHIcon(ico.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());src.Freeze();return src;
   }
  }catch{return null;}finally{if(icon!=IntPtr.Zero)DestroyIcon(icon);}
 }
 static BitmapSource ShellIcon(string path,bool thumbnail=false){
  if(string.IsNullOrEmpty(path)||path.StartsWith("https://"))return null;
  if(IsApp(path))path=@"shell:AppsFolder\"+path.Substring(4);
  ImageFactory item=null;IntPtr bitmap=IntPtr.Zero;
  try{
   var g=typeof(ImageFactory).GUID;
   if(SHCreateItemFromParsingName(path,IntPtr.Zero,ref g,out item)!=0||item==null)return null;
   if(item.GetImage(new IconSize{x=96,y=96},thumbnail?0u:5u,out bitmap)!=0||bitmap==IntPtr.Zero)return null;
   var src=Imaging.CreateBitmapSourceFromHBitmap(bitmap,IntPtr.Zero,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
   int stride=src.PixelWidth*4;byte[] bytes=new byte[stride*src.PixelHeight];src.CopyPixels(bytes,stride,0);
   bool hasAlpha=false;for(int i=3;i<bytes.Length;i+=4)if(bytes[i]>0){hasAlpha=true;break;}
   if(hasAlpha)src=BitmapSource.Create(src.PixelWidth,src.PixelHeight,96,96,PixelFormats.Pbgra32,null,bytes,stride);
   src.Freeze();return src;
  }catch{return null;}finally{if(bitmap!=IntPtr.Zero)DeleteObject(bitmap);if(item!=null)Marshal.ReleaseComObject(item);}
 }
 static ImageSource GetOriginal(Win a,string target){
  BitmapSource source=null;
  if(a!=null){
   if(IsApp(a.key)&&a.key.Contains("!"))source=ShellIcon(a.key);
   if(source==null)try{
    IntPtr icon=IntPtr.Zero;
    foreach(int t in new[]{1,2,0}){
     IntPtr result;if(SendMessageTimeout(a.id,127,new IntPtr(t),new IntPtr(144),2,45,out result)!=IntPtr.Zero&&result!=IntPtr.Zero){icon=result;break;}
    }
    if(icon==IntPtr.Zero)icon=ClassIcon(a.id,-14);
    if(icon==IntPtr.Zero)icon=ClassIcon(a.id,-34);
    if(icon!=IntPtr.Zero){source=Imaging.CreateBitmapSourceFromHIcon(icon,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());source.Freeze();}
   }catch{}
   if(source==null)source=FileIcon(a.path)??ShellIcon(a.path);
  }
  if(source==null)source=FileIcon(target)??ShellIcon(target);
  if(source==null&&target=="app:"+SettingsId)source=ShellIcon(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),@"ImmersiveControlPanel\SystemSettings.exe"));
  return source;
 }
 readonly Dictionary<string,ImageSource> images=new Dictionary<string,ImageSource>(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,List<Action<ImageSource>>> requests=new Dictionary<string,List<Action<ImageSource>>>(StringComparer.OrdinalIgnoreCase);
 readonly System.Threading.SemaphoreSlim slots=new System.Threading.SemaphoreSlim(4);
 void ResolveImage(string target,Win a,Action<ImageSource> done){
  string key=a==null?target:a.key+"#"+a.id+"#"+a.pid;
  ImageSource source;
  if(images.TryGetValue(key,out source)){done(source);return;}
  List<Action<ImageSource>> wait;
  if(requests.TryGetValue(key,out wait)){wait.Add(done);return;}
  wait=new List<Action<ImageSource>>{done};requests.Add(key,wait);
  Task.Run(async delegate{
   await slots.WaitAsync();ImageSource result=null;
   try{result=GetOriginal(a,target);}catch{}finally{slots.Release();}
   if(!closed)await Dispatcher.InvokeAsync(new Action(delegate{
    requests.Remove(key);if(images.Count>360)images.Clear();if(a==null||wins.Contains(a))images[key]=result;
    foreach(var callback in wait)callback(result);
   }));
  });
 }
 FrameworkElement IconView(string target,Win a,double size,string label){
  var surface=new Grid{Width=size,Height=size};
  var fallback=T(string.IsNullOrWhiteSpace(label)?"•":label.Substring(0,1).ToUpperInvariant(),size*.52,Brushes.White);fallback.HorizontalAlignment=HorizontalAlignment.Center;
  surface.Children.Add(Box(fallback,B("79405070"),size*.23,0,size*.13));
  if(!p.Mono)ResolveImage(target,a,source=>{
   if(source==null)return;
   var image=new Image{Source=source,Width=size,Height=size,Stretch=Stretch.Uniform};
   RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
   surface.Children.Clear();surface.Children.Add(image);
  });
  return surface;
 }
}
