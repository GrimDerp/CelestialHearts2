using Godot;

public partial class Game : Node3D
{
	private CanvasLayer _pauseLayer;
	private PanelContainer _pausePanel;
	private float _playtimeSeconds;

	public override void _Ready()
	{
		_pauseLayer = GetNode<CanvasLayer>("PauseLayer");
		_pausePanel = GetNode<PanelContainer>("PauseLayer/VBox/PausePanel");
		_pausePanel.Visible = false;
		_pauseLayer.ProcessMode = Node.ProcessModeEnum.Always;

		Button resumeButton = GetNode<Button>("PauseLayer/VBox/PausePanel/ResumeButton");
		Button saveButton = GetNode<Button>("PauseLayer/VBox/PausePanel/SaveButton");
		Button optionsButton = GetNode<Button>("PauseLayer/VBox/PausePanel/PauseOptionsButton");
		Button mainMenuButton = GetNode<Button>("PauseLayer/VBox/PausePanel/MainMenuButton");

		resumeButton.Pressed += OnResumePressed;
		saveButton.Pressed += OnSavePressed;
		optionsButton.Pressed += OnSettingsPressed;
		mainMenuButton.Pressed += OnMainMenuPressed;

		GetTree().Paused = false;
	}

	public override void _Process(double delta)
	{
		if (!GetTree().Paused)
			_playtimeSeconds += (float)delta;
	}

	private void OnResumePressed()
	{
		SetPause(false);
	}

	private void OnSavePressed()
	{
		SaveManager.Instance.SaveProgress(_playtimeSeconds);
		// Placeholder: show a "Game Saved" toast once UI polish lands.
	}

	private void OnSettingsPressed()
	{
		SceneManager.Instance.GoTo(SceneManager.SettingsMenuPath);
	}

	private void OnMainMenuPressed()
	{
		SceneManager.Instance.GoTo(SceneManager.MainMenuPath);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.Escape)
			TogglePause();
	}

	private void TogglePause()
	{
		bool paused = !_pausePanel.Visible;
		SetPause(paused);
		_pausePanel.Visible = paused;
		if (paused)
			GetNode<Button>("PauseLayer/VBox/PausePanel/ResumeButton").GrabFocus();
	}

	private void SetPause(bool paused)
	{
		GetTree().Paused = paused;
	}
}
