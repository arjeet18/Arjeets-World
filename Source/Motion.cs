using System.Collections.Generic;
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
partial class World {
 // Windows owns all thumbnail pixels. Only the destination rectangles animate.
 [DllImport("gdi32.dll")]static extern IntPtr CreatePolygonRgn([In]Vertex[] points,int count,int mode);
 [DllImport("user32.dll")]static extern int SetWindowRgn(IntPtr id,IntPtr region,bool repaint);
 [DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int SetStyle(IntPtr id,int prop,int val);
 [StructLayout(LayoutKind.Sequential)]struct Vertex{public int x,y;public Vertex(int x,int y){this.x=x;this.y=y;}}
 Action stopFlow;
 static double Smooth(double x){x=Clamp(x,0,1);return x*x*(3-2*x);}
 readonly Dictionary<Win,FRect> dockRects=new Dictionary<Win,FRect>();
 void Minimize(Win a,Item cell,bool reverse=false){
  Action fallback=()=>{if(reverse)SwitchTo(a,false);else ShowWindowAsync(a.id,6);};
  if(!p.Motion||poster||stopFlow!=null||SystemParameters.HighContrast){fallback();return;}
  FRect bounds;
  if(!(reverse?dockRects.TryGetValue(a,out bounds):GetWindowRect(a.id,out bounds))||bounds.b-bounds.t<Px(115)||bounds.r-bounds.l<Px(175)||bounds.l<-Px(18)||bounds.t<-Px(18)||bounds.r>Px(w+18)||bounds.b>Px(h+18)){fallback();return;}
  if(!reverse)dockRects[a]=bounds;
  var center=cell.cell.PointToScreen(new Point(cell.cell.ActualWidth*.5,cell.cell.ActualHeight*.5));
  int left=Math.Min(bounds.l,(int)center.X-Px(unit)),top=bounds.t;
  int right=Math.Max(bounds.r,(int)center.X+Px(unit)),bottom=Math.Max(bounds.b,(int)center.Y+Px(unit));
  int cx=(int)center.X-left,cy=(int)center.Y-top;
  int count=Math.Max(16,Math.Min(42,(bounds.b-top)/19));
  var strips=new IntPtr[count];
  var timer=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(15)};
  var host=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,ShowActivated=false,ShowInTaskbar=false,Topmost=true,IsHitTestVisible=false,Background=B("101522"),Width=(right-left)/scale,Height=(bottom-top)/scale,Top=top/scale,Left=left/scale};
  stopFlow=delegate{
   timer.Stop();stopFlow=null;
   foreach(var strip in strips)if(strip!=IntPtr.Zero)DwmUnregisterThumbnail(strip);
   host.Close();
  };
  bool started=false;
  try{
   var id=new WindowInteropHelper(host).EnsureHandle();
   SetStyle(id,-20,GetWindowLong(id,-20)|0x080000a0);
   for(int i=0;i<count;i++)if(DwmRegisterThumbnail(id,a.id,out strips[i])!=0)throw new InvalidOperationException();
   IconSize source;if(DwmQueryThumbnailSourceSize(strips[0],out source)!=0||source.x<32||source.y<count)throw new InvalidOperationException();
   var edge=new Vertex[4*count];
   Action<double> pose=t=>{
    double shrink=Smooth((t-.14)/.88),narrow=Smooth(t/.66);
    double y1=(cy-Px(unit*.38))*shrink,y2=(bounds.b-top)*(1-narrow)+cy*narrow;
    if(y2-y1<count)y1=y2-count;
    for(int i=0;i<count;i++){
     double f=i/(double)count,s=(i+.5)/count;
     double bend=Smooth((t-.33*(1-s))/.52);
     double mid=(bounds.l*.5+bounds.r*.5-left)*(1-bend)+cx*bend;
     double half=(bounds.r-bounds.l)*.5*(1-bend)+Px(unit*.33)*bend;
     int x1=(int)(mid-half),x2=(int)(mid+half);
     int start=(int)(y1+(y2-y1)*f),end=(int)(y1+(y2-y1)*(i+1)/count);
     edge[2*i]=new Vertex(x1,start);edge[2*i+1]=new Vertex(x1,end);
     edge[edge.Length-1-i*2]=new Vertex(x2,start);edge[edge.Length-2-i*2]=new Vertex(x2,end);
     var arg=new Thumb{flags=15,opacity=255,visible=1,src=new FRect{l=0,r=source.x,t=i*source.y/count,b=(i+1)*source.y/count},dest=new FRect{l=x1,r=x2,t=start,b=end}};
     DwmUpdateThumbnailProperties(strips[i],ref arg);
    }
    IntPtr region=CreatePolygonRgn(edge,edge.Length,1);
    if(region!=IntPtr.Zero&&SetWindowRgn(id,region,true)==0)DeleteObject(region);
   };
   pose(reverse?1:0);host.Show();SetWindowPos(id,IntPtr.Zero,left,top,right-left,bottom-top,20);
   if(!reverse)ShowWindowAsync(a.id,6);started=true;
   var clock=Stopwatch.StartNew();double span=Clamp(ms*1.95,245,550);
   timer.Tick+=delegate{
    double t=clock.Elapsed.TotalMilliseconds/span;
    if(t>=1||closed){if(reverse&&!closed&&wins.Contains(a))SwitchTo(a,false);if(stopFlow!=null)stopFlow();return;}
    pose(reverse?1-t:t);
   };timer.Start();
  }catch{if(stopFlow!=null)stopFlow();if(!started||reverse)fallback();}
 }
}
