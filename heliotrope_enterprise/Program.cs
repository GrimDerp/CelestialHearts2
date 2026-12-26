using System;
using System.Threading.Tasks;
using HeliotropeEnterprise.Resonance;

namespace HeliotropeEnterprise
{
    class Program
    {
        static async Task Main(string[] args)
        {
            // Path to the ledger
            string logPath = "heliotrope_enterprise/ledger/enterprise_ledger.log";
            
            var orchestrator = new EnterpriseOrchestrator(logPath);
            await orchestrator.BootSequence();

            Console.WriteLine("--- HELIOTROPE ENTERPRISE ONLINE ---");
            Console.WriteLine("Press any key to shutdown the Enterprise...");
            Console.ReadKey();
        }
    }
}