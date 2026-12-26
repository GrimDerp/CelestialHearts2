using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using HeliotropeEnterprise.Shared;

namespace HeliotropeEnterprise.Resonance
{
    /// <summary>
    /// A thread-safe, reactive store for global Enterprise variables.
    /// This represents the "Memory" of the Heliotrope Enterprise.
    /// </summary>
    public class StateStore
    {
        private readonly ConcurrentDictionary<string, object> _variables = new ConcurrentDictionary<string, object>();
        private readonly ResonanceKernel _kernel;
        private readonly string _storeId = "STATE_STORE_01";

        public StateStore(ResonanceKernel kernel)
        {
            _kernel = kernel;
            
            // Initialize some default system variables
            _variables["Enterprise_Status"] = "Boot_Complete";
            _variables["Resonance_Level"] = 0.75f;
            _variables["Auth_Level"] = 1;
            _variables["Active_Nodes"] = 4;

            _kernel.RegisterSystem("STATE_STORE", SystemStatus.Active);
        }

        /// <summary>
        /// Retrieves a value from the store.
        /// </summary>
        public T Get<T>(string key, T defaultValue = default)
        {
            if (_variables.TryGetValue(key, out var value))
            {
                return (T)value;
            }
            return defaultValue;
        }

        /// <summary>
        /// Updates a value in the store and pulses the kernel with the change.
        /// </summary>
        public void Set(string key, object value)
        {
            _variables[key] = value;
            
            _kernel.ExecutePulse(_storeId, "STATE_UPDATE", 
                $"Updated {key} to {value}", 
                SystemStatus.Active);
        }

        /// <summary>
        /// Returns a snapshot of all current variables.
        /// </summary>
        public IDictionary<string, object> GetAll()
        {
            return new Dictionary<string, object>(_variables);
        }
    }
}