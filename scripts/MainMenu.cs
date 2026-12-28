using Godot;
using CelestialHearts2.Systems.TerminalGui;

public partial class MainMenu : Control
{
	private Button _newGameButton;
	private Button _continueButton;
	private Button _settingsButton;
	private Button _creditsButton;
	private Button _quitButton;

	public override void _Ready()
	{
		TerminalUi.ApplyTheme(this);
		TerminalUi.AddCrtOverlay(this);

		_newGameButton = GetNode<Button>("CenterBox/VBox/NewGameButton");
		_continueButton = GetNode<Button>("CenterBox/VBox/ContinueButton");
		_settingsButton = GetNode<Button>("CenterBox/VBox/SettingsButton");
		_creditsButton = GetNode<Button>("CenterBox/VBox/CreditsButton");
		_quitButton = GetNode<Button>("CenterBox/VBox/QuitButton");

		_newGameButton.Pressed += OnNewGamePressed;
		_continueButton.Pressed += OnContinuePressed;
		_settingsButton.Pressed += OnSettingsPressed;
		_creditsButton.Pressed += OnCreditsPressed;
		_quitButton.Pressed += OnQuitPressed;

		UpdateContinueState();
		_newGameButton.GrabFocus();
	}

	private void UpdateContinueState()
	{
		bool hasSave = SaveManager.Instance.HasSave();
		_continueButton.Disabled = !hasSave;
		_continueButton.Text = hasSave ? "Continue" : "Continue (no save)";
	}

	private void OnNewGamePressed()
	{
		SaveManager.Instance.NewGame();
		SceneManager.Instance.PendingStarfallIntro = true;
		// Trigger the Starfall landing sequence: cinematic intro -> handoff -> gameplay
		SceneManager.Instance.GoTo(SceneManager.GamePath);
	}

	private void OnContinuePressed()
	{
		// Returning/continuing skips the Starfall intro sequence.
		SceneManager.Instance.PendingStarfallIntro = false;
		SceneManager.Instance.GoTo(SceneManager.GamePath);
	}

	private void OnSettingsPressed()
	{
		SceneManager.Instance.GoTo(SceneManager.SettingsMenuPath);
	}

	private void OnCreditsPressed()
	{
		SceneManager.Instance.GoTo(SceneManager.CreditsScreenPath);
	}

	private void OnQuitPressed()
	{
		GetTree().Quit();
	}
}
