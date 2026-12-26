using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using HeliotropeEnterprise.Shared;

namespace HeliotropeEnterprise.Ledger
{
    public class ManifestManager
    {
        private readonly string _manifestPath;

        public ManifestManager(string manifestPath)
        {
            _manifestPath = manifestPath;
        }

        public void UpdateManifest(string systemName, SystemStatus status, string version)
        {
            var manifest = new Dictionary<string, SystemInfo>
            {
                { "CONTENT_ENGINE", new SystemInfo("1.0.2", status) },
                { "RESONANCE_CORE", new SystemInfo("0.9.5-BETA", status) },
                { "LEDGER_SERVICE", new SystemInfo("1.1.0", status) },
                { "NETWORK_LAYER", new SystemInfo("0.8.0", status) }
            };

            // We could update specific entries here, but for now, let's just write the state.
            var json = JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_manifestPath, json);
        }
    }

    public record SystemInfo(string Version, SystemStatus Status);
}