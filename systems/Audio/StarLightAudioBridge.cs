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
                bus.Subscribe<ZoneNarrativeEvent>("zone.narrative_updated", ev =>
                    _music?.UpdateZoneContext(ev.DerivedSeed, ev.Tags, ev.TracerySummary));

                bus.Subscribe<string>("gm.spoke", line =>
                    _music?.TriggerGmSpeechMotif(line));

                bus.Subscribe<CombatTensionEvent>("combat.state_changed", ev =>
                    _music?.SetCombatState(ev.InCombat, ev.Tension, ev.IsBoss));

                bus.Subscribe<Vector3>("player.jumped", pos =>
                    _foley?.PlayAt(CelestialFoleyEngine.FoleyCue.Jump, pos));

                bus.Subscribe<PlayerLandedEvent>("player.landed", ev =>
                    _foley?.PlayAt(CelestialFoleyEngine.FoleyCue.Landing, ev.WorldPos, Math.Clamp(ev.ImpactSpeed / 14.0f, 0.35f, 1.5f), ev.Material));

                bus.Subscribe<PlayerGroundMotionEvent>("player.ground_motion", ev =>
                    _foley?.UpdatePlayerGroundMotion(ev.WorldPos, ev.HorizontalSpeed, ev.IsOnFloor, ev.IsSliding, ev.Material));

                bus.Subscribe<Vector3>("buster.fired", pos =>
                    _foley?.PlayAt(CelestialFoleyEngine.FoleyCue.BusterShot, pos));

                bus.Subscribe<TerrainCarveEvent>("terrain.carved", ev =>
                    _foley?.PlayAt(CelestialFoleyEngine.FoleyCue.MiningCarve, ev.WorldPos, Math.Clamp(ev.Radius, 0.6f, 1.5f), ev.Material));

                bus.Subscribe<Vector3>("combat.hit", pos =>
                    _foley?.PlayAt(CelestialFoleyEngine.FoleyCue.CombatHit, pos));

                bus.Subscribe<Vector3>("combat.zone_broken", pos =>
                    _foley?.PlayAt(CelestialFoleyEngine.FoleyCue.CombatZoneBreak, pos));

                bus.Subscribe<ElementalReactionEvent>("combat.reaction", ev =>
                {
                    _music?.TriggerReactionStinger(ev.Signature);
                    _foley?.PlayReactionAt(ev.Signature, ev.WorldPos);
                });
            }
        }

        public override void _ExitTree()
        {
            var zoneMgr = GetNodeOrNull<ZoneManager>("/root/ZoneManager");
            if (zoneMgr != null)
                zoneMgr.ActiveZoneChanged -= OnZoneChanged;
        }

        private void OnZoneChanged(string id, string description, Godot.Collections.Array<string> tags, int seed)
        {
            var tagList = new List<string>(tags?.Count ?? 0);
            if (tags != null)
            {
                foreach (string t in tags)
                    tagList.Add(t);
            }
            _music?.UpdateZoneContext(seed, tagList, description ?? string.Empty);
        }

        private void OnZoneChangedFromZone(Zone zone)
        {
            var tags = new List<string>();
            if (zone.PrimaryTag != null)
                tags.Add(zone.PrimaryTag.TagId);
            _music?.UpdateZoneContext(zone.DerivedPaletteSeed, tags, zone.Description ?? string.Empty);
        }
    }
}
