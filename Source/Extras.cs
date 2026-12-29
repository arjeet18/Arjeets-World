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
 List<KeyValuePair<DateTime,string>> agenda=new List<KeyValuePair<DateTime,string>>();
 DateTime agendaStamp;int agendaLoad;
 static List<KeyValuePair<DateTime,string>> ParseCalendar(string source){
  var items=new List<KeyValuePair<DateTime,string>>();
  bool inside=false,cancelled=false;string name=null;DateTime time=DateTime.MinValue;
  var culture=System.Globalization.CultureInfo.InvariantCulture;
  foreach(var line in source.Replace("\r","").Replace("\n ","").Replace("\n\t","").Split('\n')){
   if(line=="BEGIN:VEVENT"){inside=true;cancelled=false;time=DateTime.MinValue;name=null;}
   if(!inside)continue;
   if(line=="END:VEVENT"){
    inside=false;if(!cancelled&&time!=DateTime.MinValue&&!string.IsNullOrWhiteSpace(name))
     items.Add(new KeyValuePair<DateTime,string>(time,name.Substring(0,Math.Min(120,name.Length))));
    if(items.Count>1999)break;
    continue;
   }
   int i=line.IndexOf(':');if(i<0)continue;
   var field=line.Substring(0,i).Split(';')[0];var data=line.Substring(i+1);
   if(field=="SUMMARY")name=data.Replace("\\,",",").Replace("\\n"," ");
   if(field=="STATUS"&&data=="CANCELLED")cancelled=true;
   if(field=="DTSTART"){
    bool utc=data.EndsWith("Z");
    if(DateTime.TryParseExact(data.TrimEnd('Z'),new[]{"yyyyMMdd","yyyyMMdd'T'HHmmss","yyyyMMdd'T'HHmm"},culture,System.Globalization.DateTimeStyles.None,out time)&&utc)
     time=DateTime.SpecifyKind(time,DateTimeKind.Utc).ToLocalTime();
   }
  }
  return items.OrderBy(x=>x.Key).ToList();
 }
 async void LoadAgenda(){
  int version=++agendaLoad;string file=p.CalendarSource;agenda.Clear();agendaStamp=DateTime.UtcNow.AddMinutes(15);
  if(poster||string.IsNullOrWhiteSpace(file))return;
  try{
   var items=await Task.Run(()=>{
    if(!Path.IsPathRooted(file)||file.StartsWith(@"\\")||new FileInfo(file).Length>2097152)throw new IOException();
    return ParseCalendar(File.ReadAllText(file));
   });
   if(!closed&&version==agendaLoad)agenda=items;
  }catch{if(!closed&&version==agendaLoad)Notice("Calendar unavailable");}
 }
 string NextEvent(){
  if(agendaStamp<DateTime.UtcNow&&!string.IsNullOrEmpty(p.CalendarSource))LoadAgenda();
  var now=DateTime.Now;
  var next=agenda.FirstOrDefault(x=>x.Key>=now||(x.Key.Date==now.Date&&x.Key.TimeOfDay==TimeSpan.Zero));
  return next.Value==null?"No reminders":next.Key.ToString(next.Key.Date==now.Date?"HH:mm  ":"ddd d MMM  HH:mm  ")+next.Value;
 }
 void PickAgenda(){
  var dialog=new Microsoft.Win32.OpenFileDialog{Filter="Local calendar (*.ics)|*.ics"};
  if(dialog.ShowDialog(studio)!=true)return;
  p.CalendarSource=dialog.FileName;LoadAgenda();Save();Studio(9);
 }
 Action<string> openTab;
 int fileTabCount;
 void FileTabs(Window window,StackPanel strip,StackPanel favorites,string start,Action<string> navigate,out Action<string> changed){
  var tabs=new List<string>{start};int index=0;
  Action repaint=null;
  Action close=()=>{if(tabs.Count==1){window.Close();return;}tabs.RemoveAt(index);index=Math.Min(tabs.Count-1,index);navigate(tabs[index]);};
  openTab=path=>{if(tabs.Count>=10){Notice("Ten tabs open");return;}tabs.Add(path??tabs[index]);index=tabs.Count-1;navigate(tabs[index]);};
  repaint=()=>{
   fileTabCount=tabs.Count;strip.Children.Clear();favorites.Children.Clear();
   var path=tabs[index];bool pinned=p.Favorites.Contains(path);
   strip.Children.Add(Glyph("\uE710",14,()=>openTab(null),"New tab   ·   Ctrl + T",White,Dim,30));
   strip.Children.Add(Glyph(pinned?"\uE735":"\uE734",15,()=>{
    if(pinned)p.Favorites.Remove(path);else p.Favorites.Insert(0,path);Save();repaint();
   },pinned?"Remove favorite":"Add to favorites",pinned?Amber:White,Dim,30));
   strip.Children.Add(Glyph("\uE711",12,close,"Close tab   ·   Ctrl + W",White,Dim,30));
   for(int i=0;i<tabs.Count;i++){
    int number=i;string label=Path.GetFileName(tabs[i]);if(string.IsNullOrEmpty(label))label=tabs[i];
    var button=Btn(label,()=>{index=number;navigate(tabs[number]);},i==index?B("56658DD9"):Dim,White,12,10,5);
    button.MaxWidth=145;button.ToolTip=tabs[i];strip.Children.Add(button);
   }
   if(p.Favorites.Count>0)favorites.Children.Add(Label("   Favorites",12,Lilac,true));
   foreach(var fav in p.Favorites){
    string text=Path.GetFileName(fav);var b=Btn(string.IsNullOrEmpty(text)?fav:text,()=>navigate(fav),Dim,White,12,9,6);
    b.ToolTip=fav+"   ·   Right-click to remove";b.MouseRightButtonUp+=delegate{p.Favorites.Remove(fav);Save();repaint();};
    favorites.Children.Add(b);
   }
  };
  changed=path=>{tabs[index]=path;repaint();};
  window.PreviewKeyDown+=(o,e)=>{
   if(Keyboard.Modifiers!=ModifierKeys.Control)return;
   if(e.Key==System.Windows.Input.Key.T){e.Handled=true;openTab(null);}
   if(e.Key==System.Windows.Input.Key.W){e.Handled=true;close();}
   if(e.Key==System.Windows.Input.Key.Tab){e.Handled=true;index=(index+1)%tabs.Count;navigate(tabs[index]);}
  };
  window.Closed+=delegate{fileTabCount=0;openTab=null;};
 }
}
