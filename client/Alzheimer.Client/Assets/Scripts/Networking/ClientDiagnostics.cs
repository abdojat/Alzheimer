using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine.SceneManagement;
using UnityEngine;

namespace Alzheimer.Client.Networking
{
    // Only allowlisted metadata enters this ring. Never pass DTOs, names, URLs or tokens.
    public static class ClientDiagnostics
    {
        private static readonly object Gate = new object();
        private static readonly Queue<string> History = new Queue<string>();
        private static bool _installed;
        private static string _path;
        private static long _lastPersist;
        private static readonly object FileGate = new object();
        public static void Install()
        {
            if (_installed) return;
            _installed = true;
            _path = Path.Combine(Application.persistentDataPath, "android-diagnostics.jsonl");
            Application.logMessageReceivedThreaded += OnLog;
            Application.lowMemory += OnLowMemory;
            SceneManager.sceneLoaded += (scene, mode) => Record("scene", scene.name + ";" + mode);
            var commit = Resources.Load<TextAsset>("client-build");
            Record("startup", Application.version + ";commit=" + (commit != null ? commit.text.Trim() : "unknown")
                + ";build=" + Application.buildGUID + ";" + SystemInfo.operatingSystem + ";" + SystemInfo.deviceModel);
        }
        public static void Record(string kind, string metadata)
        {
            // Explicit JTokens avoid reflection-only anonymous properties under IL2CPP stripping.
            var entry = new JObject {
                ["utc"] = DateTimeOffset.UtcNow.ToString("O"), ["kind"] = kind,
                ["metadata"] = (metadata ?? "").Substring(0, Math.Min(metadata?.Length ?? 0, 4096))
            }.ToString(Formatting.None);
            lock (Gate) { while (History.Count >= 256) History.Dequeue(); History.Enqueue(entry); }
        }
        private static void OnLog(string message, string stack, LogType type)
        {
            // Exception messages may contain private server data; retain stack and category only.
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
            {
                var match = System.Text.RegularExpressions.Regex.Match(message ?? "", @"^([A-Za-z_][A-Za-z0-9_.]*(?:Exception|Error))\b");
                Record("managed-" + type, (match.Success ? match.Groups[1].Value : "ManagedFailure") + "\n" + stack);
                var now = System.Diagnostics.Stopwatch.GetTimestamp();
                if (_path != null && now - System.Threading.Interlocked.Read(ref _lastPersist) > System.Diagnostics.Stopwatch.Frequency)
                {
                    System.Threading.Interlocked.Exchange(ref _lastPersist, now);
                    try { Export(); }
                    catch (IOException) { } // Keep the bounded in-memory history if storage fails.
                    catch (UnauthorizedAccessException) { }
                }
            }
        }
        private static void OnLowMemory()
        {
            Record("low-memory", "optional-resource-unload");
            Resources.UnloadUnusedAssets();
        }
        public static string Export()
        {
            var path = _path ?? Path.Combine(Application.persistentDataPath, "android-diagnostics.jsonl");
            lock (FileGate)
            {
                string[] entries; lock (Gate) entries = History.ToArray();
                File.WriteAllLines(path, entries);
            }
            return path;
        }
    }
}
