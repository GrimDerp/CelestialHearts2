# Project Context & Agent Instructions

## Engine & Language
- **Engine:** Godot 4.7+ (C# / .NET)
- **Primary Scripting Language:** C# 
- **Main Scene:** `res://scenes/Main.tscn`

## Directory Structure
Place all new files strictly inside these folders:
- `res://scenes/` — All `.tscn` scene files
- `res://scripts/` — All `.cs` gameplay, UI, and system scripts
- `res://autoloads/` — Global singleton scripts and scenes
- `res://assets/` — Textures, models, audio, and fonts
- `res://addons/` — Editor plugins (do not modify unless instructed)

## Core Project Constants
- **Input Map Actions:** `move_left`, `move_right`, `move_up`, `move_down`, `jump`, `interact`, `pause`
- **Physics Layers:**
  - Layer 1: `World`
  - Layer 2: `Player`
  - Layer 3: `Enemies`
  - Layer 4: `Interactables`

## C# Coding Conventions
- Use PascalCase for classes, methods, properties, and public fields.
- Use `_camelCase` for private fields.
- Always use `[Export]` attributes for inspector-configurable values rather than hardcoding magic numbers.
- Match C# class names and filenames identically to the script filename (`PlayerController.cs` -> `public partial class PlayerController`).
- After creating or modifying `.cs` files, run a C# build before attaching scripts to nodes in `.tscn` scenes.

## Editor & MCP Safety Rules
1. **Prefer MCP Editor Tools:** When Godot is open, use the `godot-ai` MCP tools to inspect the scene tree, add/modify nodes, wire signals, and run scenes instead of hand-editing `.tscn` files.
2. **Never Edit `project.godot` While Open:** Do not directly modify `project.godot` via filesystem writes while the Godot editor is running, or Godot will overwrite changes on save.
3. **Verify Scene State:** Always read the scene tree or check editor logs after making structural changes.
