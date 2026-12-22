using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Souls
{
	public static class Store
	{
		public const string DefaultChannel = "https://raw.githubusercontent.com/gasth09/abyssal-souls-updates/main/canal-v3/canal.as";

		public static string App = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

		public static string Roam = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

		public static string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

		public static string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

		public static string StartupChannel(string folder, string preference)
		{
			string path = Path.Combine(folder, "canal.txt");
			if (!File.Exists(path))
			{
				path = preference;
			}
			string text = (File.Exists(path) ? File.ReadAllText(path).Trim() : "https://raw.githubusercontent.com/gasth09/abyssal-souls-updates/main/canal-v3/canal.as");
			if(text.Equals("https://raw.githubusercontent.com/gasth09/abyssal-souls-updates/main/canal-v2/canal.as",StringComparison.OrdinalIgnoreCase))return DefaultChannel;
			if (!string.Equals(text, "https://raw.githubusercontent.com/gasth09/abyssal-souls-updates/main/canal.as", StringComparison.OrdinalIgnoreCase) && !string.Equals(text, "https://raw.githubusercontent.com/gasth09/abyssal-souls-updates/main/estavel/canal.as", StringComparison.OrdinalIgnoreCase))
			{
				return text;
			}
			return "https://raw.githubusercontent.com/gasth09/abyssal-souls-updates/main/canal-v3/canal.as";
		}

		public static JavaScriptSerializer Json()
		{
			JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
			javaScriptSerializer.MaxJsonLength = 16777216;
			return javaScriptSerializer;
		}

		public static byte[] Asset(string key)
		{
			using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(key))
			{
				using (MemoryStream memoryStream = new MemoryStream())
				{
					if (stream == null)
					{
						throw new IOException("Recurso ausente: " + key);
					}
					stream.CopyTo(memoryStream);
					return memoryStream.ToArray();
				}
			}
		}

		public static string Text(string key)
		{
			return Encoding.UTF8.GetString(Asset(key));
		}

		public static string Hash(Stream s)
		{
			using (SHA512 sHA = SHA512.Create())
			{
				return BitConverter.ToString(sHA.ComputeHash(s)).Replace("-", "").ToLowerInvariant();
			}
		}

		public static string HashFile(string path)
		{
			using (FileStream s = File.OpenRead(path))
			{
				return Hash(s);
			}
		}

		public static bool Matches(string path, Item e)
		{
			if (File.Exists(path) && new FileInfo(path).Length == e.size)
			{
				return HashFile(path) == e.sha512;
			}
			return false;
		}

		public static string Root(string s)
		{
			if (string.IsNullOrWhiteSpace(s) || !Regex.IsMatch(s, "^[a-zA-Z]:[\\\\/]"))
			{
				throw new IOException("Escolha uma pasta local com caminho completo.");
			}
			string text = Path.GetFullPath(s).TrimEnd('\\', '/');
			if (text.Length < 4 || text.Contains(":\\..\\") || text.IndexOf(':', 2) >= 0)
			{
				throw new IOException("Escolha a pasta do jogo, não a raiz do disco.");
			}
			for (DirectoryInfo directoryInfo = new DirectoryInfo(text); directoryInfo != null; directoryInfo = directoryInfo.Parent)
			{
				if (directoryInfo.Exists && (directoryInfo.Attributes & FileAttributes.ReparsePoint) != 0)
				{
					throw new IOException("Escolha uma pasta física, sem atalhos ou junções: " + directoryInfo.Name);
				}
			}
			return text;
		}

		public static string Under(string root, string rel)
		{
			if (string.IsNullOrEmpty(rel) || rel.Contains("\\") || rel.Contains(":") || rel.StartsWith("/") || rel.Split('/').Any((string s) => s.Length == 0 || s == "." || s == ".." || s.EndsWith(".") || s.EndsWith(" ") || s.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || Regex.IsMatch(s, "^(con|prn|aux|nul|com[1-9]|lpt[1-9])(\\.|$)", RegexOptions.IgnoreCase)))
			{
				throw new IOException("Caminho inválido no pacote.");
			}
			string fullPath = Path.GetFullPath(Path.Combine(root, rel.Replace('/', '\\')));
			if (fullPath.Length > 255 || !fullPath.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase))
			{
				throw new IOException("Use um caminho mais curto para a instalação.");
			}
			string text = fullPath;
			while (text.Length > root.Length)
			{
				if ((File.Exists(text) || Directory.Exists(text)) && (File.GetAttributes(text) & FileAttributes.ReparsePoint) != 0)
				{
					throw new IOException("Link não permitido: " + text);
				}
				text = Path.GetDirectoryName(text);
			}
			return fullPath;
		}

		public static bool Allowed(string path)
		{
			if (!new string[6] { "options.txt", "servers.dat", "ARQUIVOS-SHA512.json", "LEIA-ME-MEMBROS.txt", "Relatorio-de-testes.txt", "Fontes-0.9.0.json" }.Contains(path) && (!path.StartsWith("mods/") || !path.EndsWith(".jar") || path.Split('/').Length != 2))
			{
				if (Regex.IsMatch(path, @"^kubejs/data/[a-z0-9_]+/(?:recipe|advancement|tags|loot_table)/[a-z0-9_./-]+[.]json$"))return true;
				return new string[3] { "config/", "defaultconfigs/", "resourcepacks/" }.Any((string p) => path.StartsWith(p, StringComparison.Ordinal));
			}
			return true;
		}

		public static Index Validate(Index i)
		{
			if (i == null || !Regex.IsMatch(i.version ?? "", "^\\d{1,4}\\.\\d{1,4}\\.\\d{1,4}$") || i.files == null || i.files.Length == 0 || i.files.Length > 12000)
			{
				throw new IOException("Catálogo inválido.");
			}
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			Item[] files = i.files;
			Item[] array = files;
			foreach (Item item in array)
			{
				if (!Allowed(item.path) || !hashSet.Add(item.path) || item.size < 0 || item.size > 2147483648u || !Regex.IsMatch(item.sha512, "^[a-f0-9]{128}$"))
				{
					throw new IOException("Item de atualização inválido.");
				}
				Under("C:\\Abyssal", item.path);
			}
			if (!i.files.Any((Item x) => x.path.StartsWith("mods/abyssalui-")) || !i.files.Any((Item x) => x.path.StartsWith("mods/abyssalmenuaudio-")))
			{
				throw new IOException("Este pacote não é do Abyssal Souls.");
			}
			return i;
		}

		public static string FindJava()
		{
			List<string> list = new List<string>();
			list.Add(Environment.GetEnvironmentVariable("JAVA_HOME"));
            list.Add(Path.Combine(Bootstrap.RuntimeRoot, Bootstrap.Info.javaVersion));
			list.Add(Path.Combine(Roam, "PrismLauncher\\java\\java-runtime-delta"));
			list.Add(Path.Combine(Roam, ".minecraft\\runtime\\java-runtime-delta\\windows-x64\\java-runtime-delta"));
			List<string> list2 = list;
			string[] array = new string[8]
			{
				"C:\\Program Files\\Java",
				"C:\\Program Files\\Eclipse Adoptium",
				"C:\\Program Files\\Microsoft",
				"C:\\Program Files\\Zulu",
				Path.Combine(Local, "Programs\\Eclipse Adoptium"),
				Path.Combine(Roam, "PrismLauncher\\java"),
				Path.Combine(Roam, "com.modrinth.theseus\\meta\\java_versions"),
				Path.Combine(Home, "curseforge\\minecraft\\Install\\runtime\\java-runtime-delta\\windows-x64")
			};
			string[] array2 = array;
			foreach (string path in array2)
			{
				try
				{
					if (Directory.Exists(path))
					{
						list2.AddRange(Directory.GetDirectories(path));
					}
				}
				catch
				{
				}
			}
			string[] array3 = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';');
			string[] array4 = array3;
			foreach (string text in array4)
			{
				try
				{
					if (Path.GetFileName(text.TrimEnd('\\')).Equals("bin", StringComparison.OrdinalIgnoreCase))
					{
						list2.Add(Path.GetDirectoryName(text));
					}
				}
				catch
				{
				}
			}
			foreach (string item in list2)
			{
				try
				{
					if (!string.IsNullOrWhiteSpace(item) && Path.IsPathRooted(item))
					{
						string path2 = Path.Combine(item, "bin\\java.exe");
						string path3 = Path.Combine(item, "release");
						if (Bootstrap.Java21(path2))
						{
							return Path.GetFullPath(path2);
						}
					}
				}
				catch
				{
				}
			}
			return "";
		}

		public static List<Target> Detect() { return Launchers.Detect(); }

		public static string Profile(string mc)
		{
			string[] array = new string[2] { "launcher_profiles_microsoft_store.json", "launcher_profiles.json" };
			string[] array2 = array;
			foreach (string path in array2)
			{
				if (File.Exists(Path.Combine(mc, path)))
				{
					return Path.Combine(mc, path);
				}
			}
			return null;
		}

		public static string DownloadLink(string channel, string hash)
		{
			Uri result;
			if (Uri.TryCreate(channel, UriKind.Absolute, out result) && result.Scheme == "https")
			{
				if (result.UserInfo.Length != 0 || result.IsLoopback)
				{
					throw new IOException("Canal HTTPS inválido.");
				}
				if (hash != null)
				{
					return new Uri(result, "objetos/" + hash).AbsoluteUri;
				}
				return result.AbsoluteUri;
			}
			if (!Path.IsPathRooted(channel) || channel.StartsWith("\\\\"))
			{
				throw new IOException("Escolha um arquivo local ou um endereço HTTPS.");
			}
			string root = Root(Path.GetDirectoryName(channel));
			return Under(root, (hash == null) ? Path.GetFileName(channel) : ("objetos/" + hash));
		}

		public static void Receive(string channel, string hash, Stream dest, long max)
		{
			string text = DownloadLink(channel, hash);
			if (text.StartsWith("https:", StringComparison.OrdinalIgnoreCase))
			{
				HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(text);
				httpWebRequest.Timeout = 15000;
				httpWebRequest.ReadWriteTimeout = 35000;
				httpWebRequest.AllowAutoRedirect = false;
				httpWebRequest.UserAgent = "AbyssalSouls/0.7";
				using (HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse())
				{
					if (httpWebResponse.StatusCode != HttpStatusCode.OK)
					{
						throw new IOException("O canal precisa apontar diretamente para os arquivos.");
					}
					using (Stream src = httpWebResponse.GetResponseStream())
					{
						Transfer(src, dest, max, false);
						return;
					}
				}
			}
			using (FileStream src2 = File.OpenRead(text))
			{
				Transfer(src2, dest, max, false);
			}
		}

		public static void Transfer(Stream src, Stream dest, long size, bool exact)
		{
			byte[] array = new byte[131072];
			long num = size;
			while (num > 0)
			{
				int num2 = src.Read(array, 0, (int)Math.Min(num, array.Length));
				if (num2 == 0)
				{
					break;
				}
				dest.Write(array, 0, num2);
				num -= num2;
			}
			if (exact ? (num != 0) : (src.ReadByte() != -1))
			{
				throw new IOException("Tamanho inesperado. Baixe o arquivo novamente.");
			}
		}

        public static Index Signed(byte[] bytes)
        {
				string[] array = Encoding.UTF8.GetString(bytes).Trim().Split('.');
				if (array.Length != 2)
				{
					throw new IOException("Assinatura do catálogo ausente.");
				}
				byte[] array2 = Convert.FromBase64String(array[1]);
				CspParameters cspParameters = new CspParameters(24);
				cspParameters.Flags = CspProviderFlags.CreateEphemeralKey;
				using (RSACryptoServiceProvider rSACryptoServiceProvider = new RSACryptoServiceProvider(cspParameters))
				{
					rSACryptoServiceProvider.PersistKeyInCsp = false;
					rSACryptoServiceProvider.FromXmlString(Text("public.xml"));
					if (!rSACryptoServiceProvider.VerifyData(array2, "SHA256", Convert.FromBase64String(array[0])))
					{
						throw new IOException("A assinatura da atualização não confere.");
					}
				}
				return Validate(Json().Deserialize<Index>(Encoding.UTF8.GetString(array2)));
        }
        public static void ReceiveItem(string channel, Item item, string file, Action check, Action<int,string> progress)
        {
            if (!String.IsNullOrEmpty(item.url))
            {
                Bootstrap.Download(item.url, file, item.size, item.sha512, false, check, progress, Path.GetFileName(item.path));
                return;
            }
            using (var dest = new FileStream(file, FileMode.CreateNew, FileAccess.Write))
                Receive(channel, item.sha512, dest, item.size);
        }

		public static Index Channel(string channel)
		{
			using (MemoryStream memoryStream = new MemoryStream())
			{
				Receive(channel, null, memoryStream, 8388608L);
                return Signed(memoryStream.ToArray());
			}
		}
	}
}
