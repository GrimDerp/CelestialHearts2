using Godot;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Systems.Tracery;
using CelestialHearts2.Systems.TerminalGui;

public partial class LoadingScreen : Control
{
	[Export] private float LoadDuration = 2.5f;
	[Export] private float CharactersPerSecond = 45f;
	[Export] private string[] IntroLines = {
		"Warming up the stars...",
		"Spooling the constellations.",
		"Greasing the pigeon post."
	};

	private Label _statusLabel;
	private string[] _activeLines;
	private ProgressBar _progressBar;
	private Tween _progressTween;

	private int _lineIndex;
	private int _charCount;
	private float _charTimer;
	private bool _textDone;
	private bool _finished;

	public override void _Ready()
	{
		TerminalUi.ApplyTheme(this);
		TerminalUi.AddCrtOverlay(this);

		_statusLabel = GetNode<Label>("CenterBox/VBox/StatusLabel");
		_progressBar = GetNode<ProgressBar>("CenterBox/VBox/ProgressBar");
		_statusLabel.Text = "";

		_activeLines = GenerateIntroLines();

		AudioManager.Instance.PlayMenuMusic();

		_progressTween = CreateTween();
		_progressTween.TweenProperty(_progressBar, "value", 100f, LoadDuration).SetTrans(Tween.TransitionType.Sine);
		_progressTween.Chain().TweenCallback(Callable.From(CheckComplete));
	}

	public override void _Process(double delta)
	{
		if (_textDone || _finished)
			return;

		_charTimer += (float)delta;
		while (_charTimer >= 1f / CharactersPerSecond && !_textDone)
		{
			_charTimer -= 1f / CharactersPerSecond;
			TypeNextChar();
		}
		if (_textDone)
			CheckComplete();
	}

	public override void _GuiInput(Godot.InputEvent @event)
	{
		if (@event is InputEventKey key && key.Pressed && !key.Echo)
			Skip();
	}

	private string[] GenerateIntroLines()
	{
		// Pull the intro seed from Tracery, not the wall clock — same world, same words.
		var introSeed = TracerySeedRegistry.Derive(ZoneManager.Instance.WorldSeed, "intro:loading");
		var lines = TracerySimulator.Resolve(BuiltInScripts.LoadingIntro(), introSeed);
		return lines.Count > 0 ? lines.ToArray() : IntroLines;
	}

	private void TypeNextChar()
	{
		string line = _activeLines[_lineIndex];
		_charCount = Mathf.Min(_charCount + 1, line.Length);
		_statusLabel.Text = line.Substring(0, _charCount);
		if (_charCount >= line.Length)
		{
			_lineIndex++;
			_charCount = 0;
			if (_lineIndex >= _activeLines.Length)
				_textDone = true;
		}
	}

	private void CheckComplete()
	{
		if (_textDone && _progressBar.Value >= 100d)
			Finish();
	}

	private void Skip()
	{
		_textDone = true;
		_progressTween?.Kill();
		_progressBar.Value = 100d;
		Finish();
	}

	private void Finish()
	{
		if (_finished)
			return;
		_finished = true;
		SceneManager.Instance.GoTo(SceneManager.MainMenuPath);
	}
}
