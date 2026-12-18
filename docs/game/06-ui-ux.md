# UI / UX

## Principles

World-space and diegetic first; nothing head-locked except comfort aids; readable at its distance (min text angle
from the `vr-ui` skill); one interaction model per panel (ray far, poke near).

## Visual language (from the team references, 2026-12-12)

References: `Menu1.png` (pause / settings mock, Drive) and guide card `G01 Nói với radio.png` (team sheet tab
"guide", snapshot `team-sheet/04-puzzle-controls-guide.md`). They are references, not specs: the layout and colours
are kept, items the game does not have are replaced (decision log 2026-12-12).

| Token | Value | Used for |
|---|---|---|
| Panel background | `#0E2A30`, 94 % opaque (menu); guide card `#032141`, 92 % (sheet "Rose chốt") | panel fill |
| Panel border | 2 mm, `#7FC8CC` at 55 % + soft outer glow (menu); 1 mm white at 15 % (card) | outline |
| Gold | `#F4C66B` (sheet lamp gold) | selected item, slider fill, dividers, button chip, card button label |
| Cream | `#F3EBDD` | titles, item labels |
| Grey | `#B9C2C8` | secondary lines, values, disabled |
| Row fill | `#133940`, border `#2F5C63` | nav buttons, segmented controls, Calibrate |
| Font | LiberationSans SDF (TextMeshPro essentials) for everything (user 2026-12-12: no extra fonts); titles upper case with letter spacing stand in for the serif of the mock | all text |

No pure black or white (04-art-direction). Gold is the "you can use this" colour, like amber in the world.

## Screens and panels

| Panel | Opened by | Contents | Input | Placement |
|---|---|---|---|---|
| Pause menu (left column) | Menu button on the left controller. Close with Menu, B or Continue | title "THE SEVEN LIGHTS" / "A Keeper's Story" and gold divider above Continue · Settings · Graphics · Controls · Restart Checkpoint · New Journey · Quit | controller ray + trigger | see Placement |
| Settings page (right pane, default) | Settings in the left column | Master volume in 5 % steps, Rowing Easy / Realistic, Boat motion None / Subtle, Walking vignette Off / Low / High, Height & recenter → **Calibrate** | ray + trigger, drag with trigger held | right pane |
| Controls page (right pane) | Controls in the left column | every guide card seen this run, in the order seen: button chip, title, main line; "Nothing learned yet." when empty | read only | right pane |
| Confirm (over the right pane) | Restart Checkpoint, New Journey, Quit | question above Yes / No. B or No cancels | ray + trigger | right pane |
| Guide card | game events (tab "guide", G01–G09) | button chip, title, gold rule, main line, sub line; controller drawing on the left when the art exists | none (it is read, not clicked) | see Guide cards |

Replaced from the mock (user 2026-12-12): "LIGHTHOUSE" → the game title; **Map → Controls** (v1 has no map; the
guide tab asks for a Controls page in the pause menu); **Turn Type → Rowing** (no stick turning in v1,
`07-comfort.md`); "VR Comfort: Comfort / Standard" → **Boat motion None / Subtle** (the real comfort setting);
Height Calibration → Calibrate = recenter + height behind the 0.2 s fade (`07-comfort.md` Recenter and height). The
mock's footer "A Select · B Back" becomes "Trigger Select · B Back" (ray input). Icons of the mock are left out until
icon art exists (LiberationSans has no such glyphs).

Behaviour:

- Continue resumes and recenters behind a fade. Quit asks for confirmation before exiting.
- Restart Checkpoint reloads the current scene at the home jetty or at the start of the lamp puzzle.
  Controls retains the cards already seen. New Journey clears the cards and starts at the first desk shot.
  Both actions confirm first, hide the panel and keep the game paused until `GameFlow` applies the new scene
  under black. Requests during a load are ignored. The player's settings and any headset pause remain in force.
- Calibrate raises the recenter; the open panel (and a shown guide card) re-anchors when `RigFollower` reports the
  recenter applied (`RecenterApplied`), also after a system recenter.
- A line under the settings tells the player when `settings.json` could not be written or was unreadable at start.
- Every setting is written to `settings.json` when it changes (`08-architecture.md` Save data) and applied at once:
  Master → listener volume; Music / Effects / Voice are stored for the audio mixer (not built yet); Rowing →
  `OarRig.Style`; Boat motion → `RigFollower`; Walking vignette → `ComfortVignette`.
- The world keeps rendering behind the menu (time stopped); guide cards hide while paused and come back on resume.

### Placement and size (menu)

| Item | Value | Check |
|---|---|---|
| Distance | 1.4 m from the head, yaw from the head, horizon level, placed once when opened | never head-locked |
| Height | panel centre 8° below eye level | |
| Size | 1.20 × 0.68 m (46° wide at 1.4 m) | |
| Text | title 32–34 mm in a 400 mm box, navigation 30 mm, Settings labels 28 mm and values 24–26 mm | check rendered text bounds at runtime, including all nine Controls rows |
| Targets | navigation rows and Settings controls 62 mm tall (2.5°), 7 mm between navigation rows, vignette arrows 62 × 62 mm | [Quest] check with a real ray |
| Draw order | UI draws on top of the world (ZTest Always while UI is shown, high sorting order) | never hidden in the boat or a wall |

Ray: from the controller whose trigger was pressed last (the right one at first), gold line to the hit point and a
dot; trigger press > 0.55, release < 0.35. Hover: row border turns gold + light haptic (0.15 for 20 ms) on the ray's
hand. Pressed: gold fill. No sound yet (audio is not built).

## Guide cards (tab "guide", G01–G09)

Rules from the sheet (section A), as built: one card at a time, a new one waits until the old one has faded out;
0.3 s fade in and out; visible at least 3 s even when the action is done at once; each card shows once per run
(the Controls page lists them); a card shows again when requested again with `force` (father's hint level 3, O5);
no haptic on show; cards hide while the game is paused. Card 0.70 m wide; text 50 / 25 / 20 mm (title / main / sub);
1.2–1.5 m from the eye, 10–15° below eye level, facing the player. If the player looks more than 60° away for more
than 1 s the card slides back in front at 45 °/s (never follows each head movement).

| Card | Status | Shown when | Hidden when |
|---|---|---|---|
| G01 Talk to father (A · right controller) | **live** in `Sea1` (2026-12-12): `SeaJourneyDirector` requests it when the rowing tutorial finishes (start of scene 3), anchored to the boat, front left; the `RowingPool` stand-in `GuideTrigger` was removed 2026-12-14 | `GuideRequested("G01")` | A held ≥ 1 s then released, or 10 s |
| G02–G09 | **live** in `LampRoom` (2026-12-14): `PuzzleGuides` (plain C#, `PuzzleGuidesTests`) through `LampRoomGuides`, each card once per run, from the puzzle step the player is on (matchbox, strike, mirror, rings, lens, logbook, music box key); G03 after the match has been held 1 s | `GuideRequested(id)` | `GuideDone(id)` when the step it teaches is done, or its timeout |

The controller drawings (column E) are Rose's art; until they are in the project the card shows the button chip
large on the left.

## Start screen and Graphics page (2026-12-17)

- **Start screen** (`StartScreen` scene): the pause menu opens in start mode with Start / Settings / Graphics / Quit
  (no Continue, Back closes nothing); Start is refused while a scene change is running. After the title: credits
  12 s (team page, then the CC BY sound credits page), then a 1 s fade back here.
- The Graphics page offers Low, Medium and High quality. Eye scales are 0.8, 1 and 1. High is
  visible only where supported. The game saves the selected tier.
- The father's Vietnamese lines play as audio in the intro, on the radio and in the lamp-room memory.
  There is no subtitle panel or caption setting. Older settings files load with their other preferences intact.
  The two title lines still spell out the full game name. Guide cards and credits keep their own text.

## Onboarding

How the first minutes teach the core interactions (show, do, confirm), with no text walls. Each step has a
completion condition testable by a scenario.

## Accessibility

| Option | Values | Default |
|---|---|---|
| Seated mode / height calibration | | |
| Dominant hand | left / right | right |
| Turning | none in v1 (`07-comfort.md`) | none |
| Vignette (walking) | off / low / high | low |
| Color-blind support | | |

## Localization

Languages: English only (decision 2026-12-12). Unity Localization is not installed yet: until it is, player-facing strings live in data assets (`UiText`, `GuideCardDefinition`), never in C# literals. Every player-facing string in a Localization string table (lint CS032); font coverage per language.
