using Godot;

public partial class CreditsScreen : Control
{
	private Button _backButton;

	public override void _Ready()
	{
		_backButton = GetNode<Button>("BottomBar/BackButton");
		_backButton.Pressed += OnBackPressed;
		_backButton.GrabFocus();
	}

	private void OnBackPressed()
	{
		SceneManager.Instance.GoBack();
	}
}
