using System.Threading.Tasks;
using HeliotropeEnterprise.Shared;
using SkeletonGreen.Core.Commands;

public sealed record ResonanceDispatch(string Channel, string SenderId, string Line, SystemStatus Status);

public interface IResonanceBridge
{
	void BindToStarLight(StarLight starLight);
	Task RecordMilestoneAsync(string componentId, string action, string payload, SystemStatus status = SystemStatus.Active);
	void EmitPigeonPost(ResonanceDispatch dispatch); // feeds TerminalUi / PigeonPost offline
	string ExportLedgerSnapshotJson(string agentSeedId); // shareable Founding Agent / Expedition Log

	/// <summary>
	/// Future LLM seam: submits a bounded IGmCommand through the exact same allowlisted
	/// schema GmBrain uses offline with Tracery (zero direct scene node access).
	/// </summary>
	GmCommandResult DispatchGmCommand(IGmCommand command) =>
		new(false, command?.CommandId ?? string.Empty, "bridge_not_bound");
}
