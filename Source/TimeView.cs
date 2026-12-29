using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Media.Animation;

partial class World {
 static readonly int[] lightHours={2,6,10,16,19,22,26};
 static readonly string[] lightNames={"Still night","First light","Daylight","Golden hour","Afterglow","Moonlight","Still night"};
 static readonly Color[][] lightStops={
  new[]{ColorOf("CE02071C"),ColorOf("87131C43"),ColorOf("C302091D"),ColorOf("409BB8F4")},
  new[]{ColorOf("5E7486DE"),ColorOf("7AFFB1A5"),ColorOf("2AB38189"),ColorOf("A8FFF3D6")},
  new[]{ColorOf("3444BFF4"),ColorOf("1BFFFDE3"),ColorOf("1D384262"),ColorOf("59FFFADB")},
  new[]{ColorOf("38FBAA62"),ColorOf("5BFFAC55"),ColorOf("482E143E"),ColorOf("90FFDB92")},
  new[]{ColorOf("83411A88"),ColorOf("74FC74AF"),ColorOf("90281957"),ColorOf("C0FFAD83")},
  new[]{ColorOf("B008123D"),ColorOf("6B244890"),ColorOf("A304102C"),ColorOf("91B2E9FF")},
  new[]{ColorOf("CE02071C"),ColorOf("87131C43"),ColorOf("C302091D"),ColorOf("409BB8F4")}
 };
 static Color SkyMix(Color a,Color b,double f){
  return Color.FromArgb((byte)(a.A+(b.A-a.A)*f),(byte)(a.R+(b.R-a.R)*f),(byte)(a.G+(b.G-a.G)*f),(byte)(a.B+(b.B-a.B)*f));
 }
 static int SkyPhase(DateTime at,out double f){
  double hour=at.Hour+at.Minute/60.0;if(hour<2)hour+=24;
  int i=0;while(i<5&&hour>=lightHours[i+1])i++;
  f=Smooth((hour-lightHours[i])/(lightHours[i+1]-lightHours[i]));return i;
 }
 static Color LightAt(int i,double f,int stop){return SkyMix(lightStops[i][stop],lightStops[i+1][stop],f);}
 void LivingLight(DateTime at){
  int key=at.Hour*60+at.Minute;if(key==sunSlot)return;sunSlot=key;
  double f;int i=SkyPhase(at,out f);
  if(timeView==null)TintTimeLink(at);
  var sky=new LinearGradientBrush(LightAt(i,f,0),LightAt(i,f,2),90);
  sky.GradientStops.Add(new GradientStop(LightAt(i,f,1),.53));
  var warm=LightAt(i,f,3);var clear=warm;clear.A=0;
  double angle=(key-360)*Math.PI/720;
  var light=new RadialGradientBrush(warm,clear);
  light.Center=light.GradientOrigin=new Point(.5-.33*Math.Cos(angle),.49-.32*Math.Abs(Math.Sin(angle)));
  light.RadiusX=.47;light.RadiusY=.58;
  var paint=new DrawingGroup();
  using(var dc=paint.Open()){
   var frame=new Rect(0,0,1600,900);
   dc.DrawRectangle(sky,null,frame);dc.DrawRectangle(light,null,frame);
   double night=Clamp((Math.Abs(at.Hour+at.Minute/60.0-12.5)-7)/2,0,1);
   if(night>0){
    var rng=new Random(43);
    for(int j=0;j<46;j++){
     double r=.46+rng.NextDouble()*1.04;
     var star=new SolidColorBrush(Color.FromArgb((byte)(night*(30+rng.Next(146))),218,235,255));
     dc.DrawEllipse(star,null,new Point(rng.Next(1599),rng.Next(400)),r,r);
    }
   }
  }
  var b=new DrawingBrush(paint){Stretch=Stretch.Fill};b.Freeze();sunLayer.Background=b;
 }
 Border timePill,timeView,timeResume,timeNeedle;
 Canvas timeCards,timeRail;
 TextBlock timeClock,timeDay,timeTitle,timeDetail;
 Moment chosenTime;
 bool timeDrag,railHeld;
 double timeStart,timeReach;
 DateTime timeNow,timeBegin,timeShown;
 string TimeText(DateTime value){return value.ToString(p.Twelve?"h:mm tt":"HH:mm");}
 static TextBlock CenterTime(Canvas c,string title,double size,double x,double y,double width,Brush color,bool bold=false){
  var text=At(c,Label(title,size,color,bold),x,y,width);
  text.TextAlignment=TextAlignment.Center;return text;
 }
 void TimeLink(){
  timePill=null;if(!p.Living||privateView)return;
  clock.ToolTip="Drag to look back   ·   Shift + drag to move the clock";
  clock.Cursor=Cursors.ScrollWE;
  var row=Row();row.Children.Add(Fluent("\uE81C",15,B("FFE0BD")));
  bool welcome=welcoming&&history.Count>0&&RecordTime;
  if(welcome){
   var s=new StackPanel{Margin=new Thickness(11,0,15,0)};
   s.Children.Add(Label("Welcome back, Arjeet",14,White,true));
   var last=returnMoment??history.Last();
   s.Children.Add(Label("Continue from "+LocalMoment(last).ToString("ddd")+" at "+TimeText(LocalMoment(last)),12,B("E4E5F5")));
   row.Children.Add(s);row.Children.Add(Fluent("\uE76C",13,White));
  }else{
   row.Children.Add(Label(p.PauseTime?"   History paused":"   Living Time",13,White,true));
   row.Children.Add(Label("    ·    Drag clock",12,B("DBE5F8")));
  }
  timePill=Tap(Box(row,Brushes.Transparent,18,15,welcome?9:7),()=>OpenTimeView(), "Browse Living Time",Blend("96354768","C612162D",54),welcome?24:18);
  Rim(timePill);TintTimeLink(DateTime.Now);timePill.HorizontalAlignment=HorizontalAlignment.Center;timePill.Margin=new Thickness(0,6,0,0);
  if(welcome)row.Children.Add(Glyph("\uE711",10,()=>{welcoming=false;RefreshTimeLink();},"Dismiss welcome",White,Dim,22));
  group.Children.Add(timePill);
 }
 void TintTimeLink(DateTime at){
  if(timePill==null||!p.LivingSky||SystemParameters.HighContrast)return;
  double f;int i=SkyPhase(at,out f);var c=LightAt(i,f,3);c.A=154;
  var gradient=new LinearGradientBrush(c,ColorOf("CC0B1127"),55);
  gradient.GradientStops.Add(new GradientStop(ColorOf("B82B3049"),.34));
  gradient.Freeze();timePill.Background=gradient;
 }
 void RefreshTimeLink(){
  if(timePill!=null)group.Children.Remove(timePill);
  if(p.Clock&&clock!=null){TimeLink();Place();}
 }
 bool TimePress(MouseButtonEventArgs e){
  if(!p.Living||privateView||Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))return false;
  e.Handled=true;timeStart=e.GetPosition(canvas).X;timeReach=Math.Max(timeStart,w-timeStart);
  OpenTimeView();
  timeDrag=timeView!=null&&group.CaptureMouse();return true;
 }
 void DragTime(MouseEventArgs e){
  if(!timeDrag||timeView==null)return;
  if(e.LeftButton!=MouseButtonState.Pressed){timeDrag=false;group.ReleaseMouseCapture();return;}
  double distance=Math.Abs(e.GetPosition(canvas).X-timeStart);
  if(distance>4)ScrubTime(1-Clamp((distance-4)/Math.Max(180,timeReach*.77),0,1));
  e.Handled=true;
 }
 void TimeKey(object o,KeyEventArgs e){
  if(timeView==null)return;
  if(e.Key==System.Windows.Input.Key.Escape)CloseTime();
  else if(e.Key==System.Windows.Input.Key.Left||e.Key==System.Windows.Input.Key.Right)StepTime(e.Key==System.Windows.Input.Key.Left?-1:1);
  else if(e.Key==System.Windows.Input.Key.Home)ScrubTime(0);
  else if(e.Key==System.Windows.Input.Key.End)ScrubTime(1);
  else if(e.Key==System.Windows.Input.Key.Enter&&!e.IsRepeat)ResumeTime();
  else if(e.Key!=System.Windows.Input.Key.Space)return;
  e.Handled=true;
 }
 void CloseTime(){
  if(timeView==null)return;
  timeDrag=railHeld=false;
  if(group.IsMouseCaptured)group.ReleaseMouseCapture();
  if(timeRail!=null&&timeRail.IsMouseCaptured)timeRail.ReleaseMouseCapture();
  canvas.Children.Remove(timeView);timeView=null;timeCards=timeRail=null;timeResume=timeNeedle=null;
  timeClock=timeDay=timeTitle=timeDetail=null;chosenTime=null;
  group.Opacity=expanded?0:1;group.IsHitTestVisible=true;
  group.Visibility=(clean||cinema||studying||quietLayout)?Visibility.Collapsed:Visibility.Visible;
  if(widgets!=null)widgets.Opacity=1;
  if(info!=null)info.Opacity=1;
  sunSlot=-1;Sunlight(DateTime.Now);
 }
 void OpenTimeView(){
  if(timeView!=null||privateView||!p.Living||restoring)return;
  if(!poster){BringHome();Activate();Focus();}
  var resumeFrom=welcoming&&history.Contains(returnMoment)?returnMoment:null;
  if(welcoming){welcoming=false;returnMoment=null;RefreshTimeLink();}
  timeNow=DateTime.UtcNow;timeBegin=timeNow.AddHours(-24);
  if(RecordTime&&history.Count>0&&history[0].Utc<timeBegin.Ticks)timeBegin=new DateTime(history[0].Utc,DateTimeKind.Utc);
  var page=Area(1000,560);
  var frame=new Viewbox{Child=page,Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
  timeView=Box(frame,Blend("47091028","A2050C20",90),0);
  timeView.Padding=new Thickness(18,51,18,p.Size+58);
  At(canvas,timeView,0,0,w,h);System.Windows.Controls.Panel.SetZIndex(timeView,500);
  group.BeginAnimation(OpacityProperty,null);group.Opacity=0;if(widgets!=null)widgets.Opacity=0;if(info!=null)info.Opacity=0;
  timeView.MouseLeftButtonDown+=(o,e)=>{if(e.OriginalSource==timeView){e.Handled=true;CloseTime();}};
  timeView.MouseWheel+=(o,e)=>{StepTime(e.Delta<0?1:-1);e.Handled=true;};
  var tag=Row();tag.Children.Add(Fluent("\uE81C",16,White));tag.Children.Add(Label("   Living Time",15,White,true));
  At(page,Box(tag,Dim,20,16,9),18,14);
  At(page,Glyph("\uE711",15,CloseTime,"Back to now  ·  Esc",White,B("32FFFFFF"),38),941,14);
  timeClock=CenterTime(page,"",82,180,-13,640,White,true);timeClock.FontFamily=new FontFamily("Segoe UI Variable Display, Segoe UI");
  timeClock.Effect=Shade(20,3,.26);
  timeDay=CenterTime(page,"",16,90,94,820,B("EBF1FF"),true);
  timeCards=At(page,Area(544,284),228,134);
  var tray=Area(912,116);
  var basePanel=Box(tray,Blend("DD262B45","F00E1529",72),31);Rim(basePanel);
  At(page,basePanel,43,432,914,118);
  At(tray,Glyph("\uE76B",16,()=>StepTime(-1),"Previous moment",White,Dim,32),18,16);
  At(tray,Glyph("\uE76C",16,()=>StepTime(1),"Next moment",White,Dim,32),862,16);
  timeRail=At(tray,Area(780,58),66,4);timeRail.Background=Brushes.Transparent;timeRail.Cursor=Cursors.ScrollWE;
  for(int j=0;j<=120;j++){
   bool major=j%10==0;
   double height=major?16:(j%5==0?11:6);
   At(timeRail,Box(null,major?B("A0DBE2FA"):B("48C7D4F3"),1),6+j*6.4,23-height*.5,1.25,height);
   if(j%30==0){
    var stamp=timeBegin.AddTicks((timeNow-timeBegin).Ticks*j/120).ToLocalTime();
    string s=j==120?"Now":stamp.ToString((timeNow-timeBegin).TotalHours>26?"ddd HH:mm":"HH:mm");
    CenterTime(timeRail,s,11,Clamp(j*6.4-33,-10,710),36,80,B("B4C0DD"));
   }
  }
  if(RecordTime)foreach(var mark in history){
   At(timeRail,Box(null,B("FFCC99"),4),3+768*TimeProgress(mark.Utc),20,6,6);
  }
  timeNeedle=At(timeRail,Box(null,White,2),772,4,3,32);timeNeedle.Effect=Shade(7,1,.55);
  timeRail.MouseLeftButtonDown+=(o,e)=>{railHeld=timeRail.CaptureMouse();SeekTime(e);e.Handled=true;};
  timeRail.MouseMove+=(o,e)=>{if(railHeld)SeekTime(e);};
  timeRail.MouseLeftButtonUp+=(o,e)=>{railHeld=false;timeRail.ReleaseMouseCapture();e.Handled=true;};
  timeRail.LostMouseCapture+=delegate{railHeld=false;};
  timeTitle=At(tray,Label("",15,White,true),28,62,654);
  timeDetail=At(tray,Label("",13,B("C3CEE8")),28,85,671);
  timeResume=Tap(CenterResume(),ResumeTime,"Open available apps and place the windows",B("FFF1E5"),20);
  At(tray,timeResume,710,65,178,38);
  var latest=RecordTime?(resumeFrom??history.LastOrDefault()):null;
  ShowTime(latest==null?timeNow:new DateTime(latest.Utc,DateTimeKind.Utc),latest,true);
 }
 static TextBlock CenterResume(){
  var t=Label("Resume   →",15,B("16213A"),true);t.TextAlignment=TextAlignment.Center;return t;
 }
 double TimeProgress(long utc){return Clamp((utc-timeBegin.Ticks)/(double)(timeNow-timeBegin).Ticks,0,1);}
 void SeekTime(MouseEventArgs e){ScrubTime(Clamp((e.GetPosition(timeRail).X-6)/768,0,1));}
 void ScrubTime(double pos){
  var utc=timeBegin.AddTicks((long)((timeNow-timeBegin).Ticks*Clamp(pos,0,1)));
  Moment closest=null;
  if(RecordTime){
   long distance=long.MaxValue;
   foreach(var m in history){
    long gap=Math.Abs(utc.Ticks-m.Utc);
    if(gap<distance){closest=m;distance=gap;}
   }
   if(distance>TimeSpan.FromMinutes(30).Ticks&&distance>(timeNow-timeBegin).Ticks/100)closest=null;
  }
  ShowTime(utc,closest,false);
 }
 void StepTime(int direction){
  if(timeView==null)return;
  var m=!RecordTime?null:direction<0?history.LastOrDefault(x=>x.Utc<timeShown.Ticks):history.FirstOrDefault(x=>x.Utc>timeShown.Ticks);
  if(m!=null)ShowTime(new DateTime(m.Utc,DateTimeKind.Utc),m,false);
  else if(history.Count==0||!RecordTime)ScrubTime(TimeProgress(timeShown.Ticks)+direction/24.0);
  else ScrubTime(direction<0?0:1);
 }
 void ShowTime(DateTime utc,Moment selection,bool force){
  if(!force&&chosenTime==selection&&timeShown.Ticks/TimeSpan.TicksPerMinute==utc.Ticks/TimeSpan.TicksPerMinute){timeShown=utc;return;}
  timeShown=utc;
  var local=utc.ToLocalTime();
  double blend;int phase=SkyPhase(local,out blend);
  timeClock.Text=TimeText(local);
  timeDay.Text=local.ToString("dddd, d MMMM")+"     ·     "+lightNames[phase+(blend>.5?1:0)];
  Canvas.SetLeft(timeNeedle,5+768*TimeProgress(utc.Ticks));
  if(p.LivingSky)Sunlight(local);
  var glow=LightAt(phase,blend,3);glow.A=255;
  timeResume.Background=new LinearGradientBrush(Colors.White,glow,15);
  if(!force&&selection==chosenTime)return;
  chosenTime=selection;timeCards.Children.Clear();
  timeResume.Visibility=selection==null?Visibility.Collapsed:Visibility.Visible;
  if(selection==null){
   var glyph=At(timeCards,Fluent("\uE81C",45,B("E3EAFF")),0,78,544);glyph.TextAlignment=TextAlignment.Center;
   CenterTime(timeCards,p.PauseTime?"History is paused":history.Count==0?"Your first moment starts in an app":"No moment here",21,0,141,544,White,true);
   CenterTime(timeCards,history.Count==0&&!p.PauseTime?"Use an app for a few seconds, then come back.":"Drag along the timeline to explore the light.",14,0,180,544,B("E0E6FA"));
   timeDetail.ToolTip=null;timeResume.ToolTip=null;
   timeTitle.Text=RecordTime&&history.Count>0?"Choose a gold marker to preview your windows":"Explore the last 24 hours";
   timeDetail.Text="Drag the timeline or use the arrows. Press Esc to return to now.";
   return;
  }
  var at=LocalMoment(selection);
  timeTitle.Text="Saved "+at.ToString("ddd, d MMM")+" at "+TimeText(at)+"    ·    "+selection.Items.Count+(selection.Items.Count==1?" window":" windows");
  timeDetail.Text=String.Join("   ·   ",selection.Items.Select(x=>x.Name));timeDetail.ToolTip=timeDetail.Text;
  timeResume.ToolTip="Resume "+TimeText(at)+"\n"+String.Join("\n",selection.Items.Select(x=>x.Name+(x.Link!=null?"  •  "+x.Link:x.Folder!=null?"  •  "+x.Folder:"")));
  PaintTimeCards(selection,glow);
 }

 void PaintTimeCards(Moment selection,Color reflection){
  var frame=Box(null,B("44101B35"),18);Rim(frame);
  At(timeCards,frame,0,0,544,284);

  foreach(var item in selection.Items.AsEnumerable().Reverse()){
   var part=item.Bounds;
   int depth=selection.Items.IndexOf(item);
   double shift=Math.Min(depth,3)*6;
   double width=Clamp(part.Zoom?520:part.Width*520,140,520)-(part.Zoom?shift*2:0);
   double height=Clamp(part.Zoom?260:part.Height*260,98,260)-(part.Zoom?shift:0);
   double x=12+Clamp(part.Zoom?0:part.X*520,0,520-width);
   double y=12+Clamp(part.Zoom?0:part.Y*260,0,260-height);
   if(part.Zoom){x+=shift;y+=shift*.5;}
   var panel=Area(width-2,height-2);
   var glaze=reflection;glaze.A=(byte)(depth==0?135:82);
   var tint=new LinearGradientBrush(glaze,ColorOf(depth==0?"DC16203A":"B911182A"),67);
   tint.GradientStops.Add(new GradientStop(ColorOf(depth==0?"D5354263":"BF2C3450"),.42));
   var glass=Box(panel,tint,15);Rim(glass);
   At(timeCards,glass,x,y,width,height);
   for(int j=0;j<3;j++)At(panel,Box(null,B(new[]{"FFD3C7","FFD68F","A6ECD8"}[j]),5),13+12*j,12,7,7);
   At(panel,Box(null,B("23FFFFFF"),0),0,28,width-2,1);
   bool small=width<165||height<136;
   double size=small?23:42;
   var win=MatchPart(part);
   FrameworkElement icon;
   if(poster||win==null){
    string name=Path.GetFileNameWithoutExtension(item.Exe).ToLowerInvariant();
    string symbol=name=="explorer"?"\uE8B7":name=="code"?"\uE943":IsBrowser(new Win{path=item.Exe})?"\uE774":"\uE8A5";
    icon=Box(Fluent(symbol,size*.57,White),Blend("B584BDF4","9025529B",68),size*.25);
   }else icon=IconView(win.path,win,size,item.Name);
   At(panel,icon,(width-size)*.5,(height-size)*.5-5,size,size);
   CenterTime(panel,item.Name,small?11:14,6,(height+size)*.5+2,width-12,White,true);
   glass.ToolTip=item.Name;
  }
 }
 bool confirmTime;
 void TimeStudio(StackPanel body,Action<string,bool,Action<bool>> check,Brush pale,Brush dark){
  Action<string> note=s=>{var text=Label(s,13,B("C9D5ED"));text.TextWrapping=TextWrapping.Wrap;text.Margin=new Thickness(4,4,4,10);body.Children.Add(text);};
  note("Drag the clock to look back. Shift + drag moves it. Resume opens supported apps and restores their windows. Unsaved work is outside the timeline.");
  check("Living Time",p.Living,v=>{p.Living=v;TimePrivacy();});
  check("Change the light throughout the day",p.LivingSky,v=>p.LivingSky=v);
  check("Welcome me back after a break",p.TimeWelcome,v=>{p.TimeWelcome=v;if(!v)welcoming=false;});
  check("Pause history and hide saved moments",p.PauseTime,v=>{p.PauseTime=v;TimePrivacy();});
  check("Remember local File Explorer folders",p.TimeFolders,v=>{p.TimeFolders=v;if(!v)RemoveTime(null,false,true);});
  check("Remember the foreground browser address when available",p.TimeLinks,v=>{p.TimeLinks=v;if(!v)RemoveTime(null,true,false);});
  note("Browser links are optional. Supported HTTPS addresses can include sensitive paths. Resume may open a new tab. Turn this off to erase stored links.");
  note(timeReadError?"History storage is unavailable. Check your local Windows account and disk space.":"Up to 96 moments for 7 days, protected by your Windows account. No screenshots or window titles. Privacy mode stops history.");
  var row=Row();body.Children.Add(row);
  row.Children.Add(Btn("Open timeline",()=>{if(privateView||!p.Living){Notice("Enable Living Time and leave Privacy");return;}studio.Close();OpenTimeView();},pale,dark,14));
  row.Children.Add(Btn(confirmTime?"Confirm clear":"Clear history",()=>{
   if(confirmTime)RemoveTime(null);confirmTime=!confirmTime;Draw();Studio(11);
  },pale,B("FFB8B2"),14));
  if(confirmTime)row.Children.Add(Btn("Cancel",()=>{confirmTime=false;Studio(11);},pale,dark,14));
  if(privateView)return;
  note("Exclude apps below to remove their past entries and skip them in future moments.");
  foreach(var path in wins.Select(z=>z.path).Concat(p.TimeSkip).Where(z=>!String.IsNullOrWhiteSpace(z)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(z=>Path.GetFileName(z))){
   var exe=path;
   check("Skip  "+Path.GetFileNameWithoutExtension(exe),p.TimeSkip.Contains(exe,StringComparer.OrdinalIgnoreCase),v=>{
    if(v){p.TimeSkip.Add(exe);RemoveTime(exe);}else p.TimeSkip.RemoveAll(x=>String.Equals(x,exe,StringComparison.OrdinalIgnoreCase));
   });
  }
 }
}
