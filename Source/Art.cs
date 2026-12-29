using System;
using System.Threading.Tasks;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;
class Art {
 const int W=3200,H=2000;
 static double Sat(double v){return Math.Max(0,Math.Min(1,v));}
 static double Soft(double t){t=Sat(t);return t*t*(3-2*t);}
 static int Mix(int a,int b,double t){
  t=Sat(t);return ((int)((a>>16)*(1-t)+(b>>16)*t)<<16)|((int)((a>>8&255)*(1-t)+(b>>8&255)*t)<<8)|(int)((a&255)*(1-t)+(b&255)*t);
 }
 static int Channel(int n,double s,double add){return Math.Max(0,Math.Min(255,(int)((n&255)*s+add+.5)));}
 static int[] lit={0x151e39,0x29718a,0x4bb7ac,0xffea9c,0xffb634,0xff8132,0xf3502b,0x9b201a};
 static int[] shade={0x060819,0x0b364d,0x08737a,0xffc959,0xf88d13,0xea4715,0xd83016,0x630818};
 static double[] cuts={.447,.567,.662,.817,.964,1.102,1.244,2};
 static void Draw(int style){
  int[] pixels=new int[W*H];
  Parallel.For(0,H,j=>{
   double y=(j+.5)/H;
   var noise=new Random(887+j);
   double[] edge=new double[8];
   for(int k=0;k<8;k++){
    double yy=y+.06*k;
    edge[k]=cuts[k]-.46*(y-.05)+.020*Math.Sin(17*yy+.4*k+.65)+.006*Math.Sin(y*9.1+2*k);
   }
   for(int i=0;i<W;i++){
    double x=(i+.5)/W, lum=1, light=0;
    int c;
    if(style==5){
     int k=0;while(k<7&&x>edge[k])k++;
     double a=(edge[k]-x), b=k==0?.35:x-edge[k-1];
     c=Mix(lit[k],shade[k],.12+.74*y+.16*Math.Cos(4.3*x+4*y+k));
     lum=1-.35*Math.Exp(-a*63)-.095*Math.Exp(-a*13)+.055*Math.Exp(-b*68);
     light=8*Math.Exp(-b*550);
     if(k>0&&b<1.0/W)c=Mix(shade[k-1],c,b*W);
    }else if(style==6){
     double r=Math.Sqrt(Math.Pow((x-.56)*1.05,2)+Math.Pow((y-1.21)*.85,2));
     c=Mix(0x030514,0x142669,Math.Exp(-r*r*3.4));
     double arc=.62+.16*Math.Cos(5*x-1.4)-y-.41*x;
     c=Mix(c,0x376ff2,.5*Math.Exp(-Math.Abs(arc)*5)*x);
     c=Mix(c,0x669ffc,.85*Math.Exp(-r*r*12));
     c=Mix(c,0xadcaff,.42*Math.Exp(-r*r*27));
    }else{
     double t=y-.26*x+.06*Math.Cos(6*x-1.2);
     c=Mix(0xffc574,0xf15d32,Soft((t+.24)*1.4));
     c=Mix(c,0xd02753,Soft((t-.16)*1.95));
     c=Mix(c,0x852685,Soft((t-.45)*2.2));
     c=Mix(c,0x1a205e,Soft((t-.69)*2.7));
     double a=.28+.14*Math.Sin(5.1*x-2.1)+.32*x-y;
     lum=.89+.14*x+.10*Math.Cos(6*x-y)+(a>0?.055:-.10*Math.Exp(a*10));
     light=a>0?8:0;
    }
    light+=(noise.NextDouble()+noise.NextDouble()-1)*3.2;
    pixels[j*W+i]=unchecked((int)0xff000000)|(Channel(c>>16,lum,light)<<16)|(Channel(c>>8,lum,light)<<8)|Channel(c,lum,light);
   }
  });
  using(var bmp=new Bitmap(W,H,PixelFormat.Format32bppRgb)){
   var d=bmp.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,bmp.PixelFormat);
   Marshal.Copy(pixels,0,d.Scan0,pixels.Length);bmp.UnlockBits(d);
   var encoder=ImageCodecInfo.GetImageEncoders().First(a=>a.MimeType=="image/jpeg");
   using(var args=new EncoderParameters(1)){
    args.Param[0]=new EncoderParameter(Encoder.Quality,97L);
    bmp.Save(Path.Combine("Scenes",style+".jpg"),encoder,args);
   }
  }
 }
 static void Main(){for(int n=5;n<=7;n++)Draw(n);}
}
