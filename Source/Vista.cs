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

partial class World {
 static LinearGradientBrush SkyGradient(params string[] colors){
  var g=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(0,1)};
  for(int k=0;k<colors.Length;k++)g.GradientStops.Add(new GradientStop(ColorOf(colors[k]),(double)k/(colors.Length-1)));return g;
 }
 static Brush Halo(string color,byte a){
  var c=ColorOf(color);c.A=a;var end=c;end.A=0;return new RadialGradientBrush(c,end);
 }
 static void Shape(DrawingContext dc,Brush color,params Point[] points){
  var path=new StreamGeometry();using(var s=path.Open()){s.BeginFigure(points[0],true,true);for(int n=1;n<points.Length;n++)s.LineTo(points[n],true,false);}
  path.Freeze();dc.DrawGeometry(color,null,path);
 }
 static void Fir(DrawingContext d,double x,double y,double height,Brush color,Random r){
  var shape=new List<Point>();shape.Add(new Point(x,y-height));double width=height*(.07+r.NextDouble()*.1);
  for(int k=1;k<9;k++){double t=k/9.0;shape.Add(new Point(x+width*t,y-height*(1-t)));shape.Add(new Point(x+width*t*.47,y-height*(1-t+.045)));}
  shape.Add(new Point(x+width*.09,y));shape.Add(new Point(x-width*.09,y));
  for(int k=8;k>=1;k--){double t=k/9.0;shape.Add(new Point(x-width*t*.54,y-height*(1-t+.057)));shape.Add(new Point(x-width*t,y-height*(1-t)));}
  Shape(d,color,shape.ToArray());
 }
 static ImageSource Vista(int scene,int width){
  int index=scene-8;var r=new Random(531+index*41);var v=new DrawingVisual();
  string[][] colors={
   new[]{"030A24","133766","4C93A9","294B70","112344","071532","030B20"},
   new[]{"050D2B","0E3453","58A0AA","386A87","203C61","0D1B43","060F26"},
   new[]{"111932","395171","9DAFBB","4E6B83","273C5F","142335","091322"},
   new[]{"281F4A","965D84","FFD2AA","CE8E90","795074","3B315A","191734"},
   new[]{"151822","535C6D","BEC9D3","8E9CAA","596777","2D3947","141A24"},
   new[]{"080422","452163","C881A0","864E85","51286C","251541","0F0722"},
   new[]{"181B49","88528F","FFB99D","CE777F","795284","423165","181733"},
   new[]{"0E121A","495162","CAD2D9","808897","444C5C","252B38","080D15"}
  };
  bool preview=width<400;string[] c=colors[index];bool sunset=index==6||index==3,night=index==0||index==1||index==5;
  using(var d=v.RenderOpen()){
   d.PushTransform(new ScaleTransform(width/1600.0,width/1600.0));
   d.DrawRectangle(SkyGradient(c[0],c[1],c[2],c[2]),null,new Rect(0,0,1600,675));
   double sx=index==3?500:1070,sy=night?238:444;
   d.DrawEllipse(Halo(sunset?"FFAB73":c[2],145),null,new Point(sx,sy),740,455);
   if(index==5||index==1){
    for(int j=0;j<76;j++){
     var points=new List<Point>();
     for(int x=0;x<=1600;x+=16)points.Add(new Point(x,133+149*Math.Sin(x*.005+j*.008)+x*.055+j*1.75));
     for(int x=1600;x>=0;x-=16)points.Add(new Point(x,-157+110*Math.Sin(x*.005+j*.007)+j*2+110*Math.Cos(x*.011)));
     Shape(d,SkyGradient(index==1?"005AFFCE":"00A687FF",index==1?"0559FDD4":"04836BFF",index==1?"093FFBAF":"07F78ACB"),points.ToArray());
    }
   }
   for(int k=0;k<(preview?75:night?750:235);k++){
    double x=r.Next(1600),y=r.Next(410),sz=.22+r.NextDouble()*(night?1.05:.58);
    d.DrawEllipse(B(k%4==0?"BBFBFDFF":"72EBF4FF"),null,new Point(x,y),sz,sz);
   }
   if(index!=2&&index!=4){
    double radius=sunset?53:index==5?82:34;
    d.DrawEllipse(Halo(sunset?"FFE4A0":"A5ECFF",123),null,new Point(sx,sy),radius*4.4,radius*4.4);
    d.DrawEllipse(SkyGradient("FFFCEC",sunset?"FFCF91":"A3C7EA"),null,new Point(sx,sy),radius,radius);
    if(index==5)d.DrawEllipse(SkyGradient("3F2058","AD6186"),null,new Point(sx-5,sy-6),radius-1,radius-1);
   }
   for(int k=0;k<135;k++){
    double x=r.Next(1600),y=328+r.Next(233);
    d.DrawEllipse(Halo(sunset?"FFDDC7":c[2],(byte)r.Next(12,46)),null,new Point(x,y),40+r.Next(260),2+r.Next(13));
   }
   d.DrawRectangle(SkyGradient(c[2],c[4],c[6]),null,new Rect(0,566,1600,340));
   for(int layer=0;layer<5;layer++){
    var ridge=new List<Point>();double noise=0;double baseY=445+layer*34;
    for(int x=-5;x<=1606;x+=4){
     noise=noise*.94+(r.NextDouble()-.5)*10;
     double y=baseY+Math.Sin(x*.009+layer*2)*24+Math.Sin(x*.023+layer)*7+noise+73-100*Math.Abs(x-875)/875;
     if(index==3&&layer==0)y=Math.Min(y,310+Math.Abs(x-970)*.44+noise*.3);
     if(index==0)y=555+layer*4+Math.Sin(x*.009+layer)*6+noise*.4;
     if(index==4)y=420+layer*90+Math.Cos(x*.0035+layer)*135;
     if(layer==4&&index!=4)y=675+86*Math.Cos((x-824)*.0038)+noise*.32;
     if(layer>0&&layer<4&&index!=4)y=Math.Min(574,y);
     ridge.Add(new Point(x,y));
    }
    ridge.Add(new Point(1610,layer==4||index==4?910:578));ridge.Add(new Point(-5,layer==4||index==4?910:578));
    var shade=index==4?SkyGradient("EEF5FE",c[4],c[6],c[5]):SkyGradient(c[2+layer],layer==4?c[6]:c[3+layer]);
    if(layer==0&&index!=4)shade=SkyGradient(c[3],c[2]);
    Shape(d,shade,ridge.ToArray());
    if(layer==3){
     for(int j=0;j<(preview?80:930);j++){
      double x=r.Next(1600),y=578+r.Next(202),len=r.Next(1,26)*(y-492)/173;
      var light=Math.Abs(x-sx)<r.Next(26,150)?(sunset?"7AFFD6A9":"58DBF6FF"):"1BBBDFFF";
      d.DrawEllipse(B(light),null,new Point(x,y),len,.2+r.NextDouble()*.68);
     }
    }
    if(layer==4&&index!=4&&index!=0){
     var tree=B(c[6]);
     for(int k=0;k<(preview?210:1650);k++){
      int pos=r.Next(ridge.Count-2);var pt=ridge[pos];
      double size=(r.NextDouble()*.64+.36)*(15+123*Math.Pow(Math.Abs(800-pt.X)/800,3.4));
      Fir(d,pt.X,pt.Y+3,size,tree,r);
     }
    }
   }
   if(index==2)for(int k=0;k<(preview?90:880);k++){
    double x=r.Next(1600),y=r.Next(900),sz=.5+Math.Pow(r.NextDouble(),4)*5;
    d.DrawEllipse(Blend("18030D24","6BC5E2F5"),null,new Point(x,y),sz*.74,sz*1.23);
   }
   if(sunset)for(int k=0;k<9;k++){
    double x=307+r.Next(172),y=302+r.Next(78),sz=3+r.Next(8);
    Shape(d,B("9D312244"),new Point(x-sz,y-3),new Point(x,y),new Point(x+sz,y-5),new Point(x,y+2));
   }
   d.DrawRectangle(SkyGradient("36061028","00000000","00000000","25020A23"),null,new Rect(0,0,1600,900));
   d.Pop();
  }
  var b=new RenderTargetBitmap(width,(int)Math.Ceiling(width*.5625),96,96,PixelFormats.Pbgra32);b.Render(v);b.Freeze();return b;
 }
 Border atmosphere;ClockController live;bool paused;
 void SceneDetails(int i){
  if(live!=null){live.Remove();live=null;}
  if(atmosphere!=null){canvas.Children.Remove(atmosphere);atmosphere=null;}
  if(!p.FloatScene||!p.Motion||poster||!string.IsNullOrEmpty(p.Wallpaper))return;
  bool rain=i==10;
  double fieldW=p.Eco?Math.Min(510,w*.54):w,fieldH=p.Eco?Math.Min(135,h*.20):h;
  var specks=Area(fieldW,fieldH);var r=new Random(i+44);
  var glow=Halo(i==14||i==11?"FFD6AA":"CBF7FF",181);glow.Freeze();
  for(int k=0;k<(p.Eco?10:33);k++){
   double size=2+r.NextDouble()*5;
   At(specks,Box(null,glow,6),r.NextDouble()*fieldW,r.NextDouble()*fieldH,size,rain?size*4:size);
  }
  atmosphere=new Border{Child=specks,IsHitTestVisible=false,Width=fieldW,Height=fieldH,ClipToBounds=true};
  if(p.Eco){Canvas.SetLeft(atmosphere,(w-fieldW)*.52);Canvas.SetTop(atmosphere,h*.60);}
  canvas.Children.Insert(0,atmosphere);var shift=new TranslateTransform();specks.RenderTransform=shift;
  var a=new DoubleAnimation(rain?-60:14,rain?60:-32,TimeSpan.FromSeconds(rain?5:18)){AutoReverse=!rain,RepeatBehavior=RepeatBehavior.Forever};
  Timeline.SetDesiredFrameRate(a,p.Eco?4:14);
  var timer=a.CreateClock();live=timer.Controller;paused=false;
  shift.ApplyAnimationClock(TranslateTransform.YProperty,timer);
 }
 void LiveTick(bool covered){
  if(live==null)return;bool stop=covered||(p.Adaptive&&ac==0);
  if(stop==paused)return;paused=stop;if(stop)live.Pause();else live.Resume();
 }
}
