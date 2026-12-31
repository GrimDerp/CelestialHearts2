using Godot;
using System;
using System.Collections.Generic;

public partial class SceneManager : Node
{
	public const string LoadingScreenPath = "res://scenes/LoadingScreen.tscn";
	public const string MainMenuPath = "res://scenes/MainMenu.tscn";
	public const string GamePath = "res://scenes/Game.tscn";
	public const string SettingsMenuPath = "res://scenes/SettingsMenu.tscn";
	public const string CreditsScreenPath = "res://scenes/CreditsScreen.tscn";
	public const string ShipBayPath = "res://scenes/ShipBay.tscn";

	/// <summary>
	/// Session guard controlling whether Game._Ready() runs the Starfall intro sequence.
	/// Set true on New Game (or explicit planet landing); cleared in Game.FinishHandoff().
	/// </summary>
	public bool PendingStarfallIntro { get; set; } = true;

	private static SceneManager _instance;
	private readonly List<string> _history = new();
	private CanvasLayer _overlayLayer;
	private ColorRect _overlay;

	public static SceneManager Instance => _instance ?? (Engine.GetMainLoop() as SceneTree).Root.GetNode<SceneManager>("SceneManager");

	public override void _Ready()
	{
		_instance = this;
		ProcessMode = Node.ProcessModeEnum.Always;

		_overlayLayer = new CanvasLayer { Name = "SceneTransitionOverlay" };
		_overlay = new ColorRect
		{
			Name = "FadeRect",
			Color = new Color(0, 0, 0, 1),
			MouseFilter = Control.MouseFilterEnum.Ignore,
			Visible = false
		};
		AddChild(_overlayLayer);
		_overlayLayer.AddChild(_overlay);
		CallDeferred(nameof(RegisterCapabilities));
	}

	private void RegisterCapabilities()
	{
		var bus = Constellation.Instance;
		if (bus == null) return;

		bus.RegisterHandler<string>(
			Constellation.TopicSceneCurrent,
			() => GetTree().CurrentScene?.SceneFilePath ?? string.Empty,
			"Returns the active scene resource path.",
			nameof(SceneManager));
	}

	public void GoTo(string scenePath)
	{
		GoTo(scenePath, 0.35f);
	}

	public void GoTo(string scenePath, float fadeSeconds)
	{
		string current = GetTree().CurrentScene?.SceneFilePath ?? "";
		if (!string.IsNullOrEmpty(current) && current != scenePath)
			_history.Add(current);

		ChangeSceneInternal(scenePath, fadeSeconds);
	}

	public void GoBack()
	{
		string target = GamePath;
		while (_history.Count > 0)
		{
			string previous = _history[_history.Count - 1];
			_history.RemoveAt(_history.Count - 1);
			if (!string.IsNullOrEmpty(previous))
			{
				target = previous;
				break;
			}
		}

		// Do NOT push the scene we're leaving back onto _history (prevents ShipBay <-> Game ping-pong).
		ChangeSceneInternal(target, 0.35f);
	}

	private void ChangeSceneInternal(string scenePath, float fadeSeconds)
	{
		GetTree().Paused = false;
		Input.MouseMode = Input.MouseModeEnum.Visible;

		FadeOut(fadeSeconds, () =>
		{
			try
			{
				GetTree().ChangeSceneToFile(scenePath);
				FadeIn(fadeSeconds);
			}
			catch (Exception e)
			{
				GD.PushError($"SceneManager: Failed to load {scenePath}: {e.Message}");
			}
		});
	}

	private void FadeOut(float seconds, System.Action onDone)
	{
		_overlay.Visible = true;
		Tween tween = CreateTween();
		tween.TweenProperty(_overlay, "color:a", 1f, seconds).SetTrans(Tween.TransitionType.Sine);
		tween.Chain().TweenCallback(Callable.From(onDone));
	}

	private void FadeIn(float seconds)
	{
		Tween tween = CreateTween();
		tween.TweenProperty(_overlay, "color:a", 0f, seconds).SetTrans(Tween.TransitionType.Sine);
		tween.Chain().TweenCallback(Callable.From(() => _overlay.Visible = false));
	}
}
