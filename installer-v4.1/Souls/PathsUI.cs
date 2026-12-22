using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Shape=System.Windows.Shapes.Path;
using P=System.IO.Path;
namespace Souls {
 internal partial class MainWin {
  static string Label(Target t){
   switch(t.Kind){case "prism":return "Prism Launcher";case "tl":return "TLauncher";case "official":return "Minecraft Launcher";case "multi":return "MultiMC";case "sk":return "SKlauncher 3";case "sk4":return "SKlauncher 4";case "manual":return "Pasta dedicada";case "instance":return "Outro launcher";default:return t.Title.Split('·')[0].Trim();}
  }
  UIElement Mark(Target t){
   string c="#9AC3D8",g="M1,4 H8 L10,6 H20 V18 H1 Z",second="";
   switch(t.Kind){
    case "prism":c="#5BDAD2";g="M10,0 L20,6 10,12 0,6 Z M0,7 L9,13 V23 L0,17 Z";second="M11,13 L20,7 V17 L11,23 Z";break;
    case "tl":c="#70C8FF";g="M0,2 H12 V6 H8 V20 H4 V6 H0 Z M13,7 H16 V16 H21 V20 H13 Z";break;
    case "official":c="#8BD36E";g="M10,0 L20,5 10,10 0,5 Z M0,6 L10,11 20,6 V10 L10,15 0,10 Z";second="M0,11 L10,16 20,11 V17 L10,22 0,17 Z";break;
    case "multi":c="#EBB672";g="M1,4 L6,1 11,4 6,7 Z M1,5 L5.5,8 V13 L1,10 Z M7,8 L11,5 V10 L7,13 Z M11,11 L16,8 21,11 16,14 Z M11,12 L15,15 V20 L11,17 Z M17,15 L21,12 V17 L17,20 Z";break;
    case "sk":case "sk4":c="#C5ACFA";g="M4,0 H19 L16,5 H7 L5,8 H18 L20,11 15,20 H0 L3,15 H12 L14,12 H2 L0,9 Z";break;
   }
   var icon=new Grid{Width=22,Height=23,VerticalAlignment=VerticalAlignment.Center};
   icon.Children.Add(new Shape{Data=Geometry.Parse(g),Fill=Ink(c)});
   if(second!="")icon.Children.Add(new Shape{Data=Geometry.Parse(second),Fill=Ink(t.Kind=="prism"?"#A795FE":"#C49F6C")});
   return icon;
  }
  static bool Eq(string a,string b){return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
  void Populate(Target pick){
   building=true;options.Items.Clear();
   var visible=targets.Where(x=>x==pick||!String.IsNullOrEmpty(x.Path)||!targets.Any(y=>y.Kind==x.Kind&&!String.IsNullOrEmpty(y.Path))).ToList();
   var order=new[]{"prism","tl","official","multi","sk","sk4","instance","manual"};
   visible=visible.OrderBy(t=>{int i=Array.IndexOf(order,t.Kind);return i<0?6:i;}).ToList();
   if(pick==null || !visible.Contains(pick))pick=visible.FirstOrDefault(t=>!String.IsNullOrEmpty(t.Path)&&Install.IsPack(t.Path))??visible.FirstOrDefault(t=>!String.IsNullOrEmpty(t.Path))??visible.First();
   int found=visible.Where(t=>!String.IsNullOrEmpty(t.Path)||!String.IsNullOrEmpty(t.Executable)).Select(t=>t.Kind).Distinct().Count();
   Txt("Found").Text=found==1?"1 detectado":found+" detectados";
   foreach(var t in visible){
    var box=new DockPanel{Height=38,LastChildFill=true};
    var mark=Mark(t);DockPanel.SetDock(mark,Dock.Left);box.Children.Add(mark);
    bool have=!String.IsNullOrWhiteSpace(t.Path);
    var dot=new System.Windows.Shapes.Ellipse{Width=6,Height=6,Margin=new Thickness(6,0,3,0),Fill=Ink(have?"#70E5BC":"#496079")};
    DockPanel.SetDock(dot,Dock.Right);box.Children.Add(dot);
    var info=new StackPanel{Margin=new Thickness(13,0,0,0),VerticalAlignment=VerticalAlignment.Center};
    string line=have?(Install.IsPack(t.Path)?"Atualizar":"Novo perfil")+"  ·  "+(t.Mode=="prism"||t.Mode=="multi"?P.GetFileName(P.GetDirectoryName(t.Path)):P.GetFileName(t.Path)):(t.Mode=="instance"?"Escolher instância":"Escolher pasta");
    info.Children.Add(new TextBlock{Text=Label(t),Foreground=Ink("#EBF6FF"),FontWeight=FontWeights.SemiBold,FontSize=14});
    info.Children.Add(new TextBlock{Text=line,Foreground=Ink("#A9C4D5"),FontSize=11.5});
    box.Children.Add(info);
    var li=new ListBoxItem{Tag=t,Content=box,ToolTip=Launchers.Describe(t)};
    options.Items.Add(li);if(t==pick)options.SelectedItem=li;
   }
   building=false;options.ScrollIntoView(options.SelectedItem);Select(pick);
  }
  void Adopt(Target t){targets.RemoveAll(x=>x.Kind==t.Kind&&Eq(x.Path,t.Path));targets.Insert(0,t);Populate(t);}
  void StylePresets(){
   int mode=level<0?hw.Level:level;
   for(int i=0;i<5;i++){
    bool b=level==i-1;
    presets[i].Background=Ink(b?"#153745":"#101F30");presets[i].Foreground=Ink(b?"#8DF4FC":"#B8CEDC");presets[i].BorderBrush=Ink(b?"#4F9AA6":"#25394D");
   }
   string vfx=mode==0?"VFX mínimos":mode==3?"VFX completos":"VFX leves";
   string memory=current!=null&&(current.Mode=="instance"||current.Mode=="tl"&&IsNative(current))?"RAM pelo launcher":(hw.Ram/1024.0).ToString("0.#")+" GB para o jogo";
   Txt("PresetInfo").Text=!explicitLevel&&IsHere()?"Mantém seus ajustes atuais. Escolha um perfil para alterar gráficos e memória.":(level<0?"Recomendado: "+Tuning.Names[mode]+"   ·   ":"")+memory+"   ·   "+Tuning.Chunks[mode]+" chunks   ·   "+vfx;
   Txt("Hardware").Text=(hw.Memory>0?hw.Memory+" GB   ·   ":"")+hw.Threads+" threads   ·   "+hw.Gpu;Txt("Hardware").ToolTip=Txt("Hardware").Text;
  }
  static bool IsNative(Target t){try{return !String.IsNullOrEmpty(t.Path)&&TL.IsNative(t.Path);}catch{return false;}}
  void Select(Target t){
   current=t;level=-1;explicitLevel=false;ready=false;
   string folder=t.Path;bool has=IsHere();
   Txt("Heading").Text=Label(t);Txt("Heading").ToolTip=t.Title;
   Txt("Hint").Text=t.Mode=="tl"?"Escolha a pasta versions ou um perfil do TL MODS com NeoForge 21.1.268. Os mods ficam dentro da versão escolhida.":
    t.Mode=="manual"?"Pasta isolada para o jogo. Configure esse mesmo diretório no launcher que você usa.":
    t.Mode=="instance"?"Selecione a pasta do jogo de uma instância já criada com Minecraft 1.21.1 e NeoForge 21.1.268.":
    t.Mode=="official"||t.Mode=="sk"?"Perfil separado do Minecraft padrão. Feche o jogo e o launcher antes de instalar.":
    "Escolha a pasta do launcher, a pasta instances ou uma instância compatível. Seus mundos e controles serão mantidos.";
   var loc=Get<Grid>("Locations");loc.Children.Clear();loc.RowDefinitions.Clear();loc.ColumnDefinitions.Clear();
   loc.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(92)});
   loc.ColumnDefinitions.Add(new ColumnDefinition());loc.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(32)});
   Route("Aplicativo",t.Executable,"Procurar launcher (.exe)…");
   Route("Launcher",t.LauncherRoot,"Escolher pasta do launcher");
   Route("Jogo",folder,"Definir pasta do jogo");
   Route("Mods",t.Mods,"Aguardando pasta do jogo");
   Route("Versões",t.Versions,"Gerenciadas pelo launcher");
   string info="";string v="";
   if(has)try{v=File.ReadAllText(Store.Under(folder,".abyssal/version.txt")).Trim();}catch{}
   if(!String.IsNullOrEmpty(folder))try{
    var drive=new DriveInfo(P.GetPathRoot(folder));info=(drive.AvailableFreeSpace/1073741824.0).ToString("0.0")+" GB livres em "+drive.Name.TrimEnd('\\')+"    ·    ";
   }catch{}
   ready=has&&v==latest.version;
   Txt("Title").Text=ready?"Versão "+v+" instalada":has?"Atualização disponível":"Preparar instalação";
   Status(0,info+(String.IsNullOrEmpty(java)?"Java 21 será baixado":"Java 21 detectado")+"    ·    "+(String.IsNullOrEmpty(folder)?"Selecione uma pasta":has?"Backup automático":"Pacote de "+(latest.files.Sum(e=>e.size)/1073741824.0).ToString("0.00")+" GB"));
   StylePresets();Enable(!busy&&!checking);
   Btn("Start").Content=String.IsNullOrEmpty(folder)?"Escolher pasta…":ready?"Verificar instalação":has?"Atualizar":"Instalar";
   if(!preview&&has)CheckLog(t);
  }
  async void CheckLog(Target t){
   string status=await System.Threading.Tasks.Task.Run(()=>Install.Diagnose(t));
   if(!busy&&current==t&&status!="")Status(0,status);
  }
  void Route(string label,string path,string fallback){
   var loc=Get<Grid>("Locations");int row=loc.RowDefinitions.Count;loc.RowDefinitions.Add(new RowDefinition());
   bool has=!String.IsNullOrEmpty(path);bool app=label=="Aplicativo";
   string shown=has?(path.StartsWith("shell:",StringComparison.OrdinalIgnoreCase)?"Minecraft Launcher  ·  Microsoft Store":path):fallback;
   var key=new TextBlock{Text=label,Foreground=Ink("#90ABBF"),FontWeight=FontWeights.SemiBold,FontSize=12};
   Grid.SetRow(key,row);loc.Children.Add(key);
   var v=new TextBlock{Text=shown,ToolTip=shown,Foreground=Ink(has?"#D9E7F1":"#7DA8B8"),FontSize=12.5,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
   Grid.SetRow(v,row);Grid.SetColumn(v,1);loc.Children.Add(v);
   string full=path;
   var icon=new Button{Content=app?"\uE70F":"\uE8B7",Style=(Style)grid.Resources["Icon"],Width=27,Height=23,Padding=new Thickness(0),FontSize=12,ToolTip=app?"Escolher outro aplicativo":Directory.Exists(path)?"Abrir esta pasta":"Selecionar pasta de instalação"};
   icon.Click+=delegate{try{if(app)ChooseProgram();else if(Directory.Exists(full))OpenDir(full);else ChooseFolder();}catch(Exception ex){Error(ex);}};
   Grid.SetColumn(icon,2);Grid.SetRow(icon,row);loc.Children.Add(icon);
  }
 }
}
