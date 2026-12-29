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
 static readonly string[] faces={"Liquid Glass","Editorial","Minimal","Depth","Retro Digital","Aurora"};
 static readonly string[] faceFonts={"Style default","Segoe UI","Georgia","Calibri","Consolas","Cambria","Segoe UI Light","Palatino Linotype"};
 static readonly string[] tones={"Style default","Snow","Peach","Ice","Lilac","Mint","Ink"};
 static readonly string[] weights={"Style default","Light","Normal","Semibold","Bold","Black"};
 static int Limit(int n,int low,int high){return Math.Max(low,Math.Min(high,n));}
 static void Normalize(Prefs q){
  if(q.Spaces==null)q.Spaces=new List<SavedSpace>();if(q.Favorites==null)q.Favorites=new List<string>();
  q.Face=Limit(q.Face,0,5);q.TimeFont=Limit(q.TimeFont,0,7);q.DayFont=Limit(q.DayFont,0,7);
  q.TimeTone=Limit(q.TimeTone,0,6);q.DayTone=Limit(q.DayTone,0,6);q.DayWeight=Limit(q.DayWeight,0,5);q.TimeWeight=Limit(q.TimeWeight,0,5);
  q.TimeAlpha=Limit(q.TimeAlpha,25,100);q.DayAlpha=Limit(q.DayAlpha,25,100);q.Tracking=Limit(q.Tracking,0,3);q.Spacing=Limit(q.Spacing,-15,45);
  q.TimeSize=Limit(q.TimeSize,55,150);q.DaySize=Limit(q.DaySize,60,150);q.CardSize=Limit(q.CardSize,65,130);
  q.BarScale=Limit(q.BarScale,78,115);q.BarY=Limit(q.BarY,0,16);q.HoverDelay=Limit(q.HoverDelay,50,600);q.LeaveDelay=Limit(q.LeaveDelay,150,1500);
  q.CornerTL=Limit(q.CornerTL,0,7);q.CornerTR=Limit(q.CornerTR,0,7);q.CornerBL=Limit(q.CornerBL,0,7);q.CornerBR=Limit(q.CornerBR,0,7);
  if(double.IsNaN(q.CardX+q.CardY))q.CardX=q.CardY=-1;
  if(double.IsNaN(q.X+q.Y)){q.X=-1;q.Y=80;}
 }
 static Brush Tone(int id,Brush fallback){return id==0?fallback:B(new[]{"","FFFFFF","FFD8C1","BCEDFF","D4C5FF","B2F6DC","121522"}[id]);}
 static FontWeight Weight(int id,FontWeight fallback){return id==0?fallback:new[]{FontWeights.Normal,FontWeights.Light,FontWeights.Normal,FontWeights.SemiBold,FontWeights.Bold,FontWeights.Black}[id];}
 void MakeClock(bool dark){
  int i=p.Face;
  Brush t=dark?Brushes.White:ink;
  if(dark&&i==0){
   var ice=Blend("FEFFFFFF","B4D0DDFF",79);
   ice.GradientStops.Add(new GradientStop(ColorOf("F3F9F8FF"),.42));ice.GradientStops.Add(new GradientStop(ColorOf("D9FFE5E7"),.72));t=ice;
  }
  if(i==5)t=Blend("90FFDE","C7A8FF",26);
  if(i==4)t=B("AFFFE4");
  double height=Math.Min(138,h*.175)*p.TimeSize*.01;
  clock=Label("",height*new[]{1,.95,.77,1,.8,.93}[i],Tone(p.TimeTone,t));
  clock.FontFamily=new FontFamily(p.TimeFont==0?new[]{"Segoe UI Variable Display, Segoe UI","Georgia","Segoe UI Light","Segoe UI Black","Consolas","Segoe UI Semibold"}[i]:faceFonts[p.TimeFont]);
  clock.FontWeight=Weight(p.TimeWeight,new[]{FontWeights.SemiBold,FontWeights.Normal,FontWeights.Light,FontWeights.Black,FontWeights.Bold,FontWeights.Bold}[i]);
  clock.FontStyle=i==1?FontStyles.Italic:FontStyles.Normal;
  clock.TextAlignment=TextAlignment.Center;clock.TextTrimming=TextTrimming.None;
  clock.Margin=new Thickness(0,p.Spacing-height*.145,0,0);clock.Effect=Shade(i==3?9:20,i==3?10:4,i==3?.64:.34);
  clock.Opacity=p.TimeAlpha*.01;
  date=Label("",Math.Min(22,h*.028)*p.DaySize*.01,Tone(p.DayTone,dark?B("FFF6F2"):ink));
  date.FontFamily=new FontFamily(p.DayFont==0?new[]{"Segoe UI Semibold","Georgia","Segoe UI","Segoe UI","Consolas","Calibri"}[i]:faceFonts[p.DayFont]);
  date.FontWeight=Weight(p.DayWeight,FontWeights.SemiBold);date.TextAlignment=TextAlignment.Center;date.TextTrimming=TextTrimming.None;
  date.Effect=Shade(9,2,.35);date.Opacity=p.DayAlpha*.01;group.Opacity=expanded?0:1;
  ClockText(DateTime.Now);
 }
 void ClockText(DateTime now){
  var time=now.ToString(p.Twelve?"h:mm tt":"HH:mm");
  string day=now.ToString("dddd");if(p.CapDay)day=day.ToUpper(CultureInfo.CurrentCulture);
  string label=string.Join(new string('\u2009',p.Tracking),day.ToCharArray())+"    ·    "+now.ToString("d MMMM");
  if(time!=clock.Text||date.Text!=label){clock.Text=time;date.Text=label;Place();}
 }
 void PositionCards(double factor){
  var v=widgets;double ww=238*factor,hh=357*factor;
  Action<double,double> move=(x,y)=>{Canvas.SetLeft(v,Clamp(x,8,w-ww-8));Canvas.SetTop(v,Clamp(y,45,h-p.Size-53-hh));};
  move(p.CardX<0?Math.Round(w*.02353):p.CardX,p.CardY<0?Math.Round(h-54-p.Size-hh):p.CardY);
  Point start=new Point();bool moved=false;
  v.PreviewMouseLeftButtonDown+=(s,e)=>{if((Keyboard.Modifiers&ModifierKeys.Shift)==0)return;
   start=e.GetPosition(v);moved=v.CaptureMouse();e.Handled=true;};
  v.PreviewMouseMove+=(s,e)=>{if(moved&&v.IsMouseCaptured){var pt=e.GetPosition(canvas);move(pt.X-start.X,pt.Y-start.Y);e.Handled=true;}};
  v.PreviewMouseLeftButtonUp+=(s,e)=>{if(!moved)return;moved=false;v.ReleaseMouseCapture();p.CardX=Canvas.GetLeft(v);p.CardY=Canvas.GetTop(v);Save();e.Handled=true;};
  v.LostMouseCapture+=delegate{moved=false;};
 }
 void Pick(StackPanel body,string name,string[] choices,int value,Action<int> set){
  var line=new DockPanel{Margin=new Thickness(2,4,5,6)};body.Children.Add(line);
  var box=new ComboBox{ItemsSource=choices,SelectedIndex=value,FontSize=14,Padding=new Thickness(8,5,7,5),Width=198};
  box.SelectionChanged+=delegate{if(box.SelectedIndex>=0){set(box.SelectedIndex);Save();Draw();}};
  DockPanel.SetDock(box,Dock.Right);line.Children.Add(box);line.Children.Add(T(name,14,White));
 }
 void BarDesigner(StackPanel body,Action<string,bool,Action<bool>> check,Action<string,int,int,int,Action<int>> slider){
  check("Open on hover",p.HoverBar,v=>p.HoverBar=v);check("Glass tint",p.BarTint,v=>p.BarTint=v);
  slider("Hover delay (ms)",50,600,p.HoverDelay,v=>p.HoverDelay=v);
  slider("Close delay (ms)",150,1500,p.LeaveDelay,v=>p.LeaveDelay=v);
  slider("Bar size (%)",78,115,p.BarScale,v=>p.BarScale=v);
  slider("Distance from top",0,16,p.BarY,v=>{p.BarY=v;reservedWidth=0;});
  check("Show local Downloads activity",p.ActivityAlerts,v=>p.ActivityAlerts=v);
 }
 void DesignPage(int page,StackPanel body,Action<string,bool,Action<bool>> check,Action<string,int,int,int,Action<int>> slider,Brush pale,Brush dark){
  if(page==7){
   var list=new UniformGrid{Columns=3,Rows=2,Margin=new Thickness(0,1,0,14)};body.Children.Add(list);
   for(int i=0;i<faces.Length;i++){
    int face=i;var stack=new StackPanel();
    var display=Label("10:24",31,face==5?Lilac:White,face==3);
    display.TextAlignment=TextAlignment.Center;display.FontFamily=new FontFamily(new[]{"Segoe UI Semibold","Georgia","Segoe UI Light","Segoe UI Black","Consolas","Calibri"}[i]);display.FontStyle=i==1?FontStyles.Italic:FontStyles.Normal;
    var tag=Label(faces[i],12,Muted);tag.TextAlignment=TextAlignment.Center;stack.Children.Add(display);stack.Children.Add(tag);
    var cell=Tap(stack,()=>{p.Face=face;p.TimeFont=p.DayFont=p.TimeWeight=p.DayWeight=p.TimeTone=p.DayTone=0;p.Clock=true;Save();Draw();Studio(7);},faces[i],face==p.Face?B("76487BD5"):pale,14);
    cell.Margin=new Thickness(4);cell.Padding=new Thickness(6,5,6,9);list.Children.Add(cell);
   }
   check("12-hour time",p.Twelve,v=>p.Twelve=v);check("Uppercase weekday",p.CapDay,v=>p.CapDay=v);
   Pick(body,"Clock font",faceFonts,p.TimeFont,v=>p.TimeFont=v);Pick(body,"Weight",weights,p.TimeWeight,v=>p.TimeWeight=v);
   Pick(body,"Clock color",tones,p.TimeTone,v=>p.TimeTone=v);
   slider("Clock size (%)",55,150,p.TimeSize,v=>p.TimeSize=v);slider("Clock opacity (%)",25,100,p.TimeAlpha,v=>p.TimeAlpha=v);
   Pick(body,"Date font",faceFonts,p.DayFont,v=>p.DayFont=v);Pick(body,"Date weight",weights,p.DayWeight,v=>p.DayWeight=v);
   Pick(body,"Date color",tones,p.DayTone,v=>p.DayTone=v);
   slider("Date size (%)",60,150,p.DaySize,v=>p.DaySize=v);slider("Date opacity (%)",25,100,p.DayAlpha,v=>p.DayAlpha=v);
   slider("Letter spacing",0,3,p.Tracking,v=>p.Tracking=v);slider("Space above clock",-15,45,p.Spacing,v=>p.Spacing=v);
   slider("Horizontal position   (−1 centres)",-1,(int)w,(int)p.X,v=>p.X=v);slider("Vertical position",0,(int)h,(int)p.Y,v=>p.Y=v);
  }else{
   check("Keep Arjeet’s World on Show desktop",p.HomeLayer,v=>p.HomeLayer=v);
   body.Children.Add(Label("\nOverview      Ctrl + Alt + ↑     "+(upKey?"Ready":"Use Ctrl + Alt + M")+"\nDesktop        Ctrl + Alt + ↓     "+(downKey?"Ready":"Shortcut unavailable"),15,Lilac));
   body.Children.Add(Label("\nSelect Advanced gestures in Windows to assign these shortcuts.\n",13,White));
   body.Children.Add(Btn("Open touchpad settings",()=>{studio.WindowState=WindowState.Minimized;Sys("ms-settings:devices-touchpad");},pale,dark));
   body.Children.Add(T("\nHot corners    ·    Hold the pointer for a moment\n",16,White));
   Pick(body,"Upper left",corners,p.CornerTL,v=>p.CornerTL=v);Pick(body,"Upper right",corners,p.CornerTR,v=>p.CornerTR=v);
   Pick(body,"Lower left",corners,p.CornerBL,v=>p.CornerBL=v);Pick(body,"Lower right",corners,p.CornerBR,v=>p.CornerBR=v);
  }
 }
}
