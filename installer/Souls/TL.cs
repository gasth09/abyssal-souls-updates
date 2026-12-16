using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Souls {
 public static class TL {
  public const string Id="Abyssal-Souls";
  public static string Game(string path) {
   string p=Store.Root(path);
   if(Path.GetFileName(p).Equals("versions",StringComparison.OrdinalIgnoreCase)) return Store.Under(p,Id);
   if(String.Equals(Path.GetFileName(Path.GetDirectoryName(p)),"versions",StringComparison.OrdinalIgnoreCase)) {
    if(Path.GetFileName(p)==Id || File.Exists(Store.Under(p,Path.GetFileName(p)+".json"))) return p;
    throw new IOException("Escolha versions ou um perfil existente do TLauncher.");
   }
   if(Path.GetFileName(p).Equals(".tlauncher",StringComparison.OrdinalIgnoreCase)) throw new IOException("Escolha a pasta do jogo pelo ícone de pasta do TLauncher.");
   return Store.Under(p,"versions/"+Id);
  }
  public static string Root(string game) {
   var dir=Directory.GetParent(game);
   if(dir==null || !dir.Name.Equals("versions",StringComparison.OrdinalIgnoreCase)) throw new IOException("Selecione a pasta versions do TLauncher.");
   return Store.Root(dir.Parent.FullName);
  }
  public static string Exe(string root) {
   return new[]{Path.Combine(Store.Roam,".tlauncher","TLauncher.exe"),Path.Combine(Store.Local,"Programs","TLauncher","TLauncher.exe"),Path.Combine(Store.Roam,".minecraft","TLauncher.exe"),Path.Combine(root,"TLauncher.exe"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"TLauncher","TLauncher.exe"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"TLauncher","TLauncher.exe")}.FirstOrDefault(File.Exists) ?? "";
  }
  public static void Detect(List<Target> targets) {
   string mc=Path.Combine(Store.Roam,".minecraft"), tl=Path.Combine(Store.Roam,".tlauncher");
   var roots=new List<string>();
   foreach(var file in new[]{Path.Combine(tl,"tlauncher-2.0.properties"),Path.Combine(tl,"tlauncher.properties"),Path.Combine(mc,"tlauncher-2.0.properties")}) {
    try {
     if(!File.Exists(file))continue;
     foreach(string line in File.ReadLines(file)) {
      var m=Regex.Match(line,@"^\s*(?:minecraft\.gamedir|minecraft\.directory|gameDir)\s*=\s*(.+)$");
      if(!m.Success)continue;
      string path=Regex.Replace(m.Groups[1].Value.Trim(),@"\\u([0-9A-Fa-f]{4})",a=>((char)Convert.ToInt32(a.Groups[1].Value,16)).ToString()).Replace("\\:",":").Replace("\\\\","\\");
      if(Regex.IsMatch(path,@"^[A-Za-z]:[\\/]") && Directory.Exists(path)) roots.Add(Store.Root(path));
     }
    } catch(IOException){} catch(UnauthorizedAccessException){}
   }
   if(Directory.Exists(tl)||Exe(mc)!=""||File.Exists(Path.Combine(mc,"TLauncherProfiles.json"))||Directory.Exists(Path.Combine(mc,"versions",Id)))roots.Add(mc);
   foreach(string root in roots.Distinct(StringComparer.OrdinalIgnoreCase)) {
    try{
     string game=Game(root);
     targets.Add(new Target("tl","TLauncher  ·  "+(Install.IsPack(game)?"atualizar":"criar")+" Abyssal Souls  ·  "+root,game));
     var versions=Path.GetDirectoryName(game);
     if(Directory.Exists(versions))foreach(string dir in Directory.GetDirectories(versions)) {
      if(!dir.Equals(game,StringComparison.OrdinalIgnoreCase) && Install.IsPack(dir) && File.Exists(Path.Combine(dir,Path.GetFileName(dir)+".json")))
       targets.Add(new Target("tl","TLauncher  ·  "+Path.GetFileName(dir),dir));
     }
    }catch(IOException){}catch(UnauthorizedAccessException){}
   }
   targets.Add(new Target("tl","TLauncher  ·  escolher .minecraft, versions ou perfil TL MODS",""));
  }
  public static bool Existing(string game) {
   string id=Path.GetFileName(game), file=Store.Under(game,id+".json");
   if(!File.Exists(file)){
    if(id!=Id)throw new IOException("Perfil TL ausente.");
    return false;
   }
   var info=Store.Json().Deserialize<Dictionary<string,object>>(File.ReadAllText(file));
   object name,parent;
   if(!info.TryGetValue("id",out name)||!id.Equals(name)||!info.TryGetValue("inheritsFrom",out parent)||
    !("neoforge-21.1.268".Equals(parent)||("1.21.1".Equals(parent)&&Regex.IsMatch(File.ReadAllText(file), @"""--fml\.neoForgeVersion""\s*,\s*""21\.1\.268"""))))
     throw new IOException("Perfil incompatível. Escolha uma pasta nova ou um perfil NeoForge 21.1.268 para Minecraft 1.21.1.");
   return true;
  }
 }
}
