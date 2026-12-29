using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Path=System.IO.Path;
partial class World {
 class Match {
  public string name,path,type;
  public Action action;
  public Win win;
  public Match(string label,string group,string target,Action go){name=label;type=group;path=target;action=go;}
 }
 List<Match> catalogue=new List<Match>();bool loading;
 void Applications(){
  if(loading||catalogue.Count>0)return;
  loading=true;
  Task.Run(delegate{
   var installed=new List<Match>();
   try{
    dynamic sh=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
    dynamic apps=sh.NameSpace("shell:AppsFolder");
    if(apps!=null)foreach(dynamic entry in apps.Items()){
     try{
      string name=entry.Name,id=entry.Path;
      if(string.IsNullOrWhiteSpace(name)||string.IsNullOrWhiteSpace(id))continue;
      string address=File.Exists(id)?id:"app:"+id;
      if(!IsApp(address)&&!File.Exists(address))continue;
      installed.Add(new Match(name,"Application",address,()=>Launch(address)));
     }catch{}finally{Marshal.ReleaseComObject(entry);}
    }
    if(apps!=null)Marshal.ReleaseComObject(apps);Marshal.ReleaseComObject(sh);
   }catch{}
   if(!closed)Dispatcher.BeginInvoke(new Action(delegate{catalogue=installed;loading=false;if(refreshResults!=null)refreshResults();}));
  });
 }
 void Spotlight(bool gridMode){
  Dismiss();Index();Applications();
  var a=Float();fly=a;a.ShowActivated=true;a.SizeToContent=SizeToContent.Manual;
  a.Width=Math.Min(w-40,gridMode?802:725);a.Height=Math.Min(h-140,gridMode?516:414);
  a.Top=Math.Max(32,(h-a.Height)*.43);a.Left=(w-a.Width)/2;
  var root=new DockPanel();
  var shell=Box(root,Pane(true),23,14,12);Rim(shell);shell.VerticalAlignment=VerticalAlignment.Stretch;
  var header=new DockPanel{Margin=new Thickness(8,0,0,7)};DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
  var lens=Fluent("\uE721",19,Brushes.White);header.Children.Add(lens);
  var close=Btn("✕",Dismiss,B("1FFFFFFF"),Brushes.White,12,10,6);DockPanel.SetDock(close,Dock.Right);header.Children.Add(close);
  var input=new Grid{Margin=new Thickness(13,0,7,0)};
  var hint=T(gridMode?"Find an application":"Search apps, files and windows",20,B("94FFFFFF"));input.Children.Add(hint);
  var field=Field("");field.Background=Brushes.Transparent;field.FontSize=20;field.Margin=new Thickness(0);field.Padding=new Thickness(0,6,0,6);field.Foreground=Brushes.White;field.CaretBrush=Brushes.White;
  input.Children.Add(field);header.Children.Add(input);
  var rule=new Border{Background=B("22FFFFFF"),Height=1,Margin=new Thickness(3,0,3,7)};DockPanel.SetDock(rule,Dock.Top);root.Children.Add(rule);
  var foot=T(gridMode?"Applications     ·     Enter to open     ·     Esc to dismiss":"↑ ↓   Select         Enter   Open         Esc   Close",11.5,B("B7DDE7FA"));
  foot.Margin=new Thickness(8,7,0,1);DockPanel.SetDock(foot,Dock.Bottom);root.Children.Add(foot);
  var results=new DockPanel();
  var detail=new StackPanel{Width=a.Width*.36,VerticalAlignment=VerticalAlignment.Center};
  if(!gridMode){
   var border=new Border{Child=detail,BorderBrush=B("20FFFFFF"),BorderThickness=new Thickness(1,0,0,0),Padding=new Thickness(13,0,0,0)};
   DockPanel.SetDock(border,Dock.Right);results.Children.Add(border);
  }
  int cols=gridMode?Math.Max(3,(int)(a.Width/115)):1;
  var list=new System.Windows.Controls.Primitives.UniformGrid{Columns=cols,VerticalAlignment=VerticalAlignment.Top};
  var scroll=new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};results.Children.Add(scroll);root.Children.Add(results);
  var rows=new List<Match>();int selected=-1;
  Action choose=delegate{if(selected>=0&&selected<rows.Count)Run(rows[selected].action);};
  Action<int> select=i=>{
   if(i<0||i>=rows.Count)return;
   if(selected>=0&&selected<list.Children.Count)((Border)list.Children[selected]).Background=Brushes.Transparent;
   selected=i;var card=(Border)list.Children[i];card.Background=B("67416DAA");card.BringIntoView();
   if(gridMode)return;
   var row=rows[i];detail.Children.Clear();detail.Children.Add(IconView(row.path,row.win,76,row.name));
   var title=T(row.name,18,Brushes.White);title.TextTrimming=TextTrimming.CharacterEllipsis;title.TextAlignment=TextAlignment.Center;title.Margin=new Thickness(0,14,0,1);detail.Children.Add(title);
   var type=T(row.type,12,B("BADCEDFF"));type.HorizontalAlignment=HorizontalAlignment.Center;type.Margin=new Thickness(0,0,0,22);detail.Children.Add(type);
   detail.Children.Add(Btn(row.type=="Calculation"?"Copy result":"Open    ↵",choose,B("32BFD8FF"),Brushes.White,14));
   if(row.type=="Application")detail.Children.Add(Btn("Pin to dock",()=>Run(()=>Pin(row.path)),B("1ABFD8FF"),Brushes.White,14));
  };
  Action populate=delegate{
   if(fly!=a)return;
   string q=field.Text.Trim();hint.Visibility=field.Text.Length==0?Visibility.Visible:Visibility.Hidden;
   list.Children.Clear();rows.Clear();selected=-1;detail.Children.Clear();
   Func<string,bool> match=s=>s.IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0;
   var programs=catalogue.Concat(files.Where(x=>x.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)).Select(x=>new Match(Path.GetFileNameWithoutExtension(x),"Application",x,()=>Launch(x))))
    .Where(v=>match(v.name)).GroupBy(v=>v.name,StringComparer.CurrentCultureIgnoreCase).Select(group=>group.First()).OrderBy(v=>!v.name.StartsWith(q,StringComparison.CurrentCultureIgnoreCase)).ThenBy(v=>v.name).ToList();
   if(gridMode)rows.AddRange(programs);
   else{
    var result=Calc(q);if(result!="")rows.Add(new Match("= "+result,"Calculation","",()=>{try{Clipboard.SetText(result);}catch{}}));
    if(q!=""&&Valid(q))rows.Add(new Match(q,"Open location",q,()=>Launch(q)));
    if(q!="")rows.AddRange(programs.Take(14));
    foreach(var window in wins.Where(v=>match(v.label)||match(v.name)).Take(7))rows.Add(new Match(privateView?window.name:window.label,"Open window",window.path,()=>SwitchTo(window,false)){win=window});
    string own=System.Reflection.Assembly.GetExecutingAssembly().Location;
    var commands=new[]{new Match("Studio","Desktop settings",own,()=>Studio()),new Match("Applications","Launcher",own,()=>Panel(6)),new Match("Control Centre","Controls",own,()=>Panel(1)),new Match("Downloads","Folder",Downloads(),()=>Launch(Downloads())),new Match("Calendar and notes","Today",own,()=>Panel(2))};
    rows.AddRange(commands.Where(v=>match(v.name)));
    if(q=="")rows.AddRange(programs.Take(8));
    else if(!privateView)foreach(var f in files.Where(x=>match(Path.GetFileName(x))&&!x.EndsWith(".lnk")).Take(16))rows.Add(new Match(Path.GetFileName(f),"File or folder",f,()=>Launch(f)));
    if(q!="")rows.Add(new Match("Search the web for “"+q+"”","Open Google in browser",Executable("edge"),()=>Launch("https://www.google.com/search?q="+Uri.EscapeDataString(q))));
   }
   if(rows.Count==0){var t=T(loading||indexing?"Loading apps…":"No matches",14,Brushes.White);list.Children.Add(t);return;}
   for(int i=0;i<rows.Count;i++){
    int j=i;var row=rows[i];var block=new DockPanel();var image=IconView(row.path,row.win,gridMode?49:25,row.name);
    if(gridMode)DockPanel.SetDock(image,Dock.Top);block.Children.Add(image);
    var title=T(row.name,gridMode?12:13,Brushes.White);title.TextTrimming=TextTrimming.CharacterEllipsis;title.TextAlignment=gridMode?TextAlignment.Center:TextAlignment.Left;title.Margin=gridMode?new Thickness(0,7,0,0):new Thickness(10,0,1,0);block.Children.Add(title);
    var cell=Box(block,Brushes.Transparent,11,8,gridMode?12:7);cell.Margin=new Thickness(1);cell.Cursor=Cursors.Hand;cell.ToolTip=row.name;
    cell.MouseLeftButtonUp+=delegate{select(j);choose();};cell.MouseMove+=delegate{if(selected!=j)select(j);};
    list.Children.Add(cell);
   }
   select(0);scroll.ScrollToTop();
  };
  refreshResults=populate;field.TextChanged+=delegate{populate();};
  a.PreviewKeyDown+=(o,e)=>{
   if(e.Key==System.Windows.Input.Key.Escape)Dismiss();
   else if(e.Key==System.Windows.Input.Key.Enter)choose();
   else if(e.Key==System.Windows.Input.Key.Up)select(selected-cols);
   else if(e.Key==System.Windows.Input.Key.Down)select(selected+cols);
   else if(gridMode&&field.Text==""&&e.Key==System.Windows.Input.Key.Right)select(selected+1);
   else if(gridMode&&field.Text==""&&e.Key==System.Windows.Input.Key.Left)select(selected-1);
   else return;e.Handled=true;
  };
  a.Closed+=delegate{if(fly==a)fly=null;if(refreshResults==populate)refreshResults=null;};
  a.Deactivated+=delegate{if(fly==a)Dispatcher.BeginInvoke(new Action(()=>{if(fly==a&&!a.IsActive)Dismiss();}));};
  a.Content=shell;populate();a.Show();a.Activate();field.Focus();Fade(shell);
  if(p.Motion){var lift=new ScaleTransform(.975,.975);shell.RenderTransformOrigin=new Point(.5,.5);shell.RenderTransform=lift;Ease(lift,ScaleTransform.ScaleXProperty,1);Ease(lift,ScaleTransform.ScaleYProperty,1);}
 }
}
