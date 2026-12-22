using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Souls
{
    // The 0.7.0 release is only read as a sequence of verified byte ranges.
    // Never download or execute the old installer itself.
    public sealed class RemoteBase
    {
        public const string Release = "https://github.com/gasth09/abyssal-souls-updates/releases/download/v0.7.0/Abyssal-Souls-Installer-0.7.0.exe";
        public const long ArchiveSize = 905633920L;
        private const long BodyStart = 2473472L;
        private const long GroupLimit = 67108864L;
        private const long GapLimit = 32768L;

        private readonly TransferCache cache;
        private readonly Dictionary<string,Item> byHash = new Dictionary<string,Item>();
        private readonly Dictionary<string,List<Item>> groups = new Dictionary<string,List<Item>>();
        private Uri resolved;

        public int Requests { get; private set; }
        public long Bytes { get; private set; }
        public long Needed { get; private set; }

        public RemoteBase(string stage, Index catalog, Action check)
            : this(new TransferCache(check, delegate {}), catalog) { }

        internal RemoteBase(TransferCache cache, Index catalog)
        {
            this.cache = cache;
            long next = 0;
            if (catalog.length != ArchiveSize - BodyStart || catalog.neo == null)
                throw new IOException("Índice base inválido.");
            foreach (Item file in catalog.files.Concat(new[] { catalog.neo }).OrderBy(e => e.offset).ThenBy(e => e.size))
            {
                if (file.offset != next || file.size < 0 || file.offset > catalog.length - file.size)
                    throw new IOException("Faixa inválida no pacote base.");
                if (!byHash.ContainsKey(file.sha512)) byHash.Add(file.sha512, file);
                next += file.size;
            }
            if (next != catalog.length) throw new IOException("Tamanho base inválido.");
        }

        private Item Source(Item requested)
        {
            Item file;
            if (!byHash.TryGetValue(requested.sha512, out file) || file.size != requested.size)
                throw new IOException("Arquivo ausente do índice base.");
            return file;
        }

        public void Plan(IEnumerable<Item> needed)
        {
            Needed = 0;
            groups.Clear();
            List<Item> group = null;
            long end = 0;
            foreach (Item file in needed.Select(Source).Distinct().OrderBy(e => e.offset))
            {
                cache.Check();
                if (file.size == 0 || cache.Existing(file) != null) continue;
                long prefix = cache.PartSize(file);
                long next = file.offset + file.size;
                if (group == null || prefix > 0 || file.offset - end > GapLimit || next - group[0].offset > GroupLimit)
                    group = new List<Item>();
                else Needed += file.offset - end;
                Needed += file.size - prefix;
                group.Add(file);
                groups.Add(file.sha512, group);
                end = next;
            }
        }

        private void ReadBatch(List<Item> group, int attempt)
        {
            if (attempt > 0) resolved = null;
            // Re-evaluate after a failure or another installer completing a range.
            // Validated objects survive cancellation even if the next plan differs.
            var pending = group.Where(f => !cache.Ready(f)).ToList();
            if (pending.Count == 0) return;
            Item first = pending.First(), last = pending.Last();
            long prefix = cache.PartSize(first);
            long pos = first.offset + prefix;
            long end = last.offset + last.size;
            using (var response = cache.Open(resolved ?? new Uri(Release), BodyStart + pos, BodyStart + end - 1,
                                              ArchiveSize, true, false))
            using (var stream = response.GetResponseStream())
            {
                resolved = response.ResponseUri;
                foreach (Item file in pending)
                {
                    if (file != first) cache.Pump(stream, null, file.offset - pos, true);
                    cache.SavePart(file, stream, file == first ? prefix : 0, file == last, true);
                    pos = file.offset + file.size;
                }
            }
        }

        public void Fetch(Item item, string destination)
        {
            cache.Check();
            Item file = Source(item);
            long start = cache.Bytes;
            int before = cache.Requests;
            try
            {
                using (cache.Lock())
                {
                    if (!cache.Ready(file))
                    {
                        List<Item> group;
                        if (!groups.TryGetValue(file.sha512, out group)) group = new List<Item> { file };
                        cache.Retry(n => ReadBatch(group, n));
                    }
                    if (!cache.TryCopy(file, cache.PathFor(file), destination))
                        throw new IOException("Falha de integridade em " + Path.GetFileName(item.path) + ".");
                }
            }
            finally
            {
                Bytes += cache.Bytes - start;
                Requests += cache.Requests - before;
            }
        }
    }
}
