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
partial class World{
 void AddShelf(IEnumerable<string> paths){
  foreach(var path in paths){
   if(!File.Exists(path)&&!Directory.Exists(path))continue;
   p.Shelf.RemoveAll(x=>string.Equals(x,path,StringComparison.OrdinalIgnoreCase));p.Shelf.Insert(0,path);
  }
  p.Shelf=p.Shelf.Take(30).ToList();Save();
 }
 void SelectShelf(){
  var dialog=new Microsoft.Win32.OpenFileDialog{Multiselect=true,Title="Add files to the shelf"};
  choosing=true;try{if(dialog.ShowDialog(isle)==true){AddShelf(dialog.FileNames);OpenBar(3);}}finally{choosing=false;}
 }
 async void ShelfImage(Image image,string file){
  await slots.WaitAsync();
  try{var src=await Task.Run(()=>ShellIcon(file,true)??ShellIcon(file));if(!closed&&tab==3)image.Source=src;}catch{}finally{slots.Release();}
 }
 void ShelfPage(Canvas body){
  var drop=Inside(Card(body,0,0,161,187,Blend("2D354E","1A2134"),SelectShelf,"Select files"));
  At(drop,Fluent("\uE898",31,B("B1C9FF")),64,29);
  At(drop,Label("Drop files here",15,White,true),26,72);
  At(drop,Label("or click to browse",12,Muted),33,96);
  At(drop,Label(p.Shelf.Count+" / 30 saved",12,Lilac,true),42,143);
  var rail=At(body,new ScrollViewer{HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled},170,0,462,187);
  var row=Row();rail.Content=row;
  rail.PreviewMouseWheel+=(o,e)=>{rail.ScrollToHorizontalOffset(rail.HorizontalOffset-Math.Sign(e.Delta)*153);e.Handled=true;};
  if(p.Shelf.Count==0){
   var c=Area(450,187);row.Children.Add(c);
   At(c,Label("Your file shelf",19,White,true),24,44);
   At(c,Label("Open a saved file or drag it into another app.\nRemoving a card keeps your original file.",13,Muted),24,80,414,66);
  }
  foreach(var item in p.Shelf){
   string path=item;var c=Area(145,187);var tile=Box(c,B("202129"),16);tile.Margin=new Thickness(0,0,9,0);row.Children.Add(tile);
   var picture=At(c,new Image{Stretch=Stretch.Uniform},15,30,115,83);ShelfImage(picture,path);
   var caption=At(c,Label(Path.GetFileName(path),12,White,true),10,120,125,37);caption.TextAlignment=TextAlignment.Center;caption.TextWrapping=TextWrapping.Wrap;
   string info="Unavailable";try{info=Directory.Exists(path)?"Folder":Math.Ceiling(new FileInfo(path).Length/1024.0)+" KB";}catch{}
   At(c,Label(info,11,Muted),10,161,125).TextAlignment=TextAlignment.Center;
   var hit=At(c,Box(null,Brushes.Transparent,12),0,29,145,158);hit.Cursor=Cursors.Hand;hit.ToolTip=path;
   bool armed=false;Point origin=new Point();
   hit.MouseLeftButtonDown+=(o,e)=>{armed=true;origin=e.GetPosition(hit);};
   hit.MouseMove+=(o,e)=>{
    if(armed&&e.LeftButton==MouseButtonState.Pressed&&(e.GetPosition(hit)-origin).Length>6){
     armed=false;choosing=true;try{DragDrop.DoDragDrop(hit,new DataObject(DataFormats.FileDrop,new string[]{path}),DragDropEffects.Copy);}finally{choosing=false;}
    }
   };
   hit.MouseLeftButtonUp+=delegate{if(armed){armed=false;if(File.Exists(path)||Directory.Exists(path))Launch(path);else caption.Text="File unavailable";}};
   At(c,Glyph("\uE711",10,()=>{p.Shelf.Remove(path);Save();BuildIsland(false);},"Remove from shelf",Muted,Dim,21),116,7);
  }
 }
 [DllImport("user32.dll")]static extern bool AddClipboardFormatListener(IntPtr hwnd);
 [DllImport("user32.dll")]static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
 [DllImport("user32.dll")]static extern uint GetClipboardSequenceNumber();
 class ClipItem{public string content,kind;public BitmapSource image;public bool pin;}
 List<ClipItem> clips=new List<ClipItem>();bool collect;uint ignore;string filter="All";Action repaintClips;
 static string Classify(string s){
  if(System.Text.RegularExpressions.Regex.IsMatch(s,@"^#[0-9a-fA-F]{6}$"))return "Colors";
  if(s.StartsWith("https://",StringComparison.OrdinalIgnoreCase)||s.StartsWith("http://",StringComparison.OrdinalIgnoreCase))return "Links";
  if(s.Contains("=>")||s.Contains("();")||s.Contains("</")||s.Contains("{")||s.StartsWith("def ")||s.StartsWith("import "))return "Code";return "Text";
 }
 void CaptureClip(){
  if(privateView)return;
  if(!collect||closed||poster||GetClipboardSequenceNumber()==ignore)return;
  try{
   var data=Clipboard.GetDataObject();if(data==null)return;
   if(new[]{"ExcludeClipboardContentFromMonitorProcessing","CanIncludeInClipboardHistory","CanUploadToCloudClipboard","ClipboardViewerIgnore","Password","KeePassXC"}.Any(k=>data.GetDataPresent(k)))return;
   ClipItem item=new ClipItem();
   if(Clipboard.ContainsImage()){
    var image=Clipboard.GetImage();if(image==null||image.PixelWidth*(long)image.PixelHeight>3000000)return;
    image.Freeze();item.image=image;item.kind="Images";
   }else if(Clipboard.ContainsText()){
    string s=Clipboard.GetText();if(string.IsNullOrWhiteSpace(s)||s.Length>30000||clips.Any(v=>v.content==s))return;
    if(System.Text.RegularExpressions.Regex.IsMatch(s,@"(?i)(password|secret|authorization:|api[_ -]?key|bearer |private key|^\d{4,8}$|^[a-z0-9+=/_\-]{28,}$)"))return;
    item.content=s;item.kind=Classify(s);
   }else return;
   if(item.image!=null&&clips.Count(v=>v.image!=null)>=5){
    var discard=clips.LastOrDefault(v=>v.image!=null&&!v.pin);if(discard==null)return;clips.Remove(discard);
   }
   if(clips.Count>=30){var discard=clips.LastOrDefault(v=>!v.pin);if(discard==null)return;clips.Remove(discard);}
   clips.Insert(0,item);if(expanded&&tab==4&&repaintClips!=null)repaintClips();
  }catch{}
 }
 void ClipboardPage(Canvas c){
  if(!collect){
   var intro=Inside(Card(c,0,0,632,187,Blend("212330","15161E")));
   At(intro,Fluent("\uE77F",41,Lilac),36,67);
   At(intro,Label("Clipboard history is off",19,White,true),109,24);
   At(intro,Label("Keep up to 30 new copies in memory until you turn it off or exit.\nText and images may contain private data. Avoid copying passwords.",13,Muted),110,60,507,53);
   At(intro,Btn("Enable for this session",()=>{if(!poster&&AddClipboardFormatListener(handle)){collect=true;BuildIsland(false);}else Notice("Clipboard unavailable");},White,Brushes.Black,12,14,7),105,121);return;
  }
  var field=At(c,Field(""),0,0,134,34);field.Foreground=field.CaretBrush=White;field.Background=Dim;field.FontSize=12;field.Padding=new Thickness(6,4,5,4);field.ToolTip="Search history";
  var hint=At(c,Label("Search",12,Muted),12,8);hint.IsHitTestVisible=false;
  double x=139;
  foreach(string label in new[]{"All","Pinned","Text","Links","Images","Colors","Code"}){
   double width=label.Length*6.2+16;var cap=Label(label,11,filter==label?Brushes.Black:White);cap.TextAlignment=TextAlignment.Center;
   At(c,Tap(cap,()=>{filter=label;BuildIsland(false);},label,filter==label?White:Dim,13),x,4,width,26);x+=width+3;
  }
  At(c,Glyph("\uE74D",13,()=>{clips.Clear();repaintClips();},"Clear all"),571,3);
  At(c,Glyph("\uE7E8",13,()=>{RemoveClipboardFormatListener(handle);collect=false;clips.Clear();repaintClips=null;BuildIsland(false);},"Turn off and clear"),602,3);
  var rail=At(c,new ScrollViewer{HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled},0,41,632,146);
  rail.PreviewMouseWheel+=(o,e)=>{rail.ScrollToHorizontalOffset(rail.HorizontalOffset-Math.Sign(e.Delta)*160);e.Handled=true;};
  repaintClips=delegate{
   var row=Row();rail.Content=row;hint.Visibility=field.Text==""?Visibility.Visible:Visibility.Hidden;
   foreach(var v in clips.Where(a=>(filter=="All"||filter==a.kind||filter=="Pinned"&&a.pin)&&((a.content??a.kind).IndexOf(field.Text,StringComparison.OrdinalIgnoreCase)>=0)).OrderByDescending(a=>a.pin)){
    var card=Area(152,146);var border=Box(card,B("20212A"),14);border.Margin=new Thickness(0,0,8,0);row.Children.Add(border);
    At(card,Label(v.kind,11,Muted,true),11,10);
    At(card,Glyph("\uE718",12,()=>{v.pin=!v.pin;repaintClips();},"Pin or unpin",v.pin?Amber:Muted,null,23),96,6);
    At(card,Glyph("\uE711",11,()=>{clips.Remove(v);repaintClips();},"Remove",Muted,null,23),121,6);
    FrameworkElement preview;
    if(v.image!=null)preview=new Image{Source=v.image,Stretch=Stretch.Uniform};
    else if(v.kind=="Colors")preview=Box(Label("  "+v.content,13,White,true),B(v.content.Substring(1)),10);
    else{var t=Label(v.content,12);t.TextWrapping=TextWrapping.Wrap;preview=t;}
    preview.Height=94;At(card,Tap(preview,()=>{try{if(v.image!=null)Clipboard.SetImage(v.image);else Clipboard.SetText(v.content);ignore=GetClipboardSequenceNumber();OpenBar(-1);Notice("Copied");}catch{Notice("Clipboard busy");}},"Copy"),10,35,132,97);
   }
   if(row.Children.Count==0)row.Children.Add(Label("    No matching copies",14,Muted));
  };field.TextChanged+=delegate{repaintClips();};repaintClips();
 }
 void QuickPage(Canvas c){
  var left=Inside(Card(c,0,0,304,187));
  string[] titles={"Wi-Fi","Bluetooth","Display","Battery","Audio","Screenshot"};
  Badge[] icons={Badge.Wifi,Badge.Bluetooth,Badge.Display,Badge.Battery,Badge.Audio,Badge.Camera};
  string[] urls={"network-wifi","bluetooth","display","powersleep","sound",""};
  for(int i=0;i<6;i++){
   int j=i;
   var tile=ControlButton(icons[j],titles[j],j==5?"Capture a selection":"Open "+titles[j]+" settings",
    ()=>{OpenBar(-1);if(j==5)Chord(91,16,83);else Sys("ms-settings:"+urls[j]);},true);
   At(left,tile,10+145*(i%2),11+57*(i/2),139,51);
  }
  var right=Inside(Card(c,312,0,320,187));
  At(right,ControlIcon(Badge.Volume,23),15,10);
  At(right,Label("Volume",13,White,true),46,12);
  var slider=At(right,Level("Volume",poster?60:Math.Max(vol,0),true),14,37,292);
  var percent=At(right,Label(Math.Round(slider.Value)+"%",12,Muted,true),224,13,45);
  percent.TextAlignment=TextAlignment.Right;
  slider.ValueChanged+=delegate{percent.Text=Math.Round(slider.Value)+"%";SetControlVolume(slider.Value);};
  var mute=ControlButton(Badge.Mute,"Mute","Mute or unmute audio",()=>Key(173),true);
  mute.Content=ControlIcon(Badge.Mute,23);mute.Padding=new Thickness(0);mute.Background=Brushes.Transparent;
  At(right,mute,275,6,31,31);
  At(right,ControlButton(Badge.Sun,"Brightness and controls","Open Control Centre",()=>{OpenBar(-1);Panel(1);},true,false,true),11,69,296,50);
  At(right,ControlButton(Badge.Windows,"Switch windows","Open the window switcher",()=>{OpenBar(-1);Panel(3);},true,false,true),11,125,296,50);
 }
}
