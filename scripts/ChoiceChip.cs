using Godot;
using System;

public partial class ChoiceChip : Button
{
    [Export] public Texture2D VerbIcon { get; set; }
    [Export] public string VerbLabel { get; set; } = "SCAN";
    [Export] public string ShortActionText { get; set; } = "Inspect Signal";
    [Export] public string RiskCostBadge { get; set; } = "";
    [Export] public string KeycapHint { get; set; } = "1";
    [Export] public AudioStream HoverSfx { get; set; }
    [Export] public AudioStream ClickSfx { get; set; }

    public string CommandId { get; private set; } = string.Empty;
    public event Action<string, ChoiceChip> ChipActivated;

    private TextureRect _iconRect;
    private Label _verbLabel;
    private Label _actionLabel;
    private Label _costLabel;
    private Label _keycapLabel;
    private AudioStreamPlayer _sfxPlayer;
    private Tween _activeTween;
    private Vector2 _basePosition;
    private bool _locked;

    public override void _Ready()
    {
        _iconRect = GetNodeOrNull<TextureRect>("Margin/HBox/VerbIcon");
        _verbLabel = GetNodeOrNull<Label>("Margin/HBox/VBox/VerbLabel");
        _actionLabel = GetNodeOrNull<Label>("Margin/HBox/VBox/ActionLabel");
        _costLabel = GetNodeOrNull<Label>("Margin/HBox/CostBadge");
        _keycapLabel = GetNodeOrNull<Label>("KeycapBadge");
        _sfxPlayer = GetNodeOrNull<AudioStreamPlayer>("SfxPlayer");

        PivotOffset = Size * 0.5f;
        _basePosition = Position;

        MouseEntered += OnHoverStart;
        MouseExited += OnHoverEnd;
        Pressed += OnChipPressed;

        ApplyVisuals();
    }

    public void Bind(string commandId, string verb, string actionText, string costBadge, string keycap, Texture2D icon = null)
    {
        CommandId = commandId;
        VerbLabel = verb.ToUpperInvariant();
        ShortActionText = actionText;
        RiskCostBadge = costBadge;
        KeycapHint = keycap;
        if (icon != null) VerbIcon = icon;

        _locked = false;
        Disabled = false;
        ApplyVisuals();
    }

    public void SetLocked(bool locked)
    {
        _locked = locked;
        Disabled = locked;
        Modulate = locked ? new Color(1, 1, 1, 0.55f) : Colors.White;
    }

    private void ApplyVisuals()
    {
        if (_iconRect != null) _iconRect.Texture = VerbIcon;
        if (_verbLabel != null) _verbLabel.Text = VerbLabel;
        if (_actionLabel != null) _actionLabel.Text = ShortActionText;
        if (_costLabel != null)
        {
            _costLabel.Text = RiskCostBadge;
            _costLabel.Visible = !string.IsNullOrWhiteSpace(RiskCostBadge);
        }
        if (_keycapLabel != null) _keycapLabel.Text = KeycapHint;
    }

    private void OnHoverStart()
    {
        if (_locked || Disabled) return;
        PlaySfx(HoverSfx);
        AnimateTo(new Vector2(1.03f, 1.03f), _basePosition + new Vector2(0, -2f), 0.08f);
    }

    private void OnHoverEnd()
    {
        if (_locked || Disabled) return;
        AnimateTo(Vector2.One, _basePosition, 0.1f);
    }

    private void OnChipPressed()
    {
        if (_locked || Disabled) return;
        _locked = true;
        PlaySfx(ClickSfx);
        AnimateTo(new Vector2(0.96f, 0.96f), _basePosition + new Vector2(0, 3f), 0.06f);
        ChipActivated?.Invoke(CommandId, this);
    }

    private void AnimateTo(Vector2 targetScale, Vector2 targetPos, float duration)
    {
        _activeTween?.Kill();
        _activeTween = CreateTween();
        _activeTween.SetParallel(true);
        _activeTween.TweenProperty(this, "scale", targetScale, duration).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _activeTween.TweenProperty(this, "position", targetPos, duration).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }

    private void PlaySfx(AudioStream stream)
    {
        if (_sfxPlayer == null || stream == null) return;
        _sfxPlayer.Stream = stream;
        _sfxPlayer.Play();
    }
}