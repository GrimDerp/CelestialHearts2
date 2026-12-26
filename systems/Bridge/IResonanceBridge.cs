using System.Threading.Tasks;
using HeliotropeEnterprise.Shared;

public sealed record ResonanceDispatch(string Channel, string SenderId, string Line, SystemStatus Status);

public interface IResonanceBridge
{
	void BindToStarLight(StarLight starLight);
	Task RecordMilestoneAsync(string componentId, string action, string payload, SystemStatus status = SystemStatus.Active);
	void EmitPigeonPost(ResonanceDispatch dispatch); // feeds TerminalUi / PigeonPost offline
	string ExportLedgerSnapshotJson(string agentSeedId); // shareable Founding Agent / Expedition Log
}
