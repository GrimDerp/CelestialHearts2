using Godot;
using CelestialHearts2.Systems.TerminalGui;

public partial class MainMenu : Control
{
	private const string LoadGamePanelScenePath = "res://scenes/ui/LoadGamePanel.tscn";

	private Button _newGameButton;
	private Button _continueButton;
	private Button _loadGameButton;
	private Button _settingsButton;
	private Button _creditsButton;
	private Button _quitButton;
	private LoadGamePanel _loadOverlay;
	private CelestialHearts2.Systems.Audio.CelestialMusicConductor _menuMusic;

	public override void _Ready()
	{
		TerminalUi.ApplyTheme(this);
		TerminalUi.AddCrtOverlay(this);

		_menuMusic = new CelestialHearts2.Systems.Audio.CelestialMusicConductor { Name = "MenuMusicConductor" };
		AddChild(_menuMusic);
		_menuMusic.RestartThemeWithFade(1.4f);

		_newGameButton = GetNode<Button>("CenterBox/VBox/NewGameButton");
		_continueButton = GetNode<Button>("CenterBox/VBox/ContinueButton");
		_loadGameButton = GetNodeOrNull<Button>("CenterBox/VBox/LoadGameButton");
		_settingsButton = GetNode<Button>("CenterBox/VBox/SettingsButton");
		_creditsButton = GetNode<Button>("CenterBox/VBox/CreditsButton");
		_quitButton = GetNode<Button>("CenterBox/VBox/QuitButton");

		_newGameButton.Pressed += OnNewGamePressed;
		_continueButton.Pressed += OnContinuePressed;
		if (_loadGameButton != null)
			_loadGameButton.Pressed += OnLoadGamePressed;
		_settingsButton.Pressed += OnSettingsPressed;
		_creditsButton.Pressed += OnCreditsPressed;
		_quitButton.Pressed += OnQuitPressed;

		UpdateContinueState();
		_newGameButton.GrabFocus();
	}

	private void UpdateContinueState()
	{
		string recentSlot = SaveManager.Instance.GetMostRecentSlotId();
		bool hasSave = !string.IsNullOrEmpty(recentSlot);
		_continueButton.Disabled = !hasSave;
		_continueButton.Text = hasSave ? "Continue" : "Continue (no save)";
		if (_loadGameButton != null)
			_loadGameButton.Disabled = !hasSave;
	}

	private void OnNewGamePressed()
	{
		_menuMusic?.FadeOut(0.30f);
		SaveManager.Instance.NewGame();
		SceneManager.Instance.PendingStarfallIntro = true;
		SceneManager.Instance.GoTo(SceneManager.GamePath);
	}

	private void OnContinuePressed()
	{
		string recentSlot = SaveManager.Instance.GetMostRecentSlotId();
		if (string.IsNullOrEmpty(recentSlot))
			return;

		if (SaveManager.Instance.LoadSlot(recentSlot))
		{
			_menuMusic?.FadeOut(0.30f);
			SceneManager.Instance.PendingStarfallIntro = false;
			SceneManager.Instance.GoTo(SceneManager.GamePath);
		}
	}

	private void OnLoadGamePressed()
	{
		if (_loadOverlay != null && IsInstanceValid(_loadOverlay))
			return;

		var scene = GD.Load<PackedScene>(LoadGamePanelScenePath);
		if (scene == null)
			return;

		_loadOverlay = scene.Instantiate<LoadGamePanel>();
		_loadOverlay.IsModalOverlay = true;
		_loadOverlay.Closed += () =>
		{
			_loadOverlay = null;
			UpdateContinueState();
			if (_loadGameButton != null)
				_loadGameButton.GrabFocus();
			else
				_newGameButton.GrabFocus();
		};
		AddChild(_loadOverlay);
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
