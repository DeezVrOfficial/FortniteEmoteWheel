using System;
using System.Collections;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace FortniteEmoteWheel.Classes
{
    public static class EmoteBundle
    {
        private const string FileName = "fn";
        private const string Url = "https://files.deez.uk/mods/" + FileName;
        private const long Size = 253239447;
        private const string Sha256 = "090cd893594b6b4b2bac75e713f1def85e03747b350b6d08a4ee6a5bce557bf7";

        private const int Attempts = 3;
        private const float RetrySeconds = 10f;
        private const float StallSeconds = 30f;

        private static bool started;

        public static AssetBundle Bundle { get; private set; }

        public static string Status { get; private set; } = "Loading emotes...";

        private static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FortniteEmoteWheel");

        public static IEnumerator Load()
        {
            if (started)
                yield break;

            started = true;
            string file = Path.Combine(Folder, FileName);

            Task<bool> check = Task.Run(() => IsValid(file));
            while (!check.IsCompleted)
                yield return null;

            bool ready = check.Result;
            for (int attempt = 1; !ready && attempt <= Attempts; attempt++)
            {
                if (attempt > 1)
                    yield return new WaitForSecondsRealtime(RetrySeconds);

                string part = file + "." + Guid.NewGuid().ToString("N") + ".part";
                using (UnityWebRequest request = new UnityWebRequest(Url, UnityWebRequest.kHttpVerbGET))
                {
                    request.downloadHandler = new DownloadHandlerFile(part) { removeFileOnAbort = true };
                    request.SendWebRequest();

                    ulong lastBytes = 0;
                    float lastProgress = Time.realtimeSinceStartup;
                    while (!request.isDone)
                    {
                        if (request.downloadedBytes != lastBytes)
                        {
                            lastBytes = request.downloadedBytes;
                            lastProgress = Time.realtimeSinceStartup;
                        }
                        else if (Time.realtimeSinceStartup - lastProgress > StallSeconds)
                            request.Abort();

                        Status = "Downloading emotes " + Mathf.Min(100, (int)(lastBytes * 100 / (ulong)Size)) + "%";
                        yield return null;
                    }

                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        Debug.LogError("[FortniteEmoteWheel] Bundle download failed (attempt " + attempt + "): " + request.error);
                        TryDelete(part);
                        continue;
                    }
                }

                Status = "Checking emotes...";
                Task<bool> install = Task.Run(() => Install(part, file));
                while (!install.IsCompleted)
                    yield return null;

                ready = install.Result;
            }

            if (!ready)
            {
                Status = "Couldn't download emotes\nRestart the game to retry";
                yield break;
            }

            Status = "Loading emotes...";
            AssetBundleCreateRequest load = AssetBundle.LoadFromFileAsync(file);
            yield return load;

            Bundle = load.assetBundle;
            if (Bundle == null)
            {
                Status = "Couldn't load emotes";
                Debug.LogError("[FortniteEmoteWheel] Unity couldn't open " + file);
            }
        }

        private static bool IsValid(string file)
        {
            try
            {
                if (!File.Exists(file) || new FileInfo(file).Length != Size)
                    return false;

                using (FileStream stream = File.OpenRead(file))
                using (SHA256 sha = SHA256.Create())
                    return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").Equals(Sha256, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception e)
            {
                Debug.LogError("[FortniteEmoteWheel] Couldn't read the bundle: " + e.Message);
                return false;
            }
        }

        private static bool Install(string part, string file)
        {
            try
            {
                if (!IsValid(part))
                {
                    Debug.LogError("[FortniteEmoteWheel] The downloaded bundle doesn't match this version of the mod");
                    TryDelete(part);
                    return false;
                }

                if (File.Exists(file))
                    File.Delete(file);

                File.Move(part, file);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[FortniteEmoteWheel] Couldn't save the bundle: " + e.Message);
                TryDelete(part);
                return false;
            }
        }

        private static void TryDelete(string file)
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception)
            {
            }
        }
    }
}
