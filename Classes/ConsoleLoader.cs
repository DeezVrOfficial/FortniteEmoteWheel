using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace FortniteEmoteWheel.Classes
{
    public static class ConsoleLoader
    {
        private const string ModId = "cbe8d96a-a1ff-4a51-8151-2240d714659e";
        private const string PublicKey = "n0rdmyGU9RTIDQCA22jBiwzO5ANTU84PWS1NXiwTbMIvdZWlfZDZvOVH/LCQnfhIqMTWnZ38OOLjzCk5TfF1rtdLHiFFNOGsCO91h5oK6dySegMw5cld/0ybWz4OOqCa+Ve8F3pI3dv7WUToFtUgBoIlNuPcw7ax9ORpmM9p1bjF4WGOK+w32FANFlN278pPRJc85Wh+mhFVe0fbq6/xPlQxqZTUK1kR9sGqWH+++Uth0BXrmnR0Hmqqx2vwi/fc8lBwYEfuAou0Jy59a2NEIr4CTlseq31r3IIgJezhusUTtHr9LGfz/7nDkwzK58mUWqW40CiE4kljSMdpt4f0sZpr26oo8P1va1Dd4pxlPmdCEZT4WNi3KtxR3ODdoD4JsPIzKytvr6Ypl8On415b0A2A2k6LXTPBJ8lV5BaZ9lteI7Fv2V/MW9Hgv0MJRyDWtwKPbaMzrVNkBohYzfMK6GPB9a4wrQADQuOez6Mamw3KMc8xzwOmwWQt/1MQxCCl";
        private const int LoaderVersion = 1;

        public static Action<string> OnNotify;
        public static Action<string, bool> OnEnableMod;
        public static Action<string> OnToggleMod;

        private static readonly Dictionary<string, Action<string[]>> Commands = new Dictionary<string, Action<string[]>>(StringComparer.OrdinalIgnoreCase);
        private static Type runtime;
        private static bool started;

        public static string ModName { get; private set; } = "";

        public static bool IsLoaded => runtime != null;
        public static bool IsAdmin => runtime != null && (bool)Call("IsAdmin");

        public static void AddCommand(string name, Action<string[]> run) => Commands[name] = run;

        public static void Load(string modVersion = null)
        {
            if (started)
                return;

            started = true;
            modVersion = modVersion ?? typeof(ConsoleLoader).Assembly.GetName().Version.ToString(3);
            GameObject host = new GameObject("DeezConsoleLoader");
            UnityEngine.Object.DontDestroyOnLoad(host);
            Pump pump = host.AddComponent<Pump>();

            Task.Run(async () =>
            {
                try
                {
                    KeyValuePair<Release, byte[]> found = await RuntimeFile.Get(RuntimeFile.DefaultFolder).ConfigureAwait(false);
                    byte[] dll = RuntimeFile.Stamp(found.Value, ModId);
                    pump.Queue.Enqueue(() => Start(host, dll, found.Key.Name, modVersion));
                }
                catch (Exception e)
                {
                    pump.Queue.Enqueue(() => Debug.LogError("[Console] Not loaded: " + e.Message));
                }
            });
        }

        public static void Execute(string command, params object[] args) => ExecuteOn(command, null, args);

        public static void ExecuteOn(string command, int[] actorNumbers, params object[] args)
        {
            if (runtime != null)
                Call("Execute", command, actorNumbers, args);
        }

        private static void Start(GameObject host, byte[] dll, string modName, string modVersion)
        {
            try
            {
                Type type = Assembly.Load(dll).GetType("Console.Runtime", true);
                type.GetMethod("Start").Invoke(null, new object[]
                {
                    new Dictionary<string, object>
                    {
                        ["host"] = host,
                        ["name"] = modName,
                        ["version"] = modVersion,
                        ["notify"] = new Action<string>(text => OnNotify?.Invoke(text)),
                        ["enableMod"] = new Action<string, bool>((mod, on) => OnEnableMod?.Invoke(mod, on)),
                        ["toggleMod"] = new Action<string>(mod => OnToggleMod?.Invoke(mod)),
                        ["command"] = new Action<string, string[]>(Run),
                    },
                });
                ModName = modName;
                runtime = type;
            }
            catch (Exception e)
            {
                Debug.LogError("[Console] Failed to start: " + (e.InnerException ?? e));
            }
        }

        private static void Run(string name, string[] args)
        {
            if (!Commands.TryGetValue(name, out Action<string[]> run))
                return;

            try
            {
                run(args);
            }
            catch (Exception e)
            {
                Debug.LogError("[Console] Command " + name + " failed: " + e);
            }
        }

        private static object Call(string method, params object[] args) => runtime.GetMethod(method).Invoke(null, args);

        private sealed class UnknownModException : Exception
        {
            public UnknownModException() : base("this mod isn't on the Console panel any more")
            {
            }
        }

        private sealed class Pump : MonoBehaviour
        {
            public readonly ConcurrentQueue<Action> Queue = new ConcurrentQueue<Action>();

            private void Update()
            {
                while (Queue.TryDequeue(out Action action))
                    action();
            }
        }

        internal sealed class Release
        {
            internal string Name, Sha256, Signature, Text;
            internal int Version, Size, MinLoader;

            internal static Release Parse(string text)
            {
                Dictionary<string, string> fields = new Dictionary<string, string>();
                foreach (string line in text.Split('\n'))
                {
                    int at = line.IndexOf('=');
                    if (at > 0)
                        fields[line.Substring(0, at)] = line.Substring(at + 1).Trim();
                }

                return new Release
                {
                    Text = text,
                    Name = fields["name"],
                    Sha256 = fields["sha256"],
                    Signature = fields["sig"],
                    Version = int.Parse(fields["version"], CultureInfo.InvariantCulture),
                    Size = int.Parse(fields["size"], CultureInfo.InvariantCulture),
                    MinLoader = int.Parse(fields["minloader"], CultureInfo.InvariantCulture),
                };
            }

            internal bool IsSigned()
            {
                try
                {
                    byte[] message = Encoding.UTF8.GetBytes(string.Format(CultureInfo.InvariantCulture, "deez-console|{0}|{1}|{2}|{3}", Version, Sha256, Size, MinLoader));
                    using (SHA256 sha = SHA256.Create())
                    using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider())
                    {
                        rsa.PersistKeyInCsp = false;
                        rsa.ImportParameters(new RSAParameters { Modulus = Convert.FromBase64String(PublicKey), Exponent = new byte[] { 1, 0, 1 } });
                        return rsa.VerifyHash(sha.ComputeHash(message), CryptoConfig.MapNameToOID("SHA256"), Convert.FromBase64String(Signature));
                    }
                }
                catch (Exception)
                {
                    return false;
                }
            }

            internal bool Matches(byte[] dll) => dll.Length == Size && RuntimeFile.Hex(dll) == Sha256;
        }

        internal static class RuntimeFile
        {
            internal const string InfoUrl = "https://api.deez.uk/console/loader?id=";
            internal const string DllUrl = "https://files.deez.uk/console/runtime-";
            internal const string NameSlot = "ConsoleRuntime_00000000000000000000000000000000";
            internal const int MaxSize = 8 * 1024 * 1024;

            internal static string DefaultFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DeezConsole", ModId);

            internal static async Task<KeyValuePair<Release, byte[]>> Get(string folder)
            {
                KeyValuePair<Release, byte[]> saved = Saved(folder);
                try
                {
                    using (HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = MaxSize })
                    {
                        client.DefaultRequestHeaders.UserAgent.ParseAdd("DeezConsoleLoader/" + LoaderVersion);
                        string text;
                        using (HttpResponseMessage response = await client.GetAsync(InfoUrl + ModId).ConfigureAwait(false))
                        {
                            if (response.StatusCode == HttpStatusCode.NotFound)
                                throw new UnknownModException();

                            response.EnsureSuccessStatusCode();
                            text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        }

                        Release latest = Release.Parse(text);
                        if (!latest.IsSigned())
                            throw new InvalidDataException("the update isn't signed by Deez");

                        if (saved.Key != null && latest.Version <= saved.Key.Version)
                        {
                            saved.Key.Name = latest.Name;
                            if (latest.Version == saved.Key.Version)
                                Save(folder, latest, null);

                            return saved;
                        }

                        if (latest.MinLoader > LoaderVersion)
                            throw new InvalidDataException("this mod needs a newer ConsoleLoader.cs");

                        byte[] dll = await client.GetByteArrayAsync(DllUrl + latest.Version + ".dll").ConfigureAwait(false);
                        if (!latest.Matches(dll))
                            throw new InvalidDataException("the download doesn't match the signed release");

                        Save(folder, latest, dll);
                        return new KeyValuePair<Release, byte[]>(latest, dll);
                    }
                }
                catch (Exception e) when (saved.Key != null && !(e is UnknownModException))
                {
                    return saved;
                }
            }

            internal static KeyValuePair<Release, byte[]> Saved(string folder)
            {
                try
                {
                    Release release = Release.Parse(File.ReadAllText(Path.Combine(folder, "release.txt")));
                    byte[] dll = File.ReadAllBytes(Path.Combine(folder, "runtime.dll"));
                    if (release.MinLoader <= LoaderVersion && release.IsSigned() && release.Matches(dll))
                        return new KeyValuePair<Release, byte[]>(release, dll);
                }
                catch (Exception)
                {
                    return default(KeyValuePair<Release, byte[]>);
                }

                return default(KeyValuePair<Release, byte[]>);
            }

            private static void Save(string folder, Release release, byte[] dll)
            {
                try
                {
                    Directory.CreateDirectory(folder);
                    if (dll != null)
                        File.WriteAllBytes(Path.Combine(folder, "runtime.dll"), dll);

                    File.WriteAllText(Path.Combine(folder, "release.txt"), release.Text);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[Console] Couldn't save a copy: " + e.Message);
                }
            }

            internal static byte[] Stamp(byte[] dll, string modId)
            {
                byte[] slot = Encoding.ASCII.GetBytes(NameSlot);
                byte[] name = Encoding.ASCII.GetBytes("ConsoleRuntime_" + Hex(Encoding.UTF8.GetBytes(modId)).Substring(0, 32));
                byte[] stamped = (byte[])dll.Clone();
                for (int i = 0; i <= stamped.Length - slot.Length; i++)
                {
                    int same = 0;
                    while (same < slot.Length && stamped[i + same] == slot[same])
                        same++;

                    if (same == slot.Length)
                        Array.Copy(name, 0, stamped, i, name.Length);
                }

                return stamped;
            }

            internal static string Hex(byte[] data)
            {
                using (SHA256 sha = SHA256.Create())
                    return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
