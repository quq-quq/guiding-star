using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace ShadowTan.Core.Save
{
    // JSON is snapshotted on Unity's thread; all disk writes are serialized off-thread.
    public sealed class JsonSaveService
    {
        private readonly string directory;
        private readonly SemaphoreSlim writer = new SemaphoreSlim(1, 1);
        public string LastWarning { get; private set; }
        public string LastError { get; private set; }
        public string SavePath => Path.Combine(directory, "save.json");
        public string SettingsPath => Path.Combine(directory, "settings.json");

        public JsonSaveService(string directory) => this.directory = directory;

        public SaveData LoadSave()
        {
            return ReadWithBackup<SaveData>(SavePath, text =>
            {
                RequireVersion(text);
                return SaveMigrator.Migrate(JsonUtility.FromJson<SaveData>(text));
            });
        }

        public SettingsData LoadSettings()
        {
            return ReadWithBackup<SettingsData>(SettingsPath, text =>
            {
                RequireVersion(text);
                var data = JsonUtility.FromJson<SettingsData>(text);
                if (data == null || data.version != SettingsData.CurrentVersion) throw new FormatException("Unsupported settings version.");
                return data;
            });
        }

        private static void RequireVersion(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || !text.Contains("\"version\"")) throw new FormatException("Missing version.");
        }

        private T ReadWithBackup<T>(string path, Func<string, T> parse) where T : class
        {
            LastWarning = null;
            if (!File.Exists(path) && !File.Exists(Path.ChangeExtension(path, ".bak"))) return null;
            try { return parse(File.ReadAllText(path)); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException || error is FormatException)
            {
                LastWarning = $"Cannot read {Path.GetFileName(path)}: {error.Message}";
                try { return parse(File.ReadAllText(Path.ChangeExtension(path, ".bak"))); }
                catch (Exception backupError) when (backupError is IOException || backupError is UnauthorizedAccessException || backupError is ArgumentException || backupError is FormatException)
                {
                    LastWarning += " Backup unavailable.";
                    return null;
                }
            }
        }

        public Task WriteSaveAsync(SaveData data) => WriteAsync(SavePath, JsonUtility.ToJson(data, true));
        public Task WriteSettingsAsync(SettingsData data) => WriteAsync(SettingsPath, JsonUtility.ToJson(data, true));

        private async Task WriteAsync(string path, string json)
        {
            await writer.WaitAsync().ConfigureAwait(false);
            try
            {
                await Task.Run(() =>
                {
                    Directory.CreateDirectory(directory);
                    string temporary = path + ".tmp";
                    using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                    using (var text = new StreamWriter(stream))
                    {
                        text.Write(json);
                        text.Flush();
                        stream.Flush(true);
                    }
                    if (File.Exists(path)) File.Replace(temporary, path, Path.ChangeExtension(path, ".bak"));
                    else File.Move(temporary, path);
                }).ConfigureAwait(false);
                LastError = null;
            }
            catch (Exception error)
            {
                LastError = error.Message;
                throw;
            }
            finally { writer.Release(); }
        }
    }
}
