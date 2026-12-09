# Backyard Colony (Unity)

An original real-time ant colony game. You steer one ant, the **Scout**, around a backyard lawn: gather food, lay scent trails your nestmates follow, rally them into fights, and outgrow the rival red colony. It is inspired by memories of early-90s ant-farm sims, but every name, picture, sound and screen here is our own; only general mechanics are borrowed.

This repository is the long-term Unity version. It starts as a port of the browser prototype's core loop and grows phase by phase (see [Roadmap](#roadmap)).

## Opening the project

1. Install **Unity 6.3 LTS** (`6000.3.x`) or newer through Unity Hub. Any Unity 6 Editor should work; the pinned version is in `ProjectSettings/ProjectVersion.txt`.
2. In Unity Hub choose **Add > Add project from disk** and pick this folder.
3. The first open takes a few minutes: Unity resolves the packages in `Packages/manifest.json`, builds `Library/`, and writes `.meta` files and the rest of `ProjectSettings/`. **Commit those `.meta` files and `ProjectSettings/*.asset` files** after the first open, so asset IDs stay stable for everyone.
4. If Unity asks whether to enable the new Input System backends, say **Yes**. The game also works with the old Input Manager.
5. Press **Play** in any scene. If the scene has no game in it, one is created automatically. To make a proper scene, use the menu **Backyard Colony > Create Skirmish Scene**.

## How to play

| Control | Action |
|---|---|
| WASD / arrow keys, or hold the mouse on the yard | Steer the Scout (gold ring) |
| Walk onto food | Pick it up. Carry it home; while carrying you lay a scent trail |
| R | **Rally**: nearby nestmates follow you for a while |
| F | **March**: every soldier heads for the red nest (30 s cooldown) |
| Colony dial (slider) | Share of new ants that hatch as soldiers |
| T / P | Toggle the scent overlay / pause |

Every 4 food in the nest hatches an ant. A spider wanders in from time to time; gang up on it and it becomes a feast. Destroy the red nest to win. If your Scout dies, you wake up in the nearest nestmate.

## Project layout

```
Assets/_Project/
  Scripts/
    Simulation/   Engine-free game rules (AntColony.Simulation, noEngineReferences). World, ants, nests, food, spider, scent grid.
    Runtime/      Unity side (AntColony.Runtime)
      Core/       ColonyGame (runs a match) and GameBootstrap
      View/       WorldView (pooled SpriteRenderers) and ProceduralArt (placeholder art drawn in code)
      Controls/   ScoutInput (Input System, with legacy Input Manager fallback)
      UI/         Hud, a placeholder uGUI HUD built in code
  Editor/         Menu to create the Skirmish scene
  Tests/EditMode/ NUnit tests for the simulation
  Scenes/ Art/ Audio/ Settings/   Empty for now
```

**Why the simulation is engine-free:** the rules run in plain C# with a seeded random source, so a match can be unit tested, replayed, run faster than real time, and later moved to a job/ECS backend without touching the view. The view only reads the `World` and draws it.

Coordinates in the simulation are "yard units" matching the prototype (1200 x 752, y down). `WorldView` converts to Unity world space at 8 yard units per world unit, y up.

Rendering uses only `SpriteRenderer`s with default materials, so it works under the Built-in pipeline and under URP 2D. All art is generated at startup and is meant to be replaced.

## Tests

Open **Window > General > Test Runner**, choose **EditMode**, and run all. The tests cover start-up, scent deposit and decay, food pickup and delivery, the body swap, March and its cooldown, the win condition, and seeded determinism.

## Roadmap

Five phases, from the design doc *Ant colony game: feature inventory and design plan*. Each phase ends at a gate: don't start the next until the gate holds in playtesting. Phases 1 and 2 turn the arena into a colony; width (more map, more modes) comes only after the colony itself is fun to run.

| Phase | Goal | Main work |
|---|---|---|
| 0 (this PR) | Port the prototype | Unity scaffold, engine-free simulation, placeholder art and HUD, tests |
| 1 | Deepen the skirmish | Hunger and starvation, a queen and brood (egg, larva, pupa), terrain that blocks and slows ants, three scent types (food trail, home, alarm), food types with different value, choose which ant to take over |
| 2 | The Burrow | Burrow view (underground cutaway), digging and filling, food storage, nursing, task mix on the Colony Dial (forage, dig, nurse) |
| 3 | Hazards and creatures | More predators and prey, footsteps, mower, spray, rain and flooding, day and night |
| 4 | Claim the Yard | Campaign across a Yard Atlas of garden patches and the house, Nuptial Day mating flights to found new nests |
| 5 | Modes and polish | Garden Lab sandbox, Field Trials scenarios, Field Notes encyclopedia, Colony Pulse graphs, save and load, sound and music, final art |

### Original names

Backyard Colony (title), Skirmish (short match), Claim the Yard (campaign), Garden Lab (sandbox), Field Trials (scenarios), Scout (your ant), Rally and March (commands), Colony Dial (caste and task control), Nuptial Day (mating flights), Burrow view (underground), Yard Atlas (patch map), Field Notes (encyclopedia), Colony Pulse (history graphs).

Visual rule: our ants stay black versus red, in our own drawn style. No screen layout, palette, icon or sound is modelled on any existing game.

## Known gaps in Phase 0

- No `.meta` files or full `ProjectSettings` yet: Unity creates them on first open (see above).
- Placeholder art and HUD; legs don't animate yet (ants wobble instead).
- The rival colony uses the prototype's simple rules: more soldiers when threatened, a march every 70 to 95 seconds.
