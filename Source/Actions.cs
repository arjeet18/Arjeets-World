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
 static readonly string[] powerNames={"Lock","Sleep","Hibernate","Sign out","Restart","Shut down"};
 static readonly string[] powerIcons={"\uE72E","\uE708","\uE945","\uF3B1","\uE777","\uE7E8"};
 [DllImport("powrprof.dll",SetLastError=true)][return:MarshalAs(UnmanagedType.U1)]static extern bool SetSuspendState(byte hibernate,byte force,byte disableWake);
 [DllImport("powrprof.dll")][return:MarshalAs(UnmanagedType.U1)]static extern bool IsPwrHibernateAllowed();
 [DllImport("powrprof.dll")][return:MarshalAs(UnmanagedType.U1)]static extern bool IsPwrSuspendAllowed();
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenProcessToken(IntPtr process,uint access,out IntPtr token);
 [StructLayout(LayoutKind.Sequential,Pack=4)]struct Priv{public int count;public long luid;public int attrs;}
 [DllImport("advapi32.dll",SetLastError=true,CharSet=CharSet.Unicode)]static extern bool LookupPrivilegeValue(string machine,string name,out long luid);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool AdjustTokenPrivileges(IntPtr token,bool disable,ref Priv request,int size,out Priv old,out int bytes);
 [DllImport("kernel32.dll",EntryPoint="CloseHandle")]static extern bool ClosePowerToken(IntPtr token);
 static void Suspend(bool hibernate){
  IntPtr token;
  using(var proc=Process.GetCurrentProcess())if(!OpenProcessToken(proc.Handle,40,out token))throw new System.ComponentModel.Win32Exception();
  try{
   Priv enable=new Priv{count=1,attrs=2},old;int len;
   if(!LookupPrivilegeValue(null,"SeShutdownPrivilege",out enable.luid)||!AdjustTokenPrivileges(token,false,ref enable,16,out old,out len)||Marshal.GetLastWin32Error()!=0)throw new System.ComponentModel.Win32Exception();
   try{if(!SetSuspendState((byte)(hibernate?1:0),0,0))throw new System.ComponentModel.Win32Exception();}
   finally{AdjustTokenPrivileges(token,false,ref old,16,out enable,out len);}
  }finally{ClosePowerToken(token);}
 }
 static string PowerRequest(int id,bool confirm){
  if(!confirm||id<0||id>=6)return "";
  return new[]{"LockWorkStation","Suspend","Hibernate","/l","/r /t 0","/s /t 0"}[id];
 }
 string powerTest="";int pendingPower=-1;
 void PowerMenu(){
  pendingPower=-1;
  var root=new StackPanel();var head=new DockPanel();var heading=Label("Power",22,ink,true);heading.Width=255;head.Children.Add(heading);
  head.Children.Add(Tile("Power settings",()=>Sys("ms-settings:powersleep")));root.Children.Add(head);
  var grid=new UniformGrid{Columns=3,Rows=2,Margin=new Thickness(0,8,0,7)};root.Children.Add(grid);
  for(int i=0;i<6;i++){
   int id=i;
   var item=new StackPanel();var fg=id>=4?B(theme>=3?"FFBBAE":"922A20"):ink;
   var symbol=Fluent(powerIcons[id],22,fg);symbol.Margin=new Thickness(0,13,0,6);item.Children.Add(symbol);
   var caption=Label(powerNames[id],13,fg,true);caption.HorizontalAlignment=HorizontalAlignment.Center;item.Children.Add(caption);
   var card=Tap(item,()=>ConfirmPower(id),powerNames[id],tint,15);card.Height=78;card.Margin=new Thickness(4);
   if(id==2&&!IsPwrHibernateAllowed()){card.IsEnabled=false;card.Opacity=.36;}
   grid.Children.Add(card);
  }
  var foot=Row();foot.Children.Add(Tile("Cancel",Dismiss));foot.Children.Add(Tile("Exit Arjeet’s World",Close));root.Children.Add(foot);
  PopupPane(root,438,316,(w-438)/2,(h-316)/2,theme<3);
 }
 void ConfirmPower(int id){
  if(id<0||id>=6)return;
  var body=new StackPanel();body.Children.Add(Label(powerNames[id]+" this PC?",23,ink,true));
  var info=Label(id>=3?"Save your work first. Windows will close your apps.":id==0?"You’ll need to sign in again.":"Your open work will stay in this session.",14,ink);
  info.TextWrapping=TextWrapping.Wrap;info.Margin=new Thickness(0,13,0,21);body.Children.Add(info);
  var line=Row();line.Children.Add(Btn("Cancel",()=>CompletePower(id,false),tint,ink));
  line.Children.Add(Btn(powerNames[id],()=>CompletePower(id,true),B(id>=3?"BF4540":"2763B9"),White));
  body.Children.Add(line);
  var a=PopupPane(body,410,184,(w-410)/2,(h-184)/2,theme<3);
  pendingPower=id;a.Closed+=delegate{pendingPower=-1;};
 }
 async void CompletePower(int id,bool confirm){
  if(pendingPower!=id)return;
  var request=PowerRequest(id,confirm);pendingPower=-1;Dismiss();
  if(poster){powerTest=request;return;}
  if(request=="")return;
  Save();
  try{
   if(request=="LockWorkStation"){if(!LockWorkStation())throw new Exception("Windows could not lock the screen.");}
   else if(request=="Suspend"||request=="Hibernate"){Suspend(request=="Hibernate");relayout=true;}
   else{
    var cmd=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"shutdown.exe"),request){UseShellExecute=false,CreateNoWindow=true};
    int result=await Task.Run(()=>{using(var process=Process.Start(cmd)){process.WaitForExit();return process.ExitCode;}});
    if(result!=0)throw new System.ComponentModel.Win32Exception(result);
   }
  }catch(Exception ex){MessageBox.Show(powerNames[id]+" was unavailable.\n"+ex.Message,NameApp);}
 }
}
