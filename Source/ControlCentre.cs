using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Management;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

partial class World{
 // The two control surfaces share the same small, resolution-independent drawings.
 enum Badge { Wifi, Bluetooth, Quick, Night, Battery, Focus, Camera, Record, Audio, Display,
              Back, Play, Next, Mute, Sun, Volume, Windows, Close }
 static readonly Dictionary<Badge,DrawingImage> controlArt=new Dictionary<Badge,DrawingImage>();
 static Image ControlIcon(Badge kind,double side){
  DrawingImage art;
  if(!controlArt.TryGetValue(kind,out art)){
   string start,end,line;
   switch(kind){
    case Badge.Wifi:start="36BDFF";end="1258EA";line="M3 9 Q12 1.2 21 9 M6.2 12.5 Q12 7.5 17.8 12.5 M9.2 16 Q12 13.7 14.8 16 M12 19 L12 19.2";break;
    case Badge.Bluetooth:start="579EFF";end="2355E8";line="M6 7 L17.4 16.4 11.6 21.3 11.6 2.7 17.4 7.6 6 17";break;
    case Badge.Quick:start="91A0BA";end="4C5D7C";line="M3.8 7 H6 M12 7 H20.2 M3.8 17 H12 M18 17 H20.2 M6 7 A3 3 0 1 1 12 7 A3 3 0 1 1 6 7 M12 17 A3 3 0 1 1 18 17 A3 3 0 1 1 12 17";break;
    case Badge.Night:start="FFB44B";end="EC591B";line="M2.8 14 H21.2 M6.8 14 A5.2 5.2 0 0 1 17.2 14 M12 3.5 V5.2 M4.6 6.3 L6 7.7 M19.4 6.3 L18 7.7 M6 17.4 H18 M9.5 20.5 H14.5";break;
    case Badge.Battery:start="44D979";end="059353";line="M5 7 H17 Q19 7 19 9 V15 Q19 17 17 17 H5 Q3 17 3 15 V9 Q3 7 5 7 M21.5 11 V13 M6 10 V14 M9 10 V14 M12 10 V14";break;
    case Badge.Focus:start="BB8BFF";end="6944E9";line="M12 3.5 A8.6 8.6 0 1 0 20.5 14 A7.7 7.7 0 0 1 12 3.5 Z";break;
    case Badge.Camera:start="4CD3D6";end="057DAD";line="M4.7 7 H8 L9.5 4.6 H14.5 L16 7 H19.3 Q21 7 21 9 V17 Q21 19 19 19 H5 Q3 19 3 17 V9 Q3 7 4.7 7 M8.5 12.8 A3.5 3.5 0 1 1 15.5 12.8 A3.5 3.5 0 1 1 8.5 12.8";break;
    case Badge.Record:start="FF7889";end="EA2146";line="M3.6 12 A8.4 8.4 0 1 1 20.4 12 A8.4 8.4 0 1 1 3.6 12 M9.2 12 A2.8 2.8 0 1 1 14.8 12 A2.8 2.8 0 1 1 9.2 12 Z";break;
    case Badge.Audio:start="FB84AC";end="D82B76";line="M4 15 V11 A8 8 0 0 1 20 11 V15 M4 13 H8 V20 H6 Q4 20 4 18 Z M20 13 H16 V20 H18 Q20 20 20 18 Z";break;
    case Badge.Display:start="49D4FF";end="0976DF";line="M5 5 H19 Q21 5 21 7 V15 Q21 17 19 17 H5 Q3 17 3 15 V7 Q3 5 5 5 M12 17 V20 M8.6 20 H15.4";break;
    case Badge.Sun:start="FFCC58";end="F18713";line="M7.7 12 A4.3 4.3 0 1 1 16.3 12 A4.3 4.3 0 1 1 7.7 12 M12 2 V4 M12 20 V22 M2 12 H4 M20 12 H22 M4.9 4.9 L6.4 6.4 M17.6 17.6 L19.1 19.1 M4.9 19.1 L6.4 17.6 M17.6 6.4 L19.1 4.9";break;
    case Badge.Volume:start="66B4FF";end="2861ED";line="M3 9 H7 L11.5 5 V19 L7 15 H3 Z M15 8.6 Q18 12 15 15.4 M17.8 5.6 Q24 12 17.8 18.4";break;
    case Badge.Windows:start="809FFF";end="5045DE";line="M3 5 H16 V14 H3 Z M8 18 V19 H21 V10 H19.7";break;
    case Badge.Back:start="98A9C9";end="586884";line="M5 5 V19 M18 5 L8 12 18 19 Z";break;
    case Badge.Next:start="98A9C9";end="586884";line="M19 5 V19 M6 5 L16 12 6 19 Z";break;
    case Badge.Play:start="B18BFF";end="7541DB";line="M4 5 L13 12 4 19 Z M16 6 V18 M20.2 6 V18";break;
    case Badge.Mute:start="98A9C9";end="586884";line="M3 9 H7 L11.5 5 V19 L7 15 H3 Z M15.5 9.5 L20.5 14.5 M15.5 14.5 L20.5 9.5";break;
    default:start="8796B1";end="4D5A75";line="M6 6 L18 18 M6 18 L18 6";break;
   }
   var group=new DrawingGroup();
   using(var dc=group.Open()){
    dc.DrawEllipse(Blend(start,end,76),new Pen(B("55FFFFFF"),.65),new Point(16,16),15.6,15.6);
    dc.PushTransform(new TranslateTransform(4,4));
    var pen=new Pen(Brushes.White,kind==Badge.Wifi?2.35:1.9){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
    dc.DrawGeometry(null,pen,Geometry.Parse(line));
    if(kind==Badge.Record)dc.DrawEllipse(Brushes.White,null,new Point(12,12),2.8,2.8);
    dc.Pop();
   }
   art=new DrawingImage(group);art.Freeze();controlArt.Add(kind,art);
  }
  return new Image{Source=art,Width=side,Height=side,Tag=kind,VerticalAlignment=VerticalAlignment.Center};
 }

 // Shared templates retain native keyboard, focus and range automation on Windows.
 static class CentreStyle{
  public static readonly ResourceDictionary Templates=(ResourceDictionary)System.Windows.Markup.XamlReader.Parse(@"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
 <ControlTemplate x:Key='Tile' TargetType='{x:Type Button}'>
  <Border x:Name='Shell' CornerRadius='14' BorderThickness='1' BorderBrush='#18FFFFFF'
          Padding='{TemplateBinding Padding}' Background='{TemplateBinding Background}'>
   <Grid>
    <Border x:Name='Hover' CornerRadius='13' Margin='-1' />
    <ContentPresenter VerticalAlignment='Center' HorizontalAlignment='Stretch'/>
   </Grid>
  </Border>
  <ControlTemplate.Triggers>
   <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Shell' Property='BorderBrush' Value='#75B2C6EA'/><Setter TargetName='Hover' Property='Background' Value='#1080ABEF'/></Trigger>
   <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Shell' Property='BorderBrush' Value='#FF439BFF'/></Trigger>
   <Trigger Property='IsPressed' Value='True'><Setter TargetName='Shell' Property='Opacity' Value='0.72'/></Trigger>
  </ControlTemplate.Triggers>
 </ControlTemplate>
 <ControlTemplate x:Key='Segment' TargetType='{x:Type RepeatButton}'>
  <Grid Background='Transparent'><Border Background='{TemplateBinding Background}' Height='7' Margin='-5,0' CornerRadius='3.5' /></Grid>
 </ControlTemplate>
 <ControlTemplate x:Key='Level' TargetType='{x:Type Slider}'>
  <Border x:Name='Outline' CornerRadius='10' BorderThickness='1' BorderBrush='Transparent' Padding='5,0'>
   <Track x:Name='PART_Track'>
    <Track.DecreaseRepeatButton>
     <RepeatButton Focusable='False' Background='{TemplateBinding Foreground}' Command='Slider.DecreaseLarge' Template='{StaticResource Segment}'/>
    </Track.DecreaseRepeatButton>
    <Track.Thumb>
     <Thumb Width='18' Height='18' Focusable='False'>
      <Thumb.Template><ControlTemplate TargetType='{x:Type Thumb}'><Ellipse Fill='White' Stroke='#510D1F42' StrokeThickness='1'/></ControlTemplate></Thumb.Template>
     </Thumb>
    </Track.Thumb>
    <Track.IncreaseRepeatButton>
     <RepeatButton Focusable='False' Background='{TemplateBinding Background}' Command='Slider.IncreaseLarge' Template='{StaticResource Segment}'/>
    </Track.IncreaseRepeatButton>
   </Track>
  </Border>
  <ControlTemplate.Triggers>
   <Trigger Property='IsKeyboardFocused' Value='True'><Setter Property='BorderBrush' TargetName='Outline' Value='#FF439BFF'/></Trigger>
  </ControlTemplate.Triggers>
 </ControlTemplate>
</ResourceDictionary>");
 }

 Button ControlButton(Badge kind,string title,string hint,Action click,bool compact=false,bool media=false,bool link=false){
  var textBrush=compact?White:ink;
  var content=new DockPanel{VerticalAlignment=VerticalAlignment.Center};
  var icon=ControlIcon(kind,media?25:compact?28:32);
  var name=Label(title,media?12:compact?13:13.5,textBrush,!media);
  if(media){
   DockPanel.SetDock(icon,Dock.Top);icon.Margin=new Thickness(0,0,0,3);
   name.HorizontalAlignment=HorizontalAlignment.Center;
  }else{
   icon.Margin=new Thickness(0,0,compact?8:10,0);
   if(link){
    var arrow=Label("›",18,textBrush);arrow.Opacity=.66;DockPanel.SetDock(arrow,Dock.Right);content.Children.Add(arrow);
   }
  }
  content.Children.Add(icon);content.Children.Add(name);
  var button=new Button{Content=content,Template=(ControlTemplate)CentreStyle.Templates["Tile"],
   Background=compact?Dim:tint,Cursor=System.Windows.Input.Cursors.Hand,ToolTip=hint,
   Tag=kind,Padding=media?new Thickness(2,0,2,0):new Thickness(compact?9:11,0,10,0),
   Height=media?64:compact?46:51,Margin=compact?new Thickness(0):new Thickness(3)};
  AutomationProperties.SetName(button,title);AutomationProperties.SetHelpText(button,hint);
  ToolTipService.SetInitialShowDelay(button,390);
  button.Click+=delegate{click();};return button;
 }
 Button ControlClose(){
  var close=ControlButton(Badge.Close,"Close","Close Control Centre",Dismiss,true);
  close.Content=ControlIcon(Badge.Close,23);close.Background=Brushes.Transparent;
  close.Padding=new Thickness(0);close.Width=close.Height=30;return close;
 }
 Slider Level(string title,double value,bool compact){
  bool dark=compact||theme>=3;
  var slider=new Slider{Template=(ControlTemplate)CentreStyle.Templates["Level"],
    Minimum=0,Maximum=100,Value=value,Height=24,IsMoveToPointEnabled=true,IsSnapToTickEnabled=true,
    Foreground=dark?Brushes.White:B("2878EB"),Background=dark?B("46BDCCE8"):B("39556A94")};
  AutomationProperties.SetName(slider,title);return slider;
 }
 void SetControlVolume(double level){
  if(poster)return;
  try{if(audio==null)InitAudio();audio.SetMasterVolumeLevelScalar((float)(level/100),IntPtr.Zero);}
  catch{audio=null;Notice("Check Audio output");}
 }
 void ControlsPanel(StackPanel body){
  var firstTiles=new UniformGrid{Columns=p.RoomyTiles?1:2};body.Children.Add(firstTiles);
  var choices=new Dictionary<Badge,Button>();
  Action<Badge,string,string,Action,bool> add=(kind,label,hint,action,link)=>
   choices[kind]=ControlButton(kind,label,hint,()=>Run(action),false,false,link);
  add(Badge.Wifi,WifiCaption(),"Open Wi-Fi settings",()=>Sys("ms-settings:network-wifi"),true);
  add(Badge.Bluetooth,"Bluetooth","Open Bluetooth settings",()=>Sys("ms-settings:bluetooth"),true);
  add(Badge.Focus,active?"Pause focus":"Focus",active?"Pause focus timer":"Start or resume focus timer",Toggle,false);
  add(Badge.Night,"Night light","Open Night light settings",()=>Sys("ms-settings:nightlight"),true);
  add(Badge.Audio,"Audio output","Choose a sound device",OutputPicker,true);
  add(Badge.Display,"Display","Open Display settings",()=>Sys("ms-settings:display"),true);

  var rows=new StackPanel();
  var card=Box(rows,tint,17,11,6);card.Margin=new Thickness(3,6,3,6);body.Children.Add(card);
  Func<Badge,string,Slider,DockPanel> levelRow=(kind,title,slider)=>{
   var row=new DockPanel{Height=45};
   row.Children.Add(ControlIcon(kind,28));
   var name=Label(title,13,ink,true);name.Width=77;name.Margin=new Thickness(9,0,1,0);row.Children.Add(name);
   var value=Label("",12,ink,true);value.Width=41;value.TextAlignment=TextAlignment.Right;
   DockPanel.SetDock(value,Dock.Right);row.Children.Add(value);
   Action refresh=()=>value.Text=Math.Round(slider.Value)+"%";refresh();
   slider.ValueChanged+=delegate{refresh();};row.Children.Add(slider);return row;
  };
  float volume=0;
  bool ready=poster;
  if(poster)volume=.6f;
  else try{InitAudio();if(audio!=null){audio.GetMasterVolumeLevelScalar(out volume);ready=true;}}catch{audio=null;}
  if(ready){
   var sound=Level("Volume",volume*100,false);
   sound.ValueChanged+=delegate{SetControlVolume(sound.Value);};
   rows.Children.Add(levelRow(Badge.Volume,"Volume",sound));
  }else rows.Children.Add(ControlButton(Badge.Volume,"Volume settings","Open Sound settings",()=>Run(()=>Sys("ms-settings:sound")),false,false,true));
  var light=Level("Brightness",poster?72:0,false);
  var brightRow=levelRow(Badge.Sun,"Brightness",light);
  if(poster&&!previewUnsupportedDisplay)rows.Children.Add(brightRow);
  else{
   var fallback=ControlButton(Badge.Sun,"Brightness settings","Open Display settings",()=>Run(()=>Sys("ms-settings:display")),false,false,true);
   fallback.Height=39;rows.Children.Add(fallback);
   if(!poster)rows.Loaded+=delegate{if(rows.Children.Contains(fallback))LoadBrightness(rows,brightRow,light,fallback);};
  }

  var tiles=new UniformGrid{Columns=p.RoomyTiles?1:2};body.Children.Add(tiles);
  add(Badge.Camera,"Screenshot","Capture a selection  •  Win + Shift + S",()=>Chord(91,16,83),false);
  add(Badge.Record,"Record screen","Start or stop Game Bar recording  •  Win + Alt + R",()=>Chord(91,18,82),false);
  add(Badge.Quick,"Quick settings","Open Windows quick settings  •  Win + A",()=>Chord(91,65),true);
  add(Badge.Battery,BatteryCaption(),"Open Power and battery settings",()=>Sys("ms-settings:powersleep"),true);
  int position=0;
  foreach(var tileId in OrderedTiles()){
   if(IsHidden(tileId))continue;
   var button=choices[tileId];if(p.RoomyTiles)button.Height=60;
   (position++<6?firstTiles:tiles).Children.Add(button);
  }

  var media=new UniformGrid{Columns=4,Margin=new Thickness(0,3,0,0)};body.Children.Add(media);
  Action<Badge,string,string,byte> key=(kind,label,hint,code)=>
   media.Children.Add(ControlButton(kind,label,hint,()=>Run(()=>Key(code)),false,true));
  key(Badge.Back,"Previous","Previous track",177);
  key(Badge.Play,"Play / pause","Play or pause media",179);
  key(Badge.Next,"Next","Next track",176);
  key(Badge.Mute,"Mute","Mute or unmute audio",173);
  var info=Label((battery.Length==0?"":"Battery "+battery+"    ·    ")+(Process.GetCurrentProcess().WorkingSet64/1048576)+" MB    ·    "+wins.Count+" windows",12,ink);
  info.HorizontalAlignment=HorizontalAlignment.Center;info.Margin=new Thickness(0,10,0,1);info.Opacity=.79;body.Children.Add(info);
 }
 async void LoadBrightness(StackPanel rows,DockPanel row,Slider light,Button fallback){
  int current=await Task.Run(delegate{
   try{using(var query=new ManagementObjectSearcher(@"root\WMI","SELECT CurrentBrightness FROM WmiMonitorBrightness"))
    foreach(ManagementObject entry in query.Get())return Convert.ToInt32(entry["CurrentBrightness"]);}
   catch{}return -1;
  });
  if(current<0||current>100||!rows.IsLoaded)return;
  light.Minimum=1;light.Value=current;
  rows.Children.Remove(fallback);rows.Children.Add(row);
  var wait=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(240)};
  light.ValueChanged+=delegate{wait.Stop();wait.Start();};
  wait.Tick+=async delegate{
   wait.Stop();byte level=(byte)light.Value;
   bool changed=await Task.Run(delegate{
    try{using(var query=new ManagementObjectSearcher(@"root\WMI","SELECT * FROM WmiMonitorBrightnessMethods"))
     foreach(ManagementObject item in query.Get()){item.InvokeMethod("WmiSetBrightness",new object[]{(uint)0,level});return true;}}
    catch{}return false;
   });
   if(!changed)Notice("Use Display settings for brightness");else if(p.Alerts)Notice("Brightness   "+level+"%");
  };
 }
}
