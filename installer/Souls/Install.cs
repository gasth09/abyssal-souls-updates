using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Souls
{
	public class Install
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

		public Index Latest;

		public string Channel;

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

		private RemoteBase remoteBase;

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
					throw new IOException("Confira os arquivos em " + Backup + ". Não consegui restaurar " + list[0], innerException);
				}
				throw;
			}
		}

		private void Embedded(FileStream src, Item e, string dst)
		{
			if (remoteBase == null)
			{
				throw new IOException("Download não preparado.");
			}
			remoteBase.Fetch(e, dst);
			BaseBytes = remoteBase.Bytes;
			BaseRequests = remoteBase.Requests;
			Downloaded++;
		}

		private static int FileState(string game, Item e, bool repair)
		{
			string path = Store.Under(game, e.path);
			if (Store.Matches(path, e))
			{
				return 1;
			}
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
            string[] keys = { "OverrideJavaLocation", "JavaPath", "AutomaticJava" };
            cfg.RemoveAll(line => keys.Any(key => line.StartsWith(key + "=")));
            cfg.Add("OverrideJavaLocation=true");
            cfg.Add("AutomaticJava=false");
            cfg.Add("JavaPath=" + Java.Replace('\\', '/'));
            if (!File.Exists(cfgPath)) { cfg.Add("OverrideMemory=true"); cfg.Add("MinMemAlloc=1024"); cfg.Add("MaxMemAlloc=6144"); }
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

		private void Official(FileStream src, bool manual, bool tl=false)
		{
			string text = tl ? TL.Root(game) : Store.Root(manual ? game : OfficialRoot);
			string text2 = Store.Profile(text);
			if (text2 == null && !manual)
			{
				throw new IOException("Abra o Minecraft Launcher oficial uma vez e feche-o antes da instalação.");
			}
			if (string.IsNullOrEmpty(Java))
			{
				throw new IOException("Instale o Java 21 de 64 bits e abra o instalador novamente.");
			}
			if (!manual && !game.Equals(Path.Combine(text, "instances\\Abyssal-Souls"), StringComparison.OrdinalIgnoreCase))
			{
				throw new IOException("Use o diretório separado do perfil oficial.");
			}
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
					Add(text6, text, text7, "launcher");
				}
			}
			if(tl) {
                if(!TL.Existing(game)) {
                    var profile=Store.Json().Deserialize<Dictionary<string,object>>(File.ReadAllText(Path.Combine(text3,"versions/neoforge-21.1.268/neoforge-21.1.268.json")));
                    profile["id"]=TL.Id;
                    Add(PutBytes(Encoding.UTF8.GetBytes(Store.Json().Serialize(profile))),game,TL.Id+".json","jogo");
                }
                return;
            }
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
			dictionary3["abyssal-souls-neo"] = new Dictionary<string, object>
			{
				{ "type", "custom" },
				{ "name", "Abyssal Souls" },
				{ "gameDir", game },
				{ "lastVersionId", "neoforge-21.1.268" },
				{ "javaDir", Java },
				{ "icon", "Ender_Eye" }
			};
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
			Index selected = Selected;
			game = Store.Root(target.Path);
            if(target.Mode=="tl"){TL.Root(game);TL.Existing(game);}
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
			if (game.Length > 133)
			{
				throw new IOException("Escolha uma pasta mais curta para manter espaço para os backups.");
			}
			string pathRoot = Path.GetPathRoot(game);
			if (new DriveInfo(pathRoot).AvailableFreeSpace < ((target.Mode == "official") ? 1700000000 : (selected.files.Sum((Item x) => x.size) + 120000000)))
			{
				throw new IOException("Libere espaço no disco de destino. Recomendamos pelo menos 2 GB.");
			}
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
                    Bootstrap.EnsureNeo(Progress, Check);
                    using (FileStream src = File.OpenRead(Archive))
					{
						remoteBase = new RemoteBase(stage, Built, Check);
						if (target.Mode == "prism")
						{
							Prism();
						}
						if (target.Mode == "official")
						{
							Official(src, false);
						}
						if (target.Mode == "manual" || target.Mode=="tl") Official(src, true, target.Mode=="tl");
                        int num = ((target.Mode == "official" || target.Mode == "manual" || target.Mode=="tl") ? 20 : 3);
						Dictionary<string, Item> dictionary = (from e in Built.files
							group e by e.sha512).ToDictionary((IGrouping<string, Item> g) => g.Key, (IGrouping<string, Item> g) => g.First());
						Progress(num, "Comparando arquivos existentes…");
						Dictionary<string, int> states = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
						List<Item> list = new List<Item>();
						Item[] files = selected.files;
						foreach (Item item in files)
						{
							Check();
							int num3 = FileState(game, item, repair);
							states.Add(item.path, num3);
							Item value;
							if (num3 == 0 && dictionary.TryGetValue(item.sha512, out value))
							{
								list.Add(value);
							}
						}
						remoteBase.Plan(list);
						long num4 = selected.files.Where((Item e) => states[e.path] == 0).Sum((Item e) => e.size);
						Progress(num, "Transferência necessária: " + ((double)num4 / 1048576.0).ToString("0.0") + " MB");
						HashSet<string> hashSet = new HashSet<string>(selected.files.Select((Item e) => e.path), StringComparer.OrdinalIgnoreCase);
						List<string> list2 = (from x in Built.files
							where x.path.StartsWith("mods/")
							select x.path).ToList();
						list2.Add("mods/abyssalui-1.21.1-1.0.0.jar");
						list2.Add("mods/abyssalgenesis-1.21.1-0.6.0.jar");
						list2.Add("mods/sodium-neoforge-0.8.15+mc1.21.1.jar");
						string path3 = Store.Under(game, ".abyssal/managed.json");
						if (File.Exists(path3))
						{
							Item[] array = Store.Json().Deserialize<Item[]>(File.ReadAllText(path3));
							Item[] array2 = array;
							Item[] array3 = array2;
							foreach (Item item2 in array3)
							{
								if (item2.path.StartsWith("mods/") && Store.Allowed(item2.path) && !hashSet.Contains(item2.path) && Store.Matches(Store.Under(game, item2.path), item2))
								{
									list2.Add(item2.path);
								}
							}
						}
						foreach (string item4 in list2.Distinct(StringComparer.OrdinalIgnoreCase))
						{
							if (!hashSet.Contains(item4) && File.Exists(Store.Under(game, item4)))
							{
								Add(null, game, item4, "jogo");
							}
						}
						long num6 = selected.files.Sum((Item e) => e.size);
						long num7 = 0L;
						int num8 = 0;
						Item[] files2 = selected.files;
						Item[] array4 = files2;
						foreach (Item item3 in array4)
						{
							Check();
							string path4 = Store.Under(game, item3.path);
							if (num8++ % 6 == 0 || item3.size > 5000000)
							{
								Progress(num + (int)(num7 * (87 - num) / num6), "Verificando " + num8 + " de " + selected.files.Length + "  ·  " + Path.GetFileName(path4));
							}
							num7 += item3.size;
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
							string text2 = Temp();
							Item value2;
							if (dictionary.TryGetValue(item3.sha512, out value2))
							{
								Progress(num + (int)(num7 * (87 - num) / num6), "Baixando do GitHub · " + Path.GetFileName(path4));
								Embedded(src, value2, text2);
							}
							else
							{
								Progress(num + (int)(num7 * (87 - num) / num6), "Baixando " + Path.GetFileName(path4));
								Store.ReceiveItem(Channel, item3, text2, Check, Progress);
								if (!Store.Matches(text2, item3))
								{
									throw new IOException("A atualização não passou na verificação: " + item3.path);
								}
								Downloaded++;
							}
							Add(text2, game, item3.path, "jogo");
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
						if (stage.StartsWith(game + "\\.abyssal\\tmp-", StringComparison.OrdinalIgnoreCase))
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
