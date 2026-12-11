# <GAME_NAME> — design docs

Source of truth for what the game is. Agents read only the file the task needs (table below); the newest row of the
decision log wins over older text it supersedes. English; conclusion first; numbers with units.

## Which file to read when

| Task | Read |
|---|---|
| What is the game, who is it for, what is in / out of scope | `01-concept.md` |
| A mechanic, control, interaction, progression or tuning number | `02-gameplay.md` |
| A level, chapter, mission, narrative beat, content count | `03-content.md` |
| Anything visible: style, palette, models, lighting, VFX | `04-art-direction.md` |
| Sound, music, voice, haptics | `05-audio.md` |
| Menus, HUD, onboarding, text, accessibility, localization | `06-ui-ux.md` |
| Camera, locomotion, speeds, fades, anything that can make players sick | `07-comfort.md` (always on) |
| Code structure, modules, events, scenes, save data | `08-architecture.md` (always on for code) |
| Frame, draw call, memory, size budgets per target | `09-performance.md` (always on) |
| What to do next, phase gates | `10-roadmap.md` |
| Unresolved questions, risks, spikes | `11-open-questions.md` |
| Sources for figures and third-party code/assets | `12-references.md` |
| Every asset, its source, license and status | `13-assets-list.md` |
| Known bugs and their severity | `14-bugs.md` |
| Playtest sessions and findings | `../playtests/` |
| Release checklist, QA plan, store submission | `../release/` |

## Decision log

| Date | Decision | Why | Files |
|---|---|---|---|
| 2026-12-11 | World: misty flooded karst valley with lanterns; paddle-and-water puzzle game, calm, no combat | user choice; scale + water + light carry the puzzles | `01-concept.md` |
| 2026-12-11 | Core action: seated, two-hand single-blade canoe paddle, facing forward | steering by stroke side is a skill; puzzles stay in view | `01-concept.md` |
| 2026-12-11 | TARGET quest, REFRESH_HZ 72, STORES none | Mac can build and measure over adb; stylized look fits mobile GPU | `01-concept.md`, `.claude/project.env` |
| 2026-12-11 | v1 scope small: tutorial + 3 chapters, 15 puzzles, ~2 h | doable by agents + user; enough to prove the idea | `01-concept.md` |
| 2026-12-11 | Concept approved (Gate 0) | user approval | `01-concept.md`, `10-roadmap.md` |
| 2026-12-11 | Phase 1 order: rowing (boat + paddle physics and feel) and water first; sky, clouds, sandbox world, audio after | user priority; the two highest risks are paddle feel and water on Quest | `10-roadmap.md` |
| 2026-12-11 | Unity 6 LTS; reference hardware = the user's Quest 3 on USB to the Mac | user answer | `08-architecture.md`, `09-performance.md` |
| 2026-12-11 | Horizon locked by default (boat pitch/roll/heave not passed to the camera), no snap/smooth turn in v1, vignette off by default | comfort: self-driven boat motion only; boat turns by paddling | `07-comfort.md` |
