using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Threading.Tasks;
using Windows.Media.Control;
using Path=System.IO.Path;
partial class World{
 Window PopupPane(UIElement child,double width,double height,double left,double top,bool light){
  Dismiss();
  var a=Float();fly=a;a.ShowActivated=true;a.SizeToContent=SizeToContent.Manual;
  a.Width=width;a.Height=height;a.Left=Clamp(left,6,w-width-6);a.Top=Clamp(top,TopHeight+5,h-height-6);
  var border=Box(child,Pane(!light),21,16,15);border.VerticalAlignment=VerticalAlignment.Stretch;Rim(border);a.Content=border;
  a.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Escape)Dismiss();};
  a.Closed+=delegate{if(fly==a)fly=null;};
  a.Deactivated+=delegate{if(fly==a)Dispatcher.BeginInvoke(new Action(()=>{if(fly==a&&!a.IsActive)Dismiss();}));};
  a.Show();a.Activate();Fade(border);return a;
 }
 static IEnumerable<FileSystemInfo> DownloadItems(){
  return new DirectoryInfo(Downloads()).EnumerateFileSystemInfos().Where(f=>(f.Attributes&(FileAttributes.Hidden|FileAttributes.System))==0);
 }
 async void AddCount(Grid root){
  try{
   int n=await Task.Run(()=>DownloadItems().Take(100).Count());
   if(n==0||closed)return;
   var t=T(n>=100?"99+":n.ToString(),9,Brushes.White);t.FontWeight=FontWeights.SemiBold;
   var badge=Box(t,B("F0445062"),10,4,1);badge.HorizontalAlignment=HorizontalAlignment.Right;badge.VerticalAlignment=VerticalAlignment.Top;
   badge.BorderBrush=B("8DFFFFFF");badge.BorderThickness=new Thickness(.7);root.Children.Add(badge);
  }catch{}
 }
 async void DownloadImage(Window a,Image image,string file){
  await slots.WaitAsync();
  try{
   if(fly!=a)return;
   var picture=await Task.Run(()=>ShellIcon(file,true)??ShellIcon(file));
   if(fly==a)image.Source=picture;
  }catch{}finally{slots.Release();}
 }
 async void DownloadsPanel(){
  double height=Math.Min(478,h-shelfHeight-85),width=Math.Min(w-28,440);
  var root=new DockPanel();
  var head=new DockPanel{Margin=new Thickness(7,0,0,11)};DockPanel.SetDock(head,Dock.Top);root.Children.Add(head);
  head.Children.Add(Fluent("\uE896",20,B("057DA8")));
  var more=Btn("Open folder   ↗",()=>Run(()=>Launch(Downloads())),B("14315E99"),B("234368"),12,11,7);DockPanel.SetDock(more,Dock.Right);head.Children.Add(more);
  var title=T("  Downloads",16,B("182036"));title.FontWeight=FontWeights.SemiBold;head.Children.Add(title);
  var content=new UniformGrid{Columns=4,VerticalAlignment=VerticalAlignment.Top};
  var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=content};root.Children.Add(scroll);
  var anchor=cells.Find(c=>c.utility==2);double x=w/2;
  if(anchor!=null&&dock.IsVisible)x=anchor.cell.PointToScreen(new Point(unit*.5,0)).X/scale;
  var a=PopupPane(root,width,height,x-width*.5,BaseY()-shelfHeight-height-22,true);
  try{
   var items=await Task.Run(()=>DownloadItems().OrderByDescending(f=>f.LastWriteTimeUtc).Take(80).ToArray());
   if(fly!=a)return;
   if(items.Length==0){scroll.Content=T("Your Downloads folder is empty.",14,B("344059"));return;}
   foreach(var file in items){
    var stack=new StackPanel();var image=new Image{Width=68,Height=47,Stretch=Stretch.Uniform};
    RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);stack.Children.Add(image);
    var name=T(file.Name,11,B("1A2743"));name.Margin=new Thickness(0,5,0,0);name.TextTrimming=TextTrimming.CharacterEllipsis;name.TextWrapping=TextWrapping.Wrap;name.TextAlignment=TextAlignment.Center;name.Height=30;stack.Children.Add(name);
    var tile=Box(stack,Brushes.Transparent,10,5,6);tile.Cursor=Cursors.Hand;tile.ToolTip=file.Name;
    tile.MouseEnter+=delegate{tile.Background=B("1937698F");};tile.MouseLeave+=delegate{tile.Background=Brushes.Transparent;};
    tile.MouseLeftButtonUp+=delegate{Run(()=>Launch(file.FullName));};content.Children.Add(tile);DownloadImage(a,image,file.FullName);
   }
  }catch{if(fly==a)scroll.Content=T("Open the folder to view your downloads.",14,B("344059"));}
 }
 static string DurationText(TimeSpan t){return ((int)t.TotalMinutes).ToString()+":"+t.Seconds.ToString("00");}
 static Task<TResult> MediaResult<TResult>(Windows.Foundation.IAsyncOperation<TResult> op){
  var result=new TaskCompletionSource<TResult>();
  op.Completed=(action,status)=>{try{result.TrySetResult(action.GetResults());}catch(Exception ex){result.TrySetException(ex);}};
  return result.Task;
 }
 void NowPlaying(){
  var root=new StackPanel();var head=new DockPanel();
  head.Children.Add(T("Now Playing",16,Brushes.White));
  var close=Btn("✕",Dismiss,B("19FFFFFF"),Brushes.White,12,10,5);close.HorizontalAlignment=HorizontalAlignment.Right;head.Children.Add(close);root.Children.Add(head);
  var art=Box(Fluent("\uE8D6",64,B("B8FFFFFF")),Blend("3B77AA","361660",45),18);art.Height=art.Width=Math.Min(177,h*.21);art.Margin=new Thickness(0,7,0,13);root.Children.Add(art);
  var buttons=Row();buttons.HorizontalAlignment=HorizontalAlignment.Right;
  foreach(var pair in new[]{new{icon="\uE892",key=177},new{icon="\uE768",key=179},new{icon="\uE893",key=176}}){
   var btn=TopItem(Fluent(pair.icon,16,Brushes.White),"Media controls",()=>Key((byte)pair.key));buttons.Children.Add(btn);
  }
  var line=new DockPanel();DockPanel.SetDock(buttons,Dock.Right);line.Children.Add(buttons);
  var title=T("No active session",15,Brushes.White);title.FontWeight=FontWeights.SemiBold;title.TextTrimming=TextTrimming.CharacterEllipsis;
  var artist=T("Play something in your music app",12,B("BAFFFFFF"));artist.TextTrimming=TextTrimming.CharacterEllipsis;
  var caption=new StackPanel();caption.Children.Add(title);caption.Children.Add(artist);line.Children.Add(caption);root.Children.Add(line);
  var progress=new ProgressBar{Height=4,Maximum=100,Foreground=Brushes.White,Background=B("33FFFFFF"),BorderThickness=new Thickness(0),Margin=new Thickness(2,16,2,4)};
  root.Children.Add(progress);var times=T("",11,B("BBFFFFFF"));root.Children.Add(times);
  var a=PopupPane(root,368,art.Height+193,w-388,TopHeight+8,false);
  string lastTrack=null;
  var watch=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};bool busy=false;
  Action sync=async delegate{
   if(busy||mgr==null)return;
   busy=true;
   try{
    var session=mgr.GetCurrentSession();if(session==null){title.Text="No active session";artist.Text="Play something in your music app";return;}
    var song=await MediaResult(session.TryGetMediaPropertiesAsync());
    if(fly!=a)return;
    title.Text=song.Title;artist.Text=song.Artist;
    var timeline=session.GetTimelineProperties();var duration=timeline.EndTime-timeline.StartTime;
    var elapsed=timeline.Position-timeline.StartTime;
    var play=session.GetPlaybackInfo().PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
    ((TextBlock)((Border)buttons.Children[1]).Child).Text=play?"\uE769":"\uE768";
    if(play)elapsed+=DateTimeOffset.UtcNow-timeline.LastUpdatedTime;
    if(duration.TotalSeconds>0&&elapsed>=TimeSpan.Zero&&elapsed<=duration){
     progress.Value=elapsed.TotalSeconds*100/duration.TotalSeconds;times.Text=DurationText(elapsed)+"   /   "+DurationText(duration);
    }
    if(song.Thumbnail!=null&&lastTrack!=song.Title+song.Artist){
     lastTrack=song.Title+song.Artist;
     using(var raw=await MediaResult(song.Thumbnail.OpenReadAsync()))using(var reader=new Windows.Storage.Streams.DataReader(raw.GetInputStreamAt(0))){
      if(raw.Size>12582912||raw.Size==0)return;
      var data=new byte[await MediaResult<uint>(reader.LoadAsync((uint)raw.Size))];reader.ReadBytes(data);
      using(var input=new MemoryStream(data)){
      var bmp=new BitmapImage();bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.DecodePixelWidth=320;bmp.StreamSource=input;bmp.EndInit();bmp.Freeze();
      if(fly==a){art.Child=null;art.Background=new ImageBrush(bmp){Stretch=Stretch.UniformToFill};}}
     }
    }
   }catch{}finally{busy=false;}
  };
  a.Closed+=delegate{watch.Stop();};watch.Tick+=delegate{sync();};watch.Start();sync();
 }
}
