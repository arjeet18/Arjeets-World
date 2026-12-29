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

public partial class Prefs{
 public bool Chromatic=true,Daylight=false,QuietFocus=false,LevelMeter=true,ReverseDock=true;
 public string CalendarSource="",TileOrder="",HiddenTiles="";
 public bool RoomyTiles;
 public List<string> Favorites=new List<string>();
 public List<SavedSpace> Spaces=new List<SavedSpace>();
}
partial class World{
 bool dirtyWindows,modeKey,cinema,privateView,quietLayout,studying,onBattery;
 delegate void WindowChanged(IntPtr hook,uint code,IntPtr hwnd,int obj,int child,uint thread,uint time);
 [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr mod,WindowChanged proc,uint pid,uint tid,uint flags);
 [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr hook);
 IntPtr windowHook,foregroundHook;
 WindowChanged windowsChanged;
 void StartSix(){
  if(poster)return;
  modeKey=RegisterHotKey(handle,9,0x4003,0x4A);
  windowsChanged=delegate(IntPtr hook,uint code,IntPtr hwnd,int obj,int child,uint thread,uint when){
   if(hwnd!=IntPtr.Zero&&obj==0&&child==0)dirtyWindows=true;
  };
  windowHook=SetWinEventHook(0x8000,0x8003,IntPtr.Zero,windowsChanged,0,0,2);
  foregroundHook=SetWinEventHook(3,3,IntPtr.Zero,windowsChanged,0,0,2);
  if(isle!=null)isle.MouseEnter+=delegate{if(!closed)SensePointer();};
  menuBar.MouseMove+=delegate{
   if(!closed&&p.Island&&!isle.IsVisible&&!cinema)SensePointer();
  };
  meter.Tick+=delegate{SampleOutput();};
  LoadAgenda();
 }
 void StopSix(){
  if(windowHook!=IntPtr.Zero)UnhookWinEvent(windowHook);
  if(foregroundHook!=IntPtr.Zero)UnhookWinEvent(foregroundHook);
  if(modeKey)UnregisterHotKey(handle,9);
  meter.Stop();FinishSession();
 }
 [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface EndpointPeak{void GetPeakValue(out float value);}
 EndpointPeak endpointPeak;string endpointId;
 readonly DispatcherTimer meter=new DispatcherTimer(DispatcherPriority.Background);
 readonly double[] levels=new double[38];
 void SetupPeak(Device d){
  endpointPeak=null;
  try{
   d.GetId(out endpointId);
   object o;Guid g=typeof(EndpointPeak).GUID;d.Activate(ref g,23,IntPtr.Zero,out o);
   endpointPeak=(EndpointPeak)o;
  }catch{}
 }
 DateTime audioCheck;
 void CheckOutput(){
  if(poster||DateTime.UtcNow<audioCheck)return;
  audioCheck=DateTime.UtcNow.AddSeconds(p.Eco?10:5);
  onBattery=System.Windows.Forms.SystemInformation.PowerStatus.PowerLineStatus==System.Windows.Forms.PowerLineStatus.Offline;
  try{
   Device d;((Devices)new Enumerator()).GetDefaultAudioEndpoint(0,1,out d);
   string id;d.GetId(out id);
   if(id==endpointId&&audio!=null)return;
   bool changed=endpointId!=null;InitAudio();
   if(changed&&p.Alerts)Notice("Sound output changed");
  }catch{audio=null;endpointPeak=null;meter.Stop();}
 }
 void SyncMeter(){
  if(playing&&p.LevelMeter&&p.Motion&&!poster&&!privateView&&endpointPeak!=null&&isle.IsVisible&&
    ((waveHost!=null&&waveHost.IsVisible)||(largeWave!=null&&largeWave.IsVisible))){
   int ms=onBattery?135:p.Eco?95:48;
   if(ms!=meter.Interval.TotalMilliseconds)meter.Interval=TimeSpan.FromMilliseconds(ms);
   if(!meter.IsEnabled)meter.Start();
  }else if(meter.IsEnabled)meter.Stop();
 }
 void SampleOutput(){
  if(closed||!isle.IsVisible){meter.Stop();return;}
  try{
   float peak;endpointPeak.GetPeakValue(out peak);
   Array.Copy(levels,1,levels,0,levels.Length-1);levels[37]=Math.Max(.12,Math.Min(1,Math.Sqrt(peak)*1.65));
   SetLevel(waveHost);SetLevel(largeWave);
  }catch{meter.Stop();endpointPeak=null;}
 }
 void SetLevel(Canvas c){
  if(c==null||!c.IsVisible)return;
  for(int i=0;i<c.Children.Count&&i<38;i++){
   var tr=c.Children[i].RenderTransform as ScaleTransform;
   if(tr!=null)tr.ScaleY=levels[38-c.Children.Count+i];
  }
 }
 Border sunLayer,collapsing;int sunSlot=-1;
 Color wallpaperTint;
 void ApplyLight(){
  if(map!=null&&map.Length>0){
   long r=0,g=0,b=0;
   foreach(int px in map){r+=(px>>16)&255;g+=(px>>8)&255;b+=px&255;}
   wallpaperTint=Color.FromRgb((byte)(r/map.Length),(byte)(g/map.Length),(byte)(b/map.Length));
  }
  if(sunLayer!=null)canvas.Children.Remove(sunLayer);
  sunLayer=null;sunSlot=-1;
  if((p.Daylight||p.Living&&p.LivingSky)&&!SystemParameters.HighContrast){
   sunLayer=new Border{IsHitTestVisible=false,Width=w,Height=h};canvas.Children.Insert(0,sunLayer);Sunlight(DateTime.Now);
  }
 }
 void Sunlight(DateTime now){
  if(sunLayer==null)return;
  if(p.Living&&p.LivingSky){LivingLight(now);return;}
  int slot=now.Hour*6+now.Minute/10;if(sunSlot==slot)return;sunSlot=slot;
  double t=slot/6.0,warm=Math.Max(0,1-Math.Min(Math.Abs(t-7),Math.Abs(t-18))/3);
  double night=Math.Min(1,Math.Max(0,(Math.Abs(t-12.5)-5)/2.5));
  var day=Color.FromArgb((byte)(6+warm*46),255,163,86);
  var dusk=Color.FromArgb((byte)(night*65),6,10,46);
  sunLayer.Background=new LinearGradientBrush(day,dusk,30+t*5);
 }
 Brush Toned(bool dark){
  var c=wallpaperTint;
  byte v=(byte)(dark?30:223);
  Color top=Color.FromArgb(242,(byte)(v+c.R/8),(byte)(v+c.G/8),(byte)(v+c.B/8));
  var result=new LinearGradientBrush(top,dark?Color.FromArgb(246,13,16,30):Color.FromArgb(245,248,250,255),78);
  result.Freeze();return result;
 }
 void OutputPicker(){
  if(poster)return;
  if(Environment.OSVersion.Version.Build>=22631)Chord(91,17,86);
  else Sys("ms-settings:sound");
 }
}
