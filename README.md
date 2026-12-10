# LEAPLINE

> A one-thumb neon runner where you leap a glowing orb between three light lines, dodging barriers and catching sparks.

Name: Doruk Kaya · Student No: 240404040 · GitHub: [dorukzin](https://github.com/dorukzin)
Unity version: 6000.3.10f1
Figma board: [LEAPLINE - DGD703 UI Board](https://www.figma.com/design/GlZMuGucrP3caIBMkuZ2tu/LEAPLINE---DGD703-UI-Board)

---

## 1. Concept

LEAPLINE is a short, portrait-mode arcade game for phones. A glowing orb rushes up a track made of three neon lines. The player taps the left or right half of the screen to **leap** the orb to the next line, dodging pink barriers and collecting yellow sparks. A run lasts about a minute: the goal is to catch 30 sparks before losing all your lives.

## 2. Core Mechanic

- **The player:** leaps the orb left or right between three lanes while the track scrolls upward and speeds up over time.
- **Win when:** 30 sparks are collected.
- **Lose when:** lives reach 0 (the player starts with 3 lives; hitting a barrier costs 1 life).

## 3. Controls

| Key / Input | Action |
|---|---|
| Tap left half of screen / A / ← | Leap one lane left |
| Tap right half of screen / D / → | Leap one lane right |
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
  Scripts/   ButtonPunch, TitleBreathe, MainMenuController, SettingsMenu, SplashLoader
    Editor/  LeaplineSceneBuilder (Tools > LEAPLINE > Build Splash + Main Menu)
  Art/UI/    UI_Background_Gradient, UI_Button_Rounded, UI_Panel_Rounded, UI_Bar_Fill, UI_Glow_Soft, UI_Circle
  Fonts/
  Prefabs/
  Audio/
  Plugins/   DOTween (Demigiant), left where it installs itself
```

- Scenes in build order: 0 Splash · 1 MainMenu · 2 Game
- Naming: PascalCase, no spaces, no Turkish characters (e.g. `UI_Button_Rounded.png`, `MainMenuController.cs`). Every script's file name matches its class name.
- Import settings: all UI images are Sprite (2D and UI), PNG, mipmaps off, Max Size 32–512 depending on use; stretching buttons and panels use 9-slice borders.

## 7. Screen List

| # | Screen | What's on it | Goes to | Status |
|---|---|---|---|---|
| 1 | Splash | LEAPLINE logo, tagline, loading bar | Main Menu (auto) | In Unity |
| 2 | Main Menu | Title, tagline, Play, Settings, Quit, version | Game, Settings | In Unity |
| 3 | Settings | Volume slider, music toggle, quality dropdown, Back | Main Menu / Pause | In Unity |
| 4 | Game HUD | Spark counter (x/30), timer, 3 heart icons, Pause button | Pause, Game Over / Win | Wireframed |
| 5 | Pause | Resume, Settings, Main Menu | Game, Settings, Main Menu | Wireframed |
| 6 | Game Over / Win | "You Win!" or "Game Over", sparks collected, best score, Restart, Main Menu | Game, Main Menu | Wireframed |

Status: Planned / Wireframed / In Unity / Done

## 8. Juice List

| # | Where | Effect | Trigger | DOTween | Status |
|---|---|---|---|---|---|
| 1 | All menu buttons | Punch scale + hover grow | Click / pointer enter | DOPunchScale, DOScale | Done |
| 2 | Main Menu title | Breathing | Always (loop) | DOScale + SetLoops(-1, Yoyo) | Done |
| 3 | Main Menu buttons | Staggered pop-in | Scene start | DOScale + SetEase(OutBack) + SetDelay | Done |
| 4 | Settings window | Scale in / scale out | Open / Back | DOScale (OutBack / InBack) | Done |
| 5 | Splash | Logo pops in, bar fills, logo punches | Scene start | Sequence, DOTween.To (fillAmount), DOPunchScale | Done |
| 6 | Main Menu orb | Hops between the three neon lanes with a squash, glow pulses | Always (loop) | Sequence + SetLoops(-1), DOTween.To (OutBack), DOPunchScale | Done |
| 7 | Spark counter (HUD) | Pop + yellow flash | Spark collected | DOPunchScale, DOColor | Planned |
| 8 | Hearts (HUD) | Shake + fade out | Life lost | DOShakeScale, DOFade | Planned |
| 9 | Game Over / Win panel | Scale in + fade | Game ends | DOScale, DOFade | Planned |

## 9. Playtest

(Filled in class on 17 December.)
- Tester:
- What confused them:
- What they liked:
- What I changed after the test:

## 10. AI Use

- **Claude (Claude Code, Anthropic):** brainstorming the game concept, drafting this README, writing the DOTween juice scripts (`ButtonPunch`, `TitleBreathe`, `OrbHop`, `SplashLoader`, `MainMenuController`, `SettingsMenu`) and the editor script that builds the Splash and Main Menu scenes, and building the Figma board (layout, wireframes and screen flow) through Figma's plugin API. I reviewed and tested everything in Unity.

## 11. Credits & Licences

| Asset | Source | Licence |
|---|---|---|
| DOTween (HOTween v2) by Demigiant | https://assetstore.unity.com/packages/tools/animation/dotween-hotween-v2-27676 | Free, Unity Asset Store EULA |
| Liberation Sans (via TextMesh Pro) | https://github.com/liberationfonts/liberation-fonts | SIL Open Font License 1.1 |
| UI sprites (`UI_*.png`) | Generated by my editor script | Own work |
| Moodboard reference screenshots (Figma) | Official Steam store screenshots of Geometry Dash, Super Hexagon, Thumper, Mini Metro, Neon White, Tetris Effect: Connected, Celeste, Hades | Used for reference only, © their owners |
