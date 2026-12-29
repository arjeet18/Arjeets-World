using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;
using System.Collections.Generic;
using System.Linq;
using System.IO;
partial class World {
 static Color ColorOf(string s){return ((SolidColorBrush)B(s)).Color;}
 static LinearGradientBrush Blend(string a,string b,double angle=90){return new LinearGradientBrush(ColorOf(a),ColorOf(b),angle);}
 static LinearGradientBrush RimLight(){
  var g=Blend("DAFFFFFF","82FFFFFF",50);
  g.GradientStops.Add(new GradientStop(ColorOf("51FFFFFF"),.31));
  g.GradientStops.Add(new GradientStop(ColorOf("27D0E1F2"),.68));return g;
 }
 static void Rim(Border box){box.BorderBrush=RimLight();box.BorderThickness=new Thickness(1);}
 static DropShadowEffect Shade(double blur,double offset,double alpha){
  return new DropShadowEffect{BlurRadius=blur,Direction=270,ShadowDepth=offset,Opacity=alpha,Color=Color.FromRgb(4,10,28),RenderingBias=RenderingBias.Performance};
 }
 Brush Pane(bool dark){
  if(p.Glass>=99||SystemParameters.HighContrast)return dark?B("101320"):B("F6F8FB");
  if(p.Chromatic)return Toned(dark);
  return dark?Blend("F02B3043","F30E1122",76):Blend("F6FFFFFF","F3E8EBF4",76);
 }
 UIElement Switch(string label,bool value,Action<bool> changed){
  var line=new DockPanel{Margin=new Thickness(1,5,4,5),Cursor=Cursors.Hand,Background=Brushes.Transparent};
  var thumb=Box(null,Brushes.White,11);thumb.Height=thumb.Width=18;thumb.Effect=Shade(3,1,.35);
  var rail=Box(thumb,Brushes.Transparent,15,3,3);rail.Width=43;rail.Height=24;
  Action paint=()=>{rail.Background=B(value?"3286FF":"63778CA4");thumb.HorizontalAlignment=value?HorizontalAlignment.Right:HorizontalAlignment.Left;};paint();
  line.MouseLeftButtonUp+=delegate{value=!value;paint();changed(value);};
  DockPanel.SetDock(rail,Dock.Right);line.Children.Add(rail);line.Children.Add(T(label,14,Brushes.White));return line;
 }
 ImageSource sceneImage;int[] map;int mw,mh;
 void MakeMap(){
  // A small tile of the wallpaper supplies the diffuse light. No screen capture.
  mw=Math.Max(2,(int)Math.Ceiling(w/10));mh=Math.Max(2,(int)Math.Ceiling(h/10));
  var v=new DrawingVisual();using(var dc=v.RenderOpen()){
   dc.DrawRectangle(new ImageBrush(sceneImage){Stretch=Stretch.UniformToFill},null,new Rect(0,0,mw,mh));
  }
  var bmp=new RenderTargetBitmap(mw,mh,96,96,PixelFormats.Pbgra32);bmp.Render(v);map=new int[mw*mh];bmp.CopyPixels(map,mw*4,0);
  for(int pass=0;pass<3;pass++){
   var dest=new int[map.Length];
   for(int y=0;y<mh;y++)for(int x=0;x<mw;x++){
    int i=y*mw+x;int l=map[x>0?i-1:i],r=map[x<mw-1?i+1:i],a=map[y>0?i-mw:i],b=map[y<mh-1?i+mw:i];
    for(int k=0;k<24;k+=8)dest[i]|=((((l>>k)&255)+((r>>k)&255)+((a>>k)&255)+((b>>k)&255)+4*((map[i]>>k)&255))/8)<<k;
   }
   map=dest;
  }
 }
 static double Clamp(double n,double min,double max){return Math.Min(max,Math.Max(min,n));}
 Brush Lens(double left,double top,double width,double height,double radius){
  if(SystemParameters.HighContrast||p.Glass>=99)return B("202536");
  int nx=Math.Max(1,Px(width)),ny=Math.Max(1,Px(height));var pixels=new byte[nx*ny*4];
  radius=Math.Min(radius,height*.5);
  for(int j=0;j<ny;j++)for(int i=0;i<nx;i++){
   double x=(i+.5)/scale,y=(j+.5)/scale;
   double dx=x-Clamp(x,radius,width-radius),dy=y-Clamp(y,radius,height-radius);
   double len=Math.Sqrt(dx*dx+dy*dy),dist=Math.Max(0,radius-len);
   double bend=Math.Pow(1-Math.Min(dist/9,1),2);
   double sx=Clamp((left+x-dx*bend*.86)/w*mw-.5,0,mw-1.001);
   double sy=Clamp((top+y-dy*bend*.86)/h*mh-.5,0,mh-1.001);
   int x0=(int)sx,y0=(int)sy,k=y0*mw+x0;sx-=x0;sy-=y0;
   double glint=41*Math.Exp(-dist*1.2)+13*Math.Exp(-dist*.31)+7*(1-y/height);
   double tintAmount=.065+.003*p.Glass;
   double alpha=.66+.0028*p.Glass;
   int pos=(j*nx+i)*4;
   for(int channel=0;channel<3;channel++){
    int r=channel*8;
    double c=((map[k]>>r&255)*(1-sx)+(map[k+1]>>r&255)*sx)*(1-sy)+((map[k+mw]>>r&255)*(1-sx)+(map[k+mw+1]>>r&255)*sx)*sy;
    c=c*(.92-tintAmount)+(255-10*channel)*tintAmount+glint;
    pixels[pos+channel]=(byte)Clamp(c,0,255);
   }
   pixels[pos+3]=(byte)(alpha*255);
  }
  var src=BitmapSource.Create(nx,ny,96,96,PixelFormats.Bgra32,null,pixels,nx*4);src.Freeze();return new ImageBrush(src){Stretch=Stretch.Fill};
 }
 static TextBlock Fluent(string code,double n,Brush brush){var t=T(code,n,brush);t.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");t.HorizontalAlignment=HorizontalAlignment.Center;return t;}
 Border Tool(string s,Action a){return Btn(s,a,Brushes.Transparent,ink,13,6,2);}
 Border TopItem(UIElement item,string label,Action action){
  var b=Box(item,Brushes.Transparent,6,8,1);b.Height=22;b.Cursor=Cursors.Hand;b.ToolTip=label;
  b.MouseEnter+=delegate{b.Background=B("30FFFFFF");};b.MouseLeave+=delegate{b.Background=Brushes.Transparent;};
  b.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;action();};return b;
 }
 StackPanel topLeft,topRight;
 void RoomForIsland(){
  if(topRight==null)return;
  double slotWidth=(w-656*ratio)*.5-14;
  topLeft.MaxWidth=expanded?Math.Max(0,slotWidth):w*.5-110;
  topRight.MaxWidth=expanded?Math.Max(0,slotWidth):w*.5-119;
  int i=0;foreach(FrameworkElement item in topRight.Children){
   bool hidden=expanded&&((i<3&&w>=1040&&slotWidth<410)||(slotWidth<300&&i<topRight.Children.Count-3)||(slotWidth<160&&i<topRight.Children.Count-1));
   item.Visibility=hidden?Visibility.Collapsed:Visibility.Visible;i++;
  }
  i=0;foreach(FrameworkElement item in topLeft.Children){
   item.Visibility=expanded&&((i>=2&&slotWidth<320)||(i>=5&&slotWidth<405)||(i>=4&&slotWidth<354))?Visibility.Collapsed:Visibility.Visible;i++;
  }
  topLeft.ClipToBounds=topRight.ClipToBounds=true;
 }
 void Header(){
  var white=Brushes.White;
  var grid=new Grid{Width=w,Height=TopHeight,Background=p.Glass>=99?(Brush)B("151C2A"):Blend("45121522","14131B2C")};
  var l=Row();l.HorizontalAlignment=HorizontalAlignment.Left;l.Margin=new Thickness(7,0,0,0);
  l.Children.Add(TopItem(Label("A",14,white,true),"Studio",()=>Studio()));
  current=T(NameApp,12.5,white);current.FontWeight=FontWeights.SemiBold;current.TextTrimming=TextTrimming.CharacterEllipsis;current.MaxWidth=Math.Min(145,w*.12);
  l.Children.Add(TopItem(current,"Desktop menu",()=>Panel(5)));
  if(w>990){
   l.Children.Add(TopItem(T("Files",12,white),"Glass Files",()=>OpenFiles(null)));
   l.Children.Add(TopItem(T("Overview",12,white),"Window overview",()=>Overview()));
   l.Children.Add(TopItem(T("Apps",12,white),"Launchpad",Launchpad));
   if(w>=1180)l.Children.Add(TopItem(T("Modes",12,white),"Study, Cinema, Privacy and window layouts   ·   Ctrl + Alt + J",Modes));
   l.Children.Add(TopItem(T("Guide",12,white),"Keyboard shortcuts",Guide));
  }
  grid.Children.Add(l);var right=Row();right.HorizontalAlignment=HorizontalAlignment.Right;right.Margin=new Thickness(0,0,8,0);
  if(w>=1040){
   right.Children.Add(TopItem(Fluent("\uE8D6",13,white),"Now Playing",()=>OpenBar(1)));
   right.Children.Add(TopItem(Fluent("\uEA8F",13,white),"Activity",()=>OpenBar(7)));
   right.Children.Add(TopItem(Fluent("\uE713",13,white),"Studio",()=>Studio()));
  }
  net=T("",11.5,white);right.Children.Add(net);
  if(System.Windows.Forms.SystemInformation.PowerStatus.BatteryLifePercent<=1)
   right.Children.Add(TopItem(Fluent("\uEBA8",16,white),"Battery",()=>Sys("ms-settings:batterysaver")));
  var online=System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable();
  right.Children.Add(TopItem(Fluent(online?"\uE701":"\uF384",13,white),"Network",()=>Chord(91,65)));
  right.Children.Add(TopItem(Fluent("\uE721",13,white),"Search  ·  Alt + Space",()=>Panel(0)));
  right.Children.Add(TopItem(Fluent("\uE9E9",14,white),"Control Centre",()=>Panel(1)));
  stamp=T("",12,white);stamp.FontWeight=FontWeights.Medium;
  right.Children.Add(TopItem(stamp,"Calendar and notes",()=>Panel(2)));
  topLeft=l;topRight=right;grid.Children.Add(right);menuBar.SizeToContent=SizeToContent.Manual;menuBar.Width=w;menuBar.Height=TopHeight;
  menuBar.Content=grid;menuBar.Left=0;menuBar.Top=0;
 }
 FrameworkElement Utility(int index,double size){
  var root=new Grid{Width=48,Height=48};
  if(index>=5){
   if(index==5){
    var logo=new UniformGrid{Rows=2,Columns=2,Width=36,Height=36};
    for(int i=0;i<4;i++){var pane=Box(null,Blend("51C9FF","1680ED",45),1.1);pane.Margin=new Thickness(1.15);pane.Height=15.7;logo.Children.Add(pane);}root.Children.Add(logo);
   }else if(index==6)root.Children.Add(Fluent("\uE721",32,White));
   else if(index==7)root.Children.Add(Fluent("\uE8B7",30,White));
   else root.Children.Add(Fluent("\uE9E9",28,White));
  }else if(index==0){
   var grid=new UniformGrid{Rows=3,Columns=3};
   foreach(var color in new[]{"5BC4FD","FC6752","F7B435","7592FF","53D1D4","41DE84","E95D80","B587ED","FAEB65"}){
    var dot=Box(null,Blend("FF"+color,"B0"+color),2.6);dot.Margin=new Thickness(1.3);dot.Height=9;grid.Children.Add(dot);
   }
   var tile=Box(grid,Blend("474A5C","0B0C16"),11,4,4);tile.Margin=new Thickness(2);Rim(tile);root.Children.Add(tile);
  }else if(index==1){
   var datePanel=new StackPanel();var day=T(DateTime.Today.ToString("ddd").ToUpperInvariant(),9.2,B("E93440"));day.FontWeight=FontWeights.Bold;day.HorizontalAlignment=HorizontalAlignment.Center;
   var num=T(DateTime.Today.Day.ToString(),24,B("14151A"));num.FontWeight=FontWeights.Light;num.HorizontalAlignment=HorizontalAlignment.Center;num.Margin=new Thickness(0,-3,0,0);
   datePanel.Children.Add(day);datePanel.Children.Add(num);var tile=Box(datePanel,Blend("FFFFFF","F2F3F6"),10,0,3);tile.Margin=new Thickness(2);root.Children.Add(tile);
  }else if(index==2){
   var tab=Box(null,B("A5EEFF"),3);tab.Width=21;tab.Height=11;tab.Margin=new Thickness(3,7,0,0);tab.VerticalAlignment=VerticalAlignment.Top;tab.HorizontalAlignment=HorizontalAlignment.Left;root.Children.Add(tab);
   var folder=Box(Fluent("\uE896",19,Brushes.White),Blend("72E6EE","1598C7"),5);
   folder.BorderBrush=B("93F4FFFF");folder.BorderThickness=new Thickness(.8);folder.Height=31;folder.Margin=new Thickness(2,7,2,0);root.Children.Add(folder);
   if(!poster)AddCount(root);
  }else if(index==3){
   var bin=Box(Fluent("\uE74D",24,B("BF657793")),Blend("F5FFFFFF","B8DCF0FF"),8);bin.Margin=new Thickness(7,4,7,3);bin.Height=36;Rim(bin);root.Children.Add(bin);
   var cap=Box(null,Brushes.White,3);cap.Height=4;cap.Margin=new Thickness(5,5,5,0);cap.VerticalAlignment=VerticalAlignment.Top;root.Children.Add(cap);
  }else{
   var orb=Box(null,Blend("26FFF6","3053D3",62),22);orb.Width=orb.Height=28;Rim(orb);
   var tile=Box(orb,Blend("689DFB","082153",110),24);tile.Height=43;tile.Margin=new Thickness(2);Rim(tile);root.Children.Add(tile);
   for(int n=0;n<12;n++){var tick=Box(null,B("B3CEFCFF"),1);tick.Width=2.6;tick.Height=1.5;tick.VerticalAlignment=VerticalAlignment.Top;tick.Margin=new Thickness(0,5,0,0);var wrap=new Grid{RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(n*30)};wrap.Children.Add(tick);root.Children.Add(wrap);}
  }
  return new Viewbox{Width=size,Height=size,Child=root};
 }
}
