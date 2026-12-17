
Triggering the Re-Entry State

Games rarely calculate true air density; instead, they check a simplified "envelope" of conditions:
• Altitude Thresholds: Defined as a simple sphere radius (in spherical planet games like No Man's Sky or Outer Wilds) 
or a flat Y-plane height (in skybox-to-ground transitions).
• Velocity & Angle Checks: Shaders and effects only fire when the ship's speed exceeds a minimum threshold and its downward 
pitch angle falls within a steep enough entry corridor.
• Normalized Intensity Factor (0.0 to 1.0): The engine maps the ship's current altitude and speed into a single float value 
(reentry_intensity) that smoothly drives all visual, audio, and camera effects simultaneously.

2. Visual & Shader Techniques

Rather than spawning thousands of particles around the hull, developers wrap the ship in lightweight geometry and shaders:
• Velocity-Aligned Fresnel / Rim Glow: A custom shader calculates the dot product between each vertex normal and the ship's
 velocity vector (dot(normal, velocity_dir)). Surfaces facing directly into the wind glow white-hot or orange, while trailing surfaces stay dark.
• Plasma Bow-Shock Shell: A slightly scaled-up, transparent duplicate of the ship's mesh (or a capsule/cone mesh) sits just 
ahead of the nose. It uses a scrolling noise texture with alpha-fading edges to simulate superheated plasma wrapping around the hull.
• Heat Distortion / Refraction: A trailing cone or screen-space post-process shader samples the background buffer with animated 
UV offsets to create heat shimmer behind the craft.

3. Particles & Trails

• Ribbon / Trail Renderers: Long, continuous mesh strips emit from the wingtips and fuselage, fading from bright orange/white near 
the ship into thick dark smoke or contrails further back.
• Sub-Emitters & Sparks: Burst particle emitters shed glowing embers and plasma flecks along the velocity vector to give a strong 
sense of speed against an empty sky.
• Cloud & Skybox Layering: To hide the transition from space to atmosphere, games pass the ship through a dense, scrolling cloud/fog
 card layer or smoothly crossfade the skybox's atmospheric scattering parameters while temporarily obscuring vision with bloom and lens flare.

4. Game Feel (Audio & Camera)

• Procedural Audio: Crossfading low-frequency hull rumble, high-pass wind roar, and metallic creaking sounds tied directly to reentry_intensity.
• Camera Shake & FOV: Adding high-frequency, low-amplitude camera jitter paired with a slight FOV widening to sell turbulence and deceleration.
If you're implementing this in your game, let me know:
• Your target visual style (e.g., stylized/retro pixel-dithered vs. realistic PBR)
• Whether your planet uses spherical coordinates or a flat Y-altitude plane
I can share a concrete Godot shader and node setup tailored to your scene.

kinda retro SNES /metroid zero/ sf2 anime titties aesthetic, flat xyz, y for altitude

To nail a retro SNES / Metroid: Zero Mission / Street Fighter II arcade look on a flat Y-altitude map in Godot, the key is 
replacing smooth modern gradients and soft particles with hard-edged stepped color ramps, ordered dithering, and chunky low-res ribbon trails.
Here is a complete, lightweight setup built around your flat Y coordinate system and 32x32 texel aesthetic.

1. The Y-Altitude Envelope Controller

Attach a script to your ship that computes a clean 0.0 to 1.0 reentry_intensity based on a flat ceiling (entry_start_y) and
 floor (entry_end_y), weighted by downward velocity.
gdscript
extends Node3D

@export var entry_start_y: float = 500.0
@export var entry_end_y: float = 250.0
@export var min_entry_speed: float = 15.0

var reentry_intensity: float = 0.0
var velocity: Vector3 = Vector3.ZERO

@onready var bow_shock_mesh: MeshInstance3D = $BowShockShell
@onready var smoke_particles: GPUParticles3D = $RetroSmokeTrail
@onready var spark_particles: GPUParticles3D = $PlasmaSparks

func _process(delta: float) -> void:
	var y = global_position.y
	var downward_speed = max(0.0, -velocity.y)
	
	# 1. Calculate altitude bell curve (peaks mid-way through the entry band)
	var alt_factor = 0.0
	if y < entry_start_y and y > entry_end_y:
		var t = inverse_lerp(entry_start_y, entry_end_y, y)
		alt_factor = sin(t * PI) # Smooth 0 -> 1 -> 0 curve across the entry zone
	
	# 2. Scale by downward speed
	var speed_factor = clamp((downward_speed - min_entry_speed) / 30.0, 0.0, 1.0)
	reentry_intensity = alt_factor * speed_factor
	
	# 3. Drive shader & retro particles
	bow_shock_mesh.visible = reentry_intensity > 0.01
	if bow_shock_mesh.visible:
		var mat = bow_shock_mesh.get_active_material(0) as ShaderMaterial
		mat.set_shader_parameter("intensity", reentry_intensity)
		# Point the plasma shell into the velocity vector
		if velocity.length_squared() > 0.1:
			bow_shock_mesh.look_at(global_position + velocity.normalized(), Vector3.UP)
	
	smoke_particles.emitting = reentry_intensity > 0.15
	spark_particles.emitting = reentry_intensity > 0.25
Use code with caution.

2. Retro Dithered Plasma Bow-Shock Shader

Instead of soft additive glow, 16-bit arcade games use 3-to-4 discrete color bands (white core → bright yellow → deep orange/red)
 broken up by scrolling pixel noise and a 4x4 Bayer dither matrix for transparency.
1. Duplicate your ship mesh (or use a slightly flattened hemisphere/cone over the nose) and name it BowShockShell.
2. Apply this ShaderMaterial to it:
glsl
shader_type spatial;
render_mode unshaded, cull_disabled;

uniform float intensity : hint_range(0.0, 1.0) = 0.0;
uniform float pixel_snap : hint_range(8.0, 128.0) = 32.0; // Matches 32 texels/unit
uniform sampler2D noise_tex : filter_nearest, repeat_enable;

// Classic 4x4 Bayer matrix for 16-bit alpha dithering
float bayer4x4(vec2 pos) {
    int x = int(mod(pos.x, 4.0));
    int y = int(mod(pos.y, 4.0));
    int index = x + y * 4;
    float matrix[16] = float[16](
        0.0/16.0,  8.0/16.0,  2.0/16.0, 10.0/16.0,
        12.0/16.0, 4.0/16.0, 14.0/16.0,  6.0/16.0,
        3.0/16.0, 11.0/16.0,  1.0/16.0,  9.0/16.0,
        15.0/16.0, 7.0/16.0, 13.0/16.0,  5.0/16.0
    );
    return matrix[index];
}

void fragment() {
    // 1. Quantize UVs to lock plasma pixels to your 32x32 texel grid
    vec2 snapped_uv = floor(UV * pixel_snap) / pixel_snap;
    
    // 2. Scroll chunky noise backward along the hull
    vec2 scroll_uv = snapped_uv + vec2(0.0, TIME * 2.5);
    float n = texture(noise_tex, scroll_uv).r;
    
    // 3. Nose-forward mask (assumes local -Z is forward)
    float nose_mask = clamp(-NORMAL.z * 0.5 + 0.5, 0.0, 1.0);
    float heat = (nose_mask * 0.7 + n * 0.5) * intensity;
    
    // 4. Hard-stepped CPS1 / SNES arcade color ramp (no smooth gradients)
    vec3 col_red    = vec3(0.85, 0.15, 0.05);
    vec3 col_orange = vec3(1.00, 0.45, 0.05);
    vec3 col_yellow = vec3(1.00, 0.90, 0.25);
    vec3 col_white  = vec3(1.00, 1.00, 0.95);
    
    vec3 final_col = col_red;
    if (heat > 0.65) {
        final_col = col_white;
    } else if (heat > 0.48) {
        final_col = col_yellow;
    } else if (heat > 0.32) {
        final_col = col_orange;
    }
    
    // 5. Screen-space Bayer dither cutout instead of soft alpha blending
    float dither_threshold = bayer4x4(FRAGCOORD.xy);
    if (heat < 0.18 + dither_threshold * 0.25) {
        discard;
    }
    
    ALBEDO = final_col;
}


3. Chunky Sprite-Sheet Smoke & Spark Trails

To keep the Metroid: Zero Mission / CPS1 arcade vibe intact, avoid soft alpha-blended smoke puffs:
• Pixel-Art Smoke Puffs (GPUParticles3D):
	• Draw a 4-frame 16x16 or 32x32 pixel-art smoke puff sprite sheet (solid silhouette circles that break into smaller pixel clusters as they dissipate).
	• Set Texture Filter to Nearest.
	• Set billboard_mode = BILLBOARD_ENABLED on the StandardMaterial3D with Alpha Scissor enabled (alpha_scissor_threshold = 0.5) so edges stay razor-sharp.
	• Tint the particle color ramp from bright yellow → burnt orange → dark slate gray over its lifetime.
• Ember Sparks (GPUParticles3D):
	• Use single 2x2 or 4x4 pixel quads (QuadMesh with Nearest filtering) emitting backward at high speed with slight random spread.
	• Alternate colors between pure white and bright cyan/gold for that classic Japanese arcade flash.

4. Skybox-to-Atmosphere Transition Tricks

• Horizontal Cloud Bands: Place 2 or 3 large flat MeshInstance3D planes with scrolling dithered cloud textures right around 
entry_start_y (Y = 500) and Y = 420. Punching straight through flat pixel cloud layers sells the "breaking through the ceiling" 
moment dramatically in 2.5D/3D.
• Palette / Fog Snap: As Y drops from 500 to 250, lerp your WorldEnvironment background color and distance fog from deep space 
black/indigo to your stage's atmospheric sky color, and add a brief 2-frame white screen flash right as reentry_intensity hits its peak.



To build that classic Metroid / 16-bit anime intro sequence—where the camera idles high above the terrain, locks onto 
your ship punching through the atmosphere, tracks it through a shockwave touchdown, and smoothly hands control over to 
your over-the-shoulder rig—organize the sequence around a state-driven Camera Director paired with a ground-projected dithered shockwave shader.

1. Intro Sequence & Camera State Machine

Use a dedicated IntroCameraDirector node that smoothly blends position and look-at targets across four distinct phases 
before handing control to your standard third-person rig.
gdscript
extends Camera3D

enum IntroState { ORBIT_IDLE, TRACK_REENTRY, LANDING_IMPACT, SWOOP_TO_PLAYER, GAMEPLAY }
var state: IntroState = IntroState.ORBIT_IDLE

@export var orbit_center: Vector3 = Vector3(0, 100, 0) # ~100u up
@export var orbit_radius: float = 10.0                 # 20u diameter
@export var orbit_speed: float = 0.4
@export var skybox_break_y: float = 500.0

var orbit_angle: float = 0.0
var ship: Node3D
var player: Node3D
var over_shoulder_marker: Marker3D # Child of player

func _process(delta: float) -> void:
	match state:
		IntroState.ORBIT_IDLE:
			# Lazy 20u-diameter circle at Y=100 looking slightly toward the sky
			orbit_angle += orbit_speed * delta
			var offset = Vector3(cos(orbit_angle) * orbit_radius, 0.0, sin(orbit_angle) * orbit_radius)
			global_position = orbit_center + offset
			look_at(orbit_center + Vector3(0, 40, 0), Vector3.UP)
			
			# Trigger tracking the instant the ship punches into the skybox
			if ship and ship.global_position.y <= skybox_break_y:
				state = IntroState.TRACK_REENTRY

		IntroState.TRACK_REENTRY:
			# Hold elevated vantage point while tracking the burning ship downward
			var desired_pos = ship.global_position + Vector3(18.0, 12.0, 22.0)
			global_position = global_position.lerp(desired_pos, delta * 2.5)
			look_at(ship.global_position, Vector3.UP)

		IntroState.LANDING_IMPACT:
			# Slight downward angle framing both the ship and the expanding shockwave
			var impact_cam_pos = ship.global_position + Vector3(12.0, 6.0, 16.0)
			global_position = global_position.lerp(impact_cam_pos, delta * 4.0)
			look_at(ship.global_position + Vector3(0, 1.5, 0), Vector3.UP)

		IntroState.SWOOP_TO_PLAYER:
			# Smoothly glide into the player's over-the-shoulder marker
			global_position = global_position.lerp(over_shoulder_marker.global_position, delta * 3.5)
			var current_look = -global_transform.basis.z
			var target_look = (player.global_position + Vector3(0, 1.5, 0) - global_position).normalized()
			var blended_look = current_look.lerp(target_look, delta * 5.0)
			look_at(global_position + blended_look, Vector3.UP)
			
			if global_position.distance_to(over_shoulder_marker.global_position) < 0.15:
				state = IntroState.GAMEPLAY
Use code with caution.

2. Retro Dithered Landing Shockwave Shader

To match your SNES / Zero Mission / CPS1 aesthetic on landing, avoid soft transparent rings. Place a large flat 
QuadMesh (e.g., 40x40 units) just 0.05 units above the ground at the landing pad, give it a ShaderMaterial, and 
animate its progress uniform from 0.0 to 1.0 over 0.8 seconds upon touchdown.
glsl
shader_type spatial;
render_mode unshaded, cull_disabled;

uniform float progress : hint_range(0.0, 1.0) = 0.0;
uniform float pixel_snap : hint_range(32.0, 512.0) = 256.0; // Locks ring to 32 texels/u on a 40u quad
uniform vec3 ring_core_color : source_color = vec3(1.0, 0.95, 0.65);
uniform vec3 ring_edge_color : source_color = vec3(0.95, 0.45, 0.15);

float bayer4x4(vec2 pos) {
    int x = int(mod(pos.x, 4.0));
    int y = int(mod(pos.y, 4.0));
    float m[16] = float[16](
        0.0/16.0, 8.0/16.0, 2.0/16.0, 10.0/16.0,
        12.0/16.0, 4.0/16.0, 14.0/16.0, 6.0/16.0,
        3.0/16.0, 11.0/16.0, 1.0/16.0, 9.0/16.0,
        15.0/16.0, 7.0/16.0, 13.0/16.0, 5.0/16.0
    );
    return m[x + y * 4];
}

void fragment() {
    // Snap UVs to world texel grid so the shockwave has chunky 16-bit pixels
    vec2 snapped_uv = floor(UV * pixel_snap) / pixel_snap;
    vec2 centered = (snapped_uv - 0.5) * 2.0;
    float dist = length(centered);
    
    // Expanding ring radius and narrowing band thickness
    float radius = progress * 0.95;
    float thickness = mix(0.18, 0.03, progress);
    float ring_mask = 1.0 - smoothstep(0.0, thickness, abs(dist - radius));
    
    // Fade out as the ring reaches its maximum radius
    float fade = (1.0 - progress) * ring_mask;
    
    // Bayer dither cutout for crisp arcade transparency
    if (fade < 0.15 + bayer4x4(FRAGCOORD.xy) * 0.35 || dist > 1.0) {
        discard;
    }
    
    // Hard 2-tone color step
    ALBEDO = (ring_mask > 0.65) ? ring_core_color : ring_edge_color;
}
Use code with caution.

3. Touchdown & Player Spawn Choreography

Pair the shockwave shader with a burst of chunky pixel dust clouds and an explicit beat before spawning the player:
1. Retro Dust Ring (GPUParticles3D): Configure a RING emission shape (radius = 2.5) around the ship's landing struts 
using your Nearest-filtered, alpha-scissored pixel-art smoke sprite sheet. Set radial velocity to 12.0 with strong 
damping (8.0) so chunky dust clouds blast outward and hang in the air.
2. Screen Shake & Steam Vent: On touchdown, trigger a 0.35s decaying vertical camera shake, fire the shockwave shader 
tween, and switch the camera to LANDING_IMPACT.
3. Player Spawn & Camera Swoop: Wait 1.2s as the shockwave clears and the cockpit/hatch opens, instantiate or enable 
the player character beside the ship, and switch the camera state to SWOOP_TO_PLAYER so it glides smoothly into the over-the-shoulder position.
If you'd like to refine the transition into gameplay, let me know:
• How your ship lands (vertical VTOL thruster hover vs. angled runway/skid touchdown)
• Your over-the-shoulder camera offset and whether it uses mouse-look or tank/arcade turning
I can wire up the exact landing controller and handoff script to your player node.

in C# godot 4.7.2: the camera is for the most part fixed third person over the shoulder, but for some sequences such 
as this intro landing, it will be doing lazy circles about 20u in diameter, ~100units up, then look at the ship once it 
breaks through into the skybox, and focus on the ship as it lands (perhaps a shader to send out landing shockwaves/ 
dustclouds?) then the player spawns upon ship landing, and the camera gently swoops over to the player and takes its place over their shoulder

To implement this intro sequence in Godot 4.7.2 with C#, structure the camera as a state machine (IntroCameraRig.cs) 
that orbits high above the scene, locks onto the ship as it breaks through the Y skybox boundary, frames the landing 
shockwave and dust burst, and then smoothly swoops into your over-the-shoulder marker once the player spawns.

1. C# Intro Camera & Sequence Controller (IntroCameraRig.cs)

Attach this script to your Camera3D node. Use Quaternion.Slerp during the swoop phase so the camera rotation eases 
naturally onto the player's shoulder without gimbal snapping.
csharp
using Godot;

public partial class IntroCameraRig : Camera3D
{
    public enum CameraPhase
    {
        OrbitIdle,
        TrackReentry,
        LandingImpact,
        SwoopToPlayer,
        OverShoulderGameplay
    }

    [Export] public CameraPhase CurrentPhase { get; private set; } = CameraPhase.OrbitIdle;

    [ExportGroup("Orbit Settings")]
    [Export] public Vector3 OrbitCenter = new Vector3(0f, 100f, 0f); // ~100u up
    [Export] public float OrbitRadius = 10f;                           // 20u diameter
    [Export] public float OrbitAngularSpeed = 0.35f;

    [ExportGroup("Sequence Thresholds")]
    [Export] public float SkyboxBreakY = 500f;
    [Export] public Node3D ShipNode;
    [Export] public PackedScene PlayerScene;
    [Export] public Marker3D PlayerSpawnPoint;

    private float _orbitAngle;
    private float _shakeTimer;
    private float _shakeIntensity;
    private Node3D _spawnedPlayer;
    private Marker3D _shoulderTarget;
    private Marker3D _lookTarget;

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        switch (CurrentPhase)
        {
            case CameraPhase.OrbitIdle:
                UpdateOrbitIdle(dt);
                break;
            case CameraPhase.TrackReentry:
                UpdateTrackReentry(dt);
                break;
            case CameraPhase.LandingImpact:
                UpdateLandingImpact(dt);
                break;
            case CameraPhase.SwoopToPlayer:
                UpdateSwoopToPlayer(dt);
                break;
            case CameraPhase.OverShoulderGameplay:
                UpdateGameplayFollow(dt);
                break;
        }

        ApplyCameraShake(dt);
    }

    private void UpdateOrbitIdle(float dt)
    {
        _orbitAngle += OrbitAngularSpeed * dt;
        Vector3 offset = new Vector3(
            Mathf.Cos(_orbitAngle) * OrbitRadius,
            0f,
            Mathf.Sin(_orbitAngle) * OrbitRadius
        );

        GlobalPosition = OrbitCenter + offset;
        LookAt(OrbitCenter + new Vector3(0f, 45f, 0f), Vector3.Up);

        if (ShipNode != null && ShipNode.GlobalPosition.Y <= SkyboxBreakY)
        {
            CurrentPhase = CameraPhase.TrackReentry;
        }
    }

    private void UpdateTrackReentry(float dt)
    {
        if (ShipNode == null) return;

        // Frame the descending ship from an elevated heroic angle
        Vector3 desiredPos = ShipNode.GlobalPosition + new Vector3(16f, 10f, 20f);
        GlobalPosition = GlobalPosition.Lerp(desiredPos, dt * 2.5f);
        LookAt(ShipNode.GlobalPosition, Vector3.Up);
    }

    private void UpdateLandingImpact(float dt)
    {
        if (ShipNode == null) return;

        // Low, wide framing to capture the ship and expanding ground shockwave
        Vector3 impactPos = ShipNode.GlobalPosition + new Vector3(11f, 5.5f, 15f);
        GlobalPosition = GlobalPosition.Lerp(impactPos, dt * 4.0f);
        LookAt(ShipNode.GlobalPosition + new Vector3(0f, 1.5f, 0f), Vector3.Up);
    }

    private void UpdateSwoopToPlayer(float dt)
    {
        if (_shoulderTarget == null || _lookTarget == null) return;

        GlobalPosition = GlobalPosition.Lerp(_shoulderTarget.GlobalPosition, dt * 3.2f);

        // Smooth rotational interpolation via Quaternion Slerp
        Transform3D targetXform = GlobalTransform.LookingAt(_lookTarget.GlobalPosition, Vector3.Up);
        Quaternion currentQuat = GlobalTransform.Basis.GetRotationQuaternion();
        Quaternion targetQuat = targetXform.Basis.GetRotationQuaternion();
        GlobalBasis = new Basis(currentQuat.Slerp(targetQuat, dt * 4.5f));

        if (GlobalPosition.DistanceTo(_shoulderTarget.GlobalPosition) < 0.08f)
        {
            GlobalTransform = targetXform;
            CurrentPhase = CameraPhase.OverShoulderGameplay;
        }
    }

    private void UpdateGameplayFollow(float dt)
    {
        if (_shoulderTarget == null || _lookTarget == null) return;

        GlobalPosition = GlobalPosition.Lerp(_shoulderTarget.GlobalPosition, dt * 15.0f);
        LookAt(_lookTarget.GlobalPosition, Vector3.Up);
    }

    // Call this from your Ship's touchdown signal/method
    public async void OnShipLanded(MeshInstance3D shockwaveQuad, GpuParticles3D dustRing)
    {
        CurrentPhase = CameraPhase.LandingImpact;
        TriggerShake(0.4f, 0.35f);

        // 1. Trigger retro dust ring burst
        if (dustRing != null)
        {
            dustRing.Restart();
            dustRing.Emitting = true;
        }

        // 2. Animate ground shockwave shader uniform
        if (shockwaveQuad != null && shockwaveQuad.GetActiveMaterial(0) is ShaderMaterial mat)
        {
            shockwaveQuad.Visible = true;
            Tween waveTween = CreateTween();
            waveTween.TweenMethod(
                Callable.From<float>(val => mat.SetShaderParameter("progress", val)),
                0.0f, 1.0f, 0.85f
            ).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            waveTween.TweenCallback(Callable.From(() => shockwaveQuad.Visible = false));
        }

        // 3. Hold on the smoking ship briefly before spawning the player
        await ToSignal(GetTree().CreateTimer(1.3f), SceneTreeTimer.SignalName.Timeout);

        SpawnPlayerAndStartSwoop();
    }

    private void SpawnPlayerAndStartSwoop()
    {
        if (PlayerScene == null || PlayerSpawnPoint == null) return;

        _spawnedPlayer = PlayerScene.Instantiate<Node3D>();
        GetTree().CurrentScene.AddChild(_spawnedPlayer);
        _spawnedPlayer.GlobalTransform = PlayerSpawnPoint.GlobalTransform;

        // Expects two Marker3D children on the Player scene:
        // "ShoulderCameraAnchor" (e.g., X: 0.75, Y: 1.75, Z: 2.6)
        // "CameraLookTarget" (e.g., X: 0.4, Y: 1.5, Z: -4.0)
        _shoulderTarget = _spawnedPlayer.GetNode<Marker3D>("ShoulderCameraAnchor");
        _lookTarget = _spawnedPlayer.GetNode<Marker3D>("CameraLookTarget");

        CurrentPhase = CameraPhase.SwoopToPlayer;
    }

    public void TriggerShake(float duration, float intensity)
    {
        _shakeTimer = duration;
        _shakeIntensity = intensity;
    }

    private void ApplyCameraShake(float dt)
    {
        if (_shakeTimer <= 0f) return;

        _shakeTimer -= dt;
        float decay = Mathf.Max(0f, _shakeTimer);
        HOffset = (float)GD.RandRange(-1.0, 1.0) * _shakeIntensity * decay;
        VOffset = (float)GD.RandRange(-1.0, 1.0) * _shakeIntensity * decay;

        if (_shakeTimer <= 0f)
        {
            HOffset = 0f;
            VOffset = 0f;
        }
    }
}
Use code with caution.

2. Retro Dithered Landing Shockwave Shader (landing_shockwave.gdshader)

To keep the 16-bit SNES / Metroid: Zero Mission / CPS1 aesthetic consistent on the ground, attach a flat 
QuadMesh (Size = 36, 36, Orientation = Face Y) 0.05 units above your landing pad and assign this shader:
glsl
shader_type spatial;
render_mode unshaded, cull_disabled;

uniform float progress : hint_range(0.0, 1.0) = 0.0;
uniform float pixel_snap : hint_range(32.0, 512.0) = 288.0; // Matches 32 texels/u on a 36u quad
uniform vec3 core_color : source_color = vec3(1.0, 0.95, 0.70);
uniform vec3 edge_color : source_color = vec3(0.95, 0.45, 0.15);

float bayer4x4(vec2 pos) {
    int x = int(mod(pos.x, 4.0));
    int y = int(mod(pos.y, 4.0));
    float m[16] = float[16](
        0.0/16.0, 8.0/16.0, 2.0/16.0, 10.0/16.0,
        12.0/16.0, 4.0/16.0, 14.0/16.0, 6.0/16.0,
        3.0/16.0, 11.0/16.0, 1.0/16.0, 9.0/16.0,
        15.0/16.0, 7.0/16.0, 13.0/16.0, 5.0/16.0
    );
    return m[x + y * 4];
}

void fragment() {
    vec2 snapped_uv = floor(UV * pixel_snap) / pixel_snap;
    vec2 centered = (snapped_uv - 0.5) * 2.0;
    float dist = length(centered);

    float radius = progress * 0.92;
    float thickness = mix(0.16, 0.03, progress);
    float ring_band = 1.0 - smoothstep(0.0, thickness, abs(dist - radius));
    float fade = (1.0 - progress) * ring_band;

    // 16-bit ordered dither cutout
    if (fade < 0.15 + bayer4x4(FRAGCOORD.xy) * 0.35 || dist > 1.0) {
        discard;
    }

    ALBEDO = (ring_band > 0.65) ? core_color : edge_color;
}
Use code with caution.

3. Scene Hierarchy & Dust Ring Setup

Configure your landing pad and player nodes as follows so the C# script resolves all anchors cleanly:
• LandingPad (Node3D)
	• Ship (Node3D with your re-entry shader/script)
	• PlayerSpawnPoint (Marker3D positioned just outside the ship's hatch)
	• ShockwaveQuad (MeshInstance3D, Visible = false, positioned 0.05 above ground)
	• LandingDustRing (GpuParticles3D with OneShot = true, Explosiveness = 0.95, Amount = 48):
		• Process Material (ParticleProcessMaterial): Set Emission Shape = Ring (Radius = 2.5), Direction = (0, 0.25, 0), Spread = 180, Initial Velocity = 10.0..14.0, and Damping = 8.0 so chunky pixel dust puffs blast outward and stall in mid-air.
		• Draw Pass (QuadMesh): Use a StandardMaterial3D with your Nearest-filtered 16x16/32x32 pixel-art smoke sprite sheet, Billboard Mode = Enabled, and Transparency = Alpha Scissor (0.5).
• Player (CharacterBody3D scene)
	• ShoulderCameraAnchor (Marker3D placed behind and slightly right of the player, e.g., (0.75, 1.75, 2.5)).
	• CameraLookTarget (Marker3D placed forward of the player at chest/head height, e.g., (0.35, 1.5, -4.0)).
	
	Keeping the ship descent simple is definitely the right call—a fast constant free-fall down to Y = 50, followed by a critically damped or cubic ease-out retro-burn with a thruster flare and pitch-up, feels punchy and avoids brittle physics math.
For the gameplay camera, WoW / FFXIV-style MMO mouselook uses a clean two-button rule:
• Left-Click + Drag: Orbits the camera around the character without rotating the character's facing direction (free look).
• Right-Click + Drag: Orbits the camera and steers the character's yaw to match the camera's forward direction.
• Both Buttons Held: Moves the character forward while steering.
• Scroll Wheel: Smoothly zooms the SpringArm3D length in and out (even down into first-person if desired).

1. Simple Free-Fall + 50-Unit Retro-Burn Ship Controller (ShipLandingController.cs)

Attach this to your Ship (Node3D). It falls linearly at FreeFallSpeed until RetroBurnStartY (50.0), 
then fires the main thrusters, flares a retro plume mesh/particles, pitches the nose level, and smoothly eases onto LandingTargetY (0.0).
csharp
using Godot;

public partial class ShipLandingController : Node3D
{
    [Export] public float StartY = 600f;
    [Export] public float RetroBurnStartY = 50f;
    [Export] public float LandingTargetY = 0f;

    [Export] public float FreeFallSpeed = 95f;
    [Export] public float RetroBurnDuration = 1.6f;
    [Export] public float EntryPitchDegrees = -35f; // Nose angled down during re-entry

    [ExportGroup("Visuals & Handoff")]
    [Export] public Node3D ThrusterPlumeNode;
    [Export] public GpuParticles3D ThrusterParticles;
    [Export] public IntroCameraRig CameraRig;
    [Export] public MeshInstance3D ShockwaveQuad;
    [Export] public GpuParticles3D LandingDustRing;

    private bool _isRetroBurning;
    private bool _hasLanded;
    private float _burnTimer;
    private float _burnStartY;

    public override void _Ready()
    {
        Vector3 pos = GlobalPosition;
        pos.Y = StartY;
        GlobalPosition = pos;
        RotationDegrees = new Vector3(EntryPitchDegrees, RotationDegrees.Y, 0f);

        if (ThrusterPlumeNode != null) ThrusterPlumeNode.Visible = false;
        if (ThrusterParticles != null) ThrusterParticles.Emitting = false;
    }

    public override void _Process(double delta)
    {
        if (_hasLanded) return;
        float dt = (float)delta;

        if (!_isRetroBurning)
        {
            // Phase 1: Fast linear free-fall
            Vector3 pos = GlobalPosition;
            pos.Y -= FreeFallSpeed * dt;
            GlobalPosition = pos;

            if (GlobalPosition.Y <= RetroBurnStartY)
            {
                StartRetroBurn();
            }
        }
        else
        {
            // Phase 2: Last 50 units cubic ease-out retro-burn
            _burnTimer += dt;
            float t = Mathf.Clamp(_burnTimer / RetroBurnDuration, 0f, 1f);
            float eased = 1f - Mathf.Pow(1f - t, 3f); // Cubic ease-out

            Vector3 pos = GlobalPosition;
            pos.Y = Mathf.Lerp(_burnStartY, LandingTargetY, eased);
            GlobalPosition = pos;

            // Pitch ship nose back up to horizontal (0 deg) as thrusters arrest descent
            float currentPitch = Mathf.Lerp(EntryPitchDegrees, 0f, eased);
            RotationDegrees = new Vector3(currentPitch, RotationDegrees.Y, 0f);

            // Pulse thruster plume scale for a chunky 16-bit engine roar
            if (ThrusterPlumeNode != null)
            {
                float flicker = 1.0f + (float)GD.RandRange(-0.15, 0.25);
                ThrusterPlumeNode.Scale = new Vector3(flicker, flicker * (1.2f - eased * 0.4f), flicker);
            }

            if (t >= 1f)
            {
                CompleteLanding();
            }
        }
    }

    private void StartRetroBurn()
    {
        _isRetroBurning = true;
        _burnStartY = GlobalPosition.Y;

        if (ThrusterPlumeNode != null) ThrusterPlumeNode.Visible = true;
        if (ThrusterParticles != null) ThrusterParticles.Emitting = true;

        // Big initial thruster ignition kick on the camera
        CameraRig?.TriggerShake(0.35f, 0.25f);
    }

    private void CompleteLanding()
    {
        _hasLanded = true;
        if (ThrusterPlumeNode != null) ThrusterPlumeNode.Visible = false;
        if (ThrusterParticles != null) ThrusterParticles.Emitting = false;

        CameraRig?.OnShipLanded(ShockwaveQuad, LandingDustRing);
    }
}
Use code with caution.

2. WoW / FFXIV MMO Camera & Movement Rig (MmoPlayerCameraRig.cs)

Attach this script to a SpringArm3D child on your Player (CharacterBody3D), with a Marker3D (ShoulderCameraAnchor) placed at the tip of the SpringArm3D.

Player Scene Hierarchy

• Player (CharacterBody3D)
	• CollisionShape3D & VisualMesh
	• CameraPivot (Node3D at (0, 1.5, 0))
		• SpringArm3D (MmoPlayerCameraRig.cs, SpringLength = 4.5, Margin = 0.2)
			• ShoulderCameraAnchor (Marker3D offset slightly right, e.g., (0.65, 0.25, 0.0))
	• CameraLookTarget (Marker3D at (0.35, 1.5, -4.0) — parented to CameraPivot so pitch/yaw look-at stays aligned)
csharp
using Godot;

public partial class MmoPlayerCameraRig : SpringArm3D
{
    [Export] public Node3D CameraPivot;
    [Export] public CharacterBody3D PlayerBody;

    [ExportGroup("MMO Camera Feel")]
    [Export] public float MouseSensitivity = 0.004f;
    [Export] public float MinPitchDegrees = -75f;
    [Export] public float MaxPitchDegrees = 65f;
    [Export] public float MinZoom = 1.2f;
    [Export] public float MaxZoom = 14.0f;
    [Export] public float ZoomStep = 1.0f;
    [Export] public float ZoomLerpSpeed = 12.0f;

    private float _targetZoom;
    private float _yaw;
    private float _pitch = -12f * (Mathf.Pi / 180f);
    private bool _leftMouseHeld;
    private bool _rightMouseHeld;

    public bool IsGameplayActive { get; set; } = false;

    public override void _Ready()
    {
        _targetZoom = SpringLength;
        if (PlayerBody != null)
        {
            _yaw = PlayerBody.Rotation.Y;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!IsGameplayActive) return;

        if (@event is InputEventMouseButton mb)
        {
            if (mb.ButtonIndex == MouseButton.Left)
                _leftMouseHeld = mb.Pressed;
            else if (mb.ButtonIndex == MouseButton.Right)
                _rightMouseHeld = mb.Pressed;
            else if (mb.ButtonIndex == MouseButton.WheelUp && mb.Pressed)
                _targetZoom = Mathf.Clamp(_targetZoom - ZoomStep, MinZoom, MaxZoom);
            else if (mb.ButtonIndex == MouseButton.WheelDown && mb.Pressed)
                _targetZoom = Mathf.Clamp(_targetZoom + ZoomStep, MinZoom, MaxZoom);

            // Capture and hide cursor while dragging either mouse button (classic WoW/FFXIV)
            bool anyMouseOrbit = _leftMouseHeld || _rightMouseHeld;
            Input.MouseMode = anyMouseOrbit ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
        }

        if (@event is InputEventMouseMotion motion && (_leftMouseHeld || _rightMouseHeld))
        {
            _yaw -= motion.Relative.X * MouseSensitivity;
            _pitch = Mathf.Clamp(
                _pitch - motion.Relative.Y * MouseSensitivity,
                Mathf.DegToRad(MinPitchDegrees),
                Mathf.DegToRad(MaxPitchDegrees)
            );
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        SpringLength = Mathf.Lerp(SpringLength, _targetZoom, dt * ZoomLerpSpeed);

        if (!IsGameplayActive || CameraPivot == null || PlayerBody == null) return;

        if (_rightMouseHeld)
        {
            // Right-drag steers the player character's facing yaw directly
            PlayerBody.Rotation = new Vector3(0f, _yaw, 0f);
            CameraPivot.Rotation = new Vector3(_pitch, 0f, 0f);
        }
        else
        {
            // Left-drag (or idle) orbits the camera independently of player facing
            CameraPivot.GlobalRotation = new Vector3(_pitch, _yaw, 0f);
        }
    }

    // Helper for your Player movement script: true when holding LMB + RMB together
    public bool IsMouseRunningForward() => IsGameplayActive && _leftMouseHeld && _rightMouseHeld;
}
Use code with caution.

3. Activating MMO Controls After the Swoop

In IntroCameraRig.cs, right when CurrentPhase transitions from CameraPhase.SwoopToPlayer to CameraPhase.OverShoulderGameplay, enable the rig so the player can immediately grab the camera with left/right click:
csharp
var mmoRig = _spawnedPlayer.GetNode<MmoPlayerCameraRig>("CameraPivot/SpringArm3D");
mmoRig.IsGameplayActive = true;

Here are both pieces—the WoW / FFXIV-style CharacterBody3D movement controller and the 16-bit dithered thruster plume s
hader for your ship's final 50-unit retro-burn.

1. MMO Player Movement Controller (MmoPlayerController.cs)

Attach this to your Player (CharacterBody3D). It supports classic MMO movement rules:
• LMB + RMB held together moves forward automatically.
• A/D behavior switches dynamically: When holding Right-Click (steering), A/D strafe left/right; when 
Right-Click is released, A/D smoothly turn the character (and sync the camera yaw when idle).
• Dedicated Strafe keys (Q/E) always strafe regardless of mouse state.
• Backpedaling (S) moves at a classic reduced speed (0.55x).
csharp
using Godot;

public partial class MmoPlayerController : CharacterBody3D
{
    [Export] public MmoPlayerCameraRig CameraRig;

    [ExportGroup("Movement")]
    [Export] public float RunSpeed = 7.5f;
    [Export] public float BackpedalMultiplier = 0.55f;
    [Export] public float KeyboardTurnSpeed = 2.6f; // Radians/sec when turning with A/D
    [Export] public float JumpVelocity = 8.5f;

    private float _gravity = ProjectSettings.GetSetting("physics/3d/default_gravity").AsSingle();

    public override void _PhysicsProcess(double delta)
    {
        if (CameraRig == null || !CameraRig.IsGameplayActive) return;

        float dt = (float)delta;
        Vector3 velocity = Velocity;

        // 1. Gravity & Jump
        if (!IsOnFloor())
        {
            velocity.Y -= _gravity * dt;
        }
        else if (Input.IsActionJustPressed("jump")) // Map Spacebar to "jump" in Input Map
        {
            velocity.Y = JumpVelocity;
        }

        // 2. Read directional inputs (map these in Project Settings -> Input Map)
        bool moveForward = Input.IsActionPressed("move_forward") || CameraRig.IsMouseRunningForward();
        bool moveBack = Input.IsActionPressed("move_back");
        bool turnOrStrafeLeft = Input.IsActionPressed("move_left");   // A
        bool turnOrStrafeRight = Input.IsActionPressed("move_right"); // D
        bool pureStrafeLeft = Input.IsActionPressed("strafe_left");   // Q
        bool pureStrafeRight = Input.IsActionPressed("strafe_right"); // E

        bool rightMouseSteering = Input.IsMouseButtonPressed(MouseButton.Right);

        // 3. Keyboard Turning (only when RMB is NOT held)
        float strafeInput = 0f;
        if (rightMouseSteering)
        {
            if (turnOrStrafeLeft) strafeInput -= 1f;
            if (turnOrStrafeRight) strafeInput += 1f;
        }
        else
        {
            float turnDir = 0f;
            if (turnOrStrafeLeft) turnDir += 1f;
            if (turnOrStrafeRight) turnDir -= 1f;

            if (Mathf.Abs(turnDir) > 0.01f)
            {
                RotateY(turnDir * KeyboardTurnSpeed * dt);
            }
        }

        if (pureStrafeLeft) strafeInput -= 1f;
        if (pureStrafeRight) strafeInput += 1f;

        // 4. Forward / Backpedal Velocity
        float forwardInput = 0f;
        if (moveForward) forwardInput += 1f;
        if (moveBack) forwardInput -= 1f;

        Vector3 forwardDir = -GlobalTransform.Basis.Z;
        Vector3 rightDir = GlobalTransform.Basis.X;

        Vector3 moveDir = (forwardDir * forwardInput + rightDir * strafeInput).Normalized();
        float currentSpeed = (forwardInput < 0f && Mathf.Abs(strafeInput) < 0.01f)
            ? RunSpeed * BackpedalMultiplier
            : RunSpeed;

        velocity.X = moveDir.X * currentSpeed;
        velocity.Z = moveDir.Z * currentSpeed;

        Velocity = velocity;
        MoveAndSlide();
    }
}
Use code with caution.

Quick Input Map Checklist

In Project → Project Settings → Input Map, ensure you have:
• move_forward (W, Up)
• move_back (S, Down)
• move_left (A, Left)
• move_right (D, Right)
• strafe_left (Q)
• strafe_right (E)
• jump (Space)
(Tip: In MmoPlayerCameraRig.cs, if the player turns with A/D while neither mouse button is held, set _yaw = PlayerBody.Rotation.Y; at the end of _Process so the camera smoothly follows behind their back just like WoW.)

2. 16-Bit Dithered Thruster Plume Shader (retro_thruster.gdshader)

To give your final 50-unit retro-burn that SNES / Metroid: Zero Mission / CPS1 anime exhaust look:
1. Create a MeshInstance3D under your ship's engine nozzle using a CylinderMesh (Top Radius = 0.25, Bottom Radius = 1.1, Height = 4.5, Cap Top = false, Cap Bottom = false) and assign it to ThrusterPlumeNode in ShipLandingController.cs.
2. Apply this ShaderMaterial to create a scrolling, pixel-snapped plasma jet with a white-hot core → electric cyan/gold → deep orange stepped ramp and 4x4 Bayer dithered tail:
glsl
shader_type spatial;
render_mode unshaded, cull_disabled;

uniform float pixel_snap : hint_range(16.0, 128.0) = 32.0; // Matches 32 texels/unit
uniform float scroll_speed : hint_range(1.0, 20.0) = 9.0;
uniform vec3 core_color : source_color = vec3(1.0, 1.0, 0.95);
uniform vec3 mid_color  : source_color = vec3(0.35, 0.90, 1.0); // Classic anime/Zero Mission cyan-blue
uniform vec3 outer_color: source_color = vec3(1.0, 0.45, 0.10); // Hot orange exhaust tip

float bayer4x4(vec2 pos) {
    int x = int(mod(pos.x, 4.0));
    int y = int(mod(pos.y, 4.0));
    float m[16] = float[16](
        0.0/16.0, 8.0/16.0, 2.0/16.0, 10.0/16.0,
        12.0/16.0, 4.0/16.0, 14.0/16.0, 6.0/16.0,
        3.0/16.0, 11.0/16.0, 1.0/16.0, 9.0/16.0,
        15.0/16.0, 7.0/16.0, 13.0/16.0, 5.0/16.0
    );
    return m[x + y * 4];
}

// Lightweight procedural hash so no external noise texture is required
float pixel_hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453123);
}

void fragment() {
    // 1. Snap UVs to 32x32 texel grid (UV.y = 0 at nozzle, 1 at exhaust tip)
    vec2 snapped_uv = floor(UV * pixel_snap) / pixel_snap;
    
    // 2. Scroll blocky plasma streaks downward along the cone
    vec2 flow_uv = vec2(snapped_uv.x * 16.0, floor((snapped_uv.y - TIME * scroll_speed * 0.15) * 24.0));
    float streak = pixel_hash(flow_uv);
    
    // 3. Intensity fades from nozzle (UV.y = 0) to tip (UV.y = 1)
    float length_falloff = 1.0 - snapped_uv.y;
    float energy = length_falloff * (0.75 + streak * 0.45);
    
    // 4. Bayer dither dissolve at the exhaust tail
    if (energy < 0.22 + bayer4x4(FRAGCOORD.xy) * 0.35) {
        discard;
    }
    
    // 5. Hard 3-band arcade color step
    vec3 final_col = outer_color;
    if (energy > 0.72) {
        final_col = core_color;
    } else if (energy > 0.46) {
        final_col = mid_color;
    }
    
    ALBEDO = final_col;
}
Use code with caution.

Bonus Polish: Ignition Flash

In ShipLandingController.StartRetroBurn(), add a temporary OmniLight3D child under the thruster nozzle (LightColor = Color(0.4, 0.85, 1.0), LightEnergy = 6.0, OmniRange = 25.0) that flickers during the 1.6-second burn and turns off on touchdown—it will cast crisp retro lighting onto the ground and shockwave ring right as the ship touches down.

Here are both pieces—the WoW / FFXIV-style CharacterBody3D movement controller and the 16-bit dithered thruster plume shader for your ship's final 50-unit retro-burn.

1. MMO Player Movement Controller (MmoPlayerController.cs)

Attach this to your Player (CharacterBody3D). It supports classic MMO movement rules:
• LMB + RMB held together moves forward automatically.
• A/D behavior switches dynamically: When holding Right-Click (steering), A/D strafe left/right; when Right-Click is released, A/D smoothly turn the character (and sync the camera yaw when idle).
• Dedicated Strafe keys (Q/E) always strafe regardless of mouse state.
• Backpedaling (S) moves at a classic reduced speed (0.55x).
csharp
using Godot;

public partial class MmoPlayerController : CharacterBody3D
{
    [Export] public MmoPlayerCameraRig CameraRig;

    [ExportGroup("Movement")]
    [Export] public float RunSpeed = 7.5f;
    [Export] public float BackpedalMultiplier = 0.55f;
    [Export] public float KeyboardTurnSpeed = 2.6f; // Radians/sec when turning with A/D
    [Export] public float JumpVelocity = 8.5f;

    private float _gravity = ProjectSettings.GetSetting("physics/3d/default_gravity").AsSingle();

    public override void _PhysicsProcess(double delta)
    {
        if (CameraRig == null || !CameraRig.IsGameplayActive) return;

        float dt = (float)delta;
        Vector3 velocity = Velocity;

        // 1. Gravity & Jump
        if (!IsOnFloor())
        {
            velocity.Y -= _gravity * dt;
        }
        else if (Input.IsActionJustPressed("jump")) // Map Spacebar to "jump" in Input Map
        {
            velocity.Y = JumpVelocity;
        }

        // 2. Read directional inputs (map these in Project Settings -> Input Map)
        bool moveForward = Input.IsActionPressed("move_forward") || CameraRig.IsMouseRunningForward();
        bool moveBack = Input.IsActionPressed("move_back");
        bool turnOrStrafeLeft = Input.IsActionPressed("move_left");   // A
        bool turnOrStrafeRight = Input.IsActionPressed("move_right"); // D
        bool pureStrafeLeft = Input.IsActionPressed("strafe_left");   // Q
        bool pureStrafeRight = Input.IsActionPressed("strafe_right"); // E

        bool rightMouseSteering = Input.IsMouseButtonPressed(MouseButton.Right);

        // 3. Keyboard Turning (only when RMB is NOT held)
        float strafeInput = 0f;
        if (rightMouseSteering)
        {
            if (turnOrStrafeLeft) strafeInput -= 1f;
            if (turnOrStrafeRight) strafeInput += 1f;
        }
        else
        {
            float turnDir = 0f;
            if (turnOrStrafeLeft) turnDir += 1f;
            if (turnOrStrafeRight) turnDir -= 1f;

            if (Mathf.Abs(turnDir) > 0.01f)
            {
                RotateY(turnDir * KeyboardTurnSpeed * dt);
            }
        }

        if (pureStrafeLeft) strafeInput -= 1f;
        if (pureStrafeRight) strafeInput += 1f;

        // 4. Forward / Backpedal Velocity
        float forwardInput = 0f;
        if (moveForward) forwardInput += 1f;
        if (moveBack) forwardInput -= 1f;

        Vector3 forwardDir = -GlobalTransform.Basis.Z;
        Vector3 rightDir = GlobalTransform.Basis.X;

        Vector3 moveDir = (forwardDir * forwardInput + rightDir * strafeInput).Normalized();
        float currentSpeed = (forwardInput < 0f && Mathf.Abs(strafeInput) < 0.01f)
            ? RunSpeed * BackpedalMultiplier
            : RunSpeed;

        velocity.X = moveDir.X * currentSpeed;
        velocity.Z = moveDir.Z * currentSpeed;

        Velocity = velocity;
        MoveAndSlide();
    }
}
Use code with caution.

Quick Input Map Checklist

In Project → Project Settings → Input Map, ensure you have:
• move_forward (W, Up)
• move_back (S, Down)
• move_left (A, Left)
• move_right (D, Right)
• strafe_left (Q)
• strafe_right (E)
• jump (Space)
(Tip: In MmoPlayerCameraRig.cs, if the player turns with A/D while neither mouse button is held, set _yaw = PlayerBody.Rotation.Y; at the end of _Process so the camera smoothly follows behind their back just like WoW.)

2. 16-Bit Dithered Thruster Plume Shader (retro_thruster.gdshader)

To give your final 50-unit retro-burn that SNES / Metroid: Zero Mission / CPS1 anime exhaust look:
1. Create a MeshInstance3D under your ship's engine nozzle using a CylinderMesh (Top Radius = 0.25, Bottom Radius = 1.1, Height = 4.5, Cap Top = false, Cap Bottom = false) and assign it to ThrusterPlumeNode in ShipLandingController.cs.
2. Apply this ShaderMaterial to create a scrolling, pixel-snapped plasma jet with a white-hot core → electric cyan/gold → deep orange stepped ramp and 4x4 Bayer dithered tail:
glsl
shader_type spatial;
render_mode unshaded, cull_disabled;

uniform float pixel_snap : hint_range(16.0, 128.0) = 32.0; // Matches 32 texels/unit
uniform float scroll_speed : hint_range(1.0, 20.0) = 9.0;
uniform vec3 core_color : source_color = vec3(1.0, 1.0, 0.95);
uniform vec3 mid_color  : source_color = vec3(0.35, 0.90, 1.0); // Classic anime/Zero Mission cyan-blue
uniform vec3 outer_color: source_color = vec3(1.0, 0.45, 0.10); // Hot orange exhaust tip

float bayer4x4(vec2 pos) {
    int x = int(mod(pos.x, 4.0));
    int y = int(mod(pos.y, 4.0));
    float m[16] = float[16](
        0.0/16.0, 8.0/16.0, 2.0/16.0, 10.0/16.0,
        12.0/16.0, 4.0/16.0, 14.0/16.0, 6.0/16.0,
        3.0/16.0, 11.0/16.0, 1.0/16.0, 9.0/16.0,
        15.0/16.0, 7.0/16.0, 13.0/16.0, 5.0/16.0
    );
    return m[x + y * 4];
}

// Lightweight procedural hash so no external noise texture is required
float pixel_hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453123);
}

void fragment() {
    // 1. Snap UVs to 32x32 texel grid (UV.y = 0 at nozzle, 1 at exhaust tip)
    vec2 snapped_uv = floor(UV * pixel_snap) / pixel_snap;
    
    // 2. Scroll blocky plasma streaks downward along the cone
    vec2 flow_uv = vec2(snapped_uv.x * 16.0, floor((snapped_uv.y - TIME * scroll_speed * 0.15) * 24.0));
    float streak = pixel_hash(flow_uv);
    
    // 3. Intensity fades from nozzle (UV.y = 0) to tip (UV.y = 1)
    float length_falloff = 1.0 - snapped_uv.y;
    float energy = length_falloff * (0.75 + streak * 0.45);
    
    // 4. Bayer dither dissolve at the exhaust tail
    if (energy < 0.22 + bayer4x4(FRAGCOORD.xy) * 0.35) {
        discard;
    }
    
    // 5. Hard 3-band arcade color step
    vec3 final_col = outer_color;
    if (energy > 0.72) {
        final_col = core_color;
    } else if (energy > 0.46) {
        final_col = mid_color;
    }
    
    ALBEDO = final_col;
}
Use code with caution.





