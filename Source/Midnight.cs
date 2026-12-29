using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
// Original layered curves. Run with build.ps1 -RenderArt to regenerate the embedded scene.
class Midnight {
 static Color C(string s){return (Color)ColorConverter.ConvertFromString("#"+s);}
 [STAThread]static void Main(){
  int w=2560,h=1440;var rect=new Rect(0,0,w,h);
  var visual=new DrawingVisual();
  using(var dc=visual.RenderOpen()){
   Action<double,double,double,string> glow=(x,y,r,c)=>{
    var color=C(c);var fade=color;fade.A=0;
    var b=new RadialGradientBrush(color,fade){Center=new Point(x,y),GradientOrigin=new Point(x,y),RadiusX=r,RadiusY=r};
    dc.DrawRectangle(b,null,rect);
   };
   dc.DrawRectangle(new SolidColorBrush(C("0B1426")),null,rect);glow(1,.94,.56,"334e7e");glow(.77,.12,.5,"152343");
   var curves=new []{
    new double[]{1.01,-.09,1,.43,.752,.44,.792,1.2},
    new double[]{.748,-.1,.954,.45,.477,.30,.430,1.24},
    new double[]{.507,-.12,.771,.39,.063,.41,.129,1.20},
    new double[]{.258,-.08,.452,.43,-.08,.54,-.133,1.2},
    new double[]{.048,-.10,.222,.33,-.103,.45,-.20,.91}};
   for(int i=0;i<5;i++){
    var p=curves[i];var edge=new StreamGeometry();
    using(var ctx=edge.Open()){
     ctx.BeginFigure(new Point(p[0]*w,p[1]*h),true,true);
     ctx.BezierTo(new Point(w*p[2],h*p[3]),new Point(w*p[4],h*p[5]),new Point(w*p[6],h*p[7]),true,true);
     ctx.LineTo(new Point(-w,h*2),true,true);ctx.LineTo(new Point(-w,-h),true,true);
    }
    edge.Freeze();
    for(int k=60;k>=1;k--){
     dc.PushTransform(new TranslateTransform(k*4,0));dc.DrawGeometry(new SolidColorBrush(Color.FromArgb((byte)(14*Math.Pow(1-k/61.0,1.2)),3,6,22)),null,edge);dc.Pop();
    }
    dc.PushClip(edge);
    dc.DrawRectangle(new LinearGradientBrush(C("141829"),C("080D1D"),new Point(.15,.03),new Point(.83,1)),null,rect);
    glow(new[]{.92,.73,.53,.282,.12}[i],new[]{.54,.33,.29,.42,.35}[i],.45,new[]{"4f6494","465e91","7797d4","4c6295","384765"}[i]);
    glow(.12,.98,.48,"304675");glow(.45,.02,.27,"0b1225");
    var line=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(0,h),MappingMode=BrushMappingMode.Absolute};
    int n=0;foreach(var col in new[]{"38405d","b5d9ff","c1dfff","7f91d1","1c2744"})line.GradientStops.Add(new GradientStop(C(col),n++/4.0));
    for(int k=16;k>0;k--)dc.DrawGeometry(null,new Pen(new SolidColorBrush(C("068BB1FF")),k*2.6),edge);
    dc.DrawGeometry(null,new Pen(line,5.6),edge);dc.Pop();
   }
   var veil=new LinearGradientBrush(C("48050817"),C("44040A1B"),90);veil.GradientStops.Add(new GradientStop(C("00020D19"),.35));dc.DrawRectangle(veil,null,rect);
  }
  var frame=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);frame.Render(visual);
  var encoder=new JpegBitmapEncoder{QualityLevel=97};encoder.Frames.Add(BitmapFrame.Create(frame));using(var output=File.Create(@"..\Scenes\4.jpg"))encoder.Save(output);
 }
}
