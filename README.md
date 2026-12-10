# LEAPLINE

> A one-thumb neon runner where you leap a glowing orb between three light lines, dodging barriers and catching sparks.

Name: Doruk Kaya · Student No: 240404040 · GitHub: [dorukzin](https://github.com/dorukzin)
Unity version: 6000.3.10f1
Figma board: [LEAPLINE - DGD703 UI Board](https://www.figma.com/design/GlZMuGucrP3caIBMkuZ2tu/LEAPLINE---DGD703-UI-Board)

---

## 1. Concept

LEAPLINE is a short, portrait-mode arcade game for phones. A glowing orb rushes up a track made of three neon lines. The player swipes left or right to **leap** the orb to the next line, dodging pink barriers and collecting yellow sparks. The run never ends on its own: the track keeps getting faster, and the goal is to beat your best score before you lose all your lives.

## 2. Core Mechanic

- **The player:** leaps the orb left or right between three lanes while the track scrolls and keeps speeding up with no limit (a "SPEED UP!" alert every 15 seconds).
- **Score:** each spark is worth 1 point times the combo multiplier. Every 5 sparks in a row raise the multiplier (up to x5); missing a spark or hitting a barrier resets it.
- **Power-ups:** **Shield (S)** absorbs one hit. **Magnet (M)** pulls in sparks from the other lanes for 7 seconds.
- **Goal:** endless mode, so there is no win screen. Beat your best score, which is saved and shown on the Main Menu.
- **Lose when:** lives reach 0 (the player starts with 3 lives; hitting a barrier costs 1 life).

## 3. Controls

| Key / Input | Action |
|---|---|
| Swipe left / A / ← | Leap one lane left |
| Swipe right / D / → | Leap one lane right (a long swipe crosses two lanes) |
| Pause button (top-right) / ESC | Pause |

## 4. UI Vision

- **Feel:** neon, snappy and bouncy. A dark night background with glowing mint UI, where every press answers with a punch, a pop or a glow.
- **Inspirations:**
  - *Geometry Dash*: big, chunky buttons and a high-energy menu; I took the punchy button feedback.
  - *Super Hexagon*: a one-input arcade game on a dark screen; I took the tiny corner HUD that leaves the center free.
  - *Thumper*: a glowing track of light rushing forward; I took the "lines of light" look for the three lanes.
  - *Mini Metro*: flat, colour-coded information; I took the idea that every colour has a single meaning.
  - *Neon White* and *Tetris Effect: Connected*: neon accents on a deep navy UI; I took the mint/pink glow palette and the bold uppercase type.
  - *Celeste*: juicy but readable menus; I took the clear focus/hover states.
  - *Hades*: pause and result screens as cards over a dimmed game; I took that layout for Pause and Game Over.
- **How the UI helps the player:** every colour means one thing: **mint = you / interactive**, **yellow = sparks / score**, **pink = danger / lives**. Score and lives sit in the top corners, and the pause button sits top-right so the thumb zone at the bottom stays free for playing. Main buttons are large (160 px tall) and placed at the bottom, so the whole game works with one thumb.

## 5. Style Guide

| | |
|---|---|
| **Font(s)** | Liberation Sans Bold (titles, buttons), Liberation Sans Regular (body), via TextMesh Pro |
| **Colours** | `#0B0D1F` Night (background) · `#1C2147` Panel (panels, secondary buttons) · `#2EF2D0` Neon Mint (primary buttons, title, player) · `#FFD23F` Spark Yellow (score, collectibles) · `#FF4F9A` Neon Pink (danger, lives) · `#F5F7FF` Soft White (text) |
| **Button style** | Rounded (40 px radius), 9-sliced (`UI_Button_Rounded.png`, 48 px borders, Image Type → Sliced). Primary = solid mint with dark text; secondary = dark panel with a 3 px mint outline and white text |
| **Reference resolution** | 1080 × 1920 (portrait), Scale With Screen Size, Match = 0 (width) |

## 6. Project Structure

```
Assets/
  Scenes/    Splash, MainMenu, Game
  Scripts/   ButtonPunch, TitleBreathe, OrbHop, PanelAnimator, MainMenuController, SettingsMenu, SplashLoader,
             GameManager, GameHud, PlayerOrb, SwipeInput, UIBurst, AudioManager, AudioLibrary
    Editor/  LeaplineSceneBuilder (Tools > LEAPLINE > Build All Scenes), LeaplineAudioBuilder
  Art/UI/    UI_Background_Gradient, UI_Button_Rounded, UI_Panel_Rounded, UI_Bar_Fill, UI_Glow_Soft, UI_Circle,
             UI_Heart, UI_Ring
  Fonts/
  Prefabs/
  Audio/     SFX/ (SFX_Hop, SFX_Spark, SFX_Hit, ...), Music/ (MUS_Neon_Loop)
  Resources/ AudioLibrary (list of all sounds, loaded by AudioManager), DOTweenSettings
  Plugins/   DOTween (Demigiant), left where it installs itself
```

- Scenes in build order: 0 Splash · 1 MainMenu · 2 Game
- Naming: PascalCase, no spaces, no Turkish characters (e.g. `UI_Button_Rounded.png`, `MainMenuController.cs`). Every script's file name matches its class name.
- Import settings: all UI images are Sprite (2D and UI), PNG, mipmaps off, Max Size 32–512 depending on use; stretching buttons and panels use 9-slice borders.

## 7. Screen List

| # | Screen | What's on it | Goes to | Status |
|---|---|---|---|---|
| 1 | Splash | LEAPLINE logo, tagline, loading bar | Main Menu (auto, after fade-out) | Done |
| 2 | Main Menu | Title, tagline, best score, Play, Settings, Quit, version | Game, Settings | In Unity |
| 3 | Settings | Volume slider, music toggle, quality dropdown (Low / High), Back | Main Menu / Pause | Done |
| 4 | Game HUD | Score, timer, 3 hearts, combo multiplier, magnet timer, Pause button; 3-2-1 countdown with a swipe hint | Pause, Game Over | In Unity |
| 5 | Pause | Resume, Settings, Main Menu | Game, Settings, Main Menu | In Unity |
| 6 | Game Over | "Game Over", score, "NEW BEST!" on a record, best score, time, Restart, Main Menu | Game, Main Menu | In Unity |

Status: Planned / Wireframed / In Unity / Done

## 8. Juice List

| # | Where | Effect | Trigger | DOTween | Status |
|---|---|---|---|---|---|
| 1 | All menu buttons | Punch scale + hover grow | Click / pointer enter | DOPunchScale, DOScale | Done |
| 2 | Main Menu title | Breathing | Always (loop) | DOScale + SetLoops(-1, Yoyo) | Done |
| 3 | Main Menu buttons | Staggered pop-in | Scene start | DOScale + SetEase(OutBack) + SetDelay | Done |
| 4 | Settings panel | Fades in and pops open (0.3 s); fades out and shrinks faster on close (0.15 s) | Open / Back | DOTween.To (CanvasGroup alpha), DOScale (OutBack / InBack) | Done |
| 5 | Splash | Logo scales up and fades in, bar fills, logo and bar punch when full, screen fades out | Scene start | Sequence, DOTween.To (alpha, fillAmount), DOScale, DOPunchScale | Done |
| 6 | Main Menu orb | Hops between the three neon lanes with a squash, glow pulses | Always (loop) | Sequence + SetLoops(-1), DOTween.To (OutBack), DOPunchScale | Done |
| 7 | Score counter (HUD) | Pop + gold flash | Spark collected | DOPunchScale, DOTween.To (color) | Done |
| 8 | Hearts (HUD) | Shake + fade out | Life lost | DOShakeScale, DOTween.To (alpha) | Done |
| 9 | Game Over panel | Pops in with a fade, score ticks up, "NEW BEST!" pulses on a record | Game ends | PanelAnimator, DOTween.To (int), DOScale + SetLoops | Done |
| 10 | Player orb | Squash and stretch on every hop, wobble at the edge, blinks after a hit | Swipe / A-D / arrow keys | DOTween.To (OutQuad), DOPunchScale, SetLoops (Yoyo) | Done |
| 11 | Track | Screen shake, barrier shrinks away | Barrier hit | DOShakePosition, DOScale (InBack) | Done |
| 12 | Pause panel | Fades in and pops; game time stops | Pause button / Esc | PanelAnimator, SetUpdate(true) | Done |
| 13 | Countdown | 3-2-1-GO! numbers shrink in with a beep, swipe hint fades out | Game start | Sequence, DOScale (OutBack), DOTween.To (alpha) | Done |
| 14 | Sparks, hits, power-ups | Particle burst of small squares flying out, spinning and shrinking | Spark / hit / power-up | Sequence, DOTween.To (position), DOScale, DORotate | Done |
| 15 | Combo text (HUD) | "x2" to "x5" slams in from big to normal, fades on reset | Multiplier changes | DOScale (OutBack), DOTween.To (alpha) | Done |
| 16 | Speed up | "SPEED UP!" banner pops, lanes flash bright | Every 15 s | DOScale, Sequence on lane colours | Done |
| 17 | Shield / Magnet | Shield ring pops on and bursts when broken; magnet aura pulses, sparks fly to the orb | Power-up picked / used | DOScale, SetLoops (Yoyo), DOTween.To (position) | Done |
| 18 | Sound | Music loop + hop, spark (pitch rises with combo), hit, countdown, power-up, speed-up, game-over and click sounds | Every action | AudioSource (Settings volume / music toggle) | Done |

## 9. Playtest

(Filled in class on 17 December.)
- Tester:
- What confused them:
- What they liked:
- What I changed after the test:

## 10. AI Use

- **Claude, ChatGPT:** I only used Claude and ChatGPT for writing the README and getting help with setting up some systems.

## 11. Credits & Licences

| Asset | Source | Licence |
|---|---|---|
| DOTween (HOTween v2) by Demigiant | https://assetstore.unity.com/packages/tools/animation/dotween-hotween-v2-27676 | Free, Unity Asset Store EULA |
| Liberation Sans (via TextMesh Pro) | https://github.com/liberationfonts/liberation-fonts | SIL Open Font License 1.1 |
| UI sprites (`UI_*.png`) | Generated by my editor script | Own work |
| Music and sound effects (`MUS_*.wav`, `SFX_*.wav`) | Synthesised in code by `LeaplineAudioBuilder` | Own work |
| Moodboard reference screenshots (Figma) | Official Steam store screenshots of Geometry Dash, Super Hexagon, Thumper, Mini Metro, Neon White, Tetris Effect: Connected, Celeste, Hades | Used for reference only, © their owners |
