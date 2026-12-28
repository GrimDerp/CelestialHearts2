using Godot;
using System;
using CelestialHearts2.Systems.Saves;
using CelestialHearts2.Systems.TerminalGui;

/// <summary>
/// Data-driven Load Game panel controller.
/// Instantiates SaveSlotItem.tscn per slot returned by SaveManager.Instance.ListSlots().
/// </summary>
public partial class LoadGamePanel : Control
{
	[Export] public PackedScene SaveSlotItemScene { get; set; }
	[Export] private VBoxContainer _slotListContainer;
	[Export] private Label _emptyLabel;
	[Export] private Button _backButton;

	public bool IsModalOverlay { get; set; }
	public Action Closed;

	public override void _Ready()
	{
		if (IsModalOverlay)
			ProcessMode = Node.ProcessModeEnum.Always;

		TerminalUi.ApplyTheme(this);

		if (_backButton != null)
			_backButton.Pressed += OnBackPressed;

		RefreshSlots();

		if (_backButton != null)
			_backButton.GrabFocus();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.Escape)
		{
			GetViewport().SetInputAsHandled();
			OnBackPressed();
		}
	}

	public void RefreshSlots()
	{
		if (_slotListContainer == null)
			return;

		foreach (Node child in _slotListContainer.GetChildren())
		{
			child.QueueFree();
		}

		var slots = SaveManager.Instance?.ListSlots();
		bool hasSlots = slots != null && slots.Count > 0;

		if (_emptyLabel != null)
			_emptyLabel.Visible = !hasSlots;

		if (!hasSlots || SaveSlotItemScene == null)
			return;

		foreach (var meta in slots)
		{
			var item = SaveSlotItemScene.Instantiate<SaveSlotItem>();
			_slotListContainer.AddChild(item);
			item.Bind(meta);
			item.LoadRequested += OnLoadRequested;
			item.DeleteRequested += OnDeleteRequested;
		}
	}

	private void OnLoadRequested(string slotId)
	{
		if (SaveManager.Instance != null && SaveManager.Instance.LoadSlot(slotId))
		{
			if (SceneManager.Instance != null)
			{
				SceneManager.Instance.PendingStarfallIntro = false;
				SceneManager.Instance.GoTo(SceneManager.GamePath);
			}
		}
	}

	private void OnDeleteRequested(string slotId)
	{
		SaveManager.Instance?.DeleteSlot(slotId);
		RefreshSlots();
	}

	private void OnBackPressed()
	{
		Closed?.Invoke();
		if (IsModalOverlay)
			QueueFree();
		else
			SceneManager.Instance?.GoBack();
	}
}
