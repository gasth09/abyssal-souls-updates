using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Souls
{
	public partial class Install
	{
		private class Change
		{
			public string Stage;

			public string Dest;

			public string Backup;

			public bool Moved;

			public bool Placed;
		}

		public class Components
		{
			public Component[] components;
		}

		public class Component
		{
			public string uid;

			public string version;
		}

		public Index Built = Store.Validate(Store.Json().Deserialize<Index>(Store.Text("catalog.json")));

		public Index Latest = Store.Signed(Store.Asset("release.as"));

		public string Channel = Store.DefaultChannel;

		public string Java;

		public string Backup;

		public Action<int, string> Progress = delegate
		{
		};

		public string OfficialRoot = Path.Combine(Store.Roam, ".minecraft");

		public string Archive = Assembly.GetExecutingAssembly().Location;

		public int Copied;

		public int Saved;

		public int Unchanged;

		public int Preserved;

		public int Downloaded;

		public volatile bool Cancel;

		public long BaseBytes;

		public int BaseRequests;

		public Action<int> CommitHook;

		private readonly List<Change> pending = new List<Change>();

		private string stage;

		private string game;

		private string slot;

		private int serial;

		private Target current;
        public int Ram, Reused;
        public int Level=-1;
        public bool Duplicates;
        public IEnumerable<string> ReuseRoots;
        public Action VerifyHook;
        public string Report="";
        private bool removing;
        private bool keepStage;

		public Index Selected
		{
			get
			{
				if (Latest == null || !(new Version(Latest.version) > new Version(Built.version)))
				{
					return Built;
				}
				return Latest;
			}
		}

		public void Updates(string channel)
		{
			Latest = Store.Channel(channel);
			Channel = channel;
		}

		private string Temp()
		{
			return Path.Combine(stage, serial++.ToString());
		}

		private string PutBytes(byte[] b)
		{
			string text = Temp();
			File.WriteAllBytes(text, b);
			return text;
		}

		private void Add(string file, string root, string rel, string area)
		{
			string text = Store.Under(root, rel);
			if (Directory.Exists(text))
			{
				throw new IOException("Existe uma pasta no lugar de um arquivo: " + text);
			}
			if (file == null || !File.Exists(text) || new FileInfo(file).Length != new FileInfo(text).Length || !(Store.HashFile(file) == Store.HashFile(text)))
			{
				string backup = (File.Exists(text) ? Store.Under(game, slot + "/" + area + "/" + rel) : null);
				pending.Add(new Change
				{
					Stage = file,
					Dest = text,
					Backup = backup
				});
			}
		}

		private void Check()
		{
			if (Cancel)
			{
				throw new OperationCanceledException("Instalação cancelada.");
			}
		}

		private void Commit()
		{
			try
			{
				int num = 0;
				foreach (Change item in pending)
				{
					Check();
					if (CommitHook != null)
					{
						CommitHook(num);
					}
					if (File.Exists(item.Dest))
					{
						if (item.Backup == null)
						{
							throw new IOException("Um arquivo mudou durante a instalação. Feche o jogo e tente novamente.");
						}
						Directory.CreateDirectory(Path.GetDirectoryName(item.Backup));
						File.Move(item.Dest, item.Backup);
						item.Moved = true;
						Saved++;
					}
					if (item.Stage != null)
					{
						Directory.CreateDirectory(Path.GetDirectoryName(item.Dest));
						File.Move(item.Stage, item.Dest);
						item.Placed = true;
						Copied++;
					}
					num++;
					if (num % 12 == 0 || num == pending.Count)
					{
						Progress(88 + 11 * num / pending.Count, "Aplicando arquivos  ·  " + num + " de " + pending.Count);
					}
				}
                if(!removing) {
                    Progress(99,"Conferindo o perfil e os mods instalados…");
                    ValidateInstall();
                    if(VerifyHook!=null)VerifyHook();
                }
			}
			catch (Exception innerException)
			{
				List<string> list = new List<string>();
				foreach (Change item2 in Enumerable.Reverse(pending))
				{
					try
					{
						if (item2.Placed)
						{
							File.Move(item2.Dest, item2.Stage);
						}
						if (item2.Moved)
						{
							File.Move(item2.Backup, item2.Dest);
						}
					}
					catch
					{
						list.Add(item2.Dest);
					}
				}
				if (list.Count > 0)
				{
					keepStage=true;throw new IOException("Confira os arquivos em " + Backup + ". Não consegui restaurar " + list[0], innerException);
				}
				throw;
			}
		}

		private int FileState(string game, Item e, bool repair)
		{
			string path = Store.Under(game, e.path);
			if (Store.Matches(path, e))
			{
				return 1;
			}
            if(e.path=="config/ftbultimine-server.snbt" || e.path=="config/advanced_ae-common.toml" ||
               e.path=="config/appliedagristics-server.toml" || e.path=="config/mysticalagriculture-common.toml" ||
               e.path=="config/easy_villagers-server.toml" || e.path=="config/moremekanismprocessing-common.toml" ||
               e.path.StartsWith("config/mysticalcustomization/")) return 0;
            if(!repair && e.path=="config/DistantHorizons.toml" && File.Exists(path))return 2;
			if (File.Exists(path) && (e.path == "options.txt" || e.path == "servers.dat" || (!repair && e.path.StartsWith("config/") && !e.path.StartsWith("config/ftbquests/quests/") && e.path != "config/sable-common.toml" && e.path != "config/simulated-server.toml" && e.path != "config/aeronauticadditions-common.toml" && e.path != "config/godwand-server.json" && e.path != "config/godwand-client.json" && e.path != "config/DistantHorizons.toml" && e.path != "config/reimagined-intro.json" && e.path != "config/bettersearch.json" && !e.path.StartsWith("config/cristellib/bookofdragons/"))))
			{
				return 2;
			}
			return 0;
		}

		private void Prism()
		{
			string root = Store.Root(Path.GetDirectoryName(game));
			if (!new string[2] { "minecraft", ".minecraft" }.Contains(Path.GetFileName(game), StringComparer.OrdinalIgnoreCase))
			{
				throw new IOException("Selecione a pasta minecraft ou .minecraft da instância.");
			}
			string path = Store.Under(root, "mmc-pack.json");
			if (File.Exists(path))
			{
				Components components = Store.Json().Deserialize<Components>(File.ReadAllText(path));
				if (components.components == null || !components.components.Any((Component x) => x.uid == "net.minecraft" && x.version == "1.21.1") || !components.components.Any((Component x) => x.uid == "net.neoforged" && x.version == "21.1.268") || components.components.Any((Component x) => x.uid == "net.minecraftforge" || x.uid == "net.fabricmc.fabric-loader" || x.uid == "org.quiltmc.quilt-loader"))
				{
					throw new IOException("Essa instância usa outra versão. Escolha uma nova instância do Prism.");
				}
			}
			else
			{
				Add(PutBytes(Store.Asset("mmc.json")), root, "mmc-pack.json", "instancia");
			}
            string cfgPath = Store.Under(root, "instance.cfg");
            var cfg = File.Exists(cfgPath) ? File.ReadAllLines(cfgPath).ToList() : new System.Collections.Generic.List<string> { "[General]", "InstanceType=OneSix", "name=Abyssal Souls", "iconKey=default" };
            var settings=new Dictionary<string,string>{
                {"OverrideJavaLocation","true"},{"AutomaticJava","false"},{"JavaPath",Java.Replace('\\','/')}};
            if(Ram>0 || !File.Exists(cfgPath)){
                settings["OverrideMemory"]="true";settings["MinMemAlloc"]="1024";settings["MaxMemAlloc"]=(Ram>0?Ram:4096).ToString();
            }
            int section=cfg.FindIndex(l=>l.Trim()=="[General]");
            if(section<0) {cfg.Insert(0,"[General]"); section=0;}
            int end=cfg.FindIndex(section+1,l=>l.TrimStart().StartsWith("["));if(end<0)end=cfg.Count;
            for(int j=end-1;j>section;j--) if(settings.ContainsKey(cfg[j].Split('=')[0].Trim()))cfg.RemoveAt(j);
            cfg.InsertRange(section+1,settings.Select(k=>k.Key+"="+k.Value));
            Add(PutBytes(Encoding.UTF8.GetBytes(String.Join("\n", cfg) + "\n")), root, "instance.cfg", "instancia");
		}

		public static void RemoveScratch(string path)
		{
			if (!Directory.Exists(path))
			{
				return;
			}
			string[] files = Directory.GetFiles(path);
			string[] array = files;
			foreach (string path2 in array)
			{
				File.Delete(path2);
			}
			string[] directories = Directory.GetDirectories(path);
			string[] array2 = directories;
			foreach (string path3 in array2)
			{
				if ((File.GetAttributes(path3) & FileAttributes.ReparsePoint) != 0)
				{
					throw new IOException("Link inesperado.");
				}
				RemoveScratch(path3);
			}
			Directory.Delete(path);
		}

        const string Receipt=".abyssal/neoforge-21.1.268-v4.json";
        private bool LoaderReady(string root,bool tl)
        {
            try{
                var receipt=Store.Under(game,Receipt);
                if(!File.Exists(receipt)||new FileInfo(receipt).Length>1024*1024)return false;
                var items=Store.Json().Deserialize<Item[]>(File.ReadAllText(receipt));
                string profile=tl?"versions/"+Path.GetFileName(game)+"/"+Path.GetFileName(game)+".json":"";
                if(!items.Any(i=>i.path=="versions/neoforge-21.1.268/neoforge-21.1.268.json") ||
                   !items.Any(i=>i.path.StartsWith("libraries/net/neoforged/")) ||
                   (tl&&!items.Any(i=>i.path==profile)))return false;
                foreach(var i in items){
                    Check();
                    if(!i.path.StartsWith("libraries/")&&!i.path.StartsWith("versions/1.21.1/")&&
                       !i.path.StartsWith("versions/neoforge-21.1.268/")&&i.path!=profile)return false;
                    if(!Store.Matches(Store.Under(root,i.path),i))return false;
                }
                if(tl)TL.Verify(game);
                return true;
            }catch(OperationCanceledException){throw;}catch{return false;}
        }
        static Item Record(string path,string source){
            return new Item{path=path,size=new FileInfo(source).Length,sha512=Store.HashFile(source)};
        }
		private void Official(bool manual, bool tl,bool repair)
		{
			string text = tl ? TL.Root(game) : Store.Root(manual ? game : OfficialRoot);
			string text2 = String.IsNullOrWhiteSpace(current.Profile) ? Store.Profile(text) : current.Profile;
            if(!tl&&text2!=null){
                string filename=Path.GetFileName(text2);
                if(!new[]{"launcher_profiles.json","launcher_profiles_microsoft_store.json"}.Contains(filename,StringComparer.OrdinalIgnoreCase) ||
                   !String.Equals(Store.Under(text,filename),text2,StringComparison.OrdinalIgnoreCase)) throw new IOException("O arquivo de perfis não pertence ao launcher selecionado.");
            }
            if (string.IsNullOrEmpty(Java))
			{
				throw new IOException("Instale o Java 21 de 64 bits e abra o instalador novamente.");
			}
			if (!manual && !game.Equals(Path.Combine(text, "instances\\Abyssal-Souls"), StringComparison.OrdinalIgnoreCase) && !KnownProfile(text2,game))
			{
				throw new IOException("Use o diretório separado do perfil oficial.");
			}
            Progress(4,"Conferindo NeoForge 21.1.268…");
            if(repair || (tl&&Ram!=0&&!TL.IsNative(game)) || !LoaderReady(text,tl))PrepareLoader(text,tl);
            if(tl)return;
            OfficialProfile(text,text2);
        }
        void PrepareLoader(string text,bool tl){
            var manifest=new List<Item>();
			Progress(4, "Preparando NeoForge 21.1.268  ·  requer internet");
			string text3 = Path.Combine(stage, "nf");
			Directory.CreateDirectory(text3);
			string text4 = Path.Combine(stage, "neoforge.jar");
			File.Copy(Bootstrap.EnsureNeo(Progress, Check), text4);
			File.WriteAllText(Path.Combine(text3, "launcher_profiles.json"), "{\"profiles\":{}}");
			string text5 = Store.Under(game, ".abyssal/neoforge.log");
			string arguments = "-Djava.awt.headless=true -jar \"" + text4 + "\" --installClient \"" + text3 + "\"";
			ProcessStartInfo processStartInfo = new ProcessStartInfo(Java, arguments);
			processStartInfo.WorkingDirectory = stage;
			processStartInfo.CreateNoWindow = true;
			processStartInfo.UseShellExecute = false;
			processStartInfo.RedirectStandardError = true;
			processStartInfo.RedirectStandardOutput = true;
			ProcessStartInfo processStartInfo2 = processStartInfo;
			string[] array = new string[4] { "JAVA_TOOL_OPTIONS", "JDK_JAVA_OPTIONS", "_JAVA_OPTIONS", "CLASSPATH" };
			string[] array2 = array;
			foreach (string key in array2)
			{
				processStartInfo2.EnvironmentVariables.Remove(key);
			}
			Process process = new Process();
			process.StartInfo = processStartInfo2;
			using (Process process2 = process)
			{
				StreamWriter file = new StreamWriter(text5, false, Encoding.UTF8);
				try
				{
					DataReceivedEventHandler value = delegate(object o, DataReceivedEventArgs e)
					{
						if (e.Data != null)
						{
							lock (file)
							{
								file.WriteLine(e.Data);
							}
						}
					};
					process2.OutputDataReceived += value;
					process2.ErrorDataReceived += value;
					process2.Start();
					process2.BeginOutputReadLine();
					process2.BeginErrorReadLine();
					Stopwatch stopwatch = Stopwatch.StartNew();
					while (!process2.WaitForExit(750))
					{
						if (Cancel || stopwatch.Elapsed.TotalMinutes > 12.0)
						{
							try
							{
								process2.Kill();
							}
							catch
							{
							}
							process2.WaitForExit();
							Check();
							throw new IOException("NeoForge demorou demais. Veja " + text5);
						}
						Progress(Math.Min(19, 5 + (int)stopwatch.Elapsed.TotalSeconds / 4), "Instalando NeoForge  ·  " + (int)stopwatch.Elapsed.TotalSeconds + " s");
					}
					process2.WaitForExit();
					if (process2.ExitCode != 0 || !File.Exists(Path.Combine(text3, "versions\\neoforge-21.1.268\\neoforge-21.1.268.json")))
					{
						throw new IOException("O NeoForge não concluiu. Confira a internet e o arquivo " + text5);
					}
				}
				finally
				{
					if (file != null)
					{
						((IDisposable)file).Dispose();
					}
				}
			}
			string[] array3 = new string[2] { "versions", "libraries" };
			string[] array4 = array3;
			foreach (string path in array4)
			{
				string path2 = Path.Combine(text3, path);
				string[] files = Directory.GetFiles(path2, "*", SearchOption.AllDirectories);
				string[] array5 = files;
				foreach (string text6 in array5)
				{
					string text7 = text6.Substring(text3.Length + 1).Replace('\\', '/');
					if(tl && text7.StartsWith("versions/") && !text7.StartsWith("versions/neoforge-21.1.268/")) continue;
                    string path3 = Store.Under(text, text7);
					if (File.Exists(path3) && Store.HashFile(path3) != Store.HashFile(text6) && !text7.Contains("neoforge-21.1.268"))
					{
						throw new IOException("Biblioteca compartilhada diferente. O original foi preservado: " + text7);
					}
                    manifest.Add(Record(text7,text6));
					Add(text6, text, text7, "launcher");
				}
			}
			if(tl) {
                TL.Stage(game,text3,delegate(string source,string rel){Add(source,game,rel,"jogo");},Ram,Check,Progress);
                string id=Path.GetFileName(game);
                var file=Store.Under(game,id+".json");
                var change=pending.Find(c=>c.Dest.Equals(file,IC));
                manifest.Add(Record("versions/"+id+"/"+id+".json",change==null?file:change.Stage));
            }
            WriteSetting(Receipt,Store.Json().Serialize(manifest));
        }
        void OfficialProfile(string text,string text2){
            if (text2 == null) text2 = Store.Under(text, "launcher_profiles.json");
            Dictionary<string, object> dictionary = File.Exists(text2) ? Store.Json().Deserialize<Dictionary<string, object>>(File.ReadAllText(text2)) : new Dictionary<string,object>();
			object value2;
			if (!dictionary.TryGetValue("profiles", out value2))
			{
				object obj2 = (dictionary["profiles"] = new Dictionary<string, object>());
				value2 = obj2;
			}
			Dictionary<string, object> dictionary3 = value2 as Dictionary<string, object>;
			if (dictionary3 == null)
			{
				throw new IOException("Formato de perfil desconhecido.");
			}
			string profileKey="abyssal-souls-neo";
            object prev;var profile = dictionary3.TryGetValue(profileKey,out prev)?prev as Dictionary<string,object>:null;
            if(prev!=null && (profile==null||!PointsTo(profile,game)))throw new IOException("Já existe um perfil Abyssal Souls em outro diretório. Selecione esse perfil.");
            if(profile==null) profile=new Dictionary<string,object>();
            profile["type"]="custom";profile["name"]="Abyssal Souls";profile["gameDir"]=game;
            profile["lastVersionId"]="neoforge-21.1.268";profile["javaDir"]=Java;profile["icon"]="Ender_Eye";
            if(Ram>0) {
                object args; string jvm=profile.TryGetValue("javaArgs",out args)?Convert.ToString(args):"";
                profile["javaArgs"]=(System.Text.RegularExpressions.Regex.Replace(jvm,@"(?i)(?:^|\s)-Xm[xs]\d+[mgk]?(?=\s|$)","").Trim()+" -Xmx"+Ram+"M").Trim();
            }
            dictionary3[profileKey]=profile;
            current.Profile=text2;
            Add(PutBytes(Encoding.UTF8.GetBytes(Store.Json().Serialize(dictionary))), text, Path.GetFileName(text2), "launcher");
		}

		public static bool IsPack(string path)
		{
			string path2 = Path.Combine(path, "mods");
			if (!File.Exists(Path.Combine(path, ".abyssal\\version.txt")))
			{
				if (Directory.Exists(path2))
				{
					return Directory.GetFiles(path2, "abyssalui-*.jar").Length > 0;
				}
				return false;
			}
			return true;
		}

		public void Run(Target target, bool repair)
		{
			ResetRun(target);
            Index selected = Selected;
			game = Store.Root(target.Path);
            if(target.Mode=="tl"){TL.Root(game);TL.Existing(game);}
            if(target.Mode=="official"||target.Mode=="sk")OfficialRoot=Store.Root(current.LauncherRoot);
            if(target.Mode=="instance"&&!Directory.Exists(game))throw new IOException("Escolha a pasta de uma instância já criada.");
            if(!new[]{"prism","multi","official","manual","tl","sk","instance"}.Contains(target.Mode)) throw new IOException("Escolha um launcher suportado.");
            if(Ram<0||Ram>32768||(Ram!=0&&Ram<2048)||Level< -1||Level>3)throw new IOException("Revise as opções de desempenho.");
            GuardGame(game);
			Check();
			if (new string[7]
			{
				Store.Home,
				Store.Local,
				Store.Roam,
				Store.App,
				Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
				Environment.GetFolderPath(Environment.SpecialFolder.Windows),
				Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
			}.Contains(game, StringComparer.OrdinalIgnoreCase) || new string[6] { "mods", "config", "resourcepacks", "versions", "saves", "instances" }.Contains(Path.GetFileName(game), StringComparer.OrdinalIgnoreCase))
			{
				throw new IOException("Escolha a pasta de jogo da instância, onde ficam mods e config.");
			}
			string path = Store.Under(game, "mods");
			if (Directory.Exists(path) && Directory.GetFiles(path, "*.jar").Length > 0 && !IsPack(game))
			{
				throw new IOException("Essa pasta já tem outro conjunto de mods. Escolha uma instância limpa para evitar conflitos.");
			}
			if (repair && !IsPack(game))
			{
				throw new IOException("Selecione uma instalação do Abyssal Souls para reparar.");
			}
			string path2 = Store.Under(game, ".abyssal/version.txt");
			if (File.Exists(path2) && new Version(File.ReadAllText(path2).Trim()) > new Version(selected.version))
			{
				throw new IOException("A versão instalada é mais nova. Selecione seu canal de atualização antes de reparar.");
			}
			if (File.Exists(Path.Combine(game, "server.properties")) || File.Exists(Path.Combine(game, "eula.txt")))
			{
				throw new IOException("Esta parece ser uma pasta de servidor. Selecione o cliente.");
			}
			if (game.Length > 146)
			{
				throw new IOException("Escolha uma pasta mais curta para manter espaço para os backups.");
			}
			string pathRoot = Path.GetPathRoot(game);
			if (new DriveInfo(pathRoot).AvailableFreeSpace < 120000000)
                throw new IOException("Libere espaço no disco de destino.");
            string text = Guid.NewGuid().ToString("N").Substring(0, 8);
			slot = ".abyssal/backup/" + DateTime.Now.ToString("yyMMdd-HHmmss") + "-" + text;
			Backup = Store.Under(game, slot);
			stage = Store.Under(game, ".abyssal/tmp-" + text);
			Directory.CreateDirectory(Path.GetDirectoryName(stage));
			using (new FileStream(Store.Under(game, ".abyssal/install.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1024, FileOptions.DeleteOnClose))
			{
				Directory.CreateDirectory(stage);
				try
				{
					Java = Bootstrap.Java21(Java) ? Java : Bootstrap.EnsureJava(Progress, Check);
                    using (FileStream src = File.OpenRead(Archive))
					{
						if (target.Mode=="prism"||target.Mode=="multi")Prism();
                        if (target.Mode=="official"||target.Mode=="sk")Official(false,false,repair);
                        if (target.Mode=="manual"||target.Mode=="tl")Official(true,target.Mode=="tl",repair);
                        int num=20;
                        Progress(num, "Comparando arquivos existentes…");
						Dictionary<string, int> states = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
						
						Item[] files = selected.files;
						foreach (Item item in files)
						{
							Check();
							int num3 = FileState(game, item, repair);
							states.Add(item.path, num3);
							if(num3==1 && (item.path.StartsWith("mods/") || item.path.StartsWith("config/"))) Check();
                        }
                        var roots=ReuseRoots??Store.Detect().Where(t=>t.Path!=""&&IsPack(t.Path)).Select(t=>t.Path);
                        var dl=new Downloader(stage,Built,Channel,Check,Progress,roots.Where(x=>!String.IsNullOrWhiteSpace(x)&&!x.Equals(game,StringComparison.OrdinalIgnoreCase)));
                        dl.Plan(selected.files.Where(e=>states[e.path]==0));
                        long need=dl.StageSize+64000000L;
                        string cacheDrive=Path.GetPathRoot(Store.Local);
                        if(pathRoot.Equals(cacheDrive,StringComparison.OrdinalIgnoreCase))need+=dl.CacheSize;
                        else if(new DriveInfo(cacheDrive).AvailableFreeSpace<dl.CacheSize+40000000L)throw new IOException("Libere espaço para os downloads no disco "+cacheDrive);
                        if(new DriveInfo(pathRoot).AvailableFreeSpace<need)throw new IOException("Espaço insuficiente. São necessários "+(need/1048576+1)+" MB livres.");
                        Progress(num,"Download previsto · "+(dl.Needed/1048576.0).ToString("0.0")+" MB");
                        HashSet<string> hashSet = new HashSet<string>(selected.files.Select((Item e) => e.path), StringComparer.OrdinalIgnoreCase);
                        foreach (Item item3 in selected.files)
                        {
                            Check();
                            if (states[item3.path] == 1)
							{
								Unchanged++;
								continue;
							}
							if (states[item3.path] == 2)
							{
								Preserved++;
								continue;
							}
							string text2=Temp();
                            dl.Fetch(item3,text2);
                            Downloaded=dl.Downloaded;BaseBytes=dl.BaseBytes;BaseRequests=dl.BaseRequests;Reused=dl.Reused;
                            if(!Store.Matches(text2,item3))throw new IOException("Falha ao verificar "+item3.path);
                            Add(text2,game,item3.path,"jogo");
                        }
                        DetectConflicts(selected,hashSet);
                        if(Level>=0) {
                            Tune("options.txt",Tuning.Update);
                            Tune("config/DistantHorizons.toml",Tuning.Distance);
                            string q="config/tide-quality.txt";
                            WriteSetting(q,(Level==0?"0":Level==3?"2":"1"));
                        }
                        Add(PutBytes(Encoding.UTF8.GetBytes(Store.Json().Serialize(selected.files))), game, ".abyssal/managed.json", "estado");
						Add(PutBytes(Encoding.UTF8.GetBytes(selected.version)), game, ".abyssal/version.txt", "estado");
					}
					Check();
					Commit();
					Progress(100, "Abyssal Souls " + selected.version + " instalado.");
				}
				finally
				{
					try
					{
						if (!keepStage && stage.StartsWith(game + "\\.abyssal\\tmp-", StringComparison.OrdinalIgnoreCase))
						{
							RemoveScratch(stage);
						}
					}
					catch
					{
					}
				}
			}
		}
	}
}
