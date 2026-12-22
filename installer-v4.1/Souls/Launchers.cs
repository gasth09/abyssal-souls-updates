using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace Souls
{
    // A Target.Path is always the directory the game sees, never a launcher executable,
    // mods folder, or global versions directory. The other paths have separate roles.
    public static class Launchers
    {
        public const string Server = "103.88.233.73:41002";
        const string Id = "Abyssal-Souls";
        const string Family = "Microsoft.4297127D64EC6_8wekyb3d8bbwe";
        const string App = @"shell:AppsFolder\" + Family + "!Minecraft";
        static readonly StringComparer CI = StringComparer.OrdinalIgnoreCase;
        static string Vanilla { get { return Path.Combine(Store.Roam, ".minecraft"); } }
        static string Prefs { get { return Path.Combine(Store.Local, "AbyssalSouls", "launchers-v4"); } }

        static bool Is(string a, params string[] b) { return b.Contains(a,CI); }
        static bool IsDir(string path, params string[] names) { return Is(Path.GetFileName(path),names); }
        static string Parent(string path) { return Store.Root(Path.GetDirectoryName(path)); }
        static bool Pack(string path) { return !String.IsNullOrEmpty(path) && Directory.Exists(path) && Install.IsPack(path); }
        static bool ValidProfileId(string id) { return !String.IsNullOrWhiteSpace(id) && !id.StartsWith("-") && id.IndexOfAny(Path.GetInvalidFileNameChars()) < 0; }
        static string Canonical(string path)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new IOException("Escolha a pasta da instalação.");
            path = Store.Root(path.Trim().Trim('"'));
            if (File.Exists(path) && Is(Path.GetExtension(path),".exe",".cfg",".json")) path = Parent(path);
            if (IsDir(path,"mods","config","saves","resourcepacks","shaderpacks")) path = Parent(path);
            return path;
        }
        static void Try(Action action)
        {
            try { action(); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (System.Security.SecurityException) { }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            catch (NotSupportedException) { }
        }
        static string Name(string kind)
        {
            switch(kind){
                case "prism":return "Prism Launcher";
                case "multi":return "MultiMC";
                case "tl":return "TLauncher";
                case "official":return "Minecraft Launcher";
                case "sk":return "SKlauncher 3";
                case "sk4":return "SKlauncher 4";
                case "modrinth":return "Modrinth";
                case "curse":return "CurseForge";
                case "at":return "ATLauncher";
                case "technic":return "Technic";
                case "poly":return "PolyMC";
                default:return "Outro launcher";
            }
        }
        static string ExeName(string kind)
        {
            switch(kind){
                case "prism":return "prismlauncher.exe";
                case "multi":return "MultiMC.exe";
                case "tl":return "TLauncher.exe";
                case "official":return "MinecraftLauncher.exe";
                case "sk":case "sk4":return "SKlauncher.exe";
                case "modrinth":return "Modrinth App.exe";
                case "curse":return "CurseForge.exe";
                case "at":return "ATLauncher.exe";
                case "technic":return "TechnicLauncher.exe";
                case "poly":return "PolyMC.exe";
                default:return "";
            }
        }
        static bool MatchExe(string kind,string exe)
        {
            if(String.IsNullOrEmpty(exe)||!Is(Path.GetExtension(exe),".exe"))return false;
            var expected=ExeName(kind);
            if(IsDir(exe,expected))return true;
            if(Is(kind,"tl","sk","sk4"))
                return System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileNameWithoutExtension(exe),
                    "^"+Path.GetFileNameWithoutExtension(expected)+@"[ _-]?\d+(\.\d+)*$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return false;
        }
        static string ExeDirectory(string kind)
        {
            switch(kind){
                case "prism":return "PrismLauncher";
                case "sk":case "sk4":return "SKlauncher";
                case "modrinth":return "Modrinth App";
                default:return Name(kind);
            }
        }
        static bool LiveSystem { get { return CI.Equals(Store.Roam,Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)); } }
        static bool HasStoreApp()
        {
            if(!LiveSystem) return false;
            bool found=false;
            Try(delegate {
                using(var reg=Registry.ClassesRoot.OpenSubKey(@"ActivatableClasses\Package"))
                    if(reg!=null)found=reg.GetSubKeyNames().Any(x=>x.StartsWith("Microsoft.4297127D64EC6_",StringComparison.OrdinalIgnoreCase)&&x.EndsWith("_8wekyb3d8bbwe",StringComparison.OrdinalIgnoreCase));
            });
            return found;
        }
        static IEnumerable<string> ProgramFolders()
        {
            yield return Path.Combine(Store.Local,"Programs");
            if(!LiveSystem) yield break;
            foreach(string value in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)})
                if(!String.IsNullOrWhiteSpace(value)) yield return value;
        }
        static string AppPath(string kind)
        {
            if(!LiveSystem)return "";
            string exe=ExeName(kind), found="";
            if(exe.Length==0)return found;
            Try(delegate {
                foreach(string root in new[]{"HKEY_CURRENT_USER","HKEY_LOCAL_MACHINE"}){
                    var path=Registry.GetValue(root+@"\Software\Microsoft\Windows\CurrentVersion\App Paths\"+exe,"","") as string;
                    if(!String.IsNullOrEmpty(path) && IsDir(path.Trim('"'),exe) && File.Exists(path.Trim('"'))){found=path.Trim('"');return;}
                }
                if(kind=="prism"){
                    var line=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Classes\prismlauncher\shell\open\command","","") as string;
                    if(line!=null && line.StartsWith("\"") && line.IndexOf('"',1)>1) {
                        var path=line.Split('"')[1];
                        if(IsDir(path,exe)&&File.Exists(path))found=path;
                    }
                }
            });
            return found;
        }
        static string Preference(string kind,string ext)
        {
            if(!ValidProfileId(kind))return "";
            string value="";
            Try(delegate{
                var pref=Store.Under(Store.Root(Prefs),kind+ext);
                if(File.Exists(pref)&&new FileInfo(pref).Length<2048)value=Store.Root(File.ReadAllText(pref).Trim());
            });
            return value;
        }
        static string Executable(string kind,string root)
        {
            string exe=ExeName(kind);
            if(exe.Length==0)return "";
            var paths=new List<string>();
            if(Is(kind,"prism","multi","poly") && !String.IsNullOrEmpty(root)) paths.Add(Path.Combine(root,exe));
            string prior=Preference(kind,".exe.txt");
            if(MatchExe(kind,prior))paths.Add(prior);
            paths.Add(AppPath(kind));
            foreach(var folder in ProgramFolders())paths.Add(Path.Combine(folder,ExeDirectory(kind),exe));
            if(kind=="tl")paths.Add(TL.Exe(root));
            if(Is(kind,"sk","sk4"))paths.Add(Path.Combine(Store.Local,"SKlauncher",exe));
            if(kind=="multi")paths.Add(Path.Combine(Store.Home,"MultiMC",exe));
            if(kind=="official"&&HasStoreApp())return App;
            return paths.FirstOrDefault(x=>File.Exists(x))??"";
        }

        static Target Build(string mode,string kind,string label,string game,string root,string versions,string profile)
        {
            var result=new Target(mode,Name(kind)+"  ·  "+label,Store.Root(game));
            result.Kind=kind;
            result.LauncherRoot=Store.Root(root);
            result.Versions=versions;
            result.Profile=profile??"";
            result.Executable=Executable(kind,result.LauncherRoot);
            return result;
        }
        static string Product(string mode){return mode=="prism" ? "PrismLauncher" : "MultiMC";}
        static string Cfg(string root,string mode){return Path.Combine(root,Product(mode).ToLowerInvariant()+".cfg");}
        static string Instances(string root,string mode)
        {
            string cfg=Cfg(root,mode), rel="instances";
            if(File.Exists(cfg)){
                string row=File.ReadLines(cfg).FirstOrDefault(x=>x.StartsWith("InstanceDir=",StringComparison.OrdinalIgnoreCase));
                if(row!=null && row.Substring(12).Trim().Length!=0)
                    rel=Environment.ExpandEnvironmentVariables(row.Substring(12).Trim().Trim('"').Replace(@"\\",@"\").Replace('/','\\'));
            }
            return Store.Root(Path.Combine(root,rel));
        }
        static IEnumerable<string> Roots(string kind)
        {
            string app=Product(kind);
            yield return Path.Combine(Store.Roam,app);
            yield return Path.Combine(Store.Home,app);
            yield return Path.Combine(Store.Home,"Games",app);
            yield return Path.Combine(Store.Home,"Jogos",app);
            yield return Path.Combine(Store.Home,"Desktop",app);
            yield return Path.Combine(Store.Local,app);
            yield return Path.Combine(Store.Local,"Programs",app);
            string prior=Preference(kind,".root.txt");
            if(prior!="")yield return prior;
            string exe=AppPath(kind);
            if(exe!="")yield return Path.GetDirectoryName(exe);
        }
        static string MmcGame(string dir,string mode)
        {
            string hidden=Store.Under(dir,".minecraft"), plain=Store.Under(dir,"minecraft");
            bool h=Directory.Exists(hidden), p=Directory.Exists(plain);
            // Mirrors MinecraftInstance::gameRoot() in each launcher. Both accept
            // either folder if it is the only one. Their tie-breakers differ.
            return h==p ? (mode=="multi" ? hidden : plain) : (h ? hidden : plain);
        }
        static void CheckMmc(string folder)
        {
            var file=Store.Under(folder,"mmc-pack.json");
            if(!File.Exists(file))return;
            var data=Store.Json().Deserialize<Dictionary<string,object>>(File.ReadAllText(file));
            object values;
            if(data==null || !data.TryGetValue("components",out values) || !(values is System.Collections.IEnumerable))
                throw new IOException("O arquivo mmc-pack.json da instância é inválido.");
            bool mc=false,neo=false,other=false;
            foreach(var item in (System.Collections.IEnumerable)values){
                var c=item as Dictionary<string,object>;
                object uid,v;
                if(c==null||!c.TryGetValue("uid",out uid))continue;
                c.TryGetValue("version",out v);
                if("net.minecraft".Equals(uid)){if("1.21.1".Equals(v))mc=true;else other=true;}
                if("net.neoforged".Equals(uid)){if("21.1.268".Equals(v))neo=true;else other=true;}
                if(Is(uid as string,"net.minecraftforge","net.fabricmc.fabric-loader","org.quiltmc.quilt-loader"))other=true;
            }
            if(!mc || !neo || other)throw new IOException("A instância precisa de Minecraft 1.21.1 e NeoForge 21.1.268. Escolha a pasta de instâncias para criar uma separada.");
        }
        static Target Mmc(Target picked,string path)
        {
            string mode=picked.Mode, game="", dir="", root="", pool="";
            if(IsDir(path,"minecraft",".minecraft") && File.Exists(Path.Combine(Path.GetDirectoryName(path),"mmc-pack.json"))){
                game=path;dir=Parent(game);pool=Parent(dir);
            } else if(File.Exists(Cfg(path,mode))||File.Exists(Path.Combine(path,ExeName(mode)))||Directory.Exists(Path.Combine(path,"instances"))){
                root=path;
                if(!File.Exists(Cfg(root,mode)) && !Directory.Exists(Path.Combine(root,"instances")) && mode=="prism" && File.Exists(Cfg(Path.Combine(Store.Roam,Product(mode)),mode)) && !File.Exists(Path.Combine(root,"portable.txt")))
                    root=Path.Combine(Store.Roam,Product(mode));
                pool=Instances(root,mode);
            } else if(IsDir(path,"minecraft",".minecraft")){
                game=path;dir=Parent(game);pool=Parent(dir);
            } else if(File.Exists(Path.Combine(path,"mmc-pack.json"))||File.Exists(Path.Combine(path,"instance.cfg"))||IsDir(Path.GetDirectoryName(path),"instances") ||
                      (picked.LauncherRoot!=""&&CI.Equals(Path.GetDirectoryName(path),Instances(picked.LauncherRoot,mode)))){
                dir=path;pool=Parent(path);
            } else {
                pool=path;
            }
            if(root.Length==0){
                var candidates=new List<string>();
                if(!String.IsNullOrEmpty(picked.LauncherRoot)) candidates.Add(picked.LauncherRoot);
                candidates.Add(Parent(pool));candidates.AddRange(Roots(mode));
                foreach(var candidate in candidates.Distinct(CI)){
                    if(!Directory.Exists(candidate))continue;
                    Try(delegate{ if(CI.Equals(Instances(candidate,mode),pool) && (File.Exists(Cfg(candidate,mode))||File.Exists(Path.Combine(candidate,ExeName(mode)))))root=candidate; });
                    if(root.Length>0)break;
                }
                if(root.Length==0 && IsDir(pool,"instances")) root=Parent(pool);
                if(root.Length==0)throw new IOException("Selecione a pasta que contém "+Path.GetFileName(Cfg(path,mode))+" ou a pasta instances usada pelo launcher.");
            }
            if(!CI.Equals(Instances(root,mode),pool))throw new IOException("O launcher usa outra pasta de instâncias. Selecione a configurada nele.");
            if(dir.Length==0)dir=Store.Under(pool,Id);
            if(!ValidProfileId(Path.GetFileName(dir)))throw new IOException("O nome da pasta da instância é inválido.");
            CheckMmc(dir);
            string effective=MmcGame(dir,mode);
            if(game.Length==0 || Directory.Exists(effective))game=effective;
            return Build(mode,mode,Path.GetFileName(dir)+(File.Exists(Path.Combine(dir,"mmc-pack.json"))?"":" (nova)"),game,root,Path.Combine(root,"meta"),Path.Combine(dir,"mmc-pack.json"));
        }

        static string ProfileGame(string file,string root)
        {
            if(!File.Exists(file))return "";
            var data=Store.Json().Deserialize<Dictionary<string,object>>(File.ReadAllText(file));
            object profiles,p,field;
            if(data==null || !data.TryGetValue("profiles",out profiles))return "";
            var list=profiles as Dictionary<string,object>;
            if(list==null || !list.TryGetValue("abyssal-souls-neo",out p))return "";
            var record=p as Dictionary<string,object>;
            if(record==null || !record.TryGetValue("gameDir",out field) || String.IsNullOrWhiteSpace(field as string))return "";
            string game=Store.Root(Path.Combine(root,field as string));
            if(CI.Equals(game,root)||IsDir(game,"versions","mods","config","instances"))return "";
            return Pack(game) || CI.Equals(game,Path.Combine(root,"instances",Id)) ? game : "";
        }
        static Target Official(Target picked,string path)
        {
            string kind=picked.Mode,root=path;
            if(!String.IsNullOrEmpty(picked.LauncherRoot)&&CI.Equals(path,picked.Path))root=Store.Root(picked.LauncherRoot);
            else if(IsDir(path,"versions","instances"))root=Parent(path);
            else if(IsDir(Path.GetDirectoryName(path),"versions","instances"))root=Parent(Parent(path));
            else if(IsDir(path,"Minecraft Launcher","SKlauncher","sklauncher") && !Directory.Exists(Path.Combine(path,"versions")) && Store.Profile(path)==null){
                if(kind=="sk"&&IsDir(Path.GetDirectoryName(path),".minecraft"))root=Parent(path);
                else root=Vanilla;
            }
            string file=kind=="sk" ? Store.Under(root,"launcher_profiles.json") : Store.Profile(root)??Store.Under(root,HasStoreApp()?"launcher_profiles_microsoft_store.json":"launcher_profiles.json");
            string game=ProfileGame(file,root);
            if(game.Length==0)game=Store.Under(root,"instances/"+Id);
            return Build(kind,kind,Id,game,root,Path.Combine(root,"versions"),file);
        }
        static Target Instance(string kind,string path,string root)
        {
            if(IsDir(path,"instances","modpacks","profiles",".sklauncher","versions"))throw new IOException("Selecione uma instância específica de Minecraft 1.21.1 com NeoForge 21.1.268.");
            string game=path;
            if(!IsDir(path,"minecraft",".minecraft")){
                foreach(var sub in new[]{"minecraft",".minecraft","game"}){
                    string nested=Store.Under(path,sub);
                    if(Directory.Exists(nested)&&(Pack(nested)||Directory.Exists(Path.Combine(nested,"mods"))||File.Exists(Path.Combine(nested,"options.txt"))||File.Exists(Path.Combine(path,"mmc-pack.json")))){
                        game=nested;break;
                    }
                }
            }
            string name=IsDir(game,"minecraft",".minecraft","game")?Parent(game):game;
            if(String.IsNullOrEmpty(root)){
                string parent=Path.GetDirectoryName(name);
                root=IsDir(parent,"instances","profiles","modpacks")?Parent(parent):name;
            }
            string versions=Directory.Exists(Path.Combine(root,"versions"))?Path.Combine(root,"versions"):"";
            return Build("instance",kind,Path.GetFileName(name)+" (instância)",game,root,versions,"");
        }
        // The executable and data roots are independent. For unmanaged launchers (or
        // several plausible profiles), keep the selected binary and ask for gameDir.
        public static Target FromExe(Target picked,string exe)
        {
            exe=Store.Root((exe??"").Trim().Trim('"'));
            if(!File.Exists(exe)||!Is(Path.GetExtension(exe),".exe"))throw new IOException("Escolha o arquivo .exe do launcher já instalado.");
            string dir=Parent(exe);
            string kind=new[]{"prism","multi","tl","official","sk","poly","at","curse","modrinth","technic"}.FirstOrDefault(x=>MatchExe(x,exe));
            if(kind=="sk"&&((picked!=null&&picked.Kind=="sk4") || Directory.Exists(Path.Combine(Store.Roam,".sklauncher","instances")) && (picked==null||picked.Kind!="sk")))kind="sk4";
            if(kind==null)kind=picked!=null&&picked.Mode=="manual"?"manual":"instance";
            var mode=Is(kind,"prism","multi","tl","official","sk","manual")?kind:"instance";
            var target=new Target(mode,Name(kind)+"  ·  escolher pasta",""){Kind=kind,Executable=exe};
            if(picked!=null&&picked.Kind==kind&&!String.IsNullOrEmpty(picked.Path)&&
               (CI.Equals(exe,picked.Executable)||CI.Equals(dir,picked.LauncherRoot))) {
                target=Resolve(picked,picked.Path);
            } else if(Is(mode,"prism","multi")) {
                target=Mmc(target,dir);
            } else if(mode=="tl"){
                string game=IsDir(exe,"TLauncher.exe")?TL.Game(exe):TL.Game(Directory.Exists(Path.Combine(dir,"versions")) ? dir : Path.Combine(Store.Roam,".tlauncher"));
                target=Resolve(target,game);
            } else if(Is(mode,"official","sk")){
                string root=mode=="sk"&&Directory.Exists(Path.Combine(dir,"versions")) ? dir : Vanilla;
                target=Official(target,root);
            }
            target.Executable=exe;
            target.PickedExecutable=true;
            return target;
        }
        public static Target Resolve(Target picked,string path)
        {
            var resolved=ResolveCore(picked,path);
            if(!String.IsNullOrEmpty(picked.Executable) && File.Exists(picked.Executable) &&
               (picked.PickedExecutable||String.IsNullOrEmpty(picked.LauncherRoot)||String.IsNullOrEmpty(resolved.Executable)||CI.Equals(picked.LauncherRoot,resolved.LauncherRoot))){
                resolved.Executable=picked.Executable;
                resolved.PickedExecutable=picked.PickedExecutable;
            }
            return resolved;
        }
        static Target ResolveCore(Target picked,string path)
        {
            if(picked==null)throw new IOException("Selecione um launcher.");
            if(picked.Mode=="tl"){
                if(String.IsNullOrWhiteSpace(path))throw new IOException("Escolha a pasta do TLauncher.");
                path=path.Trim().Trim('"');
                if(IsDir(path,"mods","config","resourcepacks","shaderpacks","saves"))path=Parent(path);
                var game=TL.Game(path);
                var root=TL.Root(game);
                var id=Path.GetFileName(game);
                return Build("tl","tl",id,game,root,Path.Combine(root,"versions"),Store.Under(game,id+".json"));
            }
            string current=Canonical(path);
            switch(picked.Mode){
                case "prism":case "multi":return Mmc(picked,current);
                case "official":case "sk":return Official(picked,current);
                case "instance":
                    return Instance(picked.Kind,current,CI.Equals(picked.Path,current)?picked.LauncherRoot:"");
                case "manual":
                    if(IsDir(current,"versions"))current=Parent(current);
                    else if(IsDir(Path.GetDirectoryName(current),"versions"))throw new IOException("Selecione o perfil no modo do launcher que o criou. O modo manual precisa de uma pasta de jogo isolada.");
                    if(IsDir(current,"instances","profiles")||File.Exists(Path.Combine(current,"mmc-pack.json")))throw new IOException("Selecione a pasta do jogo de uma instância ou escolha o launcher na lista.");
                    if(!Pack(current) && (IsDir(current,".minecraft")||Store.Profile(current)!=null||Directory.Exists(Path.Combine(current,"versions"))))
                        current=Store.Under(current,Id);
                    return Build("manual","manual",Id,current,current,Path.Combine(current,"versions"),Store.Profile(current)??Path.Combine(current,"launcher_profiles.json"));
                default:throw new IOException("Tipo de instalação desconhecido.");
            }
        }

        static void Add(List<Target> all,Target value)
        {
            if(!all.Any(x=>x.Kind==value.Kind && CI.Equals(x.Path,value.Path))) all.Add(value);
        }
        static void DiscoverMmc(List<Target> all,string mode)
        {
            foreach(string candidate in Roots(mode).Distinct(CI)){
                if(!Directory.Exists(candidate))continue;
                Try(delegate{
                    var root=Store.Root(candidate);
                    if(!File.Exists(Cfg(root,mode))&&!Directory.Exists(Path.Combine(root,"instances"))&&!File.Exists(Path.Combine(root,ExeName(mode))))return;
                    var selection=new Target(mode,Name(mode),""){LauncherRoot=root};
                    var pool=Instances(root,mode);
                    Try(delegate{Add(all,Mmc(selection,root));});
                    if(!Directory.Exists(pool))return;
                    foreach(var dir in Directory.EnumerateDirectories(pool)){
                        if(!File.Exists(Path.Combine(dir,"mmc-pack.json")))continue;
                        Try(delegate{
                            var found=Mmc(selection,Store.Root(dir));
                            if(Pack(found.Path)||!Directory.Exists(found.Mods)||!Directory.EnumerateFiles(found.Mods,"*.jar").Any())Add(all,found);
                        });
                    }
                });
            }
        }
        static void InstancesFor(List<Target> all,string kind,string container)
        {
            if(!Directory.Exists(container))return;
            Try(delegate{
                foreach(string item in Directory.EnumerateDirectories(Store.Root(container))){
                    Try(delegate{
                        var current=Instance(kind,Store.Root(item),Parent(container));
                        if(Pack(current.Path) || (Directory.Exists(current.Mods)&&!Directory.EnumerateFiles(current.Mods,"*.jar").Any() && Path.GetFileName(item).IndexOf("abyssal",StringComparison.OrdinalIgnoreCase)>=0))Add(all,current);
                    });
                }
            });
        }
        public static List<Target> Detect()
        {
            var all=new List<Target>();
            DiscoverMmc(all,"prism"); DiscoverMmc(all,"multi");
            var tl=new List<Target>();
            Try(delegate{TL.Detect(tl);});
            foreach(var current in tl.Where(t=>!String.IsNullOrWhiteSpace(t.Path))) Try(delegate{Add(all,Resolve(current,current.Path));});
            Try(delegate{
                if(Store.Profile(Vanilla)!=null||Executable("official",Vanilla)!="")Add(all,Official(new Target("official","",""),Vanilla));
            });
            Try(delegate{
                if(Directory.Exists(Path.Combine(Vanilla,"sklauncher"))||File.Exists(Path.Combine(Vanilla,"sklauncher-fx.jar"))||(!Directory.Exists(Path.Combine(Store.Roam,".sklauncher"))&&Executable("sk",Vanilla)!=""))
                    Add(all,Official(new Target("sk","",""),Vanilla));
            });
            InstancesFor(all,"sk4",Path.Combine(Store.Roam,".sklauncher","instances"));
            InstancesFor(all,"curse",Path.Combine(Store.Home,"curseforge","minecraft","Instances"));
            InstancesFor(all,"modrinth",Path.Combine(Store.Roam,"com.modrinth.theseus","profiles"));
            InstancesFor(all,"modrinth",Path.Combine(Store.Roam,"ModrinthApp","profiles"));
            InstancesFor(all,"at",Path.Combine(Store.Roam,"ATLauncher","instances"));
            InstancesFor(all,"poly",Path.Combine(Store.Roam,"PolyMC","instances"));
            InstancesFor(all,"technic",Path.Combine(Store.Roam,".technic","modpacks"));
            foreach(string kind in new[]{"prism","multi","tl","official","sk","sk4","manual","instance","at","modrinth","curse","poly","technic"}){
                Try(delegate{
                    string last=Preference(kind,".game.txt");
                    if(last=="" || !Pack(last))return;
                    var picked=new Target(Is(kind,"prism","multi","tl","official","sk","manual")?kind:"instance","",""){Kind=kind,LauncherRoot=Preference(kind,".root.txt"),Path=last};
                    Add(all,Resolve(picked,last));
                });
            }
            all=all.OrderByDescending(x=>{bool pack=false;Try(delegate{pack=Pack(x.Path);});return pack;}).ToList();
            foreach(var group in all.GroupBy(t=>t.Title).Where(g=>g.Count()>1).ToList())foreach(var t in group)t.Title+="  ·  "+t.LauncherRoot;
            foreach(string mode in new[]{"prism","tl","official","multi","sk"})all.Add(new Target(mode,Name(mode)+"  ·  escolher pasta",""));
            all.Add(new Target("instance","SKlauncher 4  ·  escolher instância NeoForge",""){Kind="sk4"});
            all.Add(new Target("instance","Outro launcher  ·  instância NeoForge pronta",""));
            all.Add(new Target("manual","Outro launcher  ·  pasta dedicada",""));
            return all;
        }

        public static string Describe(Target t)
        {
            if(t==null||String.IsNullOrEmpty(t.Path))return "Escolha a pasta do launcher ou do jogo.";
            return "Launcher   "+t.LauncherRoot+"\nJogo   "+t.Path+"\nMods   "+t.Mods+"\nVersões   "+(String.IsNullOrEmpty(t.Versions)?"gerenciadas pelo launcher":t.Versions)+"\nAplicativo   "+(String.IsNullOrEmpty(t.Executable)?"escolha ao jogar":t.Executable);
        }
        public static void Remember(Target target)
        {
            if(target==null || !ValidProfileId(target.Kind) || String.IsNullOrWhiteSpace(target.Path))return;
            Try(delegate{
                if(!Pack(target.Path))return;
                string prefs=Store.Root(Prefs);
                Directory.CreateDirectory(prefs);
                File.WriteAllText(Store.Under(prefs,target.Kind+".game.txt"),Store.Root(target.Path));
                if(!String.IsNullOrWhiteSpace(target.LauncherRoot))File.WriteAllText(Store.Under(prefs,target.Kind+".root.txt"),Store.Root(target.LauncherRoot));
                if(MatchExe(target.Kind,target.Executable)&&File.Exists(target.Executable))File.WriteAllText(Store.Under(prefs,target.Kind+".exe.txt"),Store.Root(target.Executable));
            });
        }
        public static ProcessStartInfo LaunchInfo(Target target,string exe,bool joinServer=false)
        {
            if(target==null||String.IsNullOrWhiteSpace(target.Path))throw new IOException("Escolha um perfil para jogar.");
            if(target.Mode=="official"&&CI.Equals(exe,App)&&HasStoreApp())
                return new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),App){UseShellExecute=false};
            if(!File.Exists(exe)||!Is(Path.GetExtension(exe),".exe"))throw new IOException("Escolha o executável do launcher para jogar.");
            exe=Store.Root(exe);
            string expected=ExeName(target.Kind);
            if(expected.Length!=0 && !MatchExe(target.Kind,exe))throw new IOException("Escolha "+expected+" para este perfil.");
            string args="";
            if(Is(target.Mode,"prism","multi")){
                var root=Store.Root(target.LauncherRoot);
                string dir=Parent(target.Path), id=Path.GetFileName(dir);
                if(!ValidProfileId(id)||!CI.Equals(Instances(root,target.Mode),Parent(dir))||
                   (Directory.Exists(target.Path)&&!CI.Equals(MmcGame(dir,target.Mode),target.Path)))
                    throw new IOException("A pasta de instâncias mudou. Escolha novamente a instalação do launcher.");
                args="--dir \""+root+"\" --launch \""+id+"\"";
                if(joinServer&&target.Mode=="prism")args+=" --server "+Server;
            } else if(target.Mode=="sk" && !CI.Equals(target.LauncherRoot,Vanilla)){
                args="--workDir \""+Store.Root(target.LauncherRoot)+"\"";
            }
            return new ProcessStartInfo(exe,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe)};
        }
        public static bool Open(Target target,bool joinServer=false)
        {
            return Open(target,target.Executable,joinServer);
        }
        public static bool Open(Target target,string exe,bool joinServer=false)
        {
            if(String.IsNullOrEmpty(exe)||(!File.Exists(exe)&&!(target.Mode=="official"&&CI.Equals(exe,App)&&HasStoreApp())))return false;
            using(var launched=Process.Start(LaunchInfo(target,exe,joinServer))) { }
            target.Executable=exe;
            Remember(target);
            return true;
        }
    }
}
