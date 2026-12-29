using System;
using System.Diagnostics;
using System.Windows.Controls.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows.Input;
partial class World {
 [DllImport("dwmapi.dll")]static extern int DwmQueryThumbnailSourceSize(IntPtr id,out IconSize size);
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr id,int attr,ref int val,int size);
 DispatcherTimer peekWait=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(315)};
 class Item {
  public double targetZoom=1,targetX=0;
  public string name,target;public int pin=-1,utility=-1;
  public Action action; public List<Win> apps=new List<Win>();
  public Border cell;public ScaleTransform size=new ScaleTransform();
  public TranslateTransform slide=new TranslateTransform();
 }
 readonly List<Item> cells=new List<Item>();Item hover;
 double unit;
 void ReleaseMotion(){hover=null;peekWait.Stop();peekWait.Tick-=PeekReady;}
 void PeekReady(object sender,EventArgs e){
  peekWait.Stop();if(privateView)return;
  var b=hover;
  if(b==null||!b.cell.IsMouseOver||!dock.IsVisible||b.apps.Count==0)return;
  var a=b.apps.FirstOrDefault(x=>x.id==prior)??b.apps[0];
  EndPeek();var mid=b.cell.PointToScreen(new Point(b.cell.ActualWidth/2,0)).X/scale;
  peek=new Window{Width=232,Height=159,Topmost=true,ShowActivated=false,ShowInTaskbar=false,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Background=B("161A29"),Left=Clamp(mid-116,6,w-238),Top=BaseY()-shelfHeight-176-unit*p.Boost*.01};
  var name=T(a.label+(b.apps.Count>1?"   ·   "+b.apps.Count:""),12,Brushes.White);
  name.TextTrimming=TextTrimming.CharacterEllipsis;name.Margin=new Thickness(12,8,12,0);name.VerticalAlignment=VerticalAlignment.Top;
  var content=new Grid();content.Children.Add(name);
  var image=IconView(a.path,a,60,a.name);image.Margin=new Thickness(0,19,0,0);content.Children.Add(image);
  peek.Content=content;peek.Show();var id=new WindowInteropHelper(peek).Handle;int corners=2,dark=1;
  DwmSetWindowAttribute(id,33,ref corners,4);DwmSetWindowAttribute(id,20,ref dark,4);
  if(DwmRegisterThumbnail(id,a.id,out thumb)!=0)return;
  IconSize size;if(DwmQueryThumbnailSourceSize(thumb,out size)!=0||size.x<=0||size.y<=0)return;
  double factor=Math.Min(212.0/size.x,118.0/size.y),ww=size.x*factor,hh=size.y*factor;
  var args=new Thumb{flags=1|4|8,opacity=255,visible=1,dest=new FRect{l=Px(116-ww*.5),t=Px(89-hh*.5),r=Px(116+ww*.5),b=Px(89+hh*.5)}};
  if(DwmUpdateThumbnailProperties(thumb,ref args)==0)image.Visibility=Visibility.Collapsed;
 }
 void Ease(Animatable node,DependencyProperty property,double to){
  var span=TimeSpan.FromMilliseconds(Math.Max(1,ms));
  node.BeginAnimation(property,new DoubleAnimation(to,span){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}},HandoffBehavior.SnapshotAndReplace);
 }
 void Magnify(Item current){
  if(hover==current)return;
  EndPeek();peekWait.Stop();hover=current;
  if(current!=null&&current.apps.Count>0&&p.Peek)peekWait.Start();
  if(!p.Zoom||!p.Motion)return;
  int pivot=cells.IndexOf(current);
  for(int i=0;i<cells.Count;i++){
   var a=cells[i];int n=i-pivot;double boost=current==null?0:p.Boost*.01;
   double zoom=1+boost*(1+Math.Cos(Math.PI*Math.Min(1,Math.Abs(n)*.42)))/2;
   double dx=Math.Sign(n)*unit*boost*(Math.Abs(n)>1?1.16:.83);
   if(a.targetZoom!=zoom){
    a.targetZoom=zoom;Ease(a.size,ScaleTransform.ScaleXProperty,zoom);Ease(a.size,ScaleTransform.ScaleYProperty,zoom);
    Ease(a.slide,TranslateTransform.YProperty,-(zoom-1)*6);
   }
   if(dx!=a.targetX){a.targetX=dx;Ease(a.slide,TranslateTransform.XProperty,dx);}
  }
 }
 void Bounce(Item item){
  if(!p.Motion)return;
  item.slide.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(-unit*.28,TimeSpan.FromMilliseconds(ms*.76)){AutoReverse=true,EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop});
 }
 void Options(Item item){
  Magnify(null);
  Menu(item.cell,put=>{
   foreach(var window in item.apps){
    var text=privateView?window.name:window.label;put(text.Length>58?text.Substring(0,56)+"…":text,()=>SwitchTo(window,false));
   }
   if(item.utility==2)put("File shelf",()=>OpenBar(3));
   if(item.pin>=0){
    put("Open shortcut",item.action);
    put("Remove from dock",delegate{
     if(item.pin<7)p.Links[item.pin]="hidden";else if(item.pin-7<p.Extra.Count)p.Extra.RemoveAt(item.pin-7);
     Save();BuildDock();
    });
   }else if(item.apps.Count>0){
    Win a=item.apps[0];string target=IsApp(a.key)&&a.key.Contains("!")?a.key:a.path;
    if(IsApp(target)||File.Exists(target))put("Keep in dock",()=>Pin(target));
   }else if(item.utility==2)put("Open Downloads",()=>Launch(Downloads()));
   put("Dock settings",()=>Studio(1));put("Overview",()=>Overview());put("Recent apps",()=>RecentApps());put("All windows",()=>Panel(3));put("Show desktop",Reveal);
  });
 }
 Border MakeCell(Item item){
  Win a=item.apps.FirstOrDefault();
  FrameworkElement icon=item.utility>=0?Utility(item.utility,unit):IconView(item.target,a,unit,item.name);
  var cell=new Grid{Width=unit+Math.Max(7,unit*.18),Height=unit+13};
  if(!p.Eco&&!onBattery)icon.Effect=Shade(3.6,1.7,.3);
  icon.RenderTransformOrigin=new Point(.5,1);
  var transforms=new TransformGroup();transforms.Children.Add(item.size);transforms.Children.Add(item.slide);
  icon.RenderTransform=transforms;icon.Margin=new Thickness(0,0,0,2);cell.Children.Add(icon);
  if(item.apps.Count!=0){
   var indicator=Box(null,Brushes.White,3);indicator.Effect=Shade(2,1,.58);
   indicator.Width=item.apps.Count>1?9:4;indicator.Height=3.6;indicator.VerticalAlignment=VerticalAlignment.Bottom;
   indicator.Margin=new Thickness(0,0,0,0);cell.Children.Add(indicator);
  }
  var b=Box(cell,Brushes.Transparent,6);item.cell=b;b.Cursor=Cursors.Hand;
  if(a==null||!p.Peek){b.ToolTip=item.name;ToolTipService.SetInitialShowDelay(b,365);ToolTipService.SetPlacement(b,PlacementMode.Top);ToolTipService.SetVerticalOffset(b,-17);}
  b.MouseEnter+=delegate{Magnify(item);};
  b.MouseLeave+=delegate{Dispatcher.BeginInvoke(new Action(()=>{if(hover==item&&!b.IsMouseOver)Magnify(null);}),DispatcherPriority.Input);};
  Point start=new Point();bool armed=false;
  b.MouseLeftButtonDown+=(o,e)=>{start=e.GetPosition(b);armed=true;e.Handled=true;};
  b.MouseMove+=(o,e)=>{
   if(item.pin>=0&&armed&&e.LeftButton==MouseButtonState.Pressed&&(e.GetPosition(b)-start).Length>6){
    armed=false;Magnify(null);DragDrop.DoDragDrop(b,new DataObject("AW.Pin",item.pin),DragDropEffects.Move);
   }
  };
  if(item.pin>=0){
   b.AllowDrop=true;b.Drop+=(o,e)=>{if(e.Data.GetDataPresent("AW.Pin")&&e.Data.GetData("AW.Pin") is int){e.Handled=true;Swap((int)e.Data.GetData("AW.Pin"),item.pin);}};
  }
  b.MouseLeftButtonUp+=(o,e)=>{
   if(!armed)return;armed=false;e.Handled=true;peekWait.Stop();EndPeek();
   if(item.apps.Count>1){Options(item);return;}
   if(a!=null&&prior==a.id&&!IsIconic(a.id)){Minimize(a,item);return;}
   Bounce(item);if(a!=null){if(IsIconic(a.id)&&p.ReverseDock&&dockRects.ContainsKey(a))Minimize(a,item,true);else SwitchTo(a,false);return;}if(item.action!=null)item.action();
  };
  b.MouseRightButtonUp+=(o,e)=>{e.Handled=true;Options(item);};
  return b;
 }
 void RecentApps(){
  var a=new StackPanel();a.Children.Add(Label("Recent apps",18,ink,true));
  if(recentLaunches.Count==0)a.Children.Add(Label("Launch an app from this desktop first.",13,ink));
  foreach(string target in recentLaunches)a.Children.Add(Tile(DisplayName(target),()=>Launch(target)));
  double height=Math.Min(h-100,102+recentLaunches.Count*48);PopupPane(a,330,height,(w-330)*.5,h-height-90,theme<3);
 }
 void BuildDock(){
  EndPeek();ReleaseMotion();cells.Clear();peekWait.Tick+=PeekReady;
  tomorrow=DateTime.Today.AddDays(1);
  var taken=new HashSet<Win>();var pins=p.Links.Concat(p.Extra).ToArray();
  cells.Add(new Item{name="Start",utility=5,action=StartMenu});
  for(int i=1;i<pins.Length;i++){
   if(i==2)cells.Add(new Item{name="Search",utility=6,action=()=>Panel(0)});
   if(i==6)continue;
   string pin=pins[i];if(string.IsNullOrWhiteSpace(pin)||pin=="hidden")continue;
   string target=Executable(pin);
   var apps=wins.Where(a=>!taken.Contains(a)&&IsMatch(a,pin,target)).ToList();
   foreach(var a in apps)taken.Add(a);
   cells.Add(new Item{name=DisplayName(pin),target=target,pin=i,action=()=>Launch(pin),apps=apps});
  }
  if(p.Running)foreach(var g in wins.Where(x=>!taken.Contains(x)).GroupBy(x=>x.key,StringComparer.OrdinalIgnoreCase)){
   var first=g.First();cells.Add(new Item{name=first.name,target=first.path,apps=g.ToList()});
  }
  int boundary=cells.Count;
  cells.Add(new Item{name="Downloads",utility=2,action=DownloadsPanel});
  cells.Add(new Item{name="Recycle Bin",utility=3,action=()=>Process.Start("explorer.exe","shell:RecycleBinFolder")});
  double margin=Math.Ceiling(p.Size*.53)+10;
  unit=Math.Floor(Clamp((w-2*margin-186)/cells.Count-Math.Max(8,p.Size*.18),28,p.Size));
  var row=Row();row.VerticalAlignment=VerticalAlignment.Bottom;
  for(int i=0;i<cells.Count;i++){
   if(i==boundary&&boundary>0)row.Children.Add(new Border{Width=1,Height=unit*.76,Background=B("65FFFFFF"),Margin=new Thickness(7,0,7,0)});
   row.Children.Add(MakeCell(cells[i]));
  }
  row.Children.Add(BuildTray());
  row.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
  double width=Math.Ceiling(Math.Min(w-margin*2,row.DesiredSize.Width+23));
  shelfHeight=unit+20;double air=Math.Ceiling(unit*.64)+13;
  dockWidth=width+2*margin;dockHeight=shelfHeight+air+7;
  var layer=new Grid{Width=dockWidth,Height=dockHeight};
  var radius=Math.Min(shelfHeight/2,p.Radius);
  double left=DockX()+margin,top=BaseY()-shelfHeight-7;
  bar=Box(null,Lens(left,top,width,shelfHeight,radius),radius);
  bar.Width=width;bar.Height=shelfHeight;bar.VerticalAlignment=VerticalAlignment.Bottom;bar.Margin=new Thickness(0,0,0,7);
  Rim(bar);bar.Effect=Shade(16,4,.39);layer.Children.Add(bar);
  var shine=Box(null,Brushes.Transparent,radius);shine.IsHitTestVisible=false;shine.Width=width-2;shine.Height=shelfHeight-2;
  shine.Margin=new Thickness(0,0,0,8);shine.VerticalAlignment=VerticalAlignment.Bottom;layer.Children.Add(shine);
  var light=new RadialGradientBrush(ColorOf("48FFFFFF"),ColorOf("00FFFFFF")){RadiusX=Math.Min(1,100/width),RadiusY=1.24};
  shine.Background=light;shine.Opacity=0;
  layer.MouseMove+=(o,e)=>{if(!p.Motion)return;var pt=e.GetPosition(shine);light.Center=light.GradientOrigin=new Point(pt.X/shine.Width,pt.Y/shine.Height);shine.Opacity=1;};
  layer.MouseLeave+=delegate{shine.Opacity=0;Magnify(null);};
  if(row.DesiredSize.Width>width-19){
   var scroller=new ScrollViewer{Width=width-18,Height=shelfHeight+air-3,Content=row,HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,10)};
   scroller.PreviewMouseWheel+=(o,e)=>{scroller.ScrollToHorizontalOffset(scroller.HorizontalOffset-Math.Sign(e.Delta)*unit*2);e.Handled=true;};
   layer.Children.Add(scroller);
  }else{row.HorizontalAlignment=HorizontalAlignment.Center;row.Margin=new Thickness(0,0,0,10);layer.Children.Add(row);}
  layer.AllowDrop=true;
  layer.Drop+=(o,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop))foreach(string name in (string[])e.Data.GetData(DataFormats.FileDrop))Pin(name);};
  bar.MouseRightButtonUp+=delegate{Studio(1);};
  dock.SizeToContent=SizeToContent.Manual;dock.Width=dockWidth;dock.Height=dockHeight;
  dock.Left=DockX();dock.Top=BaseY()-dockHeight;dock.Content=layer;
  if(dock.IsVisible){Reserve(true);FitBars();}
 }
}
