using System.Text.Json;

namespace LoveBox.Services
{
    /// <summary>
    /// Aggregate payload sent to (and mirrored by) the future lovebox.api backend.
    /// The backend treats this as an idempotent upsert source; local files are
    /// never deleted after sync, so this is purely an additive mirror.
    /// </summary>
    public sealed class SyncPayload
    {
        public string DeviceId { get; set; } = "";
        public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;

        // Raw JSON blobs per store key. Kept as JsonElement so the sync layer
        // doesn't need a compile-time dependency on every page's model type.
        public Dictionary<string, JsonElement> Stores { get; set; } = new();
    }

    public interface ILoveboxSyncService
    {
        /// <summary>Collects every local store into a single aggregate payload.</summary>
        Task<SyncPayload> BuildPayloadAsync();
    }

    /// <summary>
    /// Decoupled client-side aggregator. It reads every JSON store via the file
    /// system (through the same AppDataDirectory ILocalStore uses) and packs them
    /// into one DTO ready to POST to the backend. Network transport is intentionally
    /// NOT implemented yet — this is the seam, ready for the API to be wired in.
    /// </summary>
    public sealed class LoveboxSyncService : ILoveboxSyncService
    {
        private readonly ILocalStore _store;

        public LoveboxSyncService(ILocalStore store) => _store = store;

        public async Task<SyncPayload> BuildPayloadAsync()
        {
            var payload = new SyncPayload
            {
                DeviceId = GetOrCreateDeviceId()
            };

            foreach (var key in _store.ListKeys())
            {
                var path = Path.Combine(FileSystem.AppDataDirectory, $"{key}.json");
                try
                {
                    var json = await File.ReadAllTextAsync(path);
                    if (string.IsNullOrWhiteSpace(json)) continue;

                    using var doc = JsonDocument.Parse(json);
                    payload.Stores[key] = doc.RootElement.Clone();
                }
                catch (Exception ex) when (ex is JsonException or IOException)
                {
                    System.Diagnostics.Debug.WriteLine($"[Sync] Skipping unreadable store '{key}': {ex.Message}");
                }
            }

            return payload;
        }

        // Stable per-install identifier so the backend can distinguish devices
        // when reconciling simultaneous offline edits.
        private static string GetOrCreateDeviceId()
        {
            const string key = "DeviceId";
            var id = Preferences.Default.Get(key, "");
            if (string.IsNullOrEmpty(id))
            {
                id = Guid.NewGuid().ToString();
                Preferences.Default.Set(key, id);
            }
            return id;
        }
    }
}
