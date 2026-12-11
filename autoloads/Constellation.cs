using Godot;

/// <summary>
/// Stub: request-response command bus (the "ask a system, wait for an answer" half
/// of the universal bus pair). StarLight covers fire-and-forget events; this one
/// will route queries like "give me zone X's seed state" without callers knowing
/// who owns the data. PigeonPost (in-game mechanic) reuses both patterns at the story layer.
/// </summary>
public partial class Constellation : Node
{
	private static Constellation _instance;

	public static Constellation Instance => _instance ?? (Engine.GetMainLoop() as SceneTree).Root.GetNode<Constellation>("Constellation");

	// TODO(M2): implement command routing (topic -> handler returning Variant), timeouts, and a registry of system capabilities.

	public override void _Ready()
	{
		_instance = this;
	}
}
