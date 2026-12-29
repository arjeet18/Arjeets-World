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
using System.Net;
using System.Web.Script.Serialization;
public partial class Prefs{
 public bool Cards=true;
 public string City="",Pointer="Default";
 public List<string> Shelf=new List<string>();
}
partial class World{
 static Brush White=Brushes.White,Muted=B("B7BDCD"),Lilac=B("C3B8FF"),Amber=B("FFB535"),Dim=B("1AFFFFFF");
 static TextBlock Label(string s,double sz,Brush color=null,bool strong=false){
  var t=T(s,sz,color??White);t.TextTrimming=TextTrimming.CharacterEllipsis;
  if(strong)t.FontWeight=FontWeights.SemiBold;return t;
 }
 static Canvas Area(double width,double height){return new Canvas{Width=width,Height=height};}
 static TNode At<TNode>(Canvas root,TNode node,double x,double y,double width=0,double height=0) where TNode:FrameworkElement{
  if(width>0)node.Width=width;if(height>0)node.Height=height;
  Canvas.SetLeft(node,x);Canvas.SetTop(node,y);root.Children.Add(node);return node;
 }
 static Border Tap(UIElement node,Action act,string hint,Brush bg=null,double r=10){
  var b=Box(node,bg??Brushes.Transparent,r);b.ToolTip=hint;b.Cursor=Cursors.Hand;ToolTipService.SetInitialShowDelay(b,480);
  b.MouseEnter+=delegate{b.Opacity=.76;};b.MouseLeave+=delegate{b.Opacity=1;};
  b.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;act();};return b;
 }
 static Border Glyph(string icon,double size,Action a,string hint,Brush fg=null,Brush bg=null,double side=28){
  var b=Tap(Fluent(icon,size,fg??White),a,hint,bg,side/2);b.Width=b.Height=side;return b;
 }
 static Border Card(Canvas root,double x,double y,double width,double height,Brush color=null,Action click=null,string hint=null){
  var panel=Area(width,height);var tile=click==null?Box(panel,color??B("1B1C22"),17):Tap(panel,click,hint,color??B("1B1C22"),17);
  return At(root,tile,x,y,width,height);
 }
 static Canvas Inside(Border card){return (Canvas)card.Child;}
 static void Ring(Canvas c,double diameter,double progress,Brush color,double thickness=2){
  c.Children.Clear();
  var track=Box(null,Brushes.Transparent,diameter/2);track.BorderThickness=new Thickness(thickness);track.BorderBrush=B("34FFFFFF");At(c,track,0,0,diameter,diameter);
  if(progress<=0)return;
  double a=Clamp(progress,0,.9999)*Math.PI*2,r=(diameter-thickness)/2,m=diameter/2;
  var g=new StreamGeometry();
  using(var ctx=g.Open()){
   ctx.BeginFigure(new Point(m,m-r),false,false);
   ctx.ArcTo(new Point(m+r*Math.Sin(a),m-r*Math.Cos(a)),new Size(r,r),0,a>Math.PI,SweepDirection.Clockwise,true,false);
  }
  At(c,new System.Windows.Shapes.Path{Data=g,Stroke=color,StrokeThickness=thickness,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round},0,0);
 }
 [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out ulong idle,out ulong kernel,out ulong user);
 [StructLayout(LayoutKind.Sequential)]struct Memory{public uint size,load;public ulong total,free,page,available,virt,avail,ext;}
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx(ref Memory mem);
 ulong idle0,busy0;DateTime measured,widgetDay;
 FrameworkElement widgets;Border levelFill;TextBlock levelText,daySummary;
 Canvas[] gauges=new Canvas[3];TextBlock[] readings=new TextBlock[3];
 int shownVol=-2;int[] values={-1,-1,-1};
 Canvas weatherTile,weatherSmall;
 void BuildWidgets(){
  if(widgets!=null)canvas.Children.Remove(widgets);
  widgets=null;weatherTile=null;widgetDay=DateTime.Today;
  ApplyPointer();if(!p.Cards)return;
  var root=Area(238,357);var bg=Blend("DB20283C","DD0B0F1E",64);
  var audioBox=Card(root,0,0,113,111,bg);var sound=Inside(audioBox);
  var track=At(sound,Box(null,B("47C5D3EE"),17),16,13,34,85);track.Cursor=Cursors.Hand;
  levelFill=At(sound,Box(null,White,17),16,98,34,0);levelFill.IsHitTestVisible=false;
  var volumeIcon=At(sound,Fluent("\uE767",16,B("182036")),24,72);volumeIcon.IsHitTestVisible=false;
  track.ToolTip="Drag or scroll for volume";
  Action<double> change=v=>{try{if(audio==null)InitAudio();if(audio!=null){audio.SetMasterVolumeLevelScalar((float)Clamp(v,0,1),IntPtr.Zero);vol=(int)Math.Round(Clamp(v,0,1)*100);Level();}else Sys("ms-settings:sound");}catch{audio=null;}};
  track.MouseLeftButtonDown+=(o,e)=>{track.CaptureMouse();change(1-e.GetPosition(track).Y/85);};
  track.MouseMove+=(o,e)=>{if(track.IsMouseCaptured)change(1-e.GetPosition(track).Y/85);};
  track.MouseLeftButtonUp+=delegate{track.ReleaseMouseCapture();};
  audioBox.MouseWheel+=(o,e)=>change((vol+Math.Sign(e.Delta)*3)/100.0);
  At(sound,Glyph("\uE7F6",16,OutputPicker,"Choose output",White,Dim,32),65,11);
  At(sound,Glyph("\uE74F",15,()=>Key(173),"Mute or unmute",White,Dim,32),65,49);
  levelText=At(sound,Label("",10,Muted,true),58,84,46);levelText.TextAlignment=TextAlignment.Center;
  var perf=Card(root,125,0,113,111,bg,()=>Chord(17,16,27),"Task Manager");
  for(int i=0;i<3;i++){
   int y=10+i*32;var c=Inside(perf);
   gauges[i]=At(c,Area(24,24),11,y);
   At(c,Fluent(new[]{"\uE950","\uE964","\uEDA2"}[i],11,White),16,y+6);
   At(c,Label(new[]{"CPU","RAM","Disk"}[i],10.5,Muted,true),42,y+5);
   readings[i]=At(c,Label("–",11.5,White,true),68,y+4,34);readings[i].TextAlignment=TextAlignment.Right;
  }
  var cal=Card(root,0,123,238,111,bg,()=>OpenBar(2),"Calendar, notes and reminders");
  var body=Inside(cal);var now=DateTime.Today;
  At(body,Label(now.ToString("dddd"),12,B("FF838B"),true),14,12,95);
  At(body,Label(now.ToString("dd"),36,White,true),13,22);
  daySummary=At(body,Label("",10.5,Muted),15,73,91,31);daySummary.TextWrapping=TextWrapping.Wrap;
  At(body,Month(now,114,90),111,10);
  var weather=Card(root,0,246,238,111,Blend("CD3D577E","E1142039",80),WeatherSetup,"Choose weather location");
  weatherTile=Inside(weather);
  foreach(Border tile in root.Children){
   tile.Effect=Shade(14,5,.25);var rim=Box(null,Brushes.Transparent,17);rim.IsHitTestVisible=false;
   rim.BorderBrush=Blend("61DEE8FF","1AD0DDFF",62);rim.BorderThickness=new Thickness(.8);At(Inside(tile),rim,.5,.5,tile.Width-1,tile.Height-1);
  }
  double factor=Math.Min((h-155)/357,Clamp(w/1050,.55,1)*p.CardSize*.01);
  widgets=new Viewbox{Child=root,Width=238*factor,Height=357*factor};
  canvas.Children.Add(widgets);PositionCards(factor);
  shownVol=-2;measured=DateTime.MinValue;Level();PaintWeather();Sample();RefreshWidgets();
 }
 void Level(){
  if(widgets==null||shownVol==vol)return;
  shownVol=vol;double v=vol<0?0:vol*.85;
  levelFill.Height=v;Canvas.SetTop(levelFill,98-v);levelText.Text=vol<0?"–":vol+"%";
 }
 static Canvas Month(DateTime month,double width,double height){
  var first=new DateTime(month.Year,month.Month,1);
  var root=Area(width,height);double step=width/7,dy=height/7,sz=Math.Min(step,dy);
  for(int i=0;i<7;i++){
   var name=At(root,Label("SMTWTFS"[i].ToString(),sz*.7,B("A5B6D0"),true),i*step,0,step);name.TextAlignment=TextAlignment.Center;
  }
  for(int d=0;d<DateTime.DaysInMonth(month.Year,month.Month);d++){
   int n=(int)first.DayOfWeek+d;bool today=first.AddDays(d)==DateTime.Today;double x=(n%7)*step,y=(1+n/7)*dy;
   if(today)At(root,Box(null,B("F66D76"),sz),x+(step-sz)/2,y,sz,sz);
   var number=At(root,Label((d+1).ToString(),sz*.68,White,today),x,y-.3,step,dy);number.TextAlignment=TextAlignment.Center;
  }return root;
 }
 void Sample(){
  try{
   ulong idle,k,u;if(GetSystemTimes(out idle,out k,out u)){
    ulong total=k+u;if(busy0>0&&total>busy0)values[0]=(int)Clamp(Math.Round(100-100.0*(idle-idle0)/(total-busy0)),0,100);
    busy0=total;idle0=idle;
   }
   var m=new Memory{size=(uint)Marshal.SizeOf(typeof(Memory))};if(GlobalMemoryStatusEx(ref m))values[1]=(int)m.load;
   var drive=new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));values[2]=(int)Math.Round(100.0*(drive.TotalSize-drive.TotalFreeSpace)/drive.TotalSize);
  }catch{}
 }
 string EventLabel(){if(privateView)return "Activity hidden";return p.When>0?new DateTime(p.When,DateTimeKind.Utc).ToLocalTime().ToString("HH:mm")+"  "+p.Reminder:NextEvent();}
 void RefreshWidgets(){
  if(widgetDay!=DateTime.Today){BuildWidgets();Place();}
  if(widgets!=null){
   widgets.Visibility=(clean||studying||quietLayout||cinema||privateView)?Visibility.Hidden:Visibility.Visible;Level();daySummary.Text=EventLabel();
   if(DateTime.UtcNow>=measured){
    measured=DateTime.UtcNow.AddSeconds(p.Eco?6:2);Sample();
    for(int i=0;i<3;i++){
     string label=values[i]<0?"–":values[i]+"%";if(readings[i].Text==label)continue;
     readings[i].Text=label;Ring(gauges[i],24,values[i]*.01,B(new[]{"7CD7FF","C6A7FF","FFB477"}[i]),2.5);
    }
   }
  }
  if(!poster&&!string.IsNullOrWhiteSpace(p.City)&&DateTime.UtcNow>=weatherDue&&!pendingWeather)FetchWeather();
 }
 class Locations{public CityResult[] results{get;set;}}
 class CityResult{public string name{get;set;}public string country_code{get;set;}public double latitude{get;set;}public double longitude{get;set;}}
 class Forecast{public Now current{get;set;}public Week daily{get;set;}}
 class Now{public double temperature_2m{get;set;}public int weather_code{get;set;}}
 class Week{public string[] time{get;set;}public double[] temperature_2m_max{get;set;}public int[] weather_code{get;set;}}
 static string Sky(int c){return c==0?"Clear":c<=2?"Partly cloudy":c==3?"Overcast":c<=48?"Fog":c<=67?"Rain":c<=77?"Snow":c<=82?"Showers":c<=86?"Snow":"Storms";}
 static Image WeatherMark(int code,double size){
  var group=new DrawingGroup();
  using(var d=group.Open()){
   d.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,24,24));
   var gold=B("FFDB7B");var air=B("ADDCFF");
   var pen=new Pen(air,1.9){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
   if(code<=2){
    var center=code==0?new Point(12,12):new Point(8,8);double r=code==0?5.7:4.1;
    d.DrawEllipse(gold,null,center,r,r);
    var ray=new Pen(gold,1.8){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
    for(int n=0;n<8;n++){
     var vec=new Vector(Math.Cos(n*Math.PI/4),Math.Sin(n*Math.PI/4));
     d.DrawLine(ray,center+vec*(r+2),center+vec*(r+3.4));
    }
   }
   if(code>0){
    d.PushTransform(new TranslateTransform(0,code<=3?4:0));
    d.DrawGeometry(B("E9F2FF"),null,Geometry.Parse("M 6,15 C 0,15 0,6.6 6.3,6.6 C 8.5,0 17,1.4 17.8,7.5 C 24,7.4 24,15 18,15 Z"));
    d.Pop();
   }
   if(code>=95)d.DrawGeometry(gold,null,Geometry.Parse("M 12,11 L 17,11 13,16 16,16 8,23 11,18 8,18 Z"));
   else if(code>3&&code<=48){
    d.DrawLine(pen,new Point(3,18),new Point(17,18));d.DrawLine(pen,new Point(7,21.5),new Point(21,21.5));
   }else if(code>=71&&code<=77||code==85||code==86){
    for(int k=0;k<3;k++)d.DrawEllipse(air,null,new Point(6+k*6,18+(k%2)*3),1.55,1.55);
   }else if(code>48){
    for(int k=0;k<3;k++)d.DrawLine(pen,new Point(7+k*6,17),new Point(5+k*6,k==1?22:20));
   }
  }
  var image=new DrawingImage(group);image.Freeze();
  return new Image{Source=image,Width=size,Height=size,IsHitTestVisible=false};
 }
 static TData Json<TData>(string url){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;var request=(HttpWebRequest)WebRequest.Create(url);request.Timeout=8500;request.ReadWriteTimeout=8500;request.UserAgent="ArjeetsWorld/5.0";
  using(var response=request.GetResponse())using(var data=new StreamReader(response.GetResponseStream()))return new JavaScriptSerializer().Deserialize<TData>(data.ReadToEnd());
 }
 DateTime weatherDue;bool pendingWeather;Forecast forecast;string cityLabel="",weatherMessage="";
 async void FetchWeather(){
  var city=p.City;if(city==""||pendingWeather)return;
  pendingWeather=true;weatherMessage="Updating…";PaintWeather();CityResult loc=null;
  try{
   var result=await Task.Run(()=>{
    var places=Json<Locations>("https://geocoding-api.open-meteo.com/v1/search?count=1&name="+Uri.EscapeDataString(city));
    if(places==null||places.results==null||places.results.Length==0)return null;
    loc=places.results[0];return Json<Forecast>(string.Format(CultureInfo.InvariantCulture,"https://api.open-meteo.com/v1/forecast?latitude={0}&longitude={1}&current=temperature_2m,weather_code&daily=weather_code,temperature_2m_max&forecast_days=5&timezone=auto",loc.latitude,loc.longitude));
   });
   if(p.City!=city||closed)return;
   if(result==null){weatherMessage="City not found";weatherDue=DateTime.UtcNow.AddHours(2);return;}
   if(result.current==null||result.daily==null||result.daily.time.Length<5||result.daily.temperature_2m_max.Length<5||result.daily.weather_code.Length<5)throw new InvalidDataException();
   foreach(string day in result.daily.time)DateTime.ParseExact(day,"yyyy-MM-dd",CultureInfo.InvariantCulture);
   forecast=result;cityLabel=loc.name+", "+loc.country_code;weatherMessage="";weatherDue=DateTime.UtcNow.AddMinutes(40);
  }catch{weatherMessage=forecast==null?"Weather unavailable":"Last reading";weatherDue=DateTime.UtcNow.AddMinutes(10);}
  finally{pendingWeather=false;if(!closed)PaintWeather();}
 }
 void PaintWeather(){
  foreach(var c in new[]{weatherTile,weatherSmall}){
   if(c==null)continue;c.Children.Clear();bool big=c==weatherTile;
   if(forecast==null){
    At(c,Fluent("\uE706",big?34:24,B("FFDB88")),big?18:13,big?22:17);
    At(c,Fluent("\uE753",big?31:22,B("E3ECFF")),big?30:19,big?37:30);
    At(c,Label(p.City==""?"Weather":p.City,big?18:14,White,true),big?76:52,big?22:13,c.Width-(big?88:58));
    At(c,Label(p.City==""?"Choose a city":weatherMessage,big?13:11,B("CBDCFF")),big?76:52,big?51:35,c.Width-(big?83:57));
    At(c,Label("Open-Meteo   ↗",10.5,B("B9CBEA")),big?17:13,big?82:62);continue;
   }
   At(c,Label(cityLabel,12,White,true),13,8,c.Width-57);
   At(c,WeatherMark(forecast.current.weather_code,25),c.Width-40,11);
   At(c,Label(Math.Round(forecast.current.temperature_2m)+"°",big?24:26,White,true),12,24,67);
   At(c,Label(weatherMessage==""?Sky(forecast.current.weather_code):weatherMessage,11,White),big?81:13,big?36:60,c.Width-30);
   if(big)for(int i=0;i<5;i++){
    double x=10+i*44;
    At(c,Label(DateTime.ParseExact(forecast.daily.time[i],"yyyy-MM-dd",CultureInfo.InvariantCulture).ToString("ddd"),10,Muted),x,61);
    At(c,WeatherMark(forecast.daily.weather_code[i],14),x,79);
    At(c,Label(Math.Round(forecast.daily.temperature_2m_max[i])+"°",10,White,true),x+15,79);
   }
  }
 }
 void WeatherSetup(){
  OpenBar(-1);
  var stack=new StackPanel();stack.Children.Add(Label("Weather",20,ink,true));
  var help=Label("Enter a city for a five-day forecast in °C. Open-Meteo receives your city and its coordinates. Updates every 40 minutes.",13,ink);help.TextWrapping=TextWrapping.Wrap;help.Margin=new Thickness(0,8,0,12);stack.Children.Add(help);
  var field=Field(p.City);field.MaxLength=80;stack.Children.Add(field);var row=Row();
  Action apply=()=>{p.City=field.Text.Trim();weatherDue=DateTime.MinValue;forecast=null;weatherMessage="";Save();Dismiss();PaintWeather();RefreshWidgets();};
  row.Children.Add(Btn("Save city",apply,tint,ink,13));row.Children.Add(Btn("Turn off",()=>{field.Text="";apply();},tint,ink,13));row.Children.Add(Btn("Open-Meteo ↗",()=>Sys("https://open-meteo.com/"),tint,ink,12));stack.Children.Add(row);
  PopupPane(stack,430,245,(w-430)/2,(h-245)/2,theme<3);field.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Return)apply();};field.Focus();
 }
}
