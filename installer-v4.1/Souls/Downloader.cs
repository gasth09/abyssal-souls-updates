using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Cache;
using System.Text.RegularExpressions;
using System.Threading;

namespace Souls
{
    // The embedded catalog maps offsets in the original archive. Entries in a signed
    // update may instead refer to separate assets. Both go through the same cache.
    public sealed class Downloader
    {
        private readonly TransferCache cache;
        private readonly RemoteBase archive;
        private readonly string channel;
        private readonly Action check;
        private readonly Action<int,string> progress;
        private readonly List<string> sources = new List<string>();
        private readonly Dictionary<string,Item> embedded;
        private readonly Dictionary<string,string> reusable = new Dictionary<string,string>();
        private readonly HashSet<string> planned = new HashSet<string>();
        private readonly Stopwatch watch = new Stopwatch();
        private long lastUpdate = -400, prepared;
        private int percentage = 20;
        private bool started;

        public long BaseBytes { get { return archive.Bytes; } }
        public int BaseRequests { get { return archive.Requests; } }
        public int Downloaded { get; private set; }
        public int Reused { get; private set; }
        public long Bytes { get { return cache.Bytes; } }
        public long Needed { get; private set; }
        public long StageSize { get; private set; }
        public long CacheSize { get; private set; }

        public Downloader(string stage, Index built, string channel, Action check,
                          Action<int,string> progress, IEnumerable<string> roots)
        {
            this.channel = channel;
            this.check = check;
            this.progress = progress;
            cache = new TransferCache(check, Report);
            archive = new RemoteBase(cache, built);
            embedded = built.files.GroupBy(f => f.sha512).ToDictionary(g => g.Key, g => g.First());
            if (roots != null)
                foreach (var candidate in roots)
                {
                    if (String.IsNullOrEmpty(candidate) || !Directory.Exists(candidate)) continue;
                    try
                    {
                        var root = Store.Root(candidate);
                        if (!sources.Contains(root, StringComparer.OrdinalIgnoreCase)) sources.Add(root);
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
        }

        // Reuse only exact, catalogued content. Never copy a player's modified settings.
        private string Local(Item item)
        {
            string cached = cache.Existing(item);
            if (cached != null) return cached;
            foreach (string root in sources)
            {
                check();
                try
                {
                    string src = Store.Under(root, item.path);
                    if (Store.Matches(src, item)) return src;
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            return null;
        }

        public void Plan(IEnumerable<Item> needed)
        {
            if (started) throw new InvalidOperationException("A transferência já foi planejada.");
            started = true;
            var groups = new List<Item>();
            int count = 0;
            foreach (var item in needed)
            {
                check();
                StageSize += item.size;
                if (!planned.Add(item.sha512)) continue;
                if ((count++ % 12) == 0 || item.size > 20000000)
                    progress(20, "Procurando arquivos já baixados  ·  " + Path.GetFileName(item.path));
                var src = Local(item);
                if (src != null) { reusable[item.sha512] = src; continue; }
                var remaining = item.size - cache.PartSize(item);
                CacheSize += remaining;
                Item original;
                if (embedded.TryGetValue(item.sha512, out original)) groups.Add(original);
                else if (!String.IsNullOrEmpty(item.url) || IsWeb(channel)) Needed += remaining;
            }
            archive.Plan(groups);
            Needed += archive.Needed;
            progress(20, String.Format("Para baixar  ·  {0:0.0} MB    |    {1} arquivos reutilizáveis",
                                       Needed / 1048576.0, reusable.Count));
        }

        private static bool IsWeb(string s)
        {
            return s != null && s.StartsWith("https:", StringComparison.OrdinalIgnoreCase);
        }

        private void Report()
        {
            if (!watch.IsRunning) return;
            long ms = watch.ElapsedMilliseconds;
            if (ms - lastUpdate < 400) return;
            lastUpdate = ms;
            long done = Math.Min(Bytes, Needed);
            string status = String.Format("Baixando  ·  {0:0.0} / {1:0.0} MB", done / 1048576.0, Needed / 1048576.0);
            if (ms >= 1000 && Bytes > 0)
            {
                double speed = Bytes * 1000.0 / ms;
                status += speed < 104857.6 ? String.Format("  ·  {0:0} KB/s", speed / 1024)
                                           : String.Format("  ·  {0:0.0} MB/s", speed / 1048576);
                long seconds = (long)Math.Ceiling((Needed - done) / speed);
                if (seconds > 0)
                    status += seconds < 60 ? "  ·  ~" + seconds + " s"
                                           : String.Format("  ·  ~{0} min {1:00} s", seconds / 60, seconds % 60);
            }
            // Cache lookups and staging also take time, even when the connection is fast.
            Update(status);
        }

        private void Update(string message)
        {
            double staged = (double)prepared / Math.Max(1, StageSize);
            double net = Needed == 0 ? staged : Math.Min(1.0, (double)Bytes / Needed);
            percentage = Math.Max(percentage, Math.Min(86, 20 + (int)(66 * (.75 * net + .25 * staged))));
            progress(percentage, message);
        }

        public void Fetch(Item item, string destination)
        {
            check();
            if (!planned.Contains(item.sha512)) throw new IOException("Arquivo fora do plano de transferência.");
            string src;
            bool copied = false;
            if (reusable.TryGetValue(item.sha512, out src))
            {
                // A launcher may have moved or changed the source since Plan.
                copied = cache.TryCopy(item, src, destination);
                if (!copied)
                {
                    reusable.Remove(item.sha512);
                    Needed += item.size;
                }
            }
            if (!copied)
            {
                Item original;
                watch.Start();
                try
                {
                    if (embedded.TryGetValue(item.sha512, out original))
                    {
                        if (original.size != item.size) throw new IOException("Tamanho divergente no catálogo.");
                        archive.Fetch(original, destination);
                    }
                    else cache.Download(channel, item, destination);
                }
                finally { watch.Stop(); }
                if (cache.Transferred.Remove(item.sha512)) Downloaded++;
                else Reused++;
                reusable[item.sha512] = cache.PathFor(item);
            }
            else Reused++;
            prepared += item.size;
            if ((Reused + Downloaded) % 9 == 1 || item.size > 5000000 || prepared == StageSize)
                Update((copied ? "Reutilizando" : "Verificado") + "  ·  " + Path.GetFileName(item.path));
        }
    }

    internal sealed class TransferCache
    {
        internal readonly Action Check;
        internal readonly HashSet<string> Transferred = new HashSet<string>();
        internal long Bytes;
        internal int Requests;
        private readonly string root;
        private readonly Action changed;
        private readonly byte[] buffer = new byte[131072];

        public TransferCache(Action check, Action changed)
        {
            this.Check = check;
            this.changed = changed;
            root = Store.Root(Path.Combine(Store.Local, "AbyssalSouls", "objects-v4"));
        }

        internal string PathFor(Item item, bool part = false)
        {
            if (item.size < 0 || !Regex.IsMatch(item.sha512 ?? "", @"\A[a-f0-9]{128}\z"))
                throw new IOException("Identificador de arquivo inválido.");
            // Short filenames keep the path inside the .NET Framework limit.
            // The complete SHA-512 and size are checked before every use.
            return Store.Under(root, item.sha512.Substring(0, 64) + (part ? ".part" : ".bin"));
        }

        internal string Existing(Item item)
        {
            string path = PathFor(item);
            return Store.Matches(path, item) ? path : null;
        }

        internal long PartSize(Item item)
        {
            var file = new FileInfo(PathFor(item, true));
            if (!file.Exists || file.Length > item.size) return 0;
            // If the previous process crashed between writing the last byte
            // and publishing the object, its length alone cannot prove success.
            if (file.Length == item.size && !Store.Matches(file.FullName, item)) return 0;
            return file.Length;
        }

        // Mutating operations have a short-lived cross-process lock. On exit,
        // only complete, verified .bin files or resumable .part files persist.
        internal IDisposable Lock()
        {
            Directory.CreateDirectory(root);
            string file = Store.Under(Store.Root(root), "transfer.lock");
            try
            {
                return new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None,
                                      4096, FileOptions.DeleteOnClose);
            }
            catch (IOException e)
            {
                throw new IOException("Não foi possível abrir o cache. Confira se há outra instalação em andamento.", e);
            }
        }

        // A verified source is copied, not linked. A profile can be changed or
        // removed independently, and a write to a mod cannot poison the cache.
        internal bool TryCopy(Item item, string src, string destination)
        {
            FileStream input;
            try
            {
                string dir = Store.Root(Path.GetDirectoryName(src));
                input = File.OpenRead(Store.Under(dir, Path.GetFileName(src)));
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            using (input)
            {
                if (input.Length != item.size) return false;
                using (var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write))
                    Pump(input, output, item.size, false);
            }
            if (Store.Matches(destination, item)) return true;
            File.Delete(destination);
            return false;
        }

        internal void Pump(Stream input, Stream output, long size, bool network)
        {
            while (size > 0)
            {
                Check();
                int n = input.Read(buffer, 0, (int)Math.Min(size, buffer.Length));
                if (n == 0) throw new EndOfStreamException("A transferência foi interrompida.");
                if (output != null) output.Write(buffer, 0, n);
                size -= n;
                if (network)
                {
                    Bytes += n;
                    changed();
                }
            }
        }

        internal void SavePart(Item item, Stream input, long offset, bool last, bool network)
        {
            string part = PathFor(item, true);
            if (offset < 0 || offset > item.size) throw new IOException("Tamanho parcial inválido.");
            if (offset == 0 && File.Exists(part)) File.Delete(part);
            using (var output = new FileStream(part, offset == 0 ? FileMode.CreateNew : FileMode.Open,
                                               FileAccess.Write, FileShare.None))
            {
                if (output.Length != offset) throw new IOException("O arquivo parcial mudou.");
                output.Position = offset;
                Pump(input, output, item.size - offset, network);
            }
            if (last && input.ReadByte() != -1)
            {
                File.Delete(part);
                throw new IOException("A resposta excedeu o tamanho esperado.");
            }
            if (!Store.Matches(part, item))
            {
                File.Delete(part);
                throw new IOException("Falha de integridade em " + Path.GetFileName(item.path) + ".");
            }
            string final = PathFor(item);
            if (File.Exists(final)) File.Delete(final);
            File.Move(part, final);
            if (network && offset < item.size) Transferred.Add(item.sha512);
        }

        internal bool Ready(Item item)
        {
            if (Existing(item) != null) return true;
            long position = PartSize(item);
            if (position < item.size) return false;
            SavePart(item, Stream.Null, position, true, false);
            return true;
        }

        internal void Retry(Action<int> run)
        {
            for (int tryNumber = 0; ; tryNumber++)
            {
                Check();
                try { run(tryNumber); return; }
                catch (WebException e)
                {
                    if (e.Response != null) e.Response.Close();
                    if (tryNumber >= 2)
                        throw new IOException("Não consegui concluir o download. O progresso foi guardado para a próxima tentativa.", e);
                }
                catch (IOException)
                {
                    if (tryNumber >= 2) throw;
                }
                for (int i = 0; i < 8 * (tryNumber + 1); ++i)
                {
                    Check();
                    Thread.Sleep(100);
                }
            }
        }

        private static bool Allowed(Uri u, bool archive)
        {
            return u.Host == "github.com" || u.Host == "release-assets.githubusercontent.com"
                || u.Host == "objects.githubusercontent.com"
                || (!archive && (u.Host == "raw.githubusercontent.com" || u.Host == "cdn.modrinth.com" || u.Host == "mediafilez.forgecdn.net" || u.Host == "maven.neoforged.net"
                    || u.Host == "api.adoptium.net"));
        }

        internal HttpWebResponse Open(Uri source, long from, long end, long total, bool archive, bool direct)
        {
            for (int hop = 0; hop < 5; ++hop)
            {
                Check();
                if (source.Scheme != Uri.UriSchemeHttps || source.UserInfo.Length != 0 || source.IsLoopback ||
                    (!direct && (source.Port != 443 || !Allowed(source, archive))))
                    throw new InvalidDataException("Origem de download inesperada.");
                var request = (HttpWebRequest)WebRequest.Create(source);
                request.AllowAutoRedirect = false;
                request.Timeout = 25000;
                request.ReadWriteTimeout = 35000;
                request.AutomaticDecompression = DecompressionMethods.None;
                request.CachePolicy = new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore);
                request.UserAgent = "AbyssalSouls/4";
                if (from > 0 || archive) request.AddRange(from, end);
                var response = (HttpWebResponse)request.GetResponse();
                int code = (int)response.StatusCode;
                if (!direct && code >= 300 && code < 400)
                {
                    string next = response.Headers["Location"];
                    response.Close();
                    if (String.IsNullOrWhiteSpace(next)) throw new IOException("Redirecionamento sem destino.");
                    source = new Uri(source, next);
                    continue;
                }
                string range = String.Format(CultureInfo.InvariantCulture, "bytes {0}-{1}/{2}", from, end, total);
                bool partial = code == 206 && response.Headers["Content-Range"] == range;
                bool complete = !archive && code == 200;
                long expected = partial ? end - from + 1 : total;
                if ((!partial && !complete) || (response.ContentLength >= 0 && response.ContentLength != expected) ||
                    (!String.IsNullOrEmpty(response.ContentEncoding) && response.ContentEncoding != "identity"))
                {
                    response.Close();
                    throw new IOException("A origem não retornou a faixa de bytes solicitada.");
                }
                Requests++;
                return response;
            }
            throw new IOException("Redirecionamentos demais no download.");
        }

        internal void Download(string channel, Item item, string destination)
        {
            using (Lock())
            {
                Retry(delegate(int attempt)
                {
                    if (Ready(item)) return;
                    bool direct = String.IsNullOrEmpty(item.url);
                    string url = direct ? Store.DownloadLink(channel, item.sha512) : item.url;
                    if (direct && !url.StartsWith("https:", StringComparison.OrdinalIgnoreCase))
                    {
                        using (var src = File.OpenRead(url)) SavePart(item, src, 0, true, false);
                        return;
                    }
                    long offset = PartSize(item);
                    HttpWebResponse received;
                    try { received = Open(new Uri(url), offset, item.size - 1, item.size, false, direct); }
                    catch (WebException ex)
                    {
                        var error = ex.Response as HttpWebResponse;
                        if (offset == 0 || error == null || (int)error.StatusCode != 416) throw;
                        error.Close();
                        // This origin rejects byte ranges. Retry without a range, leaving
                        // the prefix in place unless the full response is actually valid.
                        offset = 0;
                        received = Open(new Uri(url), 0, item.size - 1, item.size, false, direct);
                    }
                    using (var response = received)
                    using (var stream = response.GetResponseStream())
                    {
                        // Some object hosts ignore Range. In that case the server has
                        // sent the complete file, so never append to the old prefix.
                        if (response.StatusCode == HttpStatusCode.OK) offset = 0;
                        SavePart(item, stream, offset, true, true);
                    }
                });
                if (!TryCopy(item, PathFor(item), destination))
                    throw new IOException("O arquivo de cache mudou. Tente novamente.");
            }
        }
    }
}
