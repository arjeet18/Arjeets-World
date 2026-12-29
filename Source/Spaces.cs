using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using Path=System.IO.Path;

public class SavedSpace{
 public string Name;
 public List<SavedPart> Parts=new List<SavedPart>();
}
public class SavedPart{
 public string Key;
 public long Window;
 public int Process,Count;
 public bool Zoom;
 public double X,Y,Width,Height;
}
partial class World{
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
 SavedPart CapturePart(Win a,Rect work){
  FRect r;
  if(a==null||IsIconic(a.id)||!GetWindowRect(a.id,out r)||r.r<=r.l||r.b<=r.t)return null;
  return new SavedPart{Key=a.key,Window=a.id.ToInt64(),Process=a.pid,Count=wins.Count(b=>b.key==a.key),Zoom=IsZoomed(a.id),
   X=(r.l/scale-work.Left)/work.Width,Y=(r.t/scale-work.Top)/work.Height,
   Width=(r.r-r.l)/scale/work.Width,Height=(r.b-r.t)/scale/work.Height};
 }
 static Rect FitPart(SavedPart part,Rect work){
  double width=Math.Min(work.Width,Math.Max(160,part.Width*work.Width)),height=Math.Min(work.Height,Math.Max(100,part.Height*work.Height));
  return new Rect(work.Left+Math.Max(0,Math.Min(work.Width-width,part.X*work.Width)),
   work.Top+Math.Max(0,Math.Min(work.Height-height,part.Y*work.Height)),width,height);
 }
 Win MatchPart(SavedPart part){
  var found=wins.Where(x=>x.key==part.Key).ToList();
  var exact=found.Find(x=>x.pid==part.Process&&x.id.ToInt64()==part.Window);
  return exact??(part.Count==1&&found.Count==1?found[0]:null);
 }
 async Task<bool> PlacePart(Win target,SavedPart part){
  if(target==null||!wins.Contains(target))return false;
  if(poster&&!IsTestWindow(target))return true;
  if(part.Zoom)return ShowWindowAsync(target.id,3);
  ShowWindowAsync(target.id,9);await Task.Delay(110);
  if(closed||!wins.Contains(target))return false;
  var r=FitPart(part,SystemParameters.WorkArea);
  return SetWindowPos(target.id,IntPtr.Zero,Px(r.X),Px(r.Y),Px(r.Width),Px(r.Height),0x4014);
 }
 async void RestoreSpace(SavedSpace space){
  Dismiss();int restored=0;
  if(!poster)Scan(true);
  var used=new HashSet<Win>();
  foreach(var part in space.Parts){
   var target=MatchPart(part);
   if(target!=null&&used.Add(target)&&await PlacePart(target,part))restored++;
  }
  Notice(space.Name+"   ·   "+restored+" of "+space.Parts.Count+" placed");
 }
 void Modes(){ShowSpaces(null);}
 void ShowSpaces(string editing){
  Dismiss();OpenBar(-1);EndPeek();if(!poster)Scan(true);
  double width=Math.Min(w-64,596),height=Math.Min(h-122,488);
  var root=Area(width,height);
  var box=Box(root,Pane(true),26);Rim(box);
  At(root,Label(editing==null?"Modes & Spaces":"Save "+editing,23,White,true),24,18);
  At(root,Glyph("\uE713",16,()=>Run(()=>Studio(9)),"World 7.0 settings",White,Dim,31),width-97,17);
  At(root,Glyph("\uE711",13,Dismiss,"Close",White,Dim,31),width-56,17);
  if(editing==null){
   double span=(width-38)/3;
   string[] names={studying?"End Study":"Study",cinema?"End Cinema":"Cinema",privateView?"Leave Privacy":"Privacy"};
   string[] hints={studying?"Restore layout":"25 min  ·  Notes","Hide desktop UI","Hide personal info"};
   string[] icons={"\uE8F1","\uE714","\uE72E"};
   Action[] actions={Study,()=>{cinema=!cinema;Update();},()=>SetPrivacy(!privateView)};
   for(int i=0;i<3;i++){
    int index=i;bool on=new[]{studying,cinema,privateView}[index];
    var cell=Area(span-10,110);
    At(cell,Fluent(icons[i],23,White),16,13);
    At(cell,Label(names[i],16,White,true),16,46,span-30);
    At(cell,Label(hints[i],12,B("EDF2FF")),16,72,span-30);
    var tile=Tap(cell,()=>Run(actions[index]),hints[i],Blend(new[]{"5B529D","325984","286A63"}[i],"182035",60),18);
    if(on){tile.BorderBrush=White;tile.BorderThickness=new Thickness(1);}
    At(root,tile,22+span*i,64,span-9,110);
   }
   At(root,Label("Saved layouts",16,White,true),24,199);
   At(root,Label("Only open windows you choose will move.",12,Muted),24,222,width-41);
   int row=0;
   foreach(string name in new[]{"Study","Create","Chill"}){
    var match=p.Spaces.Find(x=>x.Name==name);
    double y=253+55*row++;
    At(root,Box(null,Dim,13),22,y,width-44,49);
    At(root,Label(name,14,White,true),39,y+13);
    At(root,Label(match==null?"Empty":match.Parts.Count+" windows",12,Muted),135,y+15);
    if(match!=null)At(root,Btn("Restore",()=>RestoreSpace(match),B("435698"),White,13,11,5),width-224,y+6,94);
    At(root,Btn(match==null?"Choose":"Edit",()=>ShowSpaces(name),Dim,White,13,9,5),width-123,y+6,90);
   }
   At(root,Label("Ctrl + Alt + J   Modes      ·      Ctrl + Alt + ↓   Return home",12,Lilac),24,439,width-34);
  }else{
   At(root,Label("Select visible windows. Minimized windows are skipped.",13,Muted),24,64,width-42);
   var list=new StackPanel();var chosen=new HashSet<Win>();
   var existing=p.Spaces.Find(x=>x.Name==editing);
   foreach(var app in wins.Where(v=>!IsIconic(v.id))){
    if(existing!=null&&existing.Parts.Any(v=>MatchPart(v)==app))chosen.Add(app);
    list.Children.Add(Switch(privateView?app.name:app.label,chosen.Contains(app),v=>{if(v)chosen.Add(app);else chosen.Remove(app);}));
   }
   if(list.Children.Count==0)list.Children.Add(Label("Open an app to save its position.",14,Lilac));
   At(root,new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},24,102,width-46,300);
   At(root,Btn("Back",Modes,Dim,White),21,421);
   if(existing!=null)At(root,Btn("Forget",()=>{p.Spaces.Remove(existing);Save();Modes();},Dim,White),113,421);
   At(root,Btn("Save layout",()=>{
    var parts=chosen.Where(x=>wins.Contains(x)).Select(x=>CapturePart(x,SystemParameters.WorkArea)).Where(x=>x!=null).ToList();
    if(parts.Count==0){Notice("Choose a visible window");return;}
    p.Spaces.RemoveAll(x=>x.Name==editing);p.Spaces.Add(new SavedSpace{Name=editing,Parts=parts});Save();Modes();
   },Lilac,B("201A37")),width-171,421,146);
  }
  UIElement content=box;
  if(height<480){root.Height=476;box.Width=width;content=new Viewbox{Child=box,Stretch=Stretch.Uniform};}
  var window=PopupPane(content,width,height,(w-width)*.5,(h-height)*.46,false);
  var frame=window.Content as Border;if(frame!=null){frame.Padding=new Thickness(0);frame.BorderThickness=new Thickness(0);frame.Background=Brushes.Transparent;}
 }
 void SetPrivacy(bool value){
  Dismiss();EndPeek();privateView=value;TimePrivacy();
  if(value){
   if(studying){active=false;FinishSession();}
   if(browser!=null)browser.Hide();
   alert="Privacy enabled";until=DateTime.UtcNow.AddSeconds(3);latest=pendingFile=caughtFile=null;latest="";
  }else if(browser!=null&&!browser.IsVisible)browser.Show();
  Draw();Update();
 }
 Window studyNotes;TextBox studyText;SavedPart beforeStudy;Win studyApp;
 int sessionVersion;
 void FinishSession(){
  quietLayout=false;
  if(!studying)return;
  studying=false;sessionVersion++;
  if(studyText!=null){p.Memo=studyText.Text;studyText=null;Save();}
  if(studyNotes!=null){var old=studyNotes;studyNotes=null;old.Close();}
  
  var oldPart=beforeStudy;var app=studyApp;beforeStudy=null;studyApp=null;
  if(oldPart!=null&&app!=null&&wins.Contains(app)){
   if(oldPart.Zoom)ShowWindowAsync(app.id,3);
   else{
    var r=FitPart(oldPart,SystemParameters.WorkArea);
    ShowWindowAsync(app.id,9);SetWindowPos(app.id,IntPtr.Zero,Px(r.X),Px(r.Y),Px(r.Width),Px(r.Height),0x4014);
   }
  }
 }
 static bool IsBrowser(Win app){
  return new[]{"msedge","firefox","chrome","brave","opera","vivaldi","arc"}.Contains((Path.GetFileNameWithoutExtension(app.path??"")??"").ToLowerInvariant());
 }
 async void Study(){
  if(studying){active=false;FinishSession();Draw();Update();return;}
  if(privateView){Modes();return;}
  cinema=false;studying=true;int version=++sessionVersion;
  if(!poster){
   Scan(true);studyApp=wins.Where(x=>IsBrowser(x)&&!IsIconic(x.id)).OrderByDescending(v=>v.id==prior).FirstOrDefault();
   if(studyApp!=null)beforeStudy=CapturePart(studyApp,SystemParameters.WorkArea);
   else{
    var original=wins.Select(x=>x.id).ToList();
    try{Process.Start("msedge.exe","--new-window about:blank");}catch{}
    for(int i=0;i<16&&studyApp==null;i++){
     await Task.Delay(200);if(version!=sessionVersion||closed)return;
     Scan(true);studyApp=wins.Find(v=>IsBrowser(v)&&!original.Contains(v.id));
    }
   }
   if(studyApp!=null)SnapTo(studyApp,0);
   else Notice("Open a browser to work beside Notes");
   var rect=Section(SystemParameters.WorkArea,1);
   var note=new Window{Title="Study notes",Left=rect.X+4,Top=rect.Y+4,Width=rect.Width-8,Height=rect.Height-8,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.CanResizeWithGrip,AllowsTransparency=true,Background=Brushes.Transparent};
   var stack=new DockPanel();var panel=Box(stack,Pane(true),20,18,20);Rim(panel);note.Content=panel;
   var head=new DockPanel{Margin=new Thickness(0,2,0,15)};
   var end=Btn("End Study",Study,Dim,White,13);DockPanel.SetDock(end,Dock.Right);head.Children.Add(end);
   head.Children.Add(Label("Study notes",19,White,true));DockPanel.SetDock(head,Dock.Top);stack.Children.Add(head);
   var entry=Field(p.Memo);entry.TextWrapping=TextWrapping.Wrap;entry.AcceptsReturn=true;entry.Foreground=entry.CaretBrush=White;entry.Background=Dim;entry.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;entry.VerticalContentAlignment=VerticalAlignment.Top;
   stack.Children.Add(entry);studyText=entry;studyNotes=note;
   note.Closed+=delegate{if(studyNotes==note){studyNotes=null;active=false;FinishSession();Update();}};
   note.Show();entry.Focus();
  }
  length=seconds=1500;active=true;due=DateTime.UtcNow.AddSeconds(seconds);Draw();Update();
 }
}
