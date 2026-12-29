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
using Windows.Media.Control;
partial class World{
 static string[] pages={"Home","Music","Calendar","Shelf","Clipboard","Controls","Apps","Activity"};
 static string[] symbols={"\uE80F","\uE8D6","\uE787","\uE8B7","\uE77F","\uE9E9","\uECA5","\uE823"};
 int tab,transition;bool held,choosing,playing,requesting,seeking,showLyrics;
 Canvas islandHost,compact,expandedBody,focusRing,waveHost,largeWave;
 Border islandShell,miniCover,mainCover,progressFill;
 TextBlock miniTime,miniAlert,minuteLabel,countdown,songTitle,artistName,elapsedText,leftText,playGlyph,focusGlyph,lyricText,agendaText;
 double ratio=1,elapsed,total,seekWidth;
 string performer="",mediaKey="",lyricKey="";ImageSource cover,lastArt;
 DateTime month=DateTime.Today;
 GlobalSystemMediaTransportControlsSession session;
 DateTime nextSession;bool? lastPlaying;
 readonly SortedList<double,string> lyrics=new SortedList<double,string>();
 void InitIsland(){
  isle.SizeToContent=SizeToContent.Manual;isle.Title=NameApp+"  •  Floating bar";
  isle.PreviewKeyDown+=(o,e)=>{
   if(e.Key==System.Windows.Input.Key.Space&&expanded&&tab==7&&CatchReady()){e.Handled=true;PreviewCatch();return;}
   if(e.Key==System.Windows.Input.Key.Escape&&expanded){OpenBar(-1);e.Handled=true;}
   if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key>=System.Windows.Input.Key.D1&&e.Key<=System.Windows.Input.Key.D8){OpenBar((int)e.Key-(int)System.Windows.Input.Key.D1);e.Handled=true;}
  };
  isle.Deactivated+=delegate{Dispatcher.BeginInvoke(new Action(()=>{if(!closed&&expanded&&!held&&!choosing&&!isle.IsActive&&!poster)OpenBar(-1);}));};
  isle.AllowDrop=true;
  isle.DragOver+=(o,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop)){e.Effects=DragDropEffects.Copy;e.Handled=true;}};
  isle.Drop+=(o,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop)){AddShelf((string[])e.Data.GetData(DataFormats.FileDrop));OpenBar(3);e.Handled=true;}};
 }
 void PlaceIsland(){
  double x=Math.Round((w-isle.Width)*.5*scale)/scale;
  if(isle.Left!=x)isle.Left=x;if(isle.Top!=p.BarY)isle.Top=p.BarY;
 }
 void FrontIsland(){
  if(isle.IsVisible)SetWindowPos(new WindowInteropHelper(isle).Handle,new IntPtr(-1),0,0,0,0,19);
 }
 void OpenBar(int page){
  if(closed)return;
  if(page<0&&!expanded)return;
  if(expanded&&page==tab&&page!=3&&page!=4&&page!=6&&page!=7&&isle.IsVisible){if(!poster&&!openingHover)isle.Activate();return;}
  if(page<0){held=false;hoverMode=false;rearm=true;outsideAt=0;}
  else if(!openingHover&&!expanded)hoverMode=false;
  if(page>=0&&!p.Island){p.Island=true;Save();Draw();}
  bool changed=expanded!=(page>=0);
  expanded=page>=0;if(expanded)tab=page;
  if(expanded){Dismiss();if(!isle.IsVisible)isle.Show();FrontIsland();if(!poster&&!openingHover)isle.Activate();}
  BuildIsland(changed);
 }
 void EndIsland(){if(saveMemo.IsEnabled){saveMemo.Stop();Save();}clips.Clear();}
 void BuildIsland(bool animate){
  if(!p.Island){expanded=hoverMode=held=false;}
  activityText=downloadText=null;transition++;repaintClips=null;
  var oldScale=collapsing==null?null:collapsing.RenderTransform as ScaleTransform;
  double fromX=oldScale==null?184d/656:oldScale.ScaleX,fromY=oldScale==null?33d/248:oldScale.ScaleY;
  collapsing=null;
  Border exiting=null;
  if(p.Motion&&animate&&!expanded&&expandedBody!=null&&islandShell!=null){
   exiting=islandShell;
   islandHost.Children.Remove(exiting);
  }
  ratio=Math.Min(p.BarScale*.01,Math.Min((w-18)/656,(h-88)/248));isle.Width=656*ratio;isle.Height=248*ratio;PlaceIsland();RoomForIsland();
  islandHost=Area(656,248);isle.Content=new Viewbox{Child=islandHost,Stretch=Stretch.Fill};
  mainCover=miniCover=progressFill=null;waveHost=largeWave=weatherSmall=focusRing=null;
  miniTime=miniAlert=minuteLabel=countdown=songTitle=artistName=elapsedText=leftText=playGlyph=focusGlyph=lyricText=agendaText=null;
  seeking=false;lastPlaying=null;
  compact=null;expandedBody=null;
  if(expanded){
   expandedBody=Area(656,248);
   islandShell=At(islandHost,Box(expandedBody,p.BarTint?(Brush)Blend("FC272A40","FC0A0D1D",70):B("08090D"),27),0,0,656,248);
   islandShell.BorderBrush=B("332E344B");islandShell.BorderThickness=new Thickness(.5);
   At(expandedBody,Label(pages[tab],16,White,true),20,13,114);
   var strip=Inside(Card(expandedBody,160,8,329,32,B("1A1B21")));
   for(int i=0;i<8;i++){
    int j=i;var button=Tap(Fluent(symbols[i],14,i==tab?Brushes.Black:Muted),()=>OpenBar(j),pages[i]+"   Ctrl + "+(i+1),i==tab?White:Brushes.Transparent,14);
    At(strip,button,3+40.3*i,2,40,28);
    if(i==3&&p.Shelf.Count>0){
     var badge=At(strip,Box(Label(p.Shelf.Count.ToString(),8,White,true),B("5954CA"),7,3,0),3+40.3*i+27,-2);badge.IsHitTestVisible=false;
    }
   }
   At(expandedBody,Glyph("\uE721",14,()=>{OpenBar(-1);Panel(0);},"Search"),524,10);
   At(expandedBody,Glyph(held?"\uE77A":"\uE718",14,()=>{held=!held;BuildIsland(false);},held?"Unpin":"Keep open",held?Amber:White),554,10);
   At(expandedBody,Glyph("\uE713",15,()=>{OpenBar(-1);Studio(2);},"Floating bar settings"),584,10);
   At(expandedBody,Glyph("\uE711",13,()=>OpenBar(-1),"Collapse  ·  Esc",White,Dim,27),615,10);
   var body=At(expandedBody,Area(632,187),12,49);
   if(privateView&&tab!=5&&tab!=6){
    At(body,Fluent("\uE72E",28,Lilac),301,26);
    At(body,Label("Personal content is hidden",17,White,true),206,72);
    At(body,Btn("Leave Privacy",()=>SetPrivacy(false),Dim,White),242,111);
   }else switch(tab){
    case 0:Home(body);break;
    case 1:MusicView(body);break;
    case 2:CalendarView(body);break;
    case 3:ShelfPage(body);break;
    case 4:ClipboardPage(body);break;
    case 5:QuickPage(body);break;
    case 6:AppsPage(body);break;
    case 7:ActivityView(body);break;
   }
   if(p.Motion&&!poster)Fade(body);
  }else{
   compact=Area(184,33);
   islandShell=At(islandHost,Tap(compact,()=>OpenBar(!privateView&&CatchReady()?7:0),"Expand   ·   Ctrl + Alt + I",p.BarTint?(Brush)Blend("FF252A40","FF090E1B",70):Brushes.Black,18),236,0,184,33);
   islandShell.MouseWheel+=(o,e)=>Key((byte)(e.Delta>0?175:174));islandShell.MouseRightButtonUp+=delegate{Studio(2);};
   if(!privateView)miniCover=At(compact,Artwork(22),7,5.5);else At(compact,Fluent("\uE72E",15,Lilac),10,8);
   waveHost=At(compact,Area(24,18),107,7);
   miniTime=At(compact,Label("",11.2,Lilac,true),133,8,41);miniTime.TextAlignment=TextAlignment.Right;
   miniAlert=At(compact,Label("",11.4,White,true),35,8,137);
   var badge=Area(33,33);focusRing=At(badge,Area(25,25),4,4);minuteLabel=At(badge,Label("",10,Amber,true),0,9,33);minuteLabel.TextAlignment=TextAlignment.Center;
   var ring=At(islandHost,Tap(badge,Toggle,"Start or pause focus  ·  Right-click to reset",Brushes.Black,17),426,0,33,33);
   ring.MouseRightButtonUp+=delegate{ResetTimer(length);};
  }
  islandShell.Effect=Shade(9,3,.4);
  group.BeginAnimation(OpacityProperty,null);double stop=expanded?0:1;
  group.Opacity=stop;
  if(p.Motion&&animate){
   group.BeginAnimation(OpacityProperty,new DoubleAnimation(1-stop,stop,TimeSpan.FromMilliseconds(185)));
   if(expanded){
    var transform=new ScaleTransform(fromX,fromY);islandShell.RenderTransformOrigin=new Point(.5,0);islandShell.RenderTransform=transform;
    var ease=new BackEase{Amplitude=.18,EasingMode=EasingMode.EaseOut};
    transform.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(fromX,1,TimeSpan.FromMilliseconds(320)){EasingFunction=ease});
    transform.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(fromY,1,TimeSpan.FromMilliseconds(320)){EasingFunction=ease});
    expandedBody.Opacity=0;expandedBody.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(155)){BeginTime=TimeSpan.FromMilliseconds(46)});
   }else if(exiting!=null){
    var host=islandHost;
    foreach(UIElement element in host.Children){
     var arrive=new DoubleAnimationUsingKeyFrames{FillBehavior=FillBehavior.Stop};
     arrive.KeyFrames.Add(new DiscreteDoubleKeyFrame(0,KeyTime.FromTimeSpan(TimeSpan.Zero)));
     arrive.KeyFrames.Add(new DiscreteDoubleKeyFrame(0,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(113))));
     arrive.KeyFrames.Add(new LinearDoubleKeyFrame(1,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(218))));
     element.BeginAnimation(OpacityProperty,arrive);
    }
    collapsing=exiting;exiting.IsHitTestVisible=false;
    var scaleBack=exiting.RenderTransform as ScaleTransform;
    double x=scaleBack==null?1:scaleBack.ScaleX,y=scaleBack==null?1:scaleBack.ScaleY;
    var shrink=new ScaleTransform(x,y);exiting.RenderTransformOrigin=new Point(.5,0);exiting.RenderTransform=shrink;
    host.Children.Add(exiting);
    var ease=new CubicEase{EasingMode=EasingMode.EaseInOut};
    shrink.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(x,184d/656,TimeSpan.FromMilliseconds(205)){EasingFunction=ease});
    shrink.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(y,33d/248,TimeSpan.FromMilliseconds(205)){EasingFunction=ease});
    exiting.Child.BeginAnimation(OpacityProperty,new DoubleAnimation(0,TimeSpan.FromMilliseconds(99)));
    var vanish=new DoubleAnimation(1,0,TimeSpan.FromMilliseconds(90)){BeginTime=TimeSpan.FromMilliseconds(130)};
    vanish.Completed+=delegate{host.Children.Remove(exiting);if(collapsing==exiting)collapsing=null;};
    exiting.BeginAnimation(OpacityProperty,vanish);
   }
  }
  RefreshIsland();
 }
 void ResetTimer(int sec){active=false;FinishSession();length=seconds=sec;if(p.Focus)Draw();else RefreshIsland();}
 Border Artwork(double size){
  var a=Box(null,null,Math.Max(5,size*.13));a.Width=a.Height=size;UpdateArt(a);return a;
 }
 void UpdateArt(Border a){
  if(a==null)return;a.Child=null;
  if(cover!=null&&p.Music){a.Background=new ImageBrush(cover){Stretch=Stretch.UniformToFill};return;}
  var brush=Blend("F49464","303E7E",35);brush.GradientStops.Add(new GradientStop(ColorOf("C45781"),.44));brush.GradientStops.Add(new GradientStop(ColorOf("654881"),.68));a.Background=brush;
  a.Child=Fluent("\uE8D6",a.Width*.49,B("F1FFFFFF"));
 }
 void Wave(Canvas c,bool live){
  if(c==null)return;
  c.Children.Clear();bool small=c.Width<40;int n=small?6:38;
  for(int i=0;i<n;i++){
   double amp=small?new double[]{5,11,16,8,13,6}[i]:5+Math.Abs(Math.Sin(i*.53)*Math.Cos(i*.14)*47);
   double barWidth=small?2.2:2.8;
   var line=At(c,Box(null,small?Lilac:Blend("FFD189","FC6F4E"),2),i*c.Width/n,(c.Height-amp)/2,barWidth,amp);
   if(live&&p.Motion&&p.LevelMeter&&!poster){
    var z=new ScaleTransform(1,.42);line.RenderTransformOrigin=new Point(.5,.5);line.RenderTransform=z;
   }
  }
 }
 void Home(Canvas body){
  var music=Inside(Card(body,0,0,249,187,Blend("373149","1F1D2B",65)));
  mainCover=At(music,Artwork(60),13,13);mainCover.Cursor=Cursors.Hand;mainCover.MouseLeftButtonUp+=delegate{OpenBar(1);};
  SongDetails(music,84,22,149,14);Transport(music,15,90,219);
  weatherSmall=Inside(Card(body,257,0,183,89,Blend("324765","1D2A41",60),WeatherSetup,"Weather and location"));PaintWeather();
  var timer=Inside(Card(body,257,97,183,90,B("25221F"),Toggle,"Start or pause  ·  Right-click for duration"));
  At(timer,Label("Focus",12,Amber,true),13,11);
  countdown=At(timer,Label("",26,White,true),13,34);
  focusGlyph=At(timer,Fluent("\uE768",16,Amber),143,36);
  ((Border)timer.Parent).AddHandler(Mouse.MouseUpEvent,new MouseButtonEventHandler((o,e)=>{if(e.ChangedButton==MouseButton.Right)TimerMenu((Border)timer.Parent);}));
  Agenda(body,448,0,184,89);Note(body,448,97,184,90);
 }
 void TimerMenu(Border target){
  Menu(target,put=>{foreach(int m in new[]{5,25,50})put("Reset to "+m+" min",()=>ResetTimer(m*60));});
 }
 void SongDetails(Canvas c,double x,double y,double width,double font){
  songTitle=At(c,Label("",font,White,true),x,y,width);artistName=At(c,Label("",12,B("C1BCCD")),x,y+font+7,width);
 }
 void Transport(Canvas c,double x,double y,double width){
  seekWidth=width;
  var timeline=At(c,Area(width,17),x,y);timeline.Background=Brushes.Transparent;
  At(timeline,Box(null,B("46FFFFFF"),3),0,6,width,4);progressFill=At(timeline,Box(null,White,3),0,6,1,4);
  timeline.Cursor=Cursors.Hand;timeline.ToolTip="Seek in supported players";
  Action<double> scrub=pos=>{progressFill.Width=Clamp(pos,0,width);elapsedText.Text=DurationText(TimeSpan.FromSeconds(total*progressFill.Width/width));};
  timeline.MouseLeftButtonDown+=(o,e)=>{if(total<=0)return;seeking=true;timeline.CaptureMouse();scrub(e.GetPosition(timeline).X);};
  timeline.MouseMove+=(o,e)=>{if(seeking)scrub(e.GetPosition(timeline).X);};
  timeline.MouseLeftButtonUp+=delegate{if(!seeking)return;seeking=false;timeline.ReleaseMouseCapture();Seek(progressFill.Width/width);};
  elapsedText=At(c,Label("0:00",10,Muted),x,y+15);leftText=At(c,Label("–:––",10,Muted),x+width-75,y+15,75);leftText.TextAlignment=TextAlignment.Right;
  At(c,Glyph("\uE892",20,()=>MediaAction(-1),"Previous",White,null,35),x+width/2-77,y+40);
  var play=At(c,Glyph("\uE768",24,()=>MediaAction(0),"Play or pause",White,null,42),x+(width-42)/2,y+36);
  playGlyph=(TextBlock)play.Child;
  At(c,Glyph("\uE893",20,()=>MediaAction(1),"Next",White,null,35),x+width/2+42,y+40);
 }
 async void Seek(double fraction){
  try{
   if(session==null)return;var ts=session.GetTimelineProperties();long pos=ts.StartTime.Ticks+(long)((ts.EndTime-ts.StartTime).Ticks*fraction);
   if(!await MediaResult(session.TryChangePlaybackPositionAsync(pos)))throw new InvalidOperationException();
  }catch{if(leftText!=null)leftText.Text="Unavailable";}
 }
 async void MediaAction(int kind){
  if(poster)return;
  if(session==null||!p.Music){Key((byte)(kind==0?179:kind<0?177:176));if(artistName!=null)artistName.Text="Start a media app";return;}
  try{
   var op=kind==0?session.TryTogglePlayPauseAsync():kind==1?session.TrySkipNextAsync():session.TrySkipPreviousAsync();
   if(!await MediaResult(op))throw new InvalidOperationException();PollMusic();
  }catch{if(artistName!=null)artistName.Text="Control unavailable";}
 }
 void MusicView(Canvas c){
  mainCover=At(c,Artwork(187),0,0);
  var middle=Inside(Card(c,195,0,255,187,B("1C1C22")));
  SongDetails(middle,15,19,223,18);Transport(middle,16,78,223);
  var side=Inside(Card(c,458,0,174,187,B("1B1B20")));
  At(side,Btn("Audio output  ↗",OutputPicker,Dim,White,12,14,6),12,9,145);
  if(showLyrics&&lyrics.Count!=0){
   lyricText=At(side,Label("",13,White,true),11,56,152,65);lyricText.TextWrapping=TextWrapping.Wrap;lyricText.TextAlignment=TextAlignment.Center;
  }else largeWave=At(side,Area(140,65),18,60);
  At(side,Btn(showLyrics?"Waveform":lyrics.Count>0?"Lyrics":"Load .lrc",Lyrics,Dim,White,12,14,6),12,138,145);
 }
 void Lyrics(){
  if(lyrics.Count==0){
   choosing=true;
   try{
    var dlg=new Microsoft.Win32.OpenFileDialog{Filter="Timestamped lyrics|*.lrc"};
    if(dlg.ShowDialog(isle)!=true)return;
    if(new FileInfo(dlg.FileName).Length>524288)throw new InvalidDataException();
    foreach(string line in File.ReadLines(dlg.FileName)){
     var m=System.Text.RegularExpressions.Regex.Match(line,@"^\[(\d{1,3}):(\d{1,2}(?:\.\d{1,3})?)\](.+)$");
     if(m.Success)lyrics[60*int.Parse(m.Groups[1].Value)+double.Parse(m.Groups[2].Value,CultureInfo.InvariantCulture)]=m.Groups[3].Value.Trim();
    }
    if(lyrics.Count==0)throw new InvalidDataException();lyricKey=mediaKey;
   }catch{MessageBox.Show("Choose a small .lrc file with [mm:ss] timestamps.",NameApp);return;}finally{choosing=false;}
  }
  showLyrics=!showLyrics;BuildIsland(false);
 }
 async void PollMusic(){
  if(requesting||poster||!p.Music||mgr==null)return;requesting=true;
  try{
   var s=mgr.GetCurrentSession();session=s;
   if(s==null){title=performer=mediaKey="";cover=null;return;}
   var data=await MediaResult(s.TryGetMediaPropertiesAsync());if(closed||!p.Music)return;
   title=data.Title??"";performer=data.Artist??"";var key=title+"|"+performer;
   if(mediaKey!=key){
    cover=null;mediaKey=key;
    if(lyricKey!=""&&lyricKey!=key){lyrics.Clear();showLyrics=false;if(expanded&&tab==1)BuildIsland(false);}
    if(data.Thumbnail!=null){
     using(var raw=await MediaResult(data.Thumbnail.OpenReadAsync()))using(var reader=new Windows.Storage.Streams.DataReader(raw.GetInputStreamAt(0))){
      if(raw.Size==0||raw.Size>12582912)return;
      var bytes=new byte[await MediaResult<uint>(reader.LoadAsync((uint)raw.Size))];reader.ReadBytes(bytes);
      using(var stream=new MemoryStream(bytes)){
       var bmp=new BitmapImage();bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.DecodePixelWidth=360;bmp.StreamSource=stream;bmp.EndInit();bmp.Freeze();cover=bmp;
      }
     }
    }
   }
  }catch{}finally{requesting=false;if(!closed&&lastArt!=cover){lastArt=cover;UpdateArt(miniCover);UpdateArt(mainCover);}}
 }
 int lastSeconds=-1;
 void RefreshIsland(){
  if(!p.Island||closed)return;
  RefreshActivity();
  if(!p.Music){session=null;cover=null;title=performer=mediaKey="";}
  if(!isle.IsVisible&&!poster){meter.Stop();return;}
  if(mgr!=null&&p.Music&&DateTime.UtcNow>=nextSession){nextSession=DateTime.UtcNow.AddSeconds(p.Eco?6:2);PollMusic();}
  playing=false;total=elapsed=0;
  if(session!=null)try{
   var a=session.GetTimelineProperties();total=Math.Max(0,(a.EndTime-a.StartTime).TotalSeconds);
   playing=session.GetPlaybackInfo().PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
   elapsed=(a.Position-a.StartTime).TotalSeconds;
   if(playing&&a.LastUpdatedTime.Year>1990)elapsed+=(DateTimeOffset.Now-a.LastUpdatedTime).TotalSeconds;
   elapsed=Clamp(elapsed,0,total>0?total:360000);
  }catch{session=null;}
  if(lastPlaying!=playing){Wave(waveHost,playing);Wave(largeWave,playing);lastPlaying=playing;}SyncMeter();
  if(miniTime!=null){
   bool notice=until>DateTime.UtcNow;miniAlert.Text=notice?alert:"";miniTime.Visibility=waveHost.Visibility=notice?Visibility.Hidden:Visibility.Visible;
   miniTime.Text=active?TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss"):session==null||privateView?DateTime.Now.ToString("HH:mm"):DurationText(TimeSpan.FromSeconds(elapsed));
   if(lastSeconds!=seconds||focusRing.Children.Count==0){
    lastSeconds=seconds;Ring(focusRing,25,seconds/(double)length,Amber,1.7);minuteLabel.Text=Math.Ceiling(seconds/60.0).ToString();
   }
  }
  if(countdown!=null){countdown.Text=TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss");focusGlyph.Text=active?"\uE769":"\uE768";}
  if(agendaText!=null)agendaText.Text=EventLabel();
  if(songTitle!=null){
   songTitle.Text=title!=""?title:"Now Playing";songTitle.ToolTip=songTitle.Text;
   artistName.Text=!p.Music?"Media disabled":session==null?"Play audio to connect":performer==""?"Windows media":performer;
   playGlyph.Text=playing?"\uE769":"\uE768";
   if(!seeking){elapsedText.Text=DurationText(TimeSpan.FromSeconds(elapsed));leftText.Text=total>0?"−"+DurationText(TimeSpan.FromSeconds(Math.Max(0,total-elapsed))):"–:––";progressFill.Width=total>0?seekWidth*elapsed/total:0;}
   if(lyricText!=null)lyricText.Text=lyrics.Where(v=>v.Key<=elapsed).Select(v=>v.Value).LastOrDefault()??"…";
  }
 }
 void Agenda(Canvas root,double x,double y,double width,double height){
  var c=Inside(Card(root,x,y,width,height,B("212126"),()=>{OpenBar(-1);Panel(2);},"Set a reminder"));
  At(c,Label("Today",12,B("EF959F"),true),13,10);
  At(c,Fluent("\uE710",12,Muted),width-27,13);
  agendaText=At(c,Label("",13,White,true),13,32,width-25,height-41);agendaText.TextWrapping=TextWrapping.Wrap;
 }
 DispatcherTimer saveMemo=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};
 void Note(Canvas root,double x,double y,double width,double height){
  var c=Inside(Card(root,x,y,width,height,B("252422")));
  At(c,Label("Quick note",12,B("FFD883"),true),13,10);
  var input=At(c,Field(p.Memo),11,31,width-21,height-38);input.TextWrapping=TextWrapping.Wrap;input.AcceptsReturn=true;input.FontSize=12.5;input.Background=Brushes.Transparent;input.Foreground=input.CaretBrush=White;input.Padding=new Thickness(1,1,1,0);input.Margin=new Thickness(0);input.MaxLength=15000;
  var hint=At(c,Label("Write something…",12.5,Muted),14,32);hint.IsHitTestVisible=false;hint.Visibility=input.Text==""?Visibility.Visible:Visibility.Hidden;
  saveMemo.Tick-=FlushNote;saveMemo.Tick+=FlushNote;
  input.TextChanged+=delegate{p.Memo=input.Text;hint.Visibility=input.Text==""?Visibility.Visible:Visibility.Hidden;saveMemo.Stop();saveMemo.Start();};
 }
 void FlushNote(object sender,EventArgs e){saveMemo.Stop();Save();}
 void CalendarView(Canvas c){
  var cal=Inside(Card(c,0,0,234,187));At(cal,Label(month.ToString("MMMM yyyy"),14,White,true),16,10);
  At(cal,Glyph("\uE76B",11,()=>{month=month.AddMonths(-1);BuildIsland(false);},"Previous month"),168,6);
  At(cal,Glyph("\uE76C",11,()=>{month=month.AddMonths(1);BuildIsland(false);},"Next month"),197,6);
  At(cal,Month(month,207,138),14,38);
  Agenda(c,242,0,177,97);var actions=Inside(Card(c,242,105,177,82));
  At(actions,Btn("Set reminder",()=>{OpenBar(-1);Panel(2);},Dim,White,12,12,5),9,4,153);
  At(actions,Btn("Back to today",()=>{month=DateTime.Today;BuildIsland(false);},Brushes.Transparent,Muted,12,12,6),9,39,153);
  Note(c,427,0,205,187);
 }
}
