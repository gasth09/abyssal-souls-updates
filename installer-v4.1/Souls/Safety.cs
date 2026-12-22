using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Management;
namespace Souls {
 public partial class Install {
  static readonly string[] Managers={"mods","versions","instances","saves","config","resourcepacks","libraries","assets",".tlauncher",".abyssal","shaderpacks"};
  static readonly StringComparison IC=StringComparison.OrdinalIgnoreCase;
  static void GuardGame(string folder){
   if(Managers.Contains(Path.GetFileName(folder),StringComparer.OrdinalIgnoreCase) || Directory.Exists(Path.Combine(folder,"world","serverconfig")) || File.Exists(Path.Combine(folder,"server.properties")) || File.Exists(Path.Combine(folder,"eula.txt")))
    throw new IOException("Escolha a pasta do jogo de um jogador.");
   bool open=false;
   try {
    using(var search=new ManagementObjectSearcher("SELECT CommandLine FROM Win32_Process WHERE Name='javaw.exe' OR Name='java.exe'"))
    using(var r=search.Get())foreach(ManagementObject p in r){
     string args=Convert.ToString(p["CommandLine"]).Replace('/','\\');
     if(args.IndexOf("--gameDir",IC)>=0 && args.IndexOf(folder,IC)>=0)open=true;
    }
   }catch{}
   if(open) throw new IOException("Feche o Minecraft dessa instância e tente de novo.");
  }
  void ResetRun(Target target){
   if(target==null||String.IsNullOrWhiteSpace(target.Path))throw new IOException("Escolha a pasta do jogo.");
   current=target;pending.Clear();Saved=Copied=Unchanged=Preserved=Downloaded=Reused=BaseRequests=0;BaseBytes=0;
   serial=0;removing=false;keepStage=false;Report="";
  }
  static bool PointsTo(Dictionary<string,object> p,string where){
   object v;
   return p.TryGetValue("gameDir",out v)&&v is string&&String.Equals(Store.Root((string)v),where,IC);
  }
  static bool KnownProfile(string file,string folder){
   if(!File.Exists(file))return false;
   var d=Store.Json().Deserialize<Dictionary<string,object>>(File.ReadAllText(file));
   object entries,profile;
   if(!d.TryGetValue("profiles",out entries)||!(entries is Dictionary<string,object>))return false;
   return ((Dictionary<string,object>)entries).TryGetValue("abyssal-souls-neo", out profile)&&profile is Dictionary<string,object>&&PointsTo((Dictionary<string,object>)profile,folder);
  }
  void WriteSetting(string rel,string content){
   string path=Store.Under(game,rel);pending.RemoveAll(c=>c.Dest.Equals(path,IC));
   Add(PutBytes(new UTF8Encoding(false).GetBytes(content)),game,rel,"jogo");
  }
  void Tune(string rel,Func<string,int,string> apply){
   var file=Store.Under(game,rel);var next=pending.Find(c=>c.Dest.Equals(file,IC));
   var input=next==null?file:next.Stage;
   if(File.Exists(input))WriteSetting(rel,apply(File.ReadAllText(input,new UTF8Encoding(false,true)),Level));
  }
  static HashSet<string> Ids(string jar){
   var ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   try{
    using(var zip=ZipFile.OpenRead(jar)){
     var entry=zip.GetEntry("META-INF/neoforge.mods.toml")??zip.GetEntry("META-INF/mods.toml");
     if(entry!=null&&entry.Length<=262144)using(var r=new StreamReader(entry.Open())){
      bool active=false;string line;
      while((line=r.ReadLine())!=null){
       if(line.TrimStart().StartsWith("["))active=line.Trim().StartsWith("[[mods]]");
       if(!active)continue;
       var m=Regex.Match(line,"^\\s*modId\\s*=\\s*['\"]([a-z0-9_]+)['\"]");
       if(m.Success)ids.Add(m.Groups[1].Value);
      }
     }
    }
   }catch(InvalidDataException){}catch(IOException){}
   return ids;
  }
  void DetectConflicts(Index selected,HashSet<string> list){
   string path=Store.Under(game,"mods");if(!Directory.Exists(path))return;
   var known=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   string managed=Store.Under(game,".abyssal/managed.json");
   if(File.Exists(managed)&&new FileInfo(managed).Length<16000000){
    try{
     foreach(var m in Store.Json().Deserialize<Item[]>(File.ReadAllText(managed))){
      if(m.path!=null && m.path.StartsWith("mods/",IC)&&Store.Allowed(m.path)&&!list.Contains(m.path)&&Store.Matches(Store.Under(game,m.path),m)) known.Add(m.path);
     }
    }catch(Exception){Report="O inventário local será refeito. ";}
   }
   foreach(var m in Built.files)if(m.path.StartsWith("mods/")&&!list.Contains(m.path)&&Store.Matches(Store.Under(game,m.path),m))known.Add(m.path);
   var hashes=new HashSet<string>(selected.files.Where(e=>e.path.StartsWith("mods/")).Select(e=>e.sha512));
   var extras=Directory.GetFiles(path,"*.jar").Select(x=>"mods/"+Path.GetFileName(x)).Where(x=>!list.Contains(x)).ToArray();
   var ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   if(extras.Length>0)foreach(var e in selected.files.Where(e=>e.path.StartsWith("mods/"))){
    var f=Store.Under(game,e.path);
    var staged=pending.Find(c=>c.Dest.Equals(f,IC));
    if(staged!=null)f=staged.Stage;
    if(File.Exists(f))ids.UnionWith(Ids(f));
   }
   int removed=0;
   foreach(var extra in extras){
    Check();
    string file=Store.Under(game,extra);
    bool managedOld=known.Contains(extra);
    bool duplicate=!managedOld&&(hashes.Contains(Store.HashFile(file))||ids.Overlaps(Ids(file)));
    if(managedOld||(Duplicates&&duplicate)){
     Add(null,game,extra,"jogo");removed++;
    }else if(duplicate)throw new IOException("Mod duplicado: "+Path.GetFileName(file)+". Use Corrigir para guardar a cópia extra no backup.");
   }
   if(removed>0)Report+=removed+" versões antigas ou duplicadas no backup. ";
  }
  void ValidateInstall(){
   if(!Bootstrap.Java21(Java))throw new IOException("O Java 21 não está disponível.");
   if(current.Mode=="tl")TL.Verify(game);
   if(current.Mode=="prism"||current.Mode=="multi"){
    string path=Store.Under(Path.GetDirectoryName(game),"mmc-pack.json");
    var mmc=Store.Json().Deserialize<Components>(File.ReadAllText(path));
    if(!mmc.components.Any(c=>c.uid=="net.neoforged"&&c.version=="21.1.268")) throw new IOException("A instância não está vinculada ao NeoForge.");
   }
   if((current.Mode=="official"||current.Mode=="manual"||current.Mode=="sk") && !KnownProfile(current.Profile,game))
    throw new IOException("A pasta do perfil e a pasta dos mods estão diferentes.");
   foreach(var m in Selected.files.Where(e=>e.path.StartsWith("mods/")||e.path.StartsWith("config/ftbquests/quests/"))){
    Check();if(!Store.Matches(Store.Under(game,m.path),m))throw new IOException("Falha na conferência final de "+m.path);
   }
  }
  public void Uninstall(Target target){
   ResetRun(target);game=Store.Root(target.Path);GuardGame(game);
   if(!IsPack(game)||!File.Exists(Store.Under(game,".abyssal/managed.json")))throw new IOException("Escolha um perfil instalado pelo Abyssal Souls.");
   if(File.ReadAllText(Store.Under(game,".abyssal/version.txt")).Trim()!=Selected.version)throw new IOException("Atualize o catálogo antes de retirar esta versão.");
   using(new FileStream(Store.Under(game,".abyssal/install.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None,1024,FileOptions.DeleteOnClose)){
    removing=true;slot=".abyssal/backup/retirado-"+DateTime.Now.ToString("yyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,5);
    Backup=Store.Under(game,slot);Progress(3,"Identificando arquivos originais…");
    var track=new HashSet<string>(Store.Json().Deserialize<Item[]>(File.ReadAllText(Store.Under(game,".abyssal/managed.json"))).Select(i=>i.path));
    foreach(var item in Selected.files){
     Check();
     if(item.path=="options.txt"||item.path=="servers.dat"||!track.Contains(item.path))continue;
     var path=Store.Under(game,item.path);if(!File.Exists(path))continue;
     if(Store.Matches(path,item))Add(null,game,item.path,"jogo");
     else Preserved++;
    }
    foreach(var q in new[]{".abyssal/version.txt",".abyssal/managed.json"})Add(null,game,q,"estado");
    Commit();Progress(100,"Pacote retirado. Seus mundos e o backup continuam na instância.");
   }
  }
  public static string Diagnose(Target t){
   if(t==null||String.IsNullOrWhiteSpace(t.Path))return "";
   try{
    var file=Store.Under(Store.Root(t.Path),"logs/latest.log");if(!File.Exists(file))return "";
    string title="";
    using(var f=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
     if(f.Length>1024*1024)f.Seek(-1024*1024,SeekOrigin.End);
     using(var r=new StreamReader(f)){
      string s;while((s=r.ReadLine())!=null){
       if(s.Contains("OutOfMemoryError"))title="O último registro indica falta de memória. Use o modo Leve.";
       if(s.Contains("Missing mandatory dependencies")||s.Contains("ModLoadingException")||s.Contains("DuplicateModsFoundException"))title="O último registro indica um conflito de mods. Use Corrigir.";
       if(s.Contains("UnsupportedClassVersionError"))title="O último registro indica Java incompatível. Use Java 21.";
      }
     }
    }return title;
   }catch{return "";}
  }
 }
}
