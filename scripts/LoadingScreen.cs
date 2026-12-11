using Godot;

public partial class LoadingScreen : Control
{
	[Export] private float LoadDuration = 2.0f;
	[Export] private string StatusText = "Warming up the stars...";

	private Label _statusLabel;
	private ProgressBar _progressBar;

	public override void _Ready()
	{
		_statusLabel = GetNode<Label>("CenterBox/VBox/StatusLabel");
		_progressBar = GetNode<ProgressBar>("CenterBox/VBox/ProgressBar");

		AudioManager.Instance.PlayMenuMusic();

		Tween tween = CreateTween();
		tween.TweenProperty(_progressBar, "value", 100f, LoadDuration).SetTrans(Tween.TransitionType.Sine);
		tween.Chain().TweenCallback(Callable.From(() => SceneManager.Instance.GoTo(SceneManager.MainMenuPath)));
	}

	public override void _GuiInput(Godot.InputEvent @event)
	{
		if (@event is InputEventKey key && key.Pressed && !key.Echo)
			Progress();
	}

	private void Progress()
	{
		double next = Mathf.Min(_progressBar.Value + 25d, 100d);
		_progressBar.Value = next;
		if (next >= 100d)
			SceneManager.Instance.GoTo(SceneManager.MainMenuPath);
	}
}
