using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
using Microsoft.Win32;
using P=System.IO.Path;
namespace Souls {
 internal partial class MainWin {
  static void OpenDir(string dir){
   if(!Directory.Exists(dir)) throw new IOException("A pasta ainda não existe.");
   System.Diagnostics.Process.Start("explorer.exe","\""+Store.Root(dir)+"\"");
  }
  string PickExe(){
   var f=new OpenFileDialog{Title="Escolha o launcher instalado",Filter="Launcher do Windows (*.exe)|*.exe",CheckFileExists=true};
   if(current!=null&&File.Exists(current.Executable))f.InitialDirectory=P.GetDirectoryName(current.Executable);
   return f.ShowDialog(this)==true?f.FileName:null;
  }
  void ChooseProgram(){
   var exe=PickExe();if(exe==null)return;
   string n=P.GetFileNameWithoutExtension(exe);
   if(n.IndexOf("installer",StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("setup",StringComparison.OrdinalIgnoreCase)>=0)throw new IOException("Escolha o programa que abre o Minecraft. Esse arquivo parece ser um instalador.");
   var target=Launchers.FromExe(current,exe);
   Adopt(target);
   if(String.IsNullOrEmpty(target.Path))ChooseFolder();
  }
  void ChooseFolder(){
   if(current==null)return;
   var w=new Window{Title=Label(current)+"  ·  Escolher pasta",Owner=this,Background=Ink("#0B1622"),WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,Width=Math.Min(680,SystemParameters.WorkArea.Width-20),Height=343};
   var box=new StackPanel{Margin=new Thickness(22,17,22,10)};
   w.Content=box;
   box.Children.Add(new TextBlock{Foreground=Ink("#ECF7FC"),FontSize=18,FontWeight=FontWeights.SemiBold,Text="Diretório de instalação"});
   box.Children.Add(new TextBlock{Text=Txt("Hint").Text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,7,0,13),Foreground=Ink("#B1C7D9")});
   var line=new DockPanel();
   var browse=new Button{Content="Procurar…",Margin=new Thickness(9,0,0,0),Style=(Style)grid.Resources[typeof(Button)]};
   DockPanel.SetDock(browse,Dock.Right);line.Children.Add(browse);
   var input=new TextBox{FontSize=13,Padding=new Thickness(7),Background=Ink("#15283A"),BorderBrush=Ink("#3B657B"),Foreground=Ink("#E6F7FF"),CaretBrush=Ink("#E6F7FF"),Text=current.Path??""};
   line.Children.Add(input);box.Children.Add(line);
   var hint=new TextBlock{Foreground=Ink("#8FDEDD"),TextWrapping=TextWrapping.Wrap,Height=84,Margin=new Thickness(0,12,0,6)};
   box.Children.Add(hint);
   var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
   var cancel=new Button{Content="Cancelar",IsCancel=true,Margin=new Thickness(0,0,10,0),Style=browse.Style};
   var ok=new Button{Content="Usar esta pasta",IsDefault=true,Background=Ink("#8FE9EC"),Foreground=Ink("#0D1B22"),Style=browse.Style};
   row.Children.Add(cancel);row.Children.Add(ok);box.Children.Add(row);
   Target resolved=null;
   Action update=delegate{
    try{
     var raw=Environment.ExpandEnvironmentVariables(input.Text.Trim().Trim('"'));
     if(String.IsNullOrEmpty(raw))throw new IOException("Cole o caminho completo ou clique em Procurar.");
     resolved=Launchers.Resolve(current,raw);
     if(resolved.Mode=="tl")TL.Existing(resolved.Path);
     hint.Text="Jogo    "+resolved.Path+"\nMods    "+resolved.Mods+"\nVersões    "+(String.IsNullOrEmpty(resolved.Versions)?"gerenciadas pelo launcher":resolved.Versions);
     hint.ToolTip=hint.Text;ok.IsEnabled=true;
    }catch(Exception ex){resolved=null;hint.Text=ex.Message;hint.ToolTip=ex.Message;ok.IsEnabled=false;}
   };
   var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(330)};
   timer.Tick+=delegate{timer.Stop();update();};
   input.TextChanged+=delegate{ok.IsEnabled=false;timer.Stop();timer.Start();};
   browse.Click+=delegate{
    using(var dialog=new System.Windows.Forms.FolderBrowserDialog{Description="Selecione a pasta do launcher, da instância ou dos mods",ShowNewFolderButton=true}){
     if(Directory.Exists(input.Text))dialog.SelectedPath=input.Text;
     if(dialog.ShowDialog()==System.Windows.Forms.DialogResult.OK)input.Text=dialog.SelectedPath;
    }
   };
   ok.Click+=delegate{update();if(resolved!=null)w.DialogResult=true;};
   w.Closed+=delegate{timer.Stop();};w.Loaded+=delegate{input.Focus();input.SelectAll();update();};
   if(w.ShowDialog()==true&&resolved!=null)Adopt(resolved);
  }
  void Menu(){
   var m=new ContextMenu{PlacementTarget=Btn("More"),Placement=System.Windows.Controls.Primitives.PlacementMode.Top};
   Action<string,bool,Action> add=delegate(string name,bool enabled,Action cb){
    var x=new MenuItem{Header=name,IsEnabled=enabled};x.Click+=delegate{try{cb();}catch(Exception e){Error(e);}};m.Items.Add(x);
   };
   add("Jogar agora",ready,()=>Play(false));
   add("Abrir pasta do jogo",Directory.Exists(current.Path),()=>OpenDir(current.Path));
   add("Abrir backups",Directory.Exists(P.Combine(current.Path??"",".abyssal","backup")),()=>OpenDir(P.Combine(current.Path,".abyssal","backup")));
   add("Verificar atualizações",true,Scan);m.Items.Add(new Separator());
   add("Remover arquivos do modpack…",ready,()=>Start(2));
   m.IsOpen=true;
  }
  void Cancel(){if(active!=null){active.Cancel=true;Btn("Start").IsEnabled=false;Status(0,"Cancelando e restaurando arquivos…");}}
  async void Start(int kind){
   if(busy||checking||current==null)return;
   if(String.IsNullOrEmpty(current.Path)){ChooseFolder();return;}
   var t=current;
   if(kind>0){
    string warning=kind==1?"Conferir o pacote, restaurar as configurações distribuídas e mover versões duplicadas dos mods para o backup? Seus mundos, controles e servidores serão mantidos.":"Mover os arquivos originais do pacote para o backup local? A instância, o Java, os mundos e as configurações modificadas serão mantidos.";
    if(MessageBox.Show(this,warning+"\n\n"+t.Path,"Abyssal Souls",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
   }
   bool tune=explicitLevel||!IsHere();busy=true;Enable(false);Btn("Start").Content="Cancelar";
   Txt("Title").Text=kind==1?"Verificando e corrigindo":kind==2?"Removendo o pacote":"Preparando o jogo";
   int chosen=level<0?hw.Level:level;
   var task=new Install{Java=java,Latest=latest,Channel=channel,Ram=tune?hw.Ram:0,Level=tune?chosen:-1,Duplicates=kind==1,ReuseRoots=targets.Where(x=>!String.IsNullOrWhiteSpace(x.Path)&&Install.IsPack(x.Path)).Select(x=>x.Path).ToArray()};
   active=task;
   task.Progress=delegate(int n,string s){Dispatcher.InvokeAsync(delegate{if(active==task&&!task.Cancel){Status(n,s);Txt("Title").Text=(kind==1?"Corrigindo":kind==2?"Removendo":"Instalando")+"    ·    "+n+"%";}});};
   try{
    await Task.Run(delegate{if(kind==2)task.Uninstall(t);else task.Run(t,kind==1);});
    if(kind!=2){java=task.Java;Launchers.Remember(t);}
    Populate(t);
    if(kind==2){Txt("Title").Text="Pacote retirado";Status(0,"Backup em "+task.Backup);}
    else{Status(100,"Todos os mods foram verificados.");Finish(t,task.Report+(task.Reused>0?task.Reused+" arquivos reaproveitados. ":""));}
   }catch(Exception ex){
    Txt("Title").Text=task.Cancel?"Instalação cancelada":"Instalação não concluída";Status(0,ex.Message);
    if(!task.Cancel)Error(ex);
   }finally{busy=false;active=null;Enable(true);if(Btn("Start").Content.ToString()=="Cancelar")Btn("Start").Content="Tentar novamente";}
  }
  void Finish(Target t,string notice){
   Get<Border>("Footer").Visibility=Visibility.Hidden;
   Get<Grid>("Finish").Visibility=Visibility.Visible;Get<Grid>("Inputs").Visibility=Visibility.Hidden;
   Txt("DoneInfo").Text="Abyssal Souls "+latest.version+"   ·   "+latest.files.Count(x=>x.path.StartsWith("mods/"))+" mods verificados\n"+notice;
   Txt("GameFolder").Text=t.Mods;Txt("GameFolder").ToolTip=Launchers.Describe(t);
   bool direct=t.Mode=="prism"||t.Mode=="multi";
   Btn("Play").Content=direct?"Jogar":"Abrir launcher";
   Btn("Join").Visibility=t.Mode=="prism"?Visibility.Visible:Visibility.Collapsed;
   Txt("PlayHint").Text=direct?"Sua instância está pronta no "+Label(t)+".":t.Mode=="tl"?"No TLauncher, atualize a lista e selecione “"+P.GetFileName(t.Path)+"”. Use Java 21.":t.Mode=="instance"?"Abra a instância correspondente no seu launcher com NeoForge 21.1.268.":t.Mode=="manual"?"Escolha NeoForge 21.1.268 e use esta pasta de jogo no launcher.":"Selecione o perfil “Abyssal Souls” no "+Label(t)+".";
  }
  void Back(){Get<Grid>("Finish").Visibility=Visibility.Collapsed;Get<Grid>("Inputs").Visibility=Visibility.Visible;Get<Border>("Footer").Visibility=Visibility.Visible;Select(current);}
  void Play(bool join){
   if(current.Mode=="tl")TL.Verify(current.Path);
   if(!Launchers.Open(current,join)){
    string exe=PickExe();if(exe==null)return;
    if(!Launchers.Open(current,exe,join))throw new IOException("Não foi possível abrir o launcher.");
   }
   WindowState=WindowState.Minimized;
  }
 }
}
