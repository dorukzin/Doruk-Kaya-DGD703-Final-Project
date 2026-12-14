# LEAPLINE

> A one-thumb neon runner where you leap a glowing orb between lines of light, dodging laser gates and catching sparks.

Name: Doruk Kaya · Student No: 240404040 · GitHub: [dorukzin](https://github.com/dorukzin)
Unity version: 6000.3.10f1
Figma board: [LEAPLINE - DGD703 UI Board](https://www.figma.com/design/GlZMuGucrP3caIBMkuZ2tu/LEAPLINE---DGD703-UI-Board)

---

## 1. Concept

LEAPLINE is a short, portrait-mode arcade game for phones. A run starts on a single neon line: the orb drops onto it, a 3-2-1 countdown plays, and on GO the line splits into three lanes. The player swipes left or right to **leap** the orb to the next line, dodging pink laser gates and collecting yellow sparks. The run never ends on its own: the track keeps getting faster and gains a new lane at 0:45, 2:00 and 3:30 (up to six), and the goal is to beat your best score before you lose all your lives. Sparks are also the game's currency: they go into a wallet and unlock new orbs in the Shop.

## 2. Core Mechanic

- **The player:** leaps the orb left or right between the lanes while the track scrolls and keeps speeding up with no limit (a "SPEED UP!" alert every 15 seconds).
- **More lanes:** the run starts with 3 lanes; a 4th lane is added at 0:45, a 5th at 2:00 and a 6th at 3:30. Before each new lane the track goes quiet for a moment, then a "NEW LANE!" alert plays with a short slow motion. With 4 or more lanes every row leaves at least two lanes free, and a free lane is always within reach.
- **Laser gates:** obstacles are laser gates that fill one lane. A blinking pink "!" at the top of the lane warns before a gate scrolls in.
- **Score:** each spark is worth 1 point times the combo multiplier. Every 5 sparks in a row raise the multiplier (up to x5); missing a spark or hitting a barrier resets it.
- **Sparks and Shop:** the sparks collected in a run are added to a saved wallet at Game Over. In the Shop they unlock 5 new orbs with different colours and shapes (Sky 40, Frost 80, Ember 150, Nova 250, Prism 400). The equipped orb is shown on the Main Menu and in the game.
- **Power-ups:** **Shield (S)** absorbs one hit. **Magnet (M)** pulls in sparks from the other lanes for 7 seconds.
- **Goal:** endless mode, so there is no win screen. Beat your best score, which is saved and shown on the Main Menu.
- **Lose when:** lives reach 0 (the player starts with 3 lives; hitting a barrier costs 1 life).

## 3. Controls

| Key / Input | Action |
|---|---|
| Swipe left / A / ← | Leap one lane left |
| Swipe right / D / → | Leap one lane right (a long swipe crosses two lanes) |
| Pause button (top-right) / ESC | Pause |
| Tap the orb or PLAY (Main Menu) | Start a run |

## 4. UI Vision

- **Feel:** neon, snappy and bouncy. A dark night background with glowing mint UI, where every press answers with a punch, a pop or a glow.
- **Inspirations:**
  - *Geometry Dash*: big, chunky buttons and a high-energy menu; I took the punchy button feedback.
  - *Super Hexagon*: a one-input arcade game on a dark screen; I took the tiny corner HUD that leaves the center free.
  - *Thumper*: a glowing track of light rushing forward; I took the "lines of light" look for the lanes.
  - *Mini Metro*: flat, colour-coded information; I took the idea that every colour has a single meaning.
  - *Neon White* and *Tetris Effect: Connected*: neon accents on a deep navy UI; I took the mint/pink glow palette and the bold uppercase type.
  - *Celeste*: juicy but readable menus; I took the clear focus/hover states.
  - *Hades*: pause and result screens as cards over a dimmed game; I took that layout for Pause and Game Over.
- **How the UI helps the player:** every colour means one thing: **mint = you / interactive**, **yellow = sparks / score**, **pink = danger / lives**. The score sits at the top centre with the timer under it, the spark counter and lives sit top-left, and the pause button sits top-right, so the thumb zone at the bottom stays free for playing. Main buttons are large (140 px tall) and placed at the bottom, so the whole game works with one thumb. Shop orbs never use pink or yellow, so the player never looks like a danger or a spark.

## 5. Style Guide

| | |
|---|---|
| **Font(s)** | Liberation Sans Bold (titles, buttons), Liberation Sans Regular (body), via TextMesh Pro |
| **Colours** | `#0B0D1F` Night (background) · `#1C2147` Panel (panels, secondary buttons) · `#2EF2D0` Neon Mint (primary buttons, title, player) · `#FFD23F` Spark Yellow (score, collectibles) · `#FF4F9A` Neon Pink (danger, lives) · `#F5F7FF` Soft White (text) · Shop orbs: `#4FB3FF` Sky, `#BFF6FF` Frost, `#FF8A3D` Ember, `#9B7BFF` Violet (Nova), rainbow (Prism) |
| **Button style** | Rounded (40 px radius), 9-sliced (`UI_Button_Rounded.png`, 48 px borders, Image Type → Sliced). Primary = solid mint with dark text; secondary = dark panel with a 3 px mint outline and white text |
| **Reference resolution** | 1080 × 1920 (portrait), Scale With Screen Size, Match = 0 (width) |

## 6. Project Structure

```
Assets/
  Scenes/    Splash, MainMenu, Game
  Scripts/   ButtonPunch, TitleBreathe, PanelAnimator, MainMenuController, SettingsMenu, SplashLoader, ShopMenu, ShopCard,
             GameManager, GameHud, PlayerOrb, LaneField, LaserBeam, SwipeInput, UIBurst, AudioManager, AudioLibrary,
             PlayerData (best score, wallet, owned orbs), SkinLibrary, SkinView
    Editor/  LeaplineSceneBuilder (Tools > LEAPLINE > Build All Scenes), LeaplineAudioBuilder
  Art/UI/    UI_Background_Gradient, UI_Button_Rounded, UI_Panel_Rounded, UI_Bar_Fill, UI_Glow_Soft, UI_Circle,
             UI_Heart, UI_Ring, UI_Shape_Diamond, UI_Shape_Square, UI_Shape_Hex, UI_Shape_Star
  Fonts/
  Prefabs/
  Audio/     SFX/ (SFX_Hop, SFX_Spark, SFX_Hit, ...), Music/ (MUS_Neon_Loop)
  Resources/ AudioLibrary (list of all sounds, loaded by AudioManager), SkinLibrary (Shop orbs), DOTweenSettings
  Plugins/   DOTween (Demigiant), left where it installs itself
```

- Scenes in build order: 0 Splash · 1 MainMenu · 2 Game
- Naming: PascalCase, no spaces, no Turkish characters (e.g. `UI_Button_Rounded.png`, `MainMenuController.cs`). Every script's file name matches its class name.
- Import settings: all UI images are Sprite (2D and UI), PNG, mipmaps off, Max Size 32–512 depending on use; stretching buttons and panels use 9-slice borders.

## 7. Screen List

| # | Screen | What's on it | Goes to | Status |
|---|---|---|---|---|
| 1 | Splash | LEAPLINE logo, tagline, loading bar | Main Menu (auto, after fade-out) | Done |
| 2 | Main Menu | Title, tagline, best score, spark wallet, glowing orb ("TAP THE ORB TO PLAY"), Play, Shop, Settings, Quit, version | Game, Shop, Settings | In Unity |
| 3 | Shop | Spark wallet, 6 orb cards (preview, name, price / SELECT / EQUIPPED), Back | Main Menu | In Unity |
| 4 | Settings | Volume slider, music toggle, quality dropdown (Low / High), Back | Main Menu / Pause | Done |
| 5 | Game HUD | Score, timer, spark counter, 3 hearts, combo multiplier, magnet timer, Pause button; 3-2-1 countdown with a swipe hint, "!" laser warnings, "NEW LANE!" alert | Pause, Game Over | In Unity |
| 6 | Pause | Resume, Settings, Main Menu | Game, Settings, Main Menu | In Unity |
| 7 | Game Over | "Game Over", score, "NEW BEST!" on a record, best score, time, sparks earned and wallet total, Restart, Main Menu | Game, Main Menu | In Unity |

Status: Planned / Wireframed / In Unity / Done

## 8. Juice List

| # | Where | Effect | Trigger | DOTween | Status |
|---|---|---|---|---|---|
| 1 | All menu buttons | Punch scale + hover grow | Click / pointer enter | DOPunchScale, DOScale | Done |
| 2 | Main Menu title | Breathing | Always (loop) | DOScale + SetLoops(-1, Yoyo) | Done |
| 3 | Main Menu buttons | Staggered pop-in | Scene start | DOScale + SetEase(OutBack) + SetDelay | Done |
| 4 | Settings panel | Fades in and pops open (0.3 s); fades out and shrinks faster on close (0.15 s) | Open / Back | DOTween.To (CanvasGroup alpha), DOScale (OutBack / InBack) | Done |
| 5 | Splash | Logo scales up and fades in, bar fills, logo and bar punch when full, screen fades out | Scene start | Sequence, DOTween.To (alpha, fillAmount), DOScale, DOPunchScale | Done |
| 6 | Main Menu orb | Floats on the middle lane, glow pulses, "TAP THE ORB TO PLAY" pulses | Always (loop) | DOTween.To + SetLoops(-1, Yoyo) | Done |
| 7 | Score and spark counter (HUD) | Score pops; spark counter pops with a gold flash | Spark collected | DOPunchScale, DOTween.To (color) | Done |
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
| 18 | Sound | Music loop + hop, spark (pitch rises with combo), hit, countdown, power-up, speed-up, new lane, landing, buy, "not enough", game-over and click sounds | Every action | AudioSource (Settings volume / music toggle) | Done |
| 19 | Menu to Game | Buttons drop away, title flies up, side lanes merge into the middle one, the orb hops and drops onto the single line with a squash and a burst | Tap the orb / PLAY | Sequence, DOTween.To (position, alpha, offsetMax), DOPunchScale | Done |
| 20 | Game start | HUD fades in, track speeds up, on Restart the orb drops in; on GO the single line splits into 3 lanes | Scene start / GO | DOTween.To (position, alpha, speed), SetEase(OutBack) | Done |
| 21 | New lane | Track goes quiet, "NEW LANE!" banner, slow motion, the new line draws in from the top, the other lines slide apart, lanes flash | 0:45, 2:00, 3:30 | Sequence, DOTween.To (time factor, x, spacing, fillAmount) | Done |
| 22 | Laser gate | Beam core and glow flicker; a blinking "!" warns before the gate arrives | Always / gate spawns | Perlin-noise flicker in Update, DOScale + SetLoops(-1, Yoyo) | Done |
| 23 | Shop | Orb previews float; buying bursts and pops the orb and counts the wallet down; equipping pops the orb; too few sparks shakes the card, flashes its price and shakes the wallet pink | Card tap | DOTween.To (position, int, color), DOPunchScale, DOPunchPosition | Done |
| 24 | Game Over sparks | "+N  TOTAL M" line counts up | Game ends | DOTween.To (int) | Done |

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
