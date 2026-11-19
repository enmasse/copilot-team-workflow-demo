---
name: masse-tetris
description: Implement, review, and test framework-neutral falling-block game mechanics using publicly documented guideline-style randomization and rotation, deterministic state transitions, and explicit rules.
---

# Falling-block game mechanics

Use this skill for the game rules and tests of a falling-block puzzle. It is independent of renderer and framework: use [WebGL](../masse-webgl/SKILL.md), [Blazor](../masse-blazor/SKILL.md), or existing application guidance for the relevant UI.

## Scope and sources

- Inspect the existing game, documented rules, target platforms, timing, input model, and tests before changing behavior. Preserve established game modes and saved/replay contracts unless the user authorizes a change.
- Public community documentation describes widely used Guideline-style mechanics, but it is not the current official specification. The [TetrisWiki overview](https://tetris.wiki/Tetris_Guideline) is inferred from observed games and other sources; variations exist. Do not claim official compliance or certification without the relevant authoritative specification and authorization.
- Use original implementation and presentation materials; do not reproduce protected assets, branding, text, or proprietary specifications. Check licensing and trademark requirements separately before distributing branded work.
- Use [Software Architecture](../masse-softwarearchitecture/SKILL.md) for domain boundaries and [Software Testing](../masse-softwaretesting/SKILL.md) for test design. Preserve existing language and test framework; do not introduce a rendering stack or package just for this skill.

## Rules and state

- Define the board, visible/hidden rows, coordinate conventions, piece geometry and rotation states, collision boundaries, active/locked pieces, preview queue, and game-over conditions. Keep game rules independent of UI rendering and input devices.
- For a seven-bag mode, shuffle one of each of the seven piece types per bag, consume each bag completely, then generate the next. Inject or otherwise control randomness for deterministic tests; do not confuse this with seven independent random draws.
- For an SRS-style mode, define the clockwise and counterclockwise transitions and apply the appropriate ordered candidate offsets for each piece group and state transition. The I piece uses distinct kick behavior and the O piece has special rotation behavior. Verify rotation centers, offset direction, and the coordinate convention against a selected, publicly documented reference; do not guess or silently label another rotation system SRS.
- Define lock delay/reset limits, gravity, soft and hard drops, hold restrictions, line-clear ordering, spawn/top-out, and pause/resume behavior for the selected ruleset. Make scoring, levels, spin recognition, and optional mechanics explicit; implementations and documented versions vary.
- Treat time and random generation as controlled inputs. Keep state transitions coherent under blocked moves, repeated input, long frames, reset, and game over; do not tie game logic to frame rate or allow invalid overlapping locked cells.

## Verification

1. Test seven unique pieces in each complete bag, consecutive bags and queue/hold behavior with deterministic random input. Do not assert a fixed sequence unless the seed and shuffle contract are intentional.
2. Test unobstructed rotation, walls, floor and stack collisions, I-piece-specific kicks, O behavior, ordered candidate selection, and complete rejection when no candidate fits. Derive expected fixtures independently from the chosen reference, including its coordinate direction.
3. Cover movement and lock timing, simultaneous line clears, spawn/hold edge cases, top-out, scoring for the selected rules, pause and restart. Use a controllable clock or explicit elapsed time instead of real sleeps.
4. Verify controls, focus and accessible alternatives using the consuming application's UI and available test tooling. Report which rules, inputs, and platforms were actually exercised; a unit test alone does not establish full game or official Guideline conformance.

## References

- [Community Guideline overview](https://tetris.wiki/Tetris_Guideline)
- [Community rotation-system reference](https://tetris.wiki/Super_Rotation_System)
- [Community seven-bag description](https://tetris.wiki/Random_Generator)

These community references describe observed behavior, not an authoritative current specification. Confirm the selected rules and source compatibility for the actual project.
