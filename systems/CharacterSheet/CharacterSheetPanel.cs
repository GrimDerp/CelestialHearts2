using Godot;
using System.Collections.Generic;
using CelestialHearts2.Systems.TerminalGui;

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

        var column = new VBoxContainer { CustomMinimumSize = new Vector2(PanelWidth, 0) };
        center.AddChild(column);

        var titleRow = new HBoxContainer();
        column.AddChild(titleRow);
        titleRow.AddChild(MakeTab("COMBINED [TAB]", Face.Combined));
        titleRow.AddChild(MakeTab("INVENTORY [I]", Face.Inventory));
        titleRow.AddChild(MakeTab("SHEET [C]", Face.Sheet));

        var spacer = new Control();
        spacer.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        titleRow.AddChild(spacer);

        var closeBtn = new Button { Text = "CLOSE" };
        closeBtn.Pressed += Close;
        titleRow.AddChild(closeBtn);

        _content = new VBoxContainer();
        column.AddChild(_content);

        // Repaint live if something mutates the sheet while we're open.
        CharacterSheetManager.Instance.Changed += () => { if (IsOpen) RebuildContent(); };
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
        RebuildContent();
    }

    private void RebuildContent()
    {
        foreach (var child in _content.GetChildren())
            child.QueueFree();

        var sheet = CharacterSheetManager.Instance.Sheet;

        switch (_face)
        {
            case Face.Combined:
                AddSection("PILOT & SHIP — STATS", StatsText(sheet));
                AddSection("AETHERWEAVE TAGS", TagsText(sheet));
                AddSection("CARGO HOLD (click to equip)", InventoryButtons(sheet));
                AddSection("PAPER DOLL (click to unequip)", PaperDollButtons(sheet));
                break;
            case Face.Inventory:
                AddSection("CARGO HOLD (click to equip)", InventoryButtons(sheet));
                AddSection("PAPER DOLL (click to unequip)", PaperDollButtons(sheet));
                break;
            case Face.Sheet:
                AddSection("STATS", StatsText(sheet));
                AddSection("AETHERWEAVE TAGS", TagsText(sheet));
                AddSection("PAPER DOLL (click to unequip)", PaperDollButtons(sheet));
                break;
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

    private static string StatsText(CharacterSheetData sheet)
    {
        var lines = new List<string>();
        foreach (var stat in sheet.Stats)
            lines.Add($"{stat.Key,-16} {stat.Value:F0}");
        return lines.Count > 0 ? string.Join("\n", lines) : "(no stats — the void is quiet)";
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
