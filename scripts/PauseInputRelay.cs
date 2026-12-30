using Godot;
using System;

/// <summary>
/// Attached under PauseLayer (ProcessMode = Always) so pressing Escape while
/// GetTree().Paused == true still closes the pause menu without unpausing Game.
/// </summary>
public partial class PauseInputRelay : Node
{
	public Action EscapeWhenPaused { get; set; }

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!GetTree().Paused)
			return;

		if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.Escape)
		{
			GetViewport().SetInputAsHandled();
			EscapeWhenPaused?.Invoke();
		}
	}
}
