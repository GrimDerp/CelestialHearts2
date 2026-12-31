using Godot;
using System;
using System.Collections.Generic;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Systems.SpitefulCartography;
using CelestialHearts2.Systems.Zones;

namespace CelestialHearts2.Systems.Audio
{
    public partial class StarLightAudioBridge : Node
    {
        [Export] public NodePath MusicConductorPath { get; set; } = new();
        [Export] public NodePath FoleyEnginePath { get; set; } = new();

        private CelestialMusicConductor? _music;
        private CelestialFoleyEngine? _foley;

        private Action<ZoneNarrativeEvent>? _onZoneNarrative;
        private Action<string>? _onGmSpoke;
        private Action<CombatTensionEvent>? _onCombatState;
        private Action<Vector3>? _onPlayerJumped;
        private Action<PlayerLandedEvent>? _onPlayerLanded;
        private Action<PlayerGroundMotionEvent>? _onPlayerGroundMotion;
        private Action<Vector3>? _onBusterFired;
        private Action<TerrainCarveEvent>? _onTerrainCarved;
        private Action<Vector3>? _onCombatHit;
        private Action<Vector3>? _onCombatZoneBroken;
        private Action<ElementalReactionEvent>? _onCombatReaction;

        private bool IsMusicValid => _music != null && IsInstanceValid(_music);
        private bool IsFoleyValid => _foley != null && IsInstanceValid(_foley);

        public override void _Ready()
        {
            _music = GetNodeOrNull<CelestialMusicConductor>(MusicConductorPath);
            _foley = GetNodeOrNull<CelestialFoleyEngine>(FoleyEnginePath);

            var zoneMgr = GetNodeOrNull<ZoneManager>("/root/ZoneManager");
            if (zoneMgr != null)
            {
                zoneMgr.ActiveZoneChanged += OnZoneChanged;
                if (zoneMgr.CurrentZone != null)
                    OnZoneChangedFromZone(zoneMgr.CurrentZone);
            }

            var bus = GetNodeOrNull<StarLight>("/root/StarLight");
            if (bus != null)
            {
                _onZoneNarrative = ev => { if (IsMusicValid) _music!.UpdateZoneContext(ev.DerivedSeed, ev.Tags, ev.TracerySummary); };
                _onGmSpoke = line => { if (IsMusicValid) _music!.TriggerGmSpeechMotif(line); };
                _onCombatState = ev => { if (IsMusicValid) _music!.SetCombatState(ev.InCombat, ev.Tension, ev.IsBoss); };
                _onPlayerJumped = pos => { if (IsFoleyValid) _foley!.PlayAt(CelestialFoleyEngine.FoleyCue.Jump, pos); };
                _onPlayerLanded = ev => { if (IsFoleyValid) _foley!.PlayAt(CelestialFoleyEngine.FoleyCue.Landing, ev.WorldPos, Math.Clamp(ev.ImpactSpeed / 14.0f, 0.35f, 1.5f), ev.Material); };
                _onPlayerGroundMotion = ev => { if (IsFoleyValid) _foley!.UpdatePlayerGroundMotion(ev.WorldPos, ev.HorizontalSpeed, ev.IsOnFloor, ev.IsSliding, ev.Material); };
                _onBusterFired = pos => { if (IsFoleyValid) _foley!.PlayAt(CelestialFoleyEngine.FoleyCue.BusterShot, pos); };
                _onTerrainCarved = ev => { if (IsFoleyValid) _foley!.PlayAt(CelestialFoleyEngine.FoleyCue.MiningCarve, ev.WorldPos, Math.Clamp(ev.Radius, 0.6f, 1.5f), ev.Material); };
                _onCombatHit = pos => { if (IsFoleyValid) _foley!.PlayAt(CelestialFoleyEngine.FoleyCue.CombatHit, pos); };
                _onCombatZoneBroken = pos => { if (IsFoleyValid) _foley!.PlayAt(CelestialFoleyEngine.FoleyCue.CombatZoneBreak, pos); };
                _onCombatReaction = ev =>
                {
                    if (IsMusicValid) _music!.TriggerReactionStinger(ev.Signature);
                    if (IsFoleyValid) _foley!.PlayReactionAt(ev.Signature, ev.WorldPos);
                };

                bus.Subscribe("zone.narrative_updated", _onZoneNarrative);
                bus.Subscribe("gm.spoke", _onGmSpoke);
                bus.Subscribe("combat.state_changed", _onCombatState);
                bus.Subscribe("player.jumped", _onPlayerJumped);
                bus.Subscribe("player.landed", _onPlayerLanded);
                bus.Subscribe("player.ground_motion", _onPlayerGroundMotion);
                bus.Subscribe("buster.fired", _onBusterFired);
                bus.Subscribe("terrain.carved", _onTerrainCarved);
                bus.Subscribe("combat.hit", _onCombatHit);
                bus.Subscribe("combat.zone_broken", _onCombatZoneBroken);
                bus.Subscribe("combat.reaction", _onCombatReaction);
            }
        }

        public override void _ExitTree()
        {
            var zoneMgr = GetNodeOrNull<ZoneManager>("/root/ZoneManager");
            if (zoneMgr != null)
                zoneMgr.ActiveZoneChanged -= OnZoneChanged;

            var bus = GetNodeOrNull<StarLight>("/root/StarLight");
            if (bus != null)
            {
                if (_onZoneNarrative != null) bus.Unsubscribe("zone.narrative_updated", _onZoneNarrative);
                if (_onGmSpoke != null) bus.Unsubscribe("gm.spoke", _onGmSpoke);
                if (_onCombatState != null) bus.Unsubscribe("combat.state_changed", _onCombatState);
                if (_onPlayerJumped != null) bus.Unsubscribe("player.jumped", _onPlayerJumped);
                if (_onPlayerLanded != null) bus.Unsubscribe("player.landed", _onPlayerLanded);
                if (_onPlayerGroundMotion != null) bus.Unsubscribe("player.ground_motion", _onPlayerGroundMotion);
                if (_onBusterFired != null) bus.Unsubscribe("buster.fired", _onBusterFired);
                if (_onTerrainCarved != null) bus.Unsubscribe("terrain.carved", _onTerrainCarved);
                if (_onCombatHit != null) bus.Unsubscribe("combat.hit", _onCombatHit);
                if (_onCombatZoneBroken != null) bus.Unsubscribe("combat.zone_broken", _onCombatZoneBroken);
                if (_onCombatReaction != null) bus.Unsubscribe("combat.reaction", _onCombatReaction);
            }

            if (IsMusicValid)
                _music!.SetCombatState(false, 0f, false);
        }

        private void OnZoneChanged(string id, string description, Godot.Collections.Array<string> tags, int seed)
        {
            if (!IsMusicValid) return;
            var tagList = new List<string>(tags?.Count ?? 0);
            if (tags != null)
            {
                foreach (string t in tags)
                    tagList.Add(t);
            }
            _music!.UpdateZoneContext(seed, tagList, description ?? string.Empty);
        }

        private void OnZoneChangedFromZone(Zone zone)
        {
            if (!IsMusicValid) return;
            var tags = new List<string>();
            if (zone.PrimaryTag != null)
                tags.Add(zone.PrimaryTag.TagId);
            _music!.UpdateZoneContext(zone.DerivedPaletteSeed, tags, zone.Description ?? string.Empty);
        }
    }
}
