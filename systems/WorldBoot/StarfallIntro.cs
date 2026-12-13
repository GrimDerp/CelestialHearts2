using Godot;

namespace CelestialHearts2.Systems.WorldBoot;

/// <summary>
/// The brief starfall intro: drops the ship from the sky onto the outcrop,
/// then hands camera + movement control back to the player via onLanded.
/// </summary>
public static class StarfallIntro
{
	public static void Run(Node parent, MeshInstance3D ship, Vector3 start, Vector3 end, float duration, System.Action onLanded)
	{
		ship.Position = start;
		var tween = parent.CreateTween();
		tween.TweenProperty(ship, "position", end, duration).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		tween.Chain().TweenCallback(Callable.From(onLanded));
	}
}
