using System;
using System.Windows.Forms;
using System.Drawing;
using System.IO;

static class DockFixture {
 [STAThread] static void Main(string[] args) {
  Application.EnableVisualStyles();
  using(var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
  using(var first = new Sample(icon,1))
  using(var second = new Sample(icon,2))
  using(var expiry = new Timer{Interval=24000})
  using(var check = new Timer{Interval=200}) {
   expiry.Tick += delegate{Application.ExitThread();};
   check.Tick += delegate{
    if(args.Length==1 && File.Exists(args[0]))Application.ExitThread();
   };
   first.Show();second.Show();expiry.Start();check.Start();Application.Run();
  }
 }
 sealed class Sample:Form {
  protected override bool ShowWithoutActivation {get {return true;}}
  public Sample(Icon art,int n) {
   Icon=art;Text="Arjeet's World dock check "+n;
   ShowInTaskbar=true;
   StartPosition=FormStartPosition.Manual;
   SetBounds(32+(n-1)*280,65,270,94);
   var text=new Label{Text="Checking window "+n+" of 2",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter};
   Controls.Add(text);
  }
 }
}
