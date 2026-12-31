using Godot;
using CelestialHearts2.Systems.TerminalGui;

namespace CelestialHearts2.Ui.Sortie;

/// <summary>
/// Compact frosted-glass Sortie quick-play card mounted inside ShipBayScene (or toggled from F9).
/// Styled strictly via TerminalUi.ApplyGlassFrame(PanelContainer).
/// </summary>
public partial class SortieCardHud : PanelContainer
{
    private SortieManager _manager;
    private Label _headerLabel;
    private Label _goalsLabel;
    private Label _logLabel;
    private ProgressBar _beatBar;
    private ProgressBar _syncBar;
    private ProgressBar _evoBar;
    private Button _launchBtn;
    private Control _activeBody;
    private LineEdit _commsInput;
    private float _syncPhase;
    private bool _syncRunning;

    public override void _Ready()
    {
        Name = "SortieCardHud";
        CustomMinimumSize = new Vector2(300f, 0f);
        TerminalUi.ApplyGlassFrame(this, borderState: 0, chamferSize: 12f);

        _manager = new SortieManager { Name = "SortieManager" };
        AddChild(_manager);
        _manager.StateChanged += RefreshUi;
        _manager.EvolutionThresholdCrossed += () =>
        {
            _logLabel.Text = "EVOLUTION THRESHOLD CROSSED! Visual flash triggered.";
        };

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 12);
        margin.AddThemeConstantOverride("margin_right", 12);
        margin.AddThemeConstantOverride("margin_top", 10);
        margin.AddThemeConstantOverride("margin_bottom", 10);
        AddChild(margin);

        var vbox = new VBoxContainer();
        vbox.AddThemeConstantOverride("separation", 6);
        margin.AddChild(vbox);

        _headerLabel = new Label { Text = "SORTIE QUICK-PLAY" };
        vbox.AddChild(_headerLabel);

        _launchBtn = new Button { Text = "Launch Sortie" };
        _launchBtn.Pressed += () =>
        {
            _manager.LaunchSortie();
            _syncRunning = true;
            _syncPhase = 0f;
        };
        vbox.AddChild(_launchBtn);

        _activeBody = new VBoxContainer();
        ((VBoxContainer)_activeBody).AddThemeConstantOverride("separation", 5);
        vbox.AddChild(_activeBody);

        _goalsLabel = new Label { Text = "Goals: - | -" };
        _activeBody.AddChild(_goalsLabel);

        _beatBar = new ProgressBar { MinValue = 0, MaxValue = SortieState.MaxBeatIndex, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 6) };
        _activeBody.AddChild(_beatBar);

        var chips = new HBoxContainer();
        chips.AddChild(MakeBtn("Scan", () => _manager.ResolveChoice("scan")));
        chips.AddChild(MakeBtn("Build", () => _manager.ResolveChoice("build")));
        chips.AddChild(MakeBtn("Bond", () => _manager.ResolveChoice("bond")));
        chips.AddChild(MakeBtn("Jump", () => _manager.ResolveChoice("jump")));
        _activeBody.AddChild(chips);

        var badges = new HBoxContainer();
        badges.AddChild(MakeBtn("Badge: Star-Wrench", () => _manager.StampQuirk("star_wrench")));
        badges.AddChild(MakeBtn("Badge: Void-Ace", () => _manager.StampQuirk("void_ace")));
        _activeBody.AddChild(badges);

        _syncBar = new ProgressBar { MinValue = 0, MaxValue = 1.0, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8) };
        _activeBody.AddChild(_syncBar);
        _activeBody.AddChild(MakeBtn("Tap Sync Resonance (0.35..0.65)", () =>
        {
            bool hit = _syncBar.Value >= 0.35 && _syncBar.Value <= 0.65;
            _manager.CompleteSyncResonance(hit);
        }));

        _evoBar = new ProgressBar { MinValue = 0, MaxValue = 1.0, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8) };
        _activeBody.AddChild(_evoBar);

        var riskRow = new HBoxContainer();
        riskRow.AddChild(MakeBtn("Push Risk", () => _manager.BankRewardsOrPushRisk(push: true)));
        riskRow.AddChild(MakeBtn("Bank XP", () => _manager.BankRewardsOrPushRisk(push: false)));
        _activeBody.AddChild(riskRow);

        var commsToggle = MakeBtn("Toggle Custom Comms", () =>
        {
            if (_commsInput != null)
                _commsInput.Visible = !_commsInput.Visible;
        });
        _activeBody.AddChild(commsToggle);

        _commsInput = new LineEdit { PlaceholderText = "Comms or Lisp S-exp...", Visible = false };
        _commsInput.TextSubmitted += txt =>
        {
            _manager.SubmitCustomComms(txt);
            _commsInput.Clear();
        };
        _activeBody.AddChild(_commsInput);

        _logLabel = new Label { Text = _manager.State.LastLine, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        vbox.AddChild(_logLabel);

        RefreshUi();
    }

    public override void _Process(double delta)
    {
        if (!_syncRunning || !_manager.State.IsActive)
            return;

        // 5-second tuning sweep across 0..1 waveform.
        _syncPhase += (float)delta / 5.0f;
        _syncBar.Value = 0.5f + 0.5f * Mathf.Sin(_syncPhase * Mathf.Tau);
    }

    private void RefreshUi()
    {
        var s = _manager.State;
        _launchBtn.Visible = !s.IsActive;
        _activeBody.Visible = s.IsActive;
        _headerLabel.Text = s.IsActive
            ? $"SORTIE [{s.ActiveCodename}] BEAT {s.BeatIndex}/{SortieState.MaxBeatIndex} | +{s.PendingXpReward} XP"
            : $"SORTIE QUICK-PLAY [{SaveManager.Instance?.GetSelectedShipCodename() ?? "KEEL-0"}]";
        _goalsLabel.Text = $"Goals: [{s.GoalTagA}] [{s.GoalTagB}]  Sync:{s.SyncCount}  Risk:{s.RiskStacks}";
        _beatBar.Value = s.BeatIndex;
        _evoBar.Value = Mathf.Clamp(s.EvolutionProgress, 0f, 1f);
        _logLabel.Text = s.LastLine;
    }

    private static Button MakeBtn(string text, System.Action onPressed)
    {
        var b = new Button { Text = text };
        b.Pressed += onPressed;
        return b;
    }
}
