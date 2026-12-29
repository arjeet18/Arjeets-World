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

partial class World{
 static readonly Badge[] tileKeys={Badge.Wifi,Badge.Bluetooth,Badge.Focus,Badge.Night,Badge.Audio,Badge.Display,Badge.Camera,Badge.Record,Badge.Quick,Badge.Battery};
 static readonly string[] tileNames={"Wi-Fi","Bluetooth","Focus","Night light","Audio output","Display","Screenshot","Record screen","Quick settings","Power & battery"};
 List<Badge> OrderedTiles(){
  var list=new List<Badge>();Badge key;
  foreach(string part in (p.TileOrder??"").Split(','))if(Enum.TryParse<Badge>(part,out key)&&tileKeys.Contains(key)&&!list.Contains(key))list.Add(key);
  return list.Concat(tileKeys.Except(list)).ToList();
 }
 bool IsHidden(Badge key){return (p.HiddenTiles??"").Split(',').Contains(key.ToString());}
 string WifiCaption(){
  if(!poster)try{
   return System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Any(n=>
    n.NetworkInterfaceType==System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211&&n.OperationalStatus==System.Net.NetworkInformation.OperationalStatus.Up)?"Wi-Fi · Linked":"Wi-Fi · Offline";
  }catch{}
  return "Wi-Fi";
 }
 string BatteryCaption(){
  if(!poster)try{
   var v=System.Windows.Forms.SystemInformation.PowerStatus.BatteryLifePercent;
   if(v>=0&&v<=1)return "Battery · "+v.ToString("P0");
  }catch{}
  return "Power & battery";
 }
 void EditControls(StackPanel body,Brush pale,Brush dark){
  var options=Row();body.Children.Add(options);
  options.Children.Add(Btn(p.RoomyTiles?"Size   ·   Large":"Size   ·   Compact",()=>{p.RoomyTiles=!p.RoomyTiles;Save();Studio(10);},pale,dark,13));
  options.Children.Add(Btn("Reset layout",()=>{p.RoomyTiles=false;p.TileOrder=p.HiddenTiles="";Save();Studio(10);},pale,dark,13));
  options.Children.Add(Btn("Open controls",()=>{if(studio!=null)studio.Hide();Panel(1);},B("3464A0"),White,13));
  body.Children.Add(Label("   Move tiles up or down. The first six appear above the sliders.",13,dark));
  var order=OrderedTiles();
  foreach(Badge key in order){
   int idx=order.IndexOf(key);
   var row=new DockPanel{Margin=new Thickness(2,2,6,2)};
   var icon=ControlIcon(key,30);icon.Margin=new Thickness(2,0,14,0);row.Children.Add(icon);
   Action<int> move=delta=>{
    if(idx+delta<0||idx+delta>=order.Count)return;
    order.RemoveAt(idx);order.Insert(idx+delta,key);p.TileOrder=string.Join(",",order);Save();Studio(10);
   };
   var arrows=Row();DockPanel.SetDock(arrows,Dock.Right);arrows.Margin=new Thickness(10,0,0,0);
   arrows.Children.Add(Btn("↑",()=>move(-1),pale,dark,14,10,4));arrows.Children.Add(Btn("↓",()=>move(1),pale,dark,14,10,4));row.Children.Add(arrows);
   row.Children.Add(Switch(tileNames[Array.IndexOf(tileKeys,key)],!IsHidden(key),v=>{
    p.HiddenTiles=string.Join(",",order.Where(x=>x==key?!v:IsHidden(x)));Save();
   }));body.Children.Add(row);
  }
 }
 void StudioSix(StackPanel body,Action<string,bool,Action<bool>> check,Brush pale,Brush dark){
  body.Children.Add(Label("Collections",17,dark,true));
  var row=Row();body.Children.Add(row);
  string[] titles={"Blue hour","Orchard","Afterglow"};
  for(int i=0;i<3;i++){
   int k=i;
   var stack=new StackPanel();stack.Children.Add(Label(titles[i],16,White,true));stack.Children.Add(Label(new[]{"Soft blue  ·  Modern","Sage  ·  Classic","Coral  ·  Bold"}[i],12,White));
   var card=Tap(Box(stack,Brushes.Transparent,12,13,16),()=>{
    p.Theme=new[]{14,0,11}[k];p.Palette=new[]{2,1,3}[k];p.Face=new[]{3,1,4}[k];p.Glass=new[]{60,77,66}[k];
    p.TimeFont=p.DayFont=p.TimeWeight=p.DayWeight=p.TimeTone=p.DayTone=0;
    p.Wallpaper="";p.Auto=false;p.Clock=p.Chromatic=true;theme=-1;Save();Draw();Studio(9);
   },titles[i],Blend(new[]{"3869A1","336858","9D4F64"}[k],"19243D",55),15);
   card.Width=163;card.Margin=new Thickness(2,8,8,9);row.Children.Add(card);
  }
  check("Tint glass with the wallpaper",p.Chromatic,v=>p.Chromatic=v);
  body.Children.Add(Btn("Living Time   ·   History and lighting",()=>Studio(11),pale,dark,13));
  check("Classic daylight when Living Time lighting is off",p.Daylight,v=>p.Daylight=v);
  check("Reduce desktop distractions during Focus",p.QuietFocus,v=>{p.QuietFocus=v;quietLayout=active&&v;});
  check("Show live output levels during playback",p.LevelMeter,v=>p.LevelMeter=v);
  check("Animate windows back from the dock",p.ReverseDock,v=>p.ReverseDock=v);
  var buttons=Row();body.Children.Add(buttons);
  buttons.Children.Add(Btn("Modes & Spaces",()=>{studio.Hide();Modes();},pale,dark,13));
  buttons.Children.Add(Btn("Edit Control Centre",()=>Studio(10),pale,dark,13));
  buttons.Children.Add(Btn("Import calendar",PickAgenda,pale,dark,13));
  if(!string.IsNullOrEmpty(p.CalendarSource))buttons.Children.Add(Btn("Clear",()=>{p.CalendarSource="";LoadAgenda();Save();Studio(9);},pale,dark,13));
  body.Children.Add(Label("Ctrl + Alt + J   Modes     •     Ctrl + Alt + ↓   Leave Cinema",13,dark));
 }
 string caughtFile;DateTime caughtAt;
 bool CatchReady(){return !privateView&&p.ActivityAlerts&&!string.IsNullOrEmpty(caughtFile)&&(DateTime.UtcNow-caughtAt).TotalMinutes<3&&File.Exists(caughtFile);}
 void PreviewCatch(){if(!CatchReady())return;var file=new FileInfo(caughtFile);OpenBar(-1);QuickLook(file);}
 void CatchCard(Canvas c){
  var panel=Inside(Card(c,242,127,390,60,Blend("244F64","193046",60)));
  var name=At(panel,Label(Path.GetFileName(caughtFile),13,White,true),13,8,208);
  At(panel,Label("Drag file   ·   Space to preview",11,Lilac),13,31,211);
  name.Cursor=Cursors.Hand;Point? down=null;
  name.MouseLeftButtonDown+=(o,e)=>{down=e.GetPosition(name);};
  name.MouseMove+=(o,e)=>{
   if(!down.HasValue||e.LeftButton!=MouseButtonState.Pressed||!CatchReady()||(e.GetPosition(name)-down.Value).Length<5)return;
   down=null;choosing=true;
   try{DragDrop.DoDragDrop(name,new DataObject(DataFormats.FileDrop,new[]{caughtFile}),DragDropEffects.Copy);}finally{choosing=false;}
  };
  At(panel,Btn("Peek",PreviewCatch,Dim,White,12,8,6),220,11,67);
  At(panel,Btn("+ Shelf",()=>{if(CatchReady()){AddShelf(new[]{caughtFile});OpenBar(3);}},Lilac,B("18253A"),12,8,6),289,11,89);
 }
 string GroupedNotices(){
  return notices.Count==0?"No new alerts":string.Join("\n",notices.Reverse().GroupBy(x=>x.Length>8?x.Substring(8):x)
   .Take(4).Select(x=>x.First()+(x.Count()>1?"    ×"+x.Count():"")));
 }
}
