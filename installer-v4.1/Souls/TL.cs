using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Map = System.Collections.Generic.Dictionary<string, object>;

namespace Souls {
    // TL MODS chooses a per-version directory. An ordinary local version normally
    // inherits the vanilla global directory instead, regardless of launcher_profiles.
    public static class TL {
        public const string Id = "Abyssal-Souls";
        const string Mc = "1.21.1", Loader = "21.1.268", Neo = "neoforge-" + Loader;
        const string ClientHash = "499f6897d1837516680f3114072d8106e11c9adcd933fe5cf051b551089b0c99";
        const long ClientBytes = 26836906;
        const string ClientUrl = "https://piston-data.mojang.com/v1/objects/30c73b1c5da787909b2f73340419fdf13b9def88/client.jar";
        const string MetaUrl = "https://piston-meta.mojang.com/v1/packages/467f556e32880aa59b8eb2d209e83d96202cf94a/1.21.1.json";
        const string MetaHash = "1f5f480e653e64eef1a7b68641b7c28dbf3b2a7f2884847a9058c21a7919d991";
        const int MetaBytes = 38472;
        static readonly StringComparer Paths = StringComparer.OrdinalIgnoreCase;

        static string Last(string p) { return Path.GetFileName(p); }
        static string Up(string p) { return Path.GetDirectoryName(p); }
        static bool Named(string path, string name) { return Paths.Equals(Last(path), name); }
        static string Vanilla(string folder, string ext) { return Store.Under(folder, "versions/" + Mc + "/" + Mc + ext); }
        static string JsonPath(string game) { return Store.Under(game, Last(game) + ".json"); }
        static string JarPath(string game) { return Store.Under(game, Last(game) + ".jar"); }
        static string DefaultGame(string root) { return Store.Under(root,"versions/" + Id); }

        // Read just location keys. Java properties escape drive colons, slashes,
        // spaces and non-ASCII characters; a raw Windows path is also accepted.
        static string ConfiguredRoot(string folder) {
            foreach(string name in new [] {"tlauncher-2.0.properties", "tlauncher.properties"}) {
                try {
                    string file = Store.Under(Store.Root(folder),name);
                    if(!File.Exists(file) || new FileInfo(file).Length > 1024 * 1024) continue;
                    string chosen = null;
                    foreach(string line in File.ReadLines(file)) {
                        Match m = Regex.Match(line, @"^\s*(?:minecraft\.gamedir|minecraft\.directory|gameDir)\s*[:=]\s*(.+?)\s*$",RegexOptions.IgnoreCase);
                        if(!m.Success) continue;
                        string raw = m.Groups[1].Value.Trim('"');
                        string path = Regex.Replace(raw, @"\\(?:u([0-9a-fA-F]{4})|([\\: !#=]))", x =>
                            x.Groups[1].Success ? ((char)Convert.ToInt32(x.Groups[1].Value,16)).ToString() : x.Groups[2].Value);
                        path = Environment.ExpandEnvironmentVariables(path);
                        if(Regex.IsMatch(path,@"^[a-zA-Z]:[\\/]") && Directory.Exists(path)) chosen = Store.Root(path);
                    }
                    if(chosen != null) return chosen;
                } catch(IOException) {} catch(UnauthorizedAccessException) {} catch(ArgumentException) {} catch(NotSupportedException) {}
            }
            return null;
        }

        public static string Game(string path) {
            string p = Store.Root(path);
            if(File.Exists(p)) {
                if(Named(p,"TLauncher.exe") || Named(p,"TLauncher.jar")) {
                    string folder = Up(p);
                    string cfg = ConfiguredRoot(folder) ?? ConfiguredRoot(Path.Combine(Store.Roam, ".tlauncher"));
                    p = cfg ?? (Directory.Exists(Path.Combine(folder,"versions")) ? folder : Path.Combine(Store.Roam,".minecraft"));
                } else if(Named(p,Last(Up(p))+".json") && Named(Up(Up(p)),"versions")) p=Up(p);
                else throw new IOException("Escolha a pasta do jogo ou o perfil do TLauncher.");
            }
            if(Named(p, ".tlauncher")) p = ConfiguredRoot(p) ?? Path.Combine(Store.Roam,".minecraft");
            if(Named(p,"mods") || Named(p,"config") || Named(p,"resourcepacks")) p = Up(p);
            p = Store.Root(p);
            if(Named(p,"versions")) return DefaultGame(Store.Root(Up(p)));
            if(Named(Up(p),"versions")) {
                Root(p);
                // Never put the modpack in a shared vanilla or base loader directory.
                if(Named(p,Mc) || Named(p,Neo)) return DefaultGame(Root(p));
                if(Named(p,Id) || File.Exists(JsonPath(p))) return p;
                throw new IOException("Escolha a pasta versions ou uma versão válida do TL MODS.");
            }
            if(Regex.IsMatch(p,@"\\versions\\",RegexOptions.IgnoreCase)) throw new IOException("Escolha a pasta da versão, sem subpastas.");
            return DefaultGame(p);
        }

        public static string Root(string game) {
            string path = Store.Root(game);
            var dir = Directory.GetParent(path);
            if(dir == null || dir.Parent == null || !Paths.Equals(dir.Name,"versions"))
                throw new IOException("Escolha a pasta versions do TLauncher ou o diretório de um perfil.");
            return Store.Root(dir.Parent.FullName);
        }

        public static string Exe(string root) {
            foreach(string dir in new [] {
                Path.Combine(Store.Roam, ".tlauncher"),
                Path.Combine(Store.Local,"Programs","TLauncher"),
                Path.Combine(Store.Local,"TLauncher"),
                Path.Combine(Store.Roam, "TLauncher"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"TLauncher"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"TLauncher"),
                Path.Combine(Store.Roam,".minecraft"), root
            }) {
                if(string.IsNullOrEmpty(dir) || !Path.IsPathRooted(dir)) continue;
                var exe = Path.Combine(dir,"TLauncher.exe");
                if(File.Exists(exe)) return exe;
            }
            return "";
        }

        static bool CanOffer(string game) {
            try {
                Existing(game);
                var mods = Store.Under(game,"mods");
                return !Directory.Exists(mods) || Install.IsPack(game) || !Directory.EnumerateFiles(mods,"*.jar").Any();
            } catch(IOException) {} catch(UnauthorizedAccessException) {} catch(ArgumentException) {} catch(NotSupportedException) {}
            return false;
        }

        public static void Detect(List<Target> targets) {
            string mc = Path.Combine(Store.Roam,".minecraft"), tl = Path.Combine(Store.Roam,".tlauncher");
            var roots = new List<string>();
            foreach(string place in new [] {tl,Path.Combine(Store.Local,".tlauncher"),mc}) {
                string cfg = ConfiguredRoot(place);
                if(!String.IsNullOrEmpty(cfg)) roots.Add(cfg);
            }
            bool oldPack = Directory.Exists(Path.Combine(mc,"versions",Id));
            if(oldPack || roots.Count==0 && (Directory.Exists(tl) || Exe(mc)!="" || File.Exists(Path.Combine(mc,"TLauncherProfiles.json")))) roots.Add(mc);
            foreach(string location in roots.Distinct(Paths)) {
                try {
                    string game = Game(location), root = Root(game), versions = Up(game);
                    if(CanOffer(game))
                        targets.Add(new Target("tl","TLauncher  ·  "+(Install.IsPack(game) ? "atualizar " : "criar ")+Last(game)+"  ·  "+root,game));
                    if(!Directory.Exists(versions)) continue;
                    foreach(string dir in Directory.EnumerateDirectories(versions)) {
                        if(Paths.Equals(dir,game) || Named(dir,Mc) || Named(dir,Neo)) continue;
                        if(!(File.Exists(Path.Combine(dir,"TLauncherAdditional.json")) || File.Exists(Path.Combine(dir,".abyssal","version.txt")))) continue;
                        if(CanOffer(dir)) targets.Add(new Target("tl","TL MODS  ·  "+Last(dir)+"  ·  "+root,dir));
                    }
                } catch(IOException) {} catch(UnauthorizedAccessException) {} catch(ArgumentException) {} catch(NotSupportedException) {}
            }
            targets.Add(new Target("tl","TLauncher  ·  escolher pasta do jogo, versões ou mods",""));
        }

        static Map Read(string file) {
            if(!File.Exists(file) || new FileInfo(file).Length>8388608) throw new IOException("Perfil ausente ou grande demais: "+Last(file));
            try {
                var result = Store.Json().Deserialize<Map>(File.ReadAllText(file));
                if(result!=null) return result;
            } catch(InvalidOperationException) {} catch(ArgumentException) {} catch(FormatException) {}
            throw new IOException("O perfil "+Last(file)+" não é válido. Escolha uma versão limpa ou confira o arquivo.");
        }

        static object Field(Map m, string key) { object v; return m!=null && m.TryGetValue(key,out v) ? v : null; }
        static string Str(Map m,string key) { return Field(m,key) as string; }
        static object[] Seq(object v) {
            var list = v as IList;
            return list == null ? new object[0] : list.Cast<object>().ToArray();
        }
        static object[] Args(Map profile,string kind) { return Seq(Field(Field(profile,"arguments") as Map,kind)); }
        static IEnumerable<string> Strings(IEnumerable<object> args) {
            foreach(object entry in args) {
                var opt = entry as Map;
                object v = opt == null ? entry : Field(opt,"value");
                if(v is string) yield return (string)v;
                else foreach(string s in Seq(v).OfType<string>()) yield return s;
            }
        }
        static string Argument(Map profile,string key) {
            var strings = Strings(Args(profile,"game")).ToList();
            int i = strings.IndexOf(key);
            if(strings.Any(a=>a.StartsWith(key+"=",StringComparison.Ordinal)) || (i>=0 && (i==strings.Count-1 || strings.LastIndexOf(key)!=i)))
                throw new IOException("O perfil contém argumentos ambíguos para "+key+".");
            return i<0 ? null : strings[i+1];
        }
        static bool Compatible(Map p) {
            var parent = Str(p,"inheritsFrom");
            string nf = Argument(p,"--fml.neoForgeVersion"), mc = Argument(p,"--fml.mcVersion"), launch = Argument(p,"--launchTarget");
            if((nf!=null && nf!=Loader) || (mc!=null && mc!=Mc) || (launch!=null && launch!="forgeclient")) return false;
            if(parent==Neo) return true;
            return (parent==Mc || (String.IsNullOrEmpty(parent) && mc==Mc)) && nf==Loader
                && launch=="forgeclient" && Str(p,"mainClass")=="cpw.mods.bootstraplauncher.BootstrapLauncher";
        }

        public static bool IsNative(string game) {
            string extra = Store.Under(game,"TLauncherAdditional.json");
            if(!File.Exists(extra)) return false;
            object pack=Field(Read(extra),"modpack");
            if(pack==null) return false;
            if(!(Field(pack as Map,"version") is Map)) throw new IOException("O TL MODS não terminou de criar o perfil. Confira a versão no TLauncher.");
            return true;
        }

        static bool Pinned(Map p, string game) {
            var dir=Argument(p,"--gameDir");
            return String.IsNullOrEmpty(Str(p,"inheritsFrom")) && dir!=null && Paths.Equals(dir.Replace('/','\\'),game)
                && !Strings(Args(p,"game")).Any(s=>s.Contains("$"+"{game_directory}"));
        }

        public static bool Existing(string game) {
            game=Store.Root(game);
            Root(game);
            if(Named(game,Mc) || Named(game,Neo)) throw new IOException("Escolha o perfil Abyssal Souls em vez da versão base.");
            string file=JsonPath(game);
            bool native=IsNative(game);
            if(!File.Exists(file)) {
                if(!Named(game,Id) || native || File.Exists(JarPath(game)) && !Install.IsPack(game))
                    throw new IOException("Perfil TL ausente ou incompleto. Escolha a pasta versions.");
                return false;
            }
            var p=Read(file);
            if(!Paths.Equals(Last(game),Str(p,"id")) || !Compatible(p))
                throw new IOException("Escolha uma versão TL MODS com Minecraft 1.21.1 e NeoForge 21.1.268 ou a pasta versions para criar o perfil.");
            if(native) {
                var dir=Argument(p,"--gameDir");
                if(dir!=null && dir!="$"+"{game_directory}" && !Pinned(p,game))
                    throw new IOException("Esse perfil TL MODS inicia em outra pasta. Escolha a pasta versions para criar um perfil separado.");
            } else if(!Named(game,Id) && !Pinned(p,game)) {
                throw new IOException("Essa versão usa os mods globais. Selecione a pasta versions ou uma versão criada pelo TL MODS.");
            }
            return true;
        }
        // Keep platform/classifier variants (e.g. LWJGL's natives-windows-x86
        // and natives-windows-arm64). Only the matching artifact is superseded.
        static string Artifact(object lib) {
            string name=Str(lib as Map,"name");
            if(String.IsNullOrEmpty(name)) throw new IOException("Biblioteca sem identificação no perfil.");
            var fields=name.Split(':');
            if(fields.Length<3) throw new IOException("Biblioteca inválida no perfil: "+name);
            return fields[0]+":"+fields[1]+":"+string.Join(":",fields.Skip(3));
        }

        static Map Flatten(Map vanilla, Map neo, string game, int ramMB) {
            if(Str(vanilla,"id")!=Mc || Str(neo,"id")!=Neo || Str(neo,"inheritsFrom")!=Mc || !Compatible(neo))
                throw new IOException("Os arquivos do NeoForge não correspondem ao Minecraft 1.21.1.");
            if(game.Contains("$"+"{")) throw new IOException("Escolha um caminho sem variáveis de inicialização.");
            Map result = new Map(vanilla);
            result["id"]=Last(game);
            result["mainClass"]=Str(neo,"mainClass");
            result["type"]="release";
            result.Remove("inheritsFrom");
            result.Remove("jar");
            result.Remove("minecraftArguments");
            object[] baseLib=Seq(Field(vanilla,"libraries")), neoLib=Seq(Field(neo,"libraries"));
            var overrides=new HashSet<string>(neoLib.Select(Artifact),StringComparer.Ordinal);
            if(!overrides.Contains("net.neoforged.fancymodloader:loader:") || !baseLib.Any(x=>Artifact(x)=="com.mojang:authlib:"))
                throw new IOException("O perfil do Minecraft ou do NeoForge está incompleto.");
            result["libraries"]=baseLib.Where(x=>!overrides.Contains(Artifact(x))).Concat(neoLib).ToArray();
            object[] gameArgs=Args(vanilla,"game").Concat(Args(neo,"game")).ToArray();
            int at=Array.IndexOf(gameArgs,"--gameDir");
            if(at<0 || at+1>=gameArgs.Length || Argument(vanilla,"--gameDir")!="$"+"{game_directory}" || Argument(neo,"--gameDir")!=null)
                throw new IOException("O perfil não permite definir uma única pasta do jogo.");
            // Literal forward-slash paths remain a single JSON argument even when
            // Windows usernames contain spaces or accents.
            gameArgs[at+1]=game.Replace('\\','/');
            var jvm=Args(vanilla,"jvm").Concat(Args(neo,"jvm")).ToList();
            if(ramMB>=1024 && ramMB<=65536) {
                jvm.RemoveAll(v=>v is string && ((string)v).StartsWith("-Xmx",StringComparison.Ordinal));
                jvm.Add("-Xmx"+ramMB+"M");
            }
            result["arguments"]=new Map { {"game",gameArgs}, {"jvm",jvm} };
            if(!Pinned(result,game) || !Compatible(result)) throw new IOException("O perfil não aponta para a versão selecionada.");
            return result;
        }

        static bool IsClient(string file) { return Bootstrap.Matches(file,ClientHash,ClientBytes,true); }

        public static void Stage(string game, string prepared, Action<string,string> add) {
            Stage(game,prepared,add,0);
        }
        public static void Stage(string game, string prepared, Action<string,string> add, int ramMB) {
            Stage(game,prepared,add,ramMB,delegate {},delegate(int n,string msg) {});
        }
        public static void Stage(string game, string prepared, Action<string,string> add, int ramMB,
                                 Action check, Action<int,string> progress) {
            game=Store.Root(game);
            prepared=Store.Root(prepared);
            string root=Root(game);
            check();
            // Never forge TL MODS metadata or overwrite a native pack definition.
            // Its own launcher resolves the placeholder to this profile's folder.
            if(Existing(game)) {
                if(IsNative(game) || !Named(game,Id)) return;
                if(ramMB==0){
                    var mem=Strings(Args(Read(JsonPath(game)),"jvm")).LastOrDefault(x=>Regex.IsMatch(x,@"^-Xmx\d{1,5}[gGmM]$"));
                    if(mem!=null)ramMB=int.Parse(mem.Substring(4,mem.Length-5))*(mem.EndsWith("G",StringComparison.OrdinalIgnoreCase)?1024:1);
                }
            }
            string meta=Vanilla(prepared,".json");
            if(!File.Exists(meta)) {
                string installed=Vanilla(root,".json");
                if(Bootstrap.Matches(installed,MetaHash,MetaBytes,true)) meta=installed;
                else {
                    meta=Store.Under(prepared,"mc.json");
                    Bootstrap.Download(MetaUrl,meta,MetaBytes,MetaHash,true,check,progress,"Perfil 1.21.1");
                }
            }
            var profile=Flatten(Read(meta),Read(Store.Under(prepared,"versions/"+Neo+"/"+Neo+".json")),game,ramMB);
            string jar=JarPath(game);
            if(!IsClient(jar)) {
                string source=Vanilla(prepared,".jar");
                if(!IsClient(source) || Paths.Equals(prepared,root)) {
                    source=Store.Under(prepared,"mc.jar");
                    var local=Vanilla(root,".jar");
                    if(IsClient(local)) File.Copy(local,source,true);
                    else Bootstrap.Download(ClientUrl,source,ClientBytes,ClientHash,true,check,progress,"Minecraft 1.21.1");
                }
                if(!IsClient(source)) throw new IOException("O cliente Minecraft 1.21.1 não passou na verificação.");
                add(source,Last(jar));
            }
            check();
            var output=Store.Under(prepared,"tl.json");
            File.WriteAllText(output,Store.Json().Serialize(profile),new UTF8Encoding(false));
            if(!Pinned(Read(output),game)) throw new IOException("Não foi possível fixar a pasta de mods na versão.");
            add(output,Last(JsonPath(game)));
        }

        public static void Verify(string game) {
            game=Store.Root(game);
            if(!Existing(game)) throw new IOException("Perfil do TLauncher ausente.");
            if(!IsNative(game)) {
                var profile=Read(JsonPath(game));
                if(!Pinned(profile,game) || !IsClient(JarPath(game)))
                    throw new IOException("A versão não aponta para os mods ou o cliente 1.21.1 está incompleto. Use Corrigir.");
            }
            if(!Directory.Exists(Store.Under(game,"mods"))) throw new IOException("A pasta de mods da versão não foi criada.");
        }
    }
}
