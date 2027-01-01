using Godot;
using System.Collections.Generic;
using System.Linq;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Systems.TerminalGui;
using CelestialHearts2.Systems.Entities;

namespace CelestialHearts2.Systems.CharacterSheet;

/// <summary>
/// Pilot-and-ship sheet UI. Three faces, one body:
/// COMBINED (Tab) = everything at a glance, INVENTORY (I) = hold + paper doll, SHEET (C) = stats + modules.
/// Content is rebuilt on every open so stale cargo can never haunt you.
/// </summary>
public partial class CharacterSheetPanel : Control
{
    public enum Face { Combined, Inventory, Sheet }

    private const float PanelWidth = 760f;

    private Face _face;
    private VBoxContainer _content;

    public Face CurrentFace { get; private set; }
    public bool IsOpen { get; private set; }

    // Fires true on Open, false on Close. The game uses this to hand the pilot over to the UI.
    public System.Action<bool> InputOwnershipChanged;

    public static CharacterSheetPanel Create()
    {
        var panel = new CharacterSheetPanel { Name = "CharacterSheetPanel" };
        panel.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        panel.Visible = false;
        panel.BuildUi();
        return panel;
    }

    private void BuildUi()
    {
        Theme = TerminalUi.GetTheme();

        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.55f) };
        dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(dim);

        var center = new CenterContainer();
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(center);

        AddChild(new BackBufferCopy
        {
            Name = "SheetBackBuffer",
            CopyMode = BackBufferCopy.CopyModeEnum.Viewport
        });

        var frame = new PanelContainer { Name = "SheetGlassFrame" };
        center.AddChild(frame);
        CelestialHearts2.Systems.TerminalGui.TerminalUi.ApplyGlassFrame(frame, borderState: 0, chamferSize: 12f);

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 16);
        margin.AddThemeConstantOverride("margin_right", 16);
        margin.AddThemeConstantOverride("margin_top", 12);
        margin.AddThemeConstantOverride("margin_bottom", 12);
        frame.AddChild(margin);

        var column = new VBoxContainer { CustomMinimumSize = new Vector2(PanelWidth, 0) };
        margin.AddChild(column);

        var titleRow = new HBoxContainer();
        column.AddChild(titleRow);
        titleRow.AddChild(MakeTab("COMBINED [TAB]", Face.Combined));
        titleRow.AddChild(MakeTab("INVENTORY [I]", Face.Inventory));
        titleRow.AddChild(MakeTab("SHEET [C]", Face.Sheet));

        var pathBtn = new Button { Text = "PATH [P]" };
        pathBtn.Pressed += () => CelestialHearts2.Ui.Progression.ProgressionTreeController.ToggleOverlay(GetTree());
        titleRow.AddChild(pathBtn);

        var jobsBtn = new Button { Text = "JOBS" };
        jobsBtn.Pressed += () => CelestialHearts2.UI.Progression.JobDeckPanel.ToggleOverlay(GetTree());
        titleRow.AddChild(jobsBtn);

        var spacer = new Control();
        spacer.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        titleRow.AddChild(spacer);

        var closeBtn = new Button { Text = "← BACK [ESC]" };
        closeBtn.Pressed += Close;
        titleRow.AddChild(closeBtn);

        _content = new VBoxContainer();
        column.AddChild(_content);

        // Repaint live if something mutates the sheet while we're open.
        if (CharacterSheetManager.Instance != null)
            CharacterSheetManager.Instance.Changed += OnSheetChanged;
    }

    public override void _ExitTree()
    {
        if (CharacterSheetManager.Instance != null)
            CharacterSheetManager.Instance.Changed -= OnSheetChanged;
    }

    private void OnSheetChanged()
    {
        if (IsOpen)
            RebuildContent();
    }

    private Button MakeTab(string text, Face face)
    {
        var button = new Button { Text = text };
        button.Pressed += () => SetFace(face);
        return button;
    }

    public void Open(Face face)
    {
        IsOpen = true;
        Visible = true;
        SetFace(face);
        InputOwnershipChanged?.Invoke(true);
    }

    public void Close()
    {
        IsOpen = false;
        Visible = false;
        InputOwnershipChanged?.Invoke(false);
    }

    private bool _inventoryExpanded = true;
		
	public void Toggle(Face face)
    {
        if (IsOpen && CurrentFace == face)
            Close();
        else
            Open(face);
    }

    private void SetFace(Face face)
    {
        _face = face;
        CurrentFace = face;
        if (face == Face.Inventory)
            _inventoryExpanded = true;
        RebuildContent();
    }

    private Game FindGameNode()
    {
        var root = GetTree()?.Root;
        if (root == null) return null;
        foreach (var child in root.GetChildren())
        {
            if (child is Game g)
                return g;
        }
        return null;
    }

    private void RebuildContent()
    {
        foreach (var child in _content.GetChildren())
            child.QueueFree();

        var sheet = CharacterSheetManager.Instance.Sheet;
        var game = FindGameNode();

        // Use targeted entity's identity if selected via Tab; otherwise show the player's identity!
        GameEntity activeIdentity = game?.CurrentTarget?.Identity ?? game?.PlayerIdentity;

        // Portrait header showing active ship/AI codename (Nearest-filtered 2D TextureRect, zero SubViewport).
        if (_face == Face.Combined || _face == Face.Sheet)
        {
            string codename = SaveManager.Instance?.GetSelectedShipCodename() ?? "KEEL-0";
            var portraitRow = new HBoxContainer();
            portraitRow.AddThemeConstantOverride("separation", 10);
            var texRect = new TextureRect
            {
                CustomMinimumSize = new Vector2(48f, 48f),
                TextureFilter = TextureFilterEnum.Nearest,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Texture = CelestialHearts2.Ui.Hud.UnitFrame.ResolveCodenamePortrait(codename, game?.ControlMode == Game.ActiveControlMode.ShipCapsule)
            };
            portraitRow.AddChild(texRect);
            int lv = CharacterSheetManager.Instance?.Level ?? 1;
            int hp = activeIdentity?.Stats?.CurrentHp ?? 100;
            int maxHp = activeIdentity?.Stats?.MaxHp ?? 100;
            portraitRow.AddChild(new Label { Text = $"{codename}  •  Lv.{lv}  •  HP {hp}/{maxHp}" });
            _content.AddChild(portraitRow);
        }

        switch (_face)
        {
            case Face.Combined:
                AddSection("ENTITY STATS", StatsText(sheet, activeIdentity));
                AddSection("AETHERWEAVE TAGS", TagsText(sheet));
                AddExpandableInventory(sheet);
                AddSection("PAPER DOLL (click to unequip)", PaperDollButtons(sheet));
                break;
            case Face.Inventory:
                _inventoryExpanded = true;
                AddExpandableInventory(sheet);
                AddSection("PAPER DOLL (click to unequip)", PaperDollButtons(sheet));
                break;
            case Face.Sheet:
                AddSection("ENTITY STATS", StatsText(sheet, activeIdentity));
                AddSection("AETHERWEAVE TAGS", TagsText(sheet));
                AddSection("PAPER DOLL (click to unequip)", PaperDollButtons(sheet));
                break;
        }
    }

    private void AddExpandableInventory(CharacterSheetData sheet)
    {
        string arrow = _inventoryExpanded ? "▼" : "▶";
        var toggleBtn = new Button
        {
            Text = $"{arrow} CARGO HOLD / INVENTORY ({sheet.Inventory.Count} items)  [Click to {(_inventoryExpanded ? "Collapse" : "Expand")}]",
            Modulate = TerminalUi.FlareOrange,
            Alignment = HorizontalAlignment.Left
        };
        toggleBtn.Pressed += () =>
        {
            _inventoryExpanded = !_inventoryExpanded;
            RebuildContent();
        };
        _content.AddChild(toggleBtn);

        if (_inventoryExpanded)
        {
            _content.AddChild(InventoryButtons(sheet));
        }
    }

    private void AddSection(string title, string body)
    {
        var header = new Label { Text = title, Modulate = TerminalUi.FlareOrange };
        _content.AddChild(header);
        _content.AddChild(new Label { Text = body });
    }

    private void AddSection(string title, Control content)
    {
        var header = new Label { Text = title, Modulate = TerminalUi.FlareOrange };
        _content.AddChild(header);
        if (content != null)
            _content.AddChild(content);
    }

    private static string StatsText(CharacterSheetData sheet, GameEntity identity = null)
    {
        var lines = new List<string>();
        var mgr = CharacterSheetManager.Instance;
        if (mgr != null)
        {
            var jm = mgr.JobMastery;
            int nextJp = ProgressionCalculator.JpRequiredForRank(jm.ActiveJobRank);
            lines.Add($"LV {mgr.Level}  |  XP {mgr.Xp}/{mgr.XpForNextLevel}  |  PERK PTS {mgr.PerkPoints}");
            lines.Add($"JOB: {jm.ActiveJobId}  R{jm.ActiveJobRank}/{ProgressionCalculator.MaxJobRank}  JP {jm.ActiveJobJp}/{nextJp}  |  CROSS-SLOTS {jm.ActiveCrossJobSlots}");
            lines.Add("");
        }

        if (identity != null && identity.Stats != null)
        {
            var stats = identity.Stats;
            lines.Add($"=== {identity.DisplayName} ({identity.Kind}) ===");
            lines.Add($"HP: {stats.CurrentHp}/{stats.MaxHp}  |  AC: {stats.Ac}");
            lines.Add("");

            lines.Add("Attributes:");
            lines.Add($"STR {stats.Str} ({EntityStats.GetModifier(stats.Str):+0;-#;+0})   DEX {stats.Dex} ({EntityStats.GetModifier(stats.Dex):+0;-#;+0})   CON {stats.Con} ({EntityStats.GetModifier(stats.Con):+0;-#;+0}) [VIT]");
            lines.Add($"INT {stats.Int} ({EntityStats.GetModifier(stats.Int):+0;-#;+0})   WIS {stats.Wis} ({EntityStats.GetModifier(stats.Wis):+0;-#;+0})   CHA {stats.Cha} ({EntityStats.GetModifier(stats.Cha):+0;-#;+0}) [MND]");
            lines.Add("");

            lines.Add("Soul & Resonance:");
            lines.Add($"Presence {stats.Presence}  |  Luck {stats.Luck}  |  Bravery {stats.Bravery}  |  Faith {stats.Faith}");
            lines.Add($"Hit {stats.Hit:+0;-#;+0}  |  Crit {stats.Crit}%");
        }
        else if (sheet.Stats.Count > 0)
        {
            foreach (var stat in sheet.Stats)
                lines.Add($"{stat.Key,-16} {stat.Value:F0}");
        }
        
     //   return string.Join("\n", lines);
    //}

        else
        {
            lines.Add("(no stats — the void is quiet)");
        }

        return string.Join("\n", lines);
    }

    private static string TagsText(CharacterSheetData sheet)
    {
        if (sheet.Tags.Count == 0)
            return "(no AetherWeave tags bound yet)";
        var lines = new List<string>();
        foreach (var tag in sheet.Tags)
            lines.Add($"{tag.TagName} — {tag.Description}");
        return string.Join("\n", lines);
    }

    private static Control InventoryButtons(CharacterSheetData sheet)
    {
        if (sheet.Inventory.Count == 0)
        {
            var empty = new Label { Text = "(hold is empty — even the cargo misses you)" };
            return empty;
        }

        var box = new VBoxContainer();
        foreach (var item in sheet.Inventory)
        {
            var button = new Button { Text = $"[{item.Kind}] {item.Name} — {item.Description}" };
            int slot = FirstEmptySlot(sheet);
            if (slot < 0)
                button.Disabled = true; // hold is full; the ship has opinions about space
            else
                button.Pressed += () => CharacterSheetManager.Instance.EquipToSlot(slot, item);
            box.AddChild(button);
        }
        return box;
    }

    private static Control PaperDollButtons(CharacterSheetData sheet)
    {
        var box = new VBoxContainer();
        for (int i = 0; i < sheet.PaperDoll.Length; i++)
        {
            var item = sheet.PaperDoll[i];
            if (item == null)
            {
                box.AddChild(new Label { Text = $"{CharacterSheetData.PaperDollSlotNames[i]}: —" });
                continue;
            }

            int slotIndex = i;
            var button = new Button { Text = $"{CharacterSheetData.PaperDollSlotNames[i]}: {item.Name} ({item.Description})" };
            button.Pressed += () => CharacterSheetManager.Instance.UnequipFromSlot(slotIndex);
            box.AddChild(button);
        }
        return box;
    }

    private static int FirstEmptySlot(CharacterSheetData sheet)
    {
        for (int i = 0; i < sheet.PaperDoll.Length; i++)
            if (sheet.PaperDoll[i] == null)
                return i;
        return -1;
    }
}
