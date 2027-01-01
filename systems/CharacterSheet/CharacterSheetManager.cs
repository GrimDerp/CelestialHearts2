using Godot;
using System.Collections.Generic;
using System.Linq;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Systems.Tracery;

namespace CelestialHearts2.Systems.CharacterSheet;

/// <summary>
/// Owns the pilot-and-ship sheet. One entity, two faces: on foot you are the pilot,
/// in ship mode you are the hull. Same stats, same cargo, different verbs.
/// Autoload so any scene (loading screen, menus, zones) can peek at the sheet.
/// Stats are computed from sources via the pipeline, never mutated by hand.
/// </summary>
public partial class CharacterSheetManager : Node
{
    private static CharacterSheetManager _instance;

    public static CharacterSheetManager Instance =>
        _instance ?? (Engine.GetMainLoop() as SceneTree).Root.GetNode<CharacterSheetManager>("CharacterSheetManager");

    public CharacterSheetData Sheet { get; private set; } = new();

    /// <summary>Fired after any mutation so open panels can repaint.</summary>
    public System.Action Changed;

    // Base stats are the only thing that is ever written. Everything else is derived.
    private readonly Dictionary<string, float> _baseStats = new();
    private readonly EquippedModuleSource _moduleSource = new();
    private readonly ZoneWeaveSource _zoneSource = new();
    private readonly DialogueTagSource _dialogueSource = new();
    private readonly JobMasterySource _jobMasterySource = new();
    private readonly List<IModifierSource> _externalSources = new();
    private List<StatModifier> _synthesisMods;
    private List<string> _activeAbilities;

    public JobMasterySource JobMastery => _jobMasterySource;

    /// <summary>Story tags earned from dialogue. Public so the panel can show what you've promised.</summary>
    public IReadOnlyList<string> StoryTags => new List<string>(_dialogueSource.GrantedTags);

    /// <summary>Flux abilities currently lit up by zone + story + synthesis.</summary>
    public IReadOnlyList<string> ActiveAbilities => _activeAbilities ?? new List<string>();

    // Dual-track Level 100 / Job Rank 20 progression (mirrored to WorldBlackboard).
    public int Xp { get; private set; }
    public int Level { get; private set; } = 1;
    public int PerkPoints => _jobMasterySource.UnspentPerkPoints;
    public int XpForNextLevel => ProgressionCalculator.XpRequiredForLevel(Level);

    public void AwardXp(int amount)
    {
        if (amount <= 0) return;
        Xp += amount;

        int perkPointsGained = 0;
        while (Level < ProgressionCalculator.MaxLevel)
        {
            int needed = ProgressionCalculator.XpRequiredForLevel(Level);
            if (Xp < needed)
                break;

            Xp -= needed;
            Level++;
            int pts = ProgressionCalculator.PerkPointsForLevelUp(Level);
            perkPointsGained += pts;
            _jobMasterySource.AddPerkPoints(pts);

            WorldBlackboard.Instance?.Announce($"LEVEL UP! Reached LV {Level} (+{pts} Perk Point{(pts == 1 ? "" : "s")}, {PerkPoints} available).");
            StarLight.Instance?.EmitAction(
                "player_leveled_up",
                nameof(CharacterSheetManager),
                new Dictionary<string, string>
                {
                    ["level"] = Level.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["perk_points"] = PerkPoints.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["perk_points_gained"] = perkPointsGained.ToString(System.Globalization.CultureInfo.InvariantCulture)
                });
        }

        SyncProgressionToBlackboard();
        Rebuild();
        LogProgressionSnapshot("AwardXp");
    }

    public int AwardJobJp(int amount)
    {
        if (amount <= 0) return 0;
        int ranksGained = _jobMasterySource.AwardJobJp(amount, out int newRank);
        if (ranksGained > 0)
        {
            int slots = ProgressionCalculator.CrossJobSlotsForRank(newRank);
            WorldBlackboard.Instance?.Announce(
                $"JOB RANK UP! {_jobMasterySource.ActiveJobId} reached Rank {newRank} (Cross-Job Slots: {slots}).");
            StarLight.Instance?.EmitAction(
                "job_rank_up",
                nameof(CharacterSheetManager),
                new Dictionary<string, string>
                {
                    ["job_id"] = _jobMasterySource.ActiveJobId,
                    ["job_rank"] = newRank.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["cross_job_slots"] = slots.ToString(System.Globalization.CultureInfo.InvariantCulture)
                });
        }

        SyncProgressionToBlackboard();
        Rebuild();
        LogProgressionSnapshot("AwardJobJp");
        return ranksGained;
    }

    public void LogProgressionSnapshot(string reason = "")
    {
        var jm = _jobMasterySource;
        int nextXp = ProgressionCalculator.XpRequiredForLevel(Level);
        int nextJp = ProgressionCalculator.JpRequiredForRank(jm.ActiveJobRank);
        GD.Print($"[Progression{(string.IsNullOrEmpty(reason) ? "" : ":" + reason)}] Lv={Level} XP={Xp}/{nextXp} Perks={PerkPoints} | Job={jm.ActiveJobId} R{jm.ActiveJobRank} JP={jm.ActiveJobJp}/{nextJp} Slots={jm.ActiveCrossJobSlots}");
    }

    public CombatRewardOutput AwardCombatRewards(in CombatRewardInput input)
    {
        int beforePoints = _jobMasterySource.UnspentPerkPoints;
        var reward = ProgressionCalculator.CalculateCombatRewards(input);

        if (reward.XpGained > 0)
            AwardXp(reward.XpGained);

        if (reward.JobJpGained > 0)
            AwardJobJp(reward.JobJpGained);

        return new CombatRewardOutput(
            reward.XpGained,
            reward.JobJpGained,
            Mathf.Max(0, _jobMasterySource.UnspentPerkPoints - beforePoints));
    }

    private void SyncProgressionToBlackboard()
    {
        var bb = WorldBlackboard.Instance;
        if (bb == null) return;
        bb.SetFlag("player.xp", Xp.ToString(System.Globalization.CultureInfo.InvariantCulture));
        bb.SetFlag("player.level", Level.ToString(System.Globalization.CultureInfo.InvariantCulture));
        bb.SetFlag("player.perk_points", PerkPoints.ToString(System.Globalization.CultureInfo.InvariantCulture));
        bb.SetFlag("player.job_id", _jobMasterySource.ActiveJobId);
        bb.SetFlag("player.job_rank", _jobMasterySource.ActiveJobRank.ToString(System.Globalization.CultureInfo.InvariantCulture));
        bb.SetFlag("player.job_jp", _jobMasterySource.ActiveJobJp.ToString(System.Globalization.CultureInfo.InvariantCulture));
        bb.SetFlag("player.cross_job_slots", _jobMasterySource.ActiveCrossJobSlots.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    public override void _Ready()
    {
        _instance = this;
        SeedSheet();
        SyncZone();
        RegisterCapabilities();
    }

    private void RegisterCapabilities()
    {
        var bus = Constellation.Instance;
        if (bus == null) return;

        bus.RegisterHandler<string, float>(
            Constellation.TopicSheetStat,
            GetStat,
            "Queries a computed character/ship stat by name.",
            nameof(CharacterSheetManager));

        bus.RegisterHandler<IReadOnlyList<string>>(
            Constellation.TopicSheetTags,
            () => StoryTags,
            "Lists story tags earned by the player.",
            nameof(CharacterSheetManager));

        bus.RegisterHandler<IReadOnlyList<string>>(
            Constellation.TopicSheetAbilities,
            () => ActiveAbilities,
            "Lists currently active Flux abilities.",
            nameof(CharacterSheetManager));
    }

    private void SeedSheet()
    {
        // One entity seed from Tracery: the ship's "personality" is as deterministic
        // as a zone's palette. Same world, same ship, every run.
        int seed = TracerySeedRegistry.ForEntity(ZoneManager.Instance.WorldSeed, "player_ship");
        var rng = new RandomNumberGenerator { Seed = (uint)(seed & 0x7FFFFFFF) };

        Sheet.OwnerId = "player_ship";
        _baseStats["Hull Integrity"] = rng.RandfRange(85f, 100f);
        _baseStats["Flux Reserve"] = rng.RandfRange(60f, 95f);
        _baseStats["Reactor Output"] = rng.RandfRange(70f, 100f);
        // Mobility stats: base walk speed = 6.9 m/s. Boots (+200% = 3x) -> 20.7 walk / 41.4 sprint (2x).
        _baseStats["Move Speed"] = 6.9f;
        _baseStats["Jump Velocity"] = 17.0f;

        // Flavor pool from the prototype: pick 3-4 by rng index instead of hardcoding.
        // A few carry template modifiers so equipping them actually moves the math.
        var pool = new[]
        {
            new CharItem("cold_brew_starlight", "Cold-Brew Starlight", CharItem.ItemKind.Consumable, "Tastes like static. Keeps you sharp."),
            new CharItem("pigeon_post_beacon", "Pigeon Post Beacon", CharItem.ItemKind.Module, "Sends word by bird. The birds judge you.")
            { Tags = { "module:comms" } },
            new CharItem("flux_capacitor_mk2", "Flux Capacitor Mk-II", CharItem.ItemKind.Module, "Holds a charge the size of a small moon.")
            { BaseStatModifiers = { new StatModifier("Flux Reserve", ModOp.Flat, 15f) } },
            new CharItem("aetheric_compass_shard", "Aetheric Compass Shard", CharItem.ItemKind.Aetheric, "Points at whatever matters most. Usually the void.")
            { Tags = { "aetheric:compass" } },
            new CharItem("void_salted_rations", "Void-Salted Rations", CharItem.ItemKind.Consumable, "Tastes like regret. Fills you up anyway."),
            new CharItem("nav_chart_east_ridge", "Nav Chart: East Ridge", CharItem.ItemKind.Module, "The ridge is drawn in red ink. So is the warning.")
            { BaseStatModifiers = { new StatModifier("Reactor Output", ModOp.PercentAdd, 0.10f) } },
            new CharItem("spiteful_survey_lens", "Spiteful Survey Lens", CharItem.ItemKind.Module, "Shows you what the terrain wants to hide.")
            { Tags = { "module:survey" } }
        };

        int pickCount = 3 + rng.RandiRange(0, 1); // 3 or 4 cargo items
        var picked = new List<CharItem>();
        while (picked.Count < pickCount)
        {
            int idx = rng.RandiRange(0, pool.Length - 1);
            if (!picked.Contains(pool[idx]))
                picked.Add(pool[idx]);
        }
        Sheet.Inventory.AddRange(picked);

        // Paper doll: always a core and a nav; the rest of the pool stays in the hold.
        var core = new CharItem("core_reactor", "Pulsar Core", CharItem.ItemKind.Module, "The ship's heart. Do not ask it questions.");
        var nav = new CharItem("nav_array", "Starweave Nav", CharItem.ItemKind.Module, "Reads the sky like a gossip reads a letter.");
        Sheet.PaperDoll[0] = core;
        Sheet.PaperDoll[1] = nav;

        // Register dual-track Job Mastery source so job ranks & milestones flow into SheetMath.
        if (!_externalSources.Contains(_jobMasterySource))
            _externalSources.Add(_jobMasterySource);

        // Overpowered Metroidvania prologue gear (strip later via StripPrologueRelics()).
        GrantPrologueRelics();

        SyncZone();
        SyncProgressionToBlackboard();
        Rebuild();
    }

    /// <summary>
    /// Equips the three overpowered mobility relics tagged "prologue:overpowered" for the opening stretch.
    /// </summary>
    public void GrantPrologueRelics()
    {
        var jumpThrusters = new CharItem(
            "aetheric_jump_thrusters",
            "Aetheric Jump Thrusters",
            CharItem.ItemKind.Module,
            "Compact micro-thrusters. Grants one mid-air double jump.")
        {
            Tags = { "ability:double_jump", "prologue:overpowered" }
        };

        var chronoGreaves = new CharItem(
            "chrono_strider_greaves",
            "Chrono-Strider Greaves",
            CharItem.ItemKind.Module,
            "Overclocked stride actuators. Triples run speed.")
        {
            Tags = { "prologue:overpowered" },
            BaseStatModifiers = { new StatModifier("Move Speed", ModOp.PercentAdd, 2.0f) }
        };

        var skyvaultCoil = new CharItem(
            "skyvault_coil",
            "Skyvault Coil",
            CharItem.ItemKind.Module,
            "Aetheric lift coil. Triples peak jump height.")
        {
            Tags = { "prologue:overpowered" },
            BaseStatModifiers = { new StatModifier("Jump Velocity", ModOp.PercentAdd, 0.732f) }
        };

        var defenderBeamCoil = new CharItem(
            "defender_beam_coil",
            "Defender Beam Coil",
            CharItem.ItemKind.Module,
            "Hold LMB 1.7s: constant buster fire. Hold 5s: long rotating Defender laser bolts.")
        {
            Tags = { "relic:defender_beam_coil", "prologue:overpowered" }
        };

        Sheet.PaperDoll[2] = skyvaultCoil;     // SHIELD
        Sheet.PaperDoll[3] = defenderBeamCoil; // WEAPON
        Sheet.PaperDoll[4] = jumpThrusters;    // AUX-1
        Sheet.PaperDoll[5] = chronoGreaves;    // AUX-2
        Rebuild();
    }

    /// <summary>Returns true if any equipped PaperDoll slot or cargo Inventory item carries the given tag.</summary>
    public bool HasRelicTag(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return false;
        if (Sheet.PaperDoll != null)
        {
            foreach (var item in Sheet.PaperDoll)
                if (item?.Tags != null && item.Tags.Contains(tag))
                    return true;
        }
        if (Sheet.Inventory != null)
        {
            foreach (var item in Sheet.Inventory)
                if (item?.Tags != null && item.Tags.Contains(tag))
                    return true;
        }
        return false;
    }

    /// <summary>
    /// Removes all items tagged "prologue:overpowered" from PaperDoll and Inventory and rebuilds stats.
    /// </summary>
    public void StripPrologueRelics()
    {
        for (int i = 0; i < Sheet.PaperDoll.Length; i++)
        {
            var item = Sheet.PaperDoll[i];
            if (item?.Tags != null && item.Tags.Contains("prologue:overpowered"))
                Sheet.PaperDoll[i] = null;
        }

        Sheet.Inventory.RemoveAll(item => item?.Tags != null && item.Tags.Contains("prologue:overpowered"));
        Rebuild();
    }

    /// <summary>Re-read the current zone's weave. Call after any zone transition.</summary>
    public void SyncZone()
    {
        var zone = ZoneManager.Instance.CurrentZone;
        _zoneSource.SetZone(zone);
        if (zone?.PrimaryTag != null && !Sheet.Tags.Contains(zone.PrimaryTag))
            Sheet.Tags.Add(zone.PrimaryTag);
        Rebuild();
    }

    /// <summary>Earn a story tag from dialogue. Synthesis rules may light up abilities.</summary>
    public void AddStoryTag(string tag)
    {
        _dialogueSource.AddTag(tag);
        Rebuild();
    }

    /// <summary>
    /// Number of mid-air jumps granted by owned or equipped items tagged "ability:double_jump".
    /// </summary>
    public int MaxAirJumps
    {
        get
        {
            int count = 0;
            foreach (var item in Sheet.PaperDoll)
                if (item?.Tags != null && item.Tags.Contains("ability:double_jump"))
                    count++;
            foreach (var item in Sheet.Inventory)
                if (item?.Tags != null && item.Tags.Contains("ability:double_jump"))
                    count++;
            return count;
        }
    }

    /// <summary>Registers an external modifier source (e.g., ProgressionPerkSource) into the live stat pipeline.</summary>
    public void RegisterModifierSource(IModifierSource source)
    {
        if (source == null || _externalSources.Contains(source))
            return;
        _externalSources.Add(source);
        Rebuild();
    }

    public void UnregisterModifierSource(IModifierSource source)
    {
        if (source != null && _externalSources.Remove(source))
            Rebuild();
    }

    public float GetStat(string name) => Sheet.Stats.TryGetValue(name, out var v) ? v : 0f;

    public void Rebuild()
    {
        // Sync module source first so newly equipped/stripped items update GrantedTags immediately.
        var modules = new List<CharItem>();
        foreach (var module in Sheet.PaperDoll)
            if (module != null)
                modules.Add(module);
        _moduleSource.SetModules(modules);

        // Assemble the unified context: zone weave + story tags + equipped modules.
        var context = new TagContext();
        context.AddRange(_zoneSource.GrantedTags);
        context.AddRange(_dialogueSource.GrantedTags);
        context.AddRange(_moduleSource.GrantedTags);
        foreach (var ext in _externalSources)
            context.AddRange(ext.GrantedTags);

        // Synthesis rules are their own source: tag combos become power.
        _synthesisMods = WeaveSynthesis.ResolveModifiers(context).ToList();
        var abilities = new List<string>(WeaveSynthesis.ResolveAbilities(context));
        foreach (var ability in _zoneSource.GetGrantedAbilityIds(context))
            if (!abilities.Contains(ability))
                abilities.Add(ability);
        foreach (var ext in _externalSources)
            foreach (var ability in ext.GetGrantedAbilityIds(context))
                if (!abilities.Contains(ability))
                    abilities.Add(ability);
        _activeAbilities = abilities;

        // The computed stats replace the display dict; the panel reads what's real.
        var allMods = new List<StatModifier>(_synthesisMods);
        foreach (var mod in _moduleSource.GetModifiers(context))
            allMods.Add(mod);
        foreach (var ext in _externalSources)
            foreach (var mod in ext.GetModifiers(context))
                if (context.HasTag(mod.RequiredTag))
                    allMods.Add(mod);
        Sheet.Stats = SheetMath.Evaluate(_baseStats, allMods);

        Changed?.Invoke();
    }

    public void AddItem(CharItem item)
    {
        Sheet.Inventory.Add(item);
        Rebuild();
    }

    public bool RemoveItem(string id)
    {
        for (int i = 0; i < Sheet.Inventory.Count; i++)
        {
            if (Sheet.Inventory[i].Id == id)
            {
                Sheet.Inventory.RemoveAt(i);
                Rebuild();
                return true;
            }
        }
        return false;
    }

    public void EquipToSlot(int slot, CharItem item)
    {
        if ((uint)slot >= (uint)Sheet.PaperDoll.Length)
            return;
        // If this item was in the hold, it leaves the hold.
        RemoveItem(item.Id);
        Sheet.PaperDoll[slot] = item;
        Rebuild();
    }

    public void UnequipFromSlot(int slot)
    {
        if ((uint)slot >= (uint)Sheet.PaperDoll.Length || Sheet.PaperDoll[slot] == null)
            return;
        Sheet.Inventory.Add(Sheet.PaperDoll[slot]);
        Sheet.PaperDoll[slot] = null;
        Rebuild();
    }
}
