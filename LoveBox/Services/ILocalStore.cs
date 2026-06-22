using System.Text.Json;

namespace LoveBox.Services
{
    /// <summary>
    /// Single abstraction over local, offline-first persistence.
    /// Every editor page reads/writes through this instead of duplicating
    /// File.ReadAllText / File.WriteAllText logic. This is also the seam the
    /// future LoveboxSyncService will use to enumerate every store and build
    /// an aggregate sync payload from one place.
    /// </summary>
    public interface ILocalStore
    {
        /// <summary>Load a list persisted under <paramref name="key"/>. Returns an empty list if missing or corrupt.</summary>
        Task<List<T>> LoadListAsync<T>(string key);

        /// <summary>Persist a list under <paramref name="key"/> (overwrites).</summary>
        Task SaveListAsync<T>(string key, List<T> data);

        /// <summary>True if a store file exists for <paramref name="key"/>.</summary>
        bool Exists(string key);

        /// <summary>All known store keys currently on disk (used by the sync layer).</summary>
        IEnumerable<string> ListKeys();
    }

    public sealed class JsonLocalStore : ILocalStore
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = false,
            // Make sure Serbian characters survive round-trips untouched.
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        // Guards against two rapid "save as you go" writes to the same file
        // racing each other (e.g. fast successive checkbox toggles).
        private readonly SemaphoreSlim _gate = new(1, 1);

        private static string PathFor(string key) =>
            Path.Combine(FileSystem.AppDataDirectory, $"{key}.json");

        public bool Exists(string key) => File.Exists(PathFor(key));

        public async Task<List<T>> LoadListAsync<T>(string key)
        {
            var path = PathFor(key);
            if (!File.Exists(path))
                return new List<T>();

            try
            {
                var json = await File.ReadAllTextAsync(path);
                if (string.IsNullOrWhiteSpace(json))
                    return new List<T>();

                return JsonSerializer.Deserialize<List<T>>(json, Options) ?? new List<T>();
            }
            catch (Exception ex) when (ex is JsonException or IOException)
            {
                // A partial write (app killed mid-save) or manual tampering must
                // never permanently brick a page. Fall back to an empty list.
                System.Diagnostics.Debug.WriteLine($"[JsonLocalStore] Failed to load '{key}': {ex.Message}");
                return new List<T>();
            }
        }

        public async Task SaveListAsync<T>(string key, List<T> data)
        {
            var path = PathFor(key);
            var json = JsonSerializer.Serialize(data, Options);

            await _gate.WaitAsync();
            try
            {
                // Write to a temp file first, then atomically swap. If the app is
                // killed mid-write only the temp file is corrupt, never the real one.
                var tmp = path + ".tmp";
                await File.WriteAllTextAsync(tmp, json);

                if (File.Exists(path))
                    File.Delete(path);
                File.Move(tmp, path);
            }
            finally
            {
                _gate.Release();
            }
        }

        public IEnumerable<string> ListKeys()
        {
            var dir = FileSystem.AppDataDirectory;
            if (!Directory.Exists(dir))
                yield break;

            foreach (var file in Directory.EnumerateFiles(dir, "*.json"))
                yield return Path.GetFileNameWithoutExtension(file);
        }
    }

    /// <summary>
    /// Central registry of store keys so filenames live in one place
    /// instead of being scattered string literals across pages.
    /// </summary>
    public static class StoreKeys
    {
        public const string BucketList = "bucket_list";
        public const string Kuponi = "nasi_kuponi";
        public const string Uspomene = "nase_uspomene";
        public const string Poruke = "dnevne_poruke";
    }
}
