// systems/Saves/SaveSlotItem.cs
using Godot;

namespace CelestialHearts2.Systems.Saves;

public partial class SaveSlotItem : PanelContainer
{
    [Signal] public delegate void LoadRequestedEventHandler(string slotId);
    [Signal] public delegate void DeleteRequestedEventHandler(string slotId);

    [Export] private TextureRect? _thumbnail;
    [Export] private Label? _titleLabel;
    [Export] private Label? _metaLabel;
    [Export] private Label? _badgeLabel;
    [Export] private Button? _loadButton;
    [Export] private Button? _deleteButton;

    private string _slotId = string.Empty;

    public override void _Ready()
    {
        if (_loadButton != null)
            _loadButton.Pressed += () => EmitSignal(SignalName.LoadRequested, _slotId);

        if (_deleteButton != null)
            _deleteButton.Pressed += () => EmitSignal(SignalName.DeleteRequested, _slotId);
    }

    public void Bind(SaveSlotMetadata meta)
    {
        _slotId = meta.SlotId;

        if (_titleLabel != null)
            _titleLabel.Text = meta.DisplayTitle;

        if (_metaLabel != null)
        {
            string localTime = meta.SavedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
            string play = $"{(int)meta.PlayTime.TotalHours:D2}:{meta.PlayTime.Minutes:D2}:{meta.PlayTime.Seconds:D2}";
            _metaLabel.Text = $"{meta.ShipCodename} | {meta.ZoneName} | {play} | {localTime}";
        }

        if (_badgeLabel != null)
        {
            string badge = meta.IsAutoSave ? "AUTO" : string.Empty;
            if (meta.UsedBackupRecovery)
                badge = string.IsNullOrEmpty(badge) ? "RECOVERED" : $"{badge} / RECOVERED";
            _badgeLabel.Text = badge;
            _badgeLabel.Visible = !string.IsNullOrEmpty(badge);
        }

        if (_deleteButton != null)
            _deleteButton.Disabled = meta.IsAutoSave;

        LoadThumbnail(meta.ThumbnailPath);
    }

    private void LoadThumbnail(string? userPath)
    {
        if (_thumbnail == null || string.IsNullOrWhiteSpace(userPath) || !FileAccess.FileExists(userPath))
            return;

        var img = new Image();
        if (img.Load(userPath) == Error.Ok)
            _thumbnail.Texture = ImageTexture.CreateFromImage(img);
    }
}
