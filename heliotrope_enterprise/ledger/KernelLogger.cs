using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using HeliotropeEnterprise.Shared;

namespace HeliotropeEnterprise.Ledger
{
    public class KernelLogger
    {
        private readonly string _logPath;
        private readonly object _lock = new object();

        public KernelLogger(string logPath)
        {
            _logPath = logPath;
            var directory = Path.GetDirectoryName(logPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
        }

        public void RecordPulse(SystemPulse pulse)
        {
            lock (_lock)
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                var entry = JsonSerializer.Serialize(pulse, options);
                
                // Unique JSON file for every pulse
                string fileName = Path.Combine(Path.GetDirectoryName(_logPath), $"pulse_{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}.json");
                File.WriteAllText(fileName, entry);
                
                // The Ledger Stream - high-frequency append for human readability
                if (!File.Exists(_logPath))
                {
                    File.WriteAllText(_logPath, $"--- HELIOTROPE ENTERPRISE LEDGER ---\n");
                }
                
                string line = $"[{pulse.Timestamp:O}] {pulse.ComponentId} | {pulse.Status} | {pulse.Action} | {pulse.Data} | OP: {pulse.Operator}\n";
                File.AppendAllText(_logPath, line);
            }
        }
    }
}