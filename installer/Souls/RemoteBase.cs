using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Cache;
using System.Threading;

namespace Souls
{
	public sealed class RemoteBase
	{
		private sealed class Group
		{
			public long start;

			public long end;

			public int users;

			public string cache;
		}

		public const string Release = "https://github.com/gasth09/abyssal-souls-updates/releases/download/v0.7.0/Abyssal-Souls-Installer-0.7.0.exe";

		public const long ArchiveSize = 905633920L;

		private const long BodyStart = 2473472L;

		private const long GroupLimit = 67108864L;

		private const long GapLimit = 32768L;

		private readonly string stage;

		private readonly Action check;

		private Uri resolved;

		private readonly Dictionary<string, Group> lookup = new Dictionary<string, Group>();

		public int Requests { get; private set; }

		public long Bytes { get; private set; }

		public RemoteBase(string stage, Index catalog, Action check)
		{
			this.stage = stage;
			this.check = check;
			long num = 0L;
			if (catalog.length != 903160448 || catalog.neo == null)
			{
				throw new IOException("Índice base inválido.");
			}
			foreach (Item item in from e in catalog.files.Concat(new Item[1] { catalog.neo })
				orderby e.offset, e.size
				select e)
			{
				if (item.offset != num || item.size < 0 || item.offset > catalog.length - item.size)
				{
					throw new IOException("Faixa inválida no pacote base.");
				}
				num += item.size;
			}
			if (num != catalog.length)
			{
				throw new IOException("Tamanho base inválido.");
			}
		}

		public void Plan(IEnumerable<Item> needed)
		{
			Group obj = null;
			foreach (IGrouping<string, Item> item2 in from e in needed
				where e.size > 0
				group e by e.sha512 into g
				orderby g.First().offset
				select g)
			{
				Item item = item2.First();
				long num = item.offset + item.size;
				if (obj == null || item.offset - obj.end > 32768 || num - obj.start > 67108864)
				{
					Group obj2 = new Group();
					obj2.start = item.offset;
					obj2.end = num;
					obj = obj2;
				}
				else
				{
					obj.end = Math.Max(num, obj.end);
				}
				lookup.Add(item.sha512, obj);
				obj.users += item2.Count();
			}
		}

		private static bool AllowedRedirect(Uri uri)
		{
			if (uri.Scheme == "https" && uri.UserInfo.Length == 0 && uri.Port == 443)
			{
				if (!(uri.Host == "github.com") && !(uri.Host == "release-assets.githubusercontent.com"))
				{
					return uri.Host == "objects.githubusercontent.com";
				}
				return true;
			}
			return false;
		}

		private HttpWebResponse Response(long start, long end)
		{
			Uri uri = resolved ?? new Uri("https://github.com/gasth09/abyssal-souls-updates/releases/download/v0.7.0/Abyssal-Souls-Installer-0.7.0.exe");
			for (int i = 0; i < 4; i++)
			{
				if (!AllowedRedirect(uri))
				{
					throw new IOException("Redirecionamento inesperado do GitHub.");
				}
				HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(uri);
				httpWebRequest.AllowAutoRedirect = false;
				httpWebRequest.AutomaticDecompression = DecompressionMethods.None;
				httpWebRequest.Timeout = 25000;
				httpWebRequest.ReadWriteTimeout = 35000;
				httpWebRequest.CachePolicy = new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore);
				httpWebRequest.UserAgent = "AbyssalSouls/0.7-lite";
				httpWebRequest.AddRange(start, end);
				HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
				int statusCode = (int)httpWebResponse.StatusCode;
				if (statusCode >= 300 && statusCode < 400)
				{
					string text = httpWebResponse.Headers["Location"];
					httpWebResponse.Dispose();
					if (string.IsNullOrWhiteSpace(text))
					{
						throw new IOException("O GitHub não informou a localização do pacote.");
					}
					uri = new Uri(uri, text);
					continue;
				}
				string text2 = string.Format(CultureInfo.InvariantCulture, "bytes {0}-{1}/{2}", start, end, 905633920L);
				if (statusCode != 206 || httpWebResponse.Headers["Content-Range"] != text2 || (httpWebResponse.ContentLength >= 0 && httpWebResponse.ContentLength != end - start + 1))
				{
					httpWebResponse.Dispose();
					throw new IOException("O GitHub não retornou a faixa solicitada. Nenhum arquivo foi instalado.");
				}
				resolved = uri;
				return httpWebResponse;
			}
			throw new IOException("Redirecionamentos demais no download.");
		}

		private void Download(Group g)
		{
			string text = Path.Combine(stage, "http-" + Guid.NewGuid().ToString("N") + ".part");
			int num = 0;
			while (true)
			{
				check();
				try
				{
					long num2 = g.end - g.start;
					using (HttpWebResponse httpWebResponse = Response(2473472 + g.start, 2473472 + g.end - 1))
					{
						using (Stream stream = httpWebResponse.GetResponseStream())
						{
							using (FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write))
							{
								Requests++;
								byte[] array = new byte[262144];
								long num3 = num2;
								while (num3 > 0)
								{
									check();
									int num4 = stream.Read(array, 0, (int)Math.Min(num3, array.Length));
									if (num4 == 0)
									{
										throw new IOException("Download interrompido.");
									}
									fileStream.Write(array, 0, num4);
									num3 -= num4;
									Bytes += num4;
								}
								if (stream.ReadByte() != -1)
								{
									throw new IOException("Resposta excedeu a faixa autorizada.");
								}
							}
						}
					}
					g.cache = text;
					break;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception innerException)
				{
					if (File.Exists(text))
					{
						File.Delete(text);
					}
					resolved = null;
					if (++num >= 3)
					{
						throw new IOException("Não foi possível baixar a base do GitHub. Confira a conexão e tente novamente.", innerException);
					}
					check();
					Thread.Sleep(num * 850);
				}
			}
		}

		public void Fetch(Item item, string destination)
		{
			check();
			if (item.size == 0)
			{
				File.WriteAllBytes(destination, new byte[0]);
			}
			else
			{
				Group value;
				if (!lookup.TryGetValue(item.sha512, out value))
				{
					Group obj = new Group();
					obj.start = item.offset;
					obj.end = item.offset + item.size;
					obj.users = 1;
					value = obj;
				}
				if (value.cache == null)
				{
					Download(value);
				}
				using (FileStream fileStream = new FileStream(value.cache, FileMode.Open, FileAccess.Read))
				{
					using (FileStream dest = new FileStream(destination, FileMode.CreateNew, FileAccess.Write))
					{
						fileStream.Position = item.offset - value.start;
						Store.Transfer(fileStream, dest, item.size, true);
					}
				}
				if (--value.users == 0)
				{
					File.Delete(value.cache);
					value.cache = null;
				}
			}
			if (!Store.Matches(destination, item))
			{
				throw new IOException("Falha na integridade de " + item.path + ".");
			}
		}
	}
}
