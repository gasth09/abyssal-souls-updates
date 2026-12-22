using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;

namespace Souls
{
    public sealed class RuntimeInfo
    {
        public string javaVersion, javaUrl, javaSha256, neoUrl, neoSha512;
        public long javaSize, neoSize;
    }

    public static class Bootstrap
    {
        public static RuntimeInfo Info { get { return Store.Json().Deserialize<RuntimeInfo>(Store.Text("bootstrap.json")); } }
        public static string CacheRoot = Path.Combine(Store.Local, "AbyssalSouls", "downloads");
        public static string RuntimeRoot = Path.Combine(Store.Local, "AbyssalSouls", "runtime");

        public static bool Java21(string file)
        {
            if (String.IsNullOrEmpty(file) || !File.Exists(file)) return false;
            string release = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(file)), "release");
            if (!File.Exists(release)) return false;
            string[] lines = File.ReadAllLines(release);
            if (!lines.Any(x => x.StartsWith("JAVA_VERSION=\"21.") || x == "JAVA_VERSION=\"21\"")) return false;
            // Mojang's runtime release file can omit OS_ARCH. Verify the executable itself.
            try
            {
                using (var binary = new BinaryReader(File.OpenRead(file)))
                {
                    if (binary.BaseStream.Length < 64 || binary.ReadUInt16() != 0x5A4D) return false;
                    binary.BaseStream.Position = 0x3C;
                    int offset = binary.ReadInt32();
                    if (offset < 64 || offset > binary.BaseStream.Length - 6) return false;
                    binary.BaseStream.Position = offset;
                    return binary.ReadUInt32() == 0x4550 && binary.ReadUInt16() == 0x8664;
                }
            }
            catch (IOException) { return false; }
        }

        private static bool AllowedHost(Uri u)
        {
            return u.Scheme == "https" && u.Port == 443 && u.UserInfo.Length == 0 &&
                new[] { "github.com", "release-assets.githubusercontent.com", "objects.githubusercontent.com",
                    "raw.githubusercontent.com", "cdn.modrinth.com", "mediafilez.forgecdn.net", "maven.neoforged.net", "api.adoptium.net", "piston-data.mojang.com", "piston-meta.mojang.com" }.Contains(u.Host);
        }

        public static bool Matches(string file, string hash, long size, bool sha256)
        {
            if (!File.Exists(file) || new FileInfo(file).Length != size) return false;
            using (var input = File.OpenRead(file))
            using (HashAlgorithm alg = sha256 ? (HashAlgorithm)SHA256.Create() : SHA512.Create())
                return BitConverter.ToString(alg.ComputeHash(input)).Replace("-", "").ToLowerInvariant() == hash;
        }

        public static void Download(string url, string file, long size, string hash, bool sha256,
            Action check, Action<int, string> progress, string label)
        {
            check();
            if (Matches(file, hash, size, sha256)) return;
            string parent = Store.Root(Path.GetDirectoryName(file));
            Store.Under(parent, Path.GetFileName(file));
            Directory.CreateDirectory(parent);
            string temp = file + "." + Guid.NewGuid().ToString("N") + ".part";
            try
            {
                Uri uri = new Uri(url);
                for (int redirects = 0; redirects < 5; redirects++)
                {
                    check();
                    if (!AllowedHost(uri)) throw new IOException("Origem de download inesperada.");
                    var request = (HttpWebRequest)WebRequest.Create(uri);
                    request.AllowAutoRedirect = false;
                    request.Timeout = 25000;
                    request.ReadWriteTimeout = 35000;
                    request.UserAgent = "AbyssalSouls/0.9-bootstrap";
                    using (var response = (HttpWebResponse)request.GetResponse())
                    {
                        int code = (int)response.StatusCode;
                        if (code >= 300 && code < 400)
                        {
                            string location = response.Headers["Location"];
                            if (String.IsNullOrWhiteSpace(location)) throw new IOException("Download sem destino.");
                            uri = new Uri(uri, location);
                            continue;
                        }
                        if (code != 200 || (response.ContentLength >= 0 && response.ContentLength != size))
                            throw new IOException("Tamanho inesperado no download de " + label);
                        using (var src = response.GetResponseStream())
                        using (var dst = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
                        {
                            byte[] buffer = new byte[131072]; long total = 0;
                            Stopwatch timer = Stopwatch.StartNew(); long last = -500;
                            int read;
                            while ((read = src.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                check(); total += read;
                                if (total > size) throw new IOException("Download maior que o esperado.");
                                dst.Write(buffer, 0, read);
                                if (timer.ElapsedMilliseconds - last >= 500)
                                {
                                    progress(2, "Baixando " + label + " · " + (100 * total / Math.Max(1, size)) + "%");
                                    last = timer.ElapsedMilliseconds;
                                }
                            }
                        }
                        if (!Matches(temp, hash, size, sha256)) throw new IOException("A verificação de " + label + " falhou.");
                        check();
                        if (File.Exists(file)) File.Delete(file);
                        File.Move(temp, file);
                        return;
                    }
                }
                throw new IOException("Muitos redirecionamentos no download.");
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        public static string EnsureJava(Action<int, string> progress, Action check, bool searchExisting = true)
        {
            string existing = searchExisting ? Store.FindJava() : "";
            if (Java21(existing)) return existing;
            RuntimeInfo info = Info;
            string root = Store.Root(RuntimeRoot);
            string final = Store.Under(root, info.javaVersion);
            string installed = Path.Combine(final, "bin", "java.exe");
            if (Java21(installed)) return installed;
            if (Directory.Exists(final)) throw new IOException("Java local incompleto. Renomeie a pasta " + final + " e tente novamente.");
            string archive = Store.Under(Store.Root(CacheRoot), info.javaSha256 + ".zip");
            Download(info.javaUrl, archive, info.javaSize, info.javaSha256, true, check, progress, "Java 21 (64 bits)");
            Directory.CreateDirectory(root);
            string staging = Store.Under(root, "tmp-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(staging);
            try
            {
                progress(3, "Preparando Java 21 na pasta do Abyssal Souls…");
                using (var z = ZipFile.OpenRead(archive))
                {
                    long expanded = 0;
                    if (z.Entries.Count > 12000) throw new IOException("Pacote Java inesperado.");
                    foreach (var e in z.Entries)
                    {
                        check();
                        if (e.FullName.EndsWith("/")) continue;
                        if (((e.ExternalAttributes >> 16) & 0xF000) == 0xA000) throw new IOException("Link no pacote Java.");
                        expanded += e.Length;
                        if (expanded > 600000000) throw new IOException("Pacote Java grande demais.");
                        string dst = Store.Under(staging, e.FullName);
                        Directory.CreateDirectory(Path.GetDirectoryName(dst));
                        using (var input = e.Open())
                        using (var output = new FileStream(dst, FileMode.CreateNew))
                        {
                            byte[] buffer = new byte[131072]; int read;
                            while ((read = input.Read(buffer, 0, buffer.Length)) > 0) { check(); output.Write(buffer, 0, read); }
                        }
                    }
                }
                string[] candidates = Directory.GetDirectories(staging);
                if (candidates.Length != 1 || !Java21(Path.Combine(candidates[0], "bin", "java.exe")))
                    throw new IOException("O pacote não contém Java 21 de 64 bits.");
                check(); Directory.Move(candidates[0], final);
                return installed;
            }
            finally { Install.RemoveScratch(staging); }
        }

        public static string EnsureNeo(Action<int, string> progress, Action check)
        {
            RuntimeInfo info = Info;
            string file = Store.Under(Store.Root(CacheRoot), "neoforge-21.1.268-installer.jar");
            Download(info.neoUrl, file, info.neoSize, info.neoSha512, false, check, progress, "NeoForge 21.1.268");
            return file;
        }

        public static ProcessStartInfo LaunchInfo(Target target, string executable, string prismData)
        {
            if (!File.Exists(executable)) throw new IOException("Escolha o executável do launcher.");
            if (target.Mode == "prism")
            {
                string instance = Path.GetFileName(Path.GetDirectoryName(target.Path));
                if (instance.IndexOf('"') >= 0 || prismData.IndexOf('"') >= 0) throw new IOException("Caminho inválido.");
                return new ProcessStartInfo(executable, "--dir \"" + prismData + "\" --launch \"" + instance + "\"")
                    { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(executable) };
            }
            return new ProcessStartInfo(executable) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(executable) };
        }
    }
}
