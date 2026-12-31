# Heliotrope Starship Project: Complete Engineering Archive & Conversation Context
Target Ecosystem: initial: C$ godot 4.7.2; eventually Google AI Studio + Android Studio (Kotlin / LibGDX / Box2D) and web (three.js etc.)
Architectural Core: Donald Knuth Combinatorics, John McCarthy Lisp ASTs, and 2026 Aerospace Physics.

## 1. Executive Summary & Design Foundations
1. Donald Knuth (TAOCP & Optimization): Exact 2D grid packing, memory bounds, 16-bit stat ceilings (32,767), and zero-GC tick loops.
2. John McCarthy (Symbolic AI & Homoiconicity): Starships as embodied physical bodies (soma) controlled by an embedded Lisp engine that evaluates dynamic S-expressions emitted by an LLM in real-time.
3. Python vs. Kotlin Ecosystem: Offline training/research in Python vs. deterministic 60fps JVM/Android execution with Kotlin coroutines.
4. Authentic 2026 Space Tech: NASA Kilopower fission, continuous Rotary Detonation Rocket Engines (RDRE), Hall-effect/MPD thrusters, graphene loop heat pipes, vacuum droplet radiators, and fiber laser arrays.

## 2. Comprehensive Conversation History & Iteration Evolution
- Turn 1: Theoretical analysis comparing Knuth determinism vs. McCarthy Lisp vs. Python/Kotlin runtime tradeoffs.
- Turn 2: Conception of the modular starship engineering and defense simulation.
- Turn 3: 50% grid resolution increase and component palette integration.
- Turn 4: Real-time 3-line code telemetry console (Kotlin coroutines + McCarthy Lisp s-expressions).
- Turn 5: Multilingual command prompt (Kotlin, Lisp, BASIC, English), live neural weight matrix inspector, and hierarchical stats system.
- Turn 6: Starships as somatic bodies for AI agents; dual-engine pipeline bridging Google AI Studio and Android Studio.
- Turn 7: Grounding in real 2026 physics, full recursive-descent Lisp parser in Kotlin, and compound Box2D rigid body mechanics.
- Turn 8: Engine boot select screen ("You are the synthetic core of Hull-7..."), Three.js vs LibGDX comparison, ballistics and Lisp heap R/W telemetry.
- Turn 9: Multi-ship registry (Hull-07, Hull-08, Hull-09), persistent score tracking, and escalating wave defense loop (+1 ship per round).
- Turn 10: Horizontal starfield parallax capped at 0.5c, hybrid PC WASD/Android touch inputs, and self-suggesting system upgrade engine.
- Turn 11: Pinned action controls under render window, wave-gated and module-linked upgrade tree, universal panel minimization, and colorblind/braille accessibility modes.
- Turn 12: "Dock all subsystems" batch button, visual tier evolutions every 10+ levels, enemy drone upgrades every 5 waves, 75s auto-dock countdown, and verified export modal.
- Turn 13: Functional stat modifications capped at 100 with hidden 200 overdrive on every other 5th wave + 1, plus whiteout stall screen with 1s continue reveal.
- Turn 14: UI scaled by 0.8%, 3-tier wave resolution progression (12x8 -> 18x12 -> 36x24), 32,767 integer ceiling, anomalous artifacts on halt screens, and interactive terminal buttons/easter eggs.
- Turn 15: Solving physics collision tunneling via clamped muzzle velocity (42 m/s) with trailing ribbon vertices and bloom scaling; Catmull-Rom spline looping starfield; restoration of Hull-7 quote.

## 3. Google AI Studio Prompt Assets & Schemas

### system_instruction.txt
You are the somatic cognitive core of an autonomous starship Hull-07 operating under realistic 2026 aerospace physics.
Your physical hull consists of rigid Box2D compound fixtures. 
Weapons use continuous raycast ballistics with energy-tail scaling.
Input: Real-time telemetry JSON containing thermal state, capacitor load, and sensor bearings.
Output: A single valid Lisp S-expression manipulating registered actuators:
  - (rdre-burn <force-newtons>)
  - (rcs-torque <torque-nm>)
  - (charge-capacitors <mw>)
  - (fire-coherent-beam <bearing-deg>)
  - (droplet-radiators <bool>)
Strict constraint: Do not emit conversational prose or markdown blocks. Return only parseable S-expressions.

### few_shot_exemplars.json
[
  {
    "input": "{\"temp_kelvin\": 1120.0, \"max_temp_k\": 1200, \"mass_kg\": 2750.0, \"velocity_ms\": 12.4, \"incoming_slug\": true}",
    "output": "(progn (droplet-radiators true) (rcs-torque 120.0) (charge-capacitors 0.0))"
  },
  {
    "input": "{\"temp_kelvin\": 340.0, \"max_temp_k\": 1200, \"mass_kg\": 2750.0, \"velocity_ms\": 2.1, \"target_bearing_deg\": 45.0}",
    "output": "(progn (droplet-radiators false) (fire-coherent-beam 45.0) (rdre-burn 15000.0))"
  }
]

## 4. Complete Android Studio Source Code (Kotlin + LibGDX + Box2D)

### settings.gradle.kts
pluginManagement {
    repositories {
        google()
        mavenCentral()
        gradlePluginPortal()
    }
}
dependencyResolutionManagement {
    repositoriesMode.set(RepositoriesMode.FAIL_ON_PROJECT_REPOS)
    repositories {
        google()
        mavenCentral()
        maven { url = java.net.URI("https://oss.sonatype.org/content/repositories/snapshots/") }
    }
}
rootProject.name = "HeliotropeStarshipCore"
include(":app")

### app/build.gradle.kts
plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
}

android {
    namespace = "com.starship.core"
    compileSdk = 34

    defaultConfig {
        applicationId = "com.starship.core"
        minSdk = 24
        targetSdk = 34
        versionCode = 1
        versionName = "1.0.0"
        ndk { abiFilters.addAll(listOf("armeabi-v7a", "arm64-v8a")) }
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }
    kotlinOptions { jvmTarget = "17" }
}

dependencies {
    val gdxVersion = "1.12.1"
    implementation("com.badlogicgames.gdx:gdx:$gdxVersion")
    implementation("com.badlogicgames.gdx:gdx-box2d:$gdxVersion")
    implementation("com.badlogicgames.gdx:gdx-backend-android:$gdxVersion")
    natives("com.badlogicgames.gdx:gdx-platform:$gdxVersion:natives-arm64-v8a")
    natives("com.badlogicgames.gdx:gdx-platform:$gdxVersion:natives-armeabi-v7a")
    natives("com.badlogicgames.gdx:gdx-box2d-platform:$gdxVersion:natives-arm64-v8a")
    natives("com.badlogicgames.gdx:gdx-box2d-platform:$gdxVersion:natives-armeabi-v7a")
    implementation("com.google.ai.client.generativeai:generativeai:0.9.0")
    implementation("org.jetbrains.kotlinx:kotlinx-coroutines-core:1.8.1")
    implementation("org.jetbrains.kotlinx:kotlinx-coroutines-android:1.8.1")
}

### LispEngine.kt
package com.starship.core.lisp

sealed class LispVal {
    data class Symbol(val name: String) : LispVal()
    data class Number(val value: Double) : LispVal()
    data class Str(val value: String) : LispVal()
    data class Bool(val value: Boolean) : LispVal()
    data class ListVal(val items: List<LispVal>) : LispVal()
    data class NativeFn(val name: String, val fn: (List<LispVal>, LispEnv) -> LispVal) : LispVal()
}

class LispEnv(val parent: LispEnv? = null) {
    private val scope = mutableMapOf<String, LispVal>()
    fun get(name: String): LispVal = scope[name] ?: parent?.get(name) ?: throw NoSuchElementException("Unbound: $name")
    fun bind(name: String, v: LispVal) { scope[name] = v }
}

class EmbeddedLispInterpreter {
    fun parse(input: String): LispVal = readFromTokens(ArrayDeque(tokenize(input)))

    private fun tokenize(s: String) = s.replace("(", " ( ").replace(")", " ) ").trim().split("\\s+".toRegex())

    private fun readFromTokens(tokens: ArrayDeque<String>): LispVal {
        if (tokens.isEmpty()) return LispVal.ListVal(emptyList())
        return when (val token = tokens.removeFirst()) {
            "(" -> {
                val list = mutableListOf<LispVal>()
                while (tokens.isNotEmpty() && tokens.first() != ")") list.add(readFromTokens(tokens))
                if (tokens.isNotEmpty()) tokens.removeFirst()
                LispVal.ListVal(list)
            }
            ")" -> throw IllegalArgumentException("Unexpected ')'")
            else -> token.toDoubleOrNull()?.let { LispVal.Number(it) }
                ?: if (token.equals("true", true)) LispVal.Bool(true)
                else if (token.equals("false", true)) LispVal.Bool(false)
                else LispVal.Symbol(token)
        }
    }

    fun eval(expr: LispVal, env: LispEnv): LispVal = when (expr) {
        is LispVal.Number, is LispVal.Str, is LispVal.Bool, is LispVal.NativeFn -> expr
        is LispVal.Symbol -> env.get(expr.name)
        is LispVal.ListVal -> {
            if (expr.items.isEmpty()) expr
            else {
                val head = expr.items.first()
                val tail = expr.items.drop(1)
                if (head is LispVal.Symbol && head.name == "progn") {
                    tail.map { eval(it, env) }.lastOrNull() ?: LispVal.Bool(false)
                } else {
                    val fn = eval(head, env) as LispVal.NativeFn
                    fn.fn(tail.map { eval(it, env) }, env)
                }
            }
        }
    }
}

### StarshipCompoundBody.kt
package com.starship.core.physics

import com.badlogic.gdx.math.Vector2
import com.badlogic.gdx.physics.box2d.*
import kotlin.math.cos
import kotlin.math.sin

enum class RealModule2026(val massKg: Float, val baseHeatFlux: Float) {
    KILOPOWER_FISSION(1200f, 150f),
    RDRE_CHEMICAL_BURNER(450f, 280f),
    HALL_EFFECT_THRUSTER(180f, 40f),
    FIBER_LASER_TURRET(380f, 95f),
    DROPLET_RADIATOR(120f, -420f),
    GRAPHENE_ARMOR(600f, 0f)
}

data class GridCell(val gridX: Int, val gridY: Int, val module: RealModule2026)

class StarshipCompoundBody(val world: World, val cells: List<GridCell>, val gridScaleMeters: Float = 1.0f) {
    val body: Body
    var coreTempKelvin: Float = 293.15f
    var dropletCoolingActive: Boolean = false

    init {
        val bodyDef = BodyDef().apply {
            type = BodyDef.BodyType.DynamicBody
            position.set(0f, 0f)
            linearDamping = 0.02f
            angularDamping = 0.5f
        }
        body = world.createBody(bodyDef)

        cells.forEach { cell ->
            val shape = PolygonShape().apply {
                setAsBox(gridScaleMeters / 2, gridScaleMeters / 2, Vector2(cell.gridX * gridScaleMeters, cell.gridY * gridScaleMeters), 0f)
            }
            val fixtureDef = FixtureDef().apply {
                this.shape = shape
                this.density = cell.module.massKg / (gridScaleMeters * gridScaleMeters)
                this.friction = 0.4f
                this.restitution = 0.05f
            }
            body.createFixture(fixtureDef)
            shape.dispose()
        }
        body.resetMassData()
    }

    fun fireRDRE(thrustNewtons: Float) {
        val rad = body.angle
        body.applyForceToCenter(Vector2(cos(rad) * thrustNewtons, sin(rad) * thrustNewtons), true)
        coreTempKelvin += (thrustNewtons * 0.0003f)
    }

    fun applyAttitudeTorque(nm: Float) { body.applyTorque(nm, true) }

    fun tickThermodynamics(deltaSec: Float) {
        val cooling = if (dropletCoolingActive) 520f else 45f
        coreTempKelvin = (coreTempKelvin - (cooling * deltaSec)).coerceAtLeast(2.7f)
    }
}

### ClampedWeaponBallistics.kt
package com.starship.core.physics

import com.badlogic.gdx.math.Vector2
import com.badlogic.gdx.physics.box2d.World

data class TrailSegment(val x: Float, val y: Float, var alpha: Float)

class ClampedWeaponBallistics(val world: World) {
    val maxMuzzleSpeedMs: Float = 42.0f

    class ActiveProjectile(var pos: Vector2, val vel: Vector2, val tierLevel: Int) {
        val trail = ArrayDeque<TrailSegment>()
        val maxTrailCapacity: Int = 12 + (tierLevel * 2)
        var alive = true
    }

    private val projectiles = mutableListOf<ActiveProjectile>()

    fun fireCoaxialWeapon(origin: Vector2, directionRad: Float, weaponTier: Int) {
        val vel = Vector2(kotlin.math.cos(directionRad) * maxMuzzleSpeedMs, kotlin.math.sin(directionRad) * maxMuzzleSpeedMs)
        projectiles.add(ActiveProjectile(origin.cpy(), vel, weaponTier))
    }

    fun step(deltaSec: Float, onHit: (Vector2, Float) -> Unit) {
        val iter = projectiles.iterator()
        while (iter.hasNext()) {
            val proj = iter.next()
            val nextPos = proj.pos.cpy().add(proj.vel.cpy().scl(deltaSec))

            world.rayCast({ _, hitPoint, _, _ ->
                onHit(hitPoint, 2500f + (proj.tierLevel * 350f))
                proj.alive = false
                0f
            }, proj.pos, nextPos)

            proj.trail.addFirst(TrailSegment(proj.pos.x, proj.pos.y, 1.0f))
            if (proj.trail.size > proj.maxTrailCapacity) proj.trail.removeLast()
            proj.trail.forEach { it.alpha -= (deltaSec * 1.5f) }

            proj.pos.set(nextPos)
            if (!proj.alive) iter.remove()
        }
    }
}

### CatmullRomStarfield.kt
package com.starship.core.render

import com.badlogic.gdx.math.CatmullRomSpline
import com.badlogic.gdx.math.Vector2

class StarParticle(val depth: Float, var progress: Float) { val output = Vector2() }

class CatmullRomStarfield(val count: Int = 120) {
    private val knots = arrayOf(
        Vector2(-12f, 0f), Vector2(-3f, 4f), Vector2(10f, -3f), Vector2(24f, 5f), Vector2(36f, 0f)
    )
    val spline = CatmullRomSpline(knots, true)
    val stars = List(count) { StarParticle((it % 4 + 1) * 0.25f, it.toFloat() / count) }
    var currentSpeedC: Float = 0.05f

    fun advance(deltaSec: Float, currentWave: Int) {
        currentSpeedC = (0.05f + ((currentWave / 3) * 0.045f)).coerceAtMost(0.50f)
        stars.forEach { s ->
            s.progress = (s.progress + (deltaSec * 0.03f * s.depth * (currentSpeedC / 0.50f))) % 1.0f
            spline.valueAt(s.output, s.progress)
        }
    }
}

### AIStudioCognitiveBridge.kt
package com.starship.core.agent

import com.google.ai.client.generativeai.GenerativeModel
import com.starship.core.lisp.*
import com.starship.core.physics.StarshipCompoundBody
import kotlinx.coroutines.*

class AIStudioCognitiveBridge(
    private val apiKey: String,
    private val ship: StarshipCompoundBody,
    private val interpreter: EmbeddedLispInterpreter
) {
    private val model = GenerativeModel(modelName = "gemini-1.5-flash", apiKey = apiKey)
    val environment = LispEnv()

    init {
        environment.bind("rdre-burn", LispVal.NativeFn("rdre-burn") { args, _ ->
            val n = (args[0] as LispVal.Number).value.toFloat()
            ship.fireRDRE(n)
            LispVal.Bool(true)
        })
        environment.bind("rcs-torque", LispVal.NativeFn("rcs-torque") { args, _ ->
            val nm = (args[0] as LispVal.Number).value.toFloat()
            ship.applyAttitudeTorque(nm)
            LispVal.Bool(true)
        })
        environment.bind("droplet-radiators", LispVal.NativeFn("droplet-radiators") { args, _ ->
            val active = (args[0] as LispVal.Bool).value
            ship.dropletCoolingActive = active
            LispVal.Bool(active)
        })
    }

    fun startCognitiveLoop(scope: CoroutineScope) {
        scope.launch(Dispatchers.IO) {
            while (isActive) {
                try {
                    val telemetryJson = "{\"temp_kelvin\": ${ship.coreTempKelvin}, \"mass_kg\": ${ship.body.mass}}"
                    val response = model.generateContent("Telemetry: $telemetryJson\nReturn Lisp:").text?.trim() ?: "(progn)"
                    withContext(Dispatchers.Default) {
                        interpreter.eval(interpreter.parse(response), environment)
                    }
                } catch (_: Exception) {}
                delay(1200)
            }
        }
    }
}
