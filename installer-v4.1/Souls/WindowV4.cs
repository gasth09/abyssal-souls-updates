using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using P=System.IO.Path;
namespace Souls {
 internal partial class MainWin:Window {
  Grid grid;Runes runes;ListBox options;Target current;
  List<Target> targets=new List<Target>();
  Index latest=Store.Signed(Store.Asset("release.as"));
  Hardware hw=new Hardware{Level=1,Ram=4096};
  string channel=Store.DefaultChannel,java="";
  bool busy,checking,preview,building,explicitLevel,ready;
  int level=-1;
  Install active;
  List<Button> presets=new List<Button>();
  T Get<T>(string id) where T:class {return (T)grid.FindName(id);}
  Button Btn(string id){return Get<Button>(id);}
  TextBlock Txt(string id){return Get<TextBlock>(id);}
  static Brush Ink(string c){var b=(SolidColorBrush)new BrushConverter().ConvertFromString(c);b.Freeze();return b;}
  static BitmapImage Pic(string name){
   var img=new BitmapImage();img.BeginInit();img.StreamSource=new MemoryStream(Store.Asset(name));img.CacheOption=BitmapCacheOption.OnLoad;img.EndInit();img.Freeze();return img;
  }
  void On(string id,Action action){Btn(id).Click+=delegate{try{action();}catch(Exception ex){Error(ex);}};}
  void Error(Exception e){MessageBox.Show(this,e.Message,"Abyssal Souls",MessageBoxButton.OK,MessageBoxImage.Warning);}
  void Visit(string link){Process.Start(new ProcessStartInfo(link){UseShellExecute=true});}
  public MainWin(bool test){
   preview=test; Title="Abyssal Souls  ·  Instalador V4.1";WindowStartupLocation=WindowStartupLocation.CenterScreen;ResizeMode=ResizeMode.CanMinimize;WindowStyle=WindowStyle.None;Background=Ink("#08121D");
   double scale=Math.Min(1,Math.Min((SystemParameters.WorkArea.Height-12)/738.0,(SystemParameters.WorkArea.Width-12)/1000.0));
   Width=1000*scale;Height=738*scale;
   grid=(Grid)XamlReader.Parse(Store.Text("View.xaml"));Content=new Viewbox{Child=grid,Stretch=Stretch.Uniform};
   Get<Image>("Banner").Source=Pic("banner.png");Get<Image>("Veil").Source=Pic("veil.png");
   runes=new Runes(Pic("glyphs.png"));Get<Grid>("Backdrop").Children.Add(runes);
   Get<Border>("Grip").MouseLeftButtonDown+=delegate{if(Mouse.LeftButton==MouseButtonState.Pressed)DragMove();};
   grid.PreviewMouseMove+=delegate(object sender,MouseEventArgs e){runes.MouseAt=e.GetPosition(grid);};
   grid.PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){runes.Burst(e.GetPosition(grid));};
   var clock=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(50)};
   clock.Tick+=delegate{if(IsActive&&WindowState!=WindowState.Minimized&&runes.Enabled&&!busy)runes.InvalidateVisual();};
   var ping=new DispatcherTimer{Interval=TimeSpan.FromSeconds(60)};
   ping.Tick+=delegate{if(!busy&&WindowState!=WindowState.Minimized)Ping();};
   Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e){if(busy){e.Cancel=true;Cancel();}};
   Closed+=delegate{clock.Stop();ping.Stop();};
   KeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Escape){if(busy)Cancel();else if(Get<Grid>("Finish").IsVisible)Back();else Close();}};
   On("Close",Close);On("Minimize",()=>WindowState=WindowState.Minimized);
   On("Motion",delegate{runes.Enabled=!runes.Enabled;Btn("Motion").Opacity=runes.Enabled?1:.4;runes.InvalidateVisual();});
   On("News",()=>Visit("https://github.com/gasth09/abyssal-souls-updates/releases/latest"));On("Discord",()=>Visit("https://discord.gg/K4xE6zTZ24"));
   options=Get<ListBox>("Options");
   options.SelectionChanged+=delegate{if(!building&&options.SelectedItem!=null)Select((Target)((ListBoxItem)options.SelectedItem).Tag);};
   On("Browse",ChooseFolder);On("BrowseExe",ChooseProgram);On("Refresh",delegate{Scan();Ping();});
   On("Repair",()=>Start(1));On("Start",delegate{if(busy)Cancel();else Start(0);});
   On("More",Menu);On("Again",Back);On("Done",Close);On("Play",()=>Play(false));On("Join",()=>Play(true));
   var group=Get<System.Windows.Controls.Primitives.UniformGrid>("Presets");
   for(int i=-1;i<4;i++){
    int n=i;var b=new Button{Content=i<0?"Automático":Tuning.Names[i],Padding=new Thickness(3,1,3,1),Margin=new Thickness(0,0,6,0)};
    b.Click+=delegate{level=n;explicitLevel=true;StylePresets();Btn("Start").Content=IsHere()?"Aplicar e verificar":"Instalar";};
    group.Children.Add(b);presets.Add(b);
   }
   VersionLine();Enable(false);
   if(!preview){clock.Start();ping.Start();Loaded+=delegate{Scan();Ping();};}
  }
  void VersionLine(){Txt("Ver").Text="V"+latest.version+"    ·    "+latest.files.Count(x=>x.path.StartsWith("mods/"))+" mods";}
  bool IsHere(){return current!=null&&!String.IsNullOrWhiteSpace(current.Path)&&Install.IsPack(current.Path);}
  void Enable(bool value){
   Get<Grid>("Inputs").IsEnabled=value;Btn("Repair").IsEnabled=value&&IsHere();Btn("More").IsEnabled=value&&current!=null;
   Btn("Refresh").IsEnabled=value;Btn("Start").IsEnabled=value||busy;
  }
  void Status(int n,string text){
   Txt("Status").Text=text;Txt("Status").ToolTip=text;Get<Border>("Bar").Width=Math.Max(0,Math.Min(100,n))*9.44;
  }
  async void Scan(){
   if(busy||checking)return;
   checking=true;Enable(false);var before=current;
   Txt("Title").Text="Detectando launchers…";Status(0,"Conferindo Java, memória e pastas do jogo");
   Txt("Check").Text="Buscando atualizações…";
   try{
    var feed=Task.Run(()=>{try{
     string address=Store.StartupChannel(Store.App,P.Combine(Store.Local,"AbyssalSouls","canal-v2.txt"));
     if(String.IsNullOrEmpty(address))address=Store.DefaultChannel;
     var index=Store.Channel(address);if(new Version(index.version)<new Version(latest.version))return false;
     latest=index;channel=address;return true;
    }catch{return false;}});
    targets=await Task.Run(()=>{hw=Hardware.Read();java=Store.FindJava();return Store.Detect();});
    bool live=await feed;Txt("Check").Text=live?"Catálogo atualizado":"Catálogo local assinado";
    VersionLine();Populate(before==null?null:targets.FirstOrDefault(t=>t.Kind==before.Kind&&Eq(t.Path,before.Path)));
   }catch(Exception e){Txt("Check").Text="Falha na detecção";Status(0,e.Message);Error(e);}
   finally{checking=false;Enable(true);}
  }
  async void Ping(){
   var n=await Task.Run(()=>StatusPing.Fetch());
   Txt("Server").Text=n!=""?"Online    ·    "+n:"Servidor sem resposta";
   Txt("Server").ToolTip="abyssalsouls.minecrafthost.com.br";
   Get<System.Windows.Shapes.Ellipse>("Dot").Fill=Ink(n!=""?"#6CFFB4":"#F3AC72");
  }
 }
}
