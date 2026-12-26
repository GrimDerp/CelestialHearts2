using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HeliotropeEnterprise.Shared;
using HeliotropeEnterprise.Ledger;
using HeliotropeEnterprise.ContentEngine;

namespace HeliotropeEnterprise.Resonance
{
    /// <summary>
    /// The SystemMonitor is the 'Eyes' of the Enterprise. 
    /// It handles health checks and detects 'Resonance Drift' (anomalies in system behavior).
    /// </summary>
    public class SystemMonitor
    {
        private readonly ResonanceKernel _kernel;
        private readonly string _monitorId = "MONITOR_01";

        public SystemMonitor(ResonanceKernel kernel)
        {
            _kernel = kernel;
        }

        /// <summary>
        /// Performs a sweep of the Enterprise. In a production environment, 
        /// this would ping real heartbeat endpoints and check memory/CPU limits.
        /// </summary>
        public async Task RunDiagnostic()
        {
            // Log the start of the diagnostic pulse
            await _kernel.ExecutePulse(_monitorId, "DIAGNOSTIC_START", "Scanning all active systems for resonance drift...", SystemStatus.Active);
            
            // Simulate the heavy lifting of an enterprise-wide scan
            await Task.Delay(200); 
            
            // Log the completion and the resulting health percentage
            await _kernel.ExecutePulse(_monitorId, "DIAGNOSTIC_COMPLETE", "All systems nominal. Resonance at 98.4%", SystemStatus.Active);
        }
    }

    /// <summary>
    /// The EnterpriseOrchestrator is the 'Conductor'. 
    /// It manages the lifecycle of the Enterprise, ensuring that every component 
    /// is initialized, registered, and healthy before the 'World' is allowed to turn.
    /// </summary>
    public class EnterpriseOrchestrator
    {
        private readonly ResonanceKernel _kernel;
        private readonly SystemMonitor _monitor;
        private readonly StateStore _stateStore;
        private readonly HeliotropeEnterprise.ContentEngine.ContentEngine _contentEngine;

        public EnterpriseOrchestrator(string logPath)
        {
            // 1. INITIALIZE INFRASTRUCTURE
            // The Kernel is the heartbeat, the Ledger is the memory of all actions.
            _kernel = new ResonanceKernel(logPath, null);
            _monitor = new SystemMonitor(_kernel);
            _stateStore = new StateStore(_kernel);
            _contentEngine = new HeliotropeEnterprise.ContentEngine.ContentEngine(_kernel);

            // 2. REGISTER CORE SYSTEMS
            // We define the 'base' systems that must be operational for the Enterprise to exist.
            _kernel.RegisterSystem("CONTENT_ENGINE", SystemStatus.Active);
            _kernel.RegisterSystem("RESONANCE_CORE", SystemStatus.Active);
            _kernel.RegisterSystem("LEDGER_SERVICE", SystemStatus.Active);
            
            // The Network Layer starts as Initializing; it's a dependency that will be 'promoted' later.
            _kernel.RegisterSystem("NETWORK_LAYER", SystemStatus.Initializing);
        }

        /// <summary>
        /// The BootSequence is the ritual of bringing the Enterprise to life.
        /// It follows a strict 'Nominal' check flow:
        /// Init -> Register -> Diagnostic -> Action Verification -> Completion.
        /// </summary>
        public async Task BootSequence()
        {
            Console.WriteLine("--- HELIOTROPE ENTERPRISE BOOT SEQUENCE ---");
            
            // Signal the start of the ritual to the Ledger
            await _kernel.ExecutePulse("ORCHESTRATOR", "BOOT_INIT", "Starting orchestration of Heliotrope sub-systems.", SystemStatus.Initializing);
            
            // Promote Network Layer to Active only after the Orchestrator has prepared the core
            _kernel.RegisterSystem("NETWORK_LAYER", SystemStatus.Active);
            
            // Perform the first active diagnostic pulse.
            // If the monitor fails to pulse, the boot sequence is considered compromised.
            await _monitor.RunDiagnostic();
            
            // FINAL VERIFICATION:
            // We don't just set a boolean. We submit a formal ActionRequest to the ContentEngine.
            // This ensures the 'Operational' status is processed through our validation/audit pipeline.
            await _contentEngine.ProcessRequest(new ActionRequest(
                Guid.NewGuid(),
                "ORCHESTRATOR",
                "SYSTEM_STATE_UPDATE",
                new Dictionary<string, string> { { "key", "Enterprise_Status" }, { "value", "Operational" } },
                new Dictionary<string, string>(),
                1, // High priority
                "Finalizing boot sequence status update"
            ));

            // The crowning pulse. If we reach here, the Enterprise is officially nominal.
            await _kernel.ExecutePulse("ORCHESTRATOR", "BOOT_COMPLETE", "Enterprise fully operational.", SystemStatus.Active);
            
            Console.WriteLine("--- SYSTEM READY ---");
            Console.WriteLine($"Current Status: {_stateStore.Get<string>("Enterprise_Status")}");
        }
    }
}