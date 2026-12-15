# LEAPLINE

> A one-thumb runner on a guitar neck: leap a glowing orb between the strings, dodge broken strings and catch sparks.

Name: Doruk Kaya · Student No: 240404040 · GitHub: [dorukzin](https://github.com/dorukzin)
Unity version: 6000.3.10f1
Figma board: [LEAPLINE - DGD703 UI Board](https://www.figma.com/design/GlZMuGucrP3caIBMkuZ2tu/LEAPLINE---DGD703-UI-Board)

---

## 1. Concept

LEAPLINE is a short, portrait-mode arcade game for phones. The track is the neck of a guitar and the lanes are its strings. A run starts on a single string: the orb drops onto it and the string rings, a 3-2-1 countdown plays, and on GO the string splits into three (A, D, G). The player swipes left or right to **leap** the orb to the next string, and every landing plucks that string's note. Broken strings are the obstacles; yellow sparks are the pickups. The run never ends on its own: the neck keeps scrolling faster and gains a new string at 0:45, 2:00 and 3:30 until all six are there, and the goal is to beat your best score before you lose all your lives. Sparks are also the game's currency: they go into a wallet and unlock new orbs and new guitars in the Shop.

## 2. Core Mechanic

- **The player:** leaps the orb left or right between the strings while the guitar neck scrolls and keeps speeding up with no limit (a "SPEED UP!" alert every 15 seconds). Each string plays its own note when the orb lands on it (E A D G B E, from thick to thin).
- **More strings:** the run starts with 3 strings; the B string is added at 0:45, the low E at 2:00 and the high E at 3:30, so a long run ends up on a full six-string guitar. Before each new string the track goes quiet for a moment, then a "NEW STRING!" alert plays with a short slow motion. With 4 or more strings every row leaves at least two strings free, and a free string is always within reach.
- **Broken strings:** the obstacle is a piece of string that has snapped: there is a gap in the string with two curled ends glowing pink. Landing in the gap costs a life. A pink "!" at the top of the string warns before a break scrolls in.
- **Score:** each spark is worth 1 point times the combo multiplier. Every 5 sparks in a row raise the multiplier (up to x5); missing a spark or hitting a barrier resets it.
- **Sparks and Shop:** the sparks collected in a run are added to a saved wallet at Game Over. The Shop has two tabs. **Orbs:** 5 new orbs with different colours and shapes (Sky 40, Frost 80, Ember 150, Nova 250, Prism 400). **Guitars:** 5 new guitars that change the background of the menu and the game: neck wood, fret markers, body and string colours (Campfire 60, Sunburst 120, Cherry 200, Arctic 300, Aurora 450; Midnight is free). The equipped orb and guitar are shown on the Main Menu and in the game.
- **Power-ups:** **Shield (S)** absorbs one hit. **Magnet (M)** pulls in sparks from the other lanes for 7 seconds.
- **Goal:** endless mode, so there is no win screen. Beat your best score, which is saved and shown on the Main Menu.
- **Lose when:** lives reach 0 (the player starts with 3 lives; hitting a barrier costs 1 life).

## 3. Controls

| Key / Input | Action |
|---|---|
| Swipe left / A / ← | Leap one string left |
| Swipe right / D / → | Leap one string right (a long swipe crosses two strings) |
| Pause button (top-right) / ESC | Pause |
| Tap the orb or PLAY (Main Menu) | Start a run |

## 4. UI Vision

- **Feel:** snappy, bouncy and musical, but calm on the eyes. A dark guitar under a night sky with soft mint UI; every press answers with a punch, a pop or a plucked note. Glows are kept soft and nothing flickers fast.
- **Inspirations:**
  - *Geometry Dash*: big, chunky buttons and a high-energy menu; I took the punchy button feedback.
  - *Super Hexagon*: a one-input arcade game on a dark screen; I took the tiny corner HUD that leaves the center free.
  - *Thumper*: a track rushing toward the player; I took the feeling of speed coming from the track itself (here the frets passing by).
  - *Guitar Hero*: a guitar neck scrolling toward the player; I took the idea of the fretboard as the track and the strings as lanes.
  - *Mini Metro*: flat, colour-coded information; I took the idea that every colour has a single meaning.
  - *Neon White* and *Tetris Effect: Connected*: neon accents on a deep navy UI; I took the mint/pink glow palette and the bold uppercase type.
  - *Celeste*: juicy but readable menus; I took the clear focus/hover states.
  - *Hades*: pause and result screens as cards over a dimmed game; I took that layout for Pause and Game Over.
- **How the UI helps the player:** every colour means one thing: **mint = you / interactive**, **yellow = sparks / score**, **pink = danger / lives**. The score sits at the top centre with the timer under it, the spark counter and lives sit top-left, and the pause button sits top-right, so the thumb zone at the bottom stays free for playing. Main buttons are large (140 px tall) and placed at the bottom, so the whole game works with one thumb. Shop orbs never use pink or yellow, so the player never looks like a danger or a spark. Every guitar is kept dark and a soft shade sits behind the title and the HUD, so text stays readable on any guitar.

## 5. Style Guide

| | |
|---|---|
| **Font(s)** | Liberation Sans Bold (titles, buttons), Liberation Sans Regular (body), via TextMesh Pro |
| **Colours** | `#0B0D1F` Night (background) · `#1C2147` Panel (panels, secondary buttons) · `#2EF2D0` Neon Mint (primary buttons, title, player) · `#FFD23F` Spark Yellow (score, collectibles) · `#FF4F9A` Neon Pink (danger, lives) · `#F5F7FF` Soft White (text) · Shop orbs: `#4FB3FF` Sky, `#BFF6FF` Frost, `#FF8A3D` Ember, `#9B7BFF` Violet (Nova), rainbow (Prism) · Guitars: Midnight (ebony neck, navy body, mint markers), Campfire (rosewood, spruce acoustic), Sunburst (acoustic sunburst), Cherry (red electric), Arctic (maple neck, white body), Aurora (ebony, gold frets, violet body) |
| **Button style** | Rounded (40 px radius), 9-sliced (`UI_Button_Rounded.png`, 48 px borders, Image Type → Sliced). Primary = solid mint with dark text; secondary = dark panel with a 3 px mint outline and white text |
| **Reference resolution** | 1080 × 1920 (portrait), Scale With Screen Size, Match = 0 (width) |

## 6. Project Structure

```
Assets/
  Scenes/    Splash, MainMenu, Game
  Scripts/   ButtonPunch, TitleBreathe, PanelAnimator, MainMenuController, SettingsMenu, SplashLoader, ShopMenu, ShopCard,
             GameManager, GameHud, PlayerOrb, LaneField (the strings), GuitarString (one vibrating string), GuitarNeck
             (scrolling neck + body), BrokenString, SwipeInput, UIBurst, AudioManager, AudioLibrary,
             PlayerData (best score, wallet, owned orbs and guitars), SkinLibrary, SkinView, GuitarLibrary
    Editor/  LeaplineSceneBuilder (Tools > LEAPLINE > Build All Scenes), LeaplineAudioBuilder, LeaplineGuitarArt
  Art/UI/    UI_Background_Gradient, UI_Button_Rounded, UI_Panel_Rounded, UI_Bar_Fill, UI_Glow_Soft, UI_Circle,
             UI_Heart, UI_Ring, UI_Shape_Diamond, UI_Shape_Square, UI_Shape_Hex, UI_Shape_Star
  Art/Guitar/ UI_String_Wound, UI_String_Plain, UI_String_BrokenEnd, UI_Shade_Top, and per guitar
             UI_Neck_<Name>, UI_Body_<Name>, UI_Guitar_<Name> (Shop preview)
  Fonts/
  Prefabs/
  Audio/     SFX/ (SFX_Hop, SFX_Spark, SFX_Hit, ...), Music/ (MUS_Guitar_Loop)
  Resources/ AudioLibrary (list of all sounds, loaded by AudioManager), SkinLibrary (Shop orbs),
             GuitarLibrary (Shop guitars), DOTweenSettings
  Plugins/   DOTween (Demigiant), left where it installs itself
```

- Scenes in build order: 0 Splash · 1 MainMenu · 2 Game
- Naming: PascalCase, no spaces, no Turkish characters (e.g. `UI_Button_Rounded.png`, `MainMenuController.cs`). Every script's file name matches its class name.
- Import settings: all UI images are Sprite (2D and UI), PNG, mipmaps off, Max Size 32–1024 depending on use; stretching buttons and panels use 9-slice borders. The guitar necks are Default textures shown with a RawImage (mipmaps on, Wrap V = Repeat) so they can scroll; the two string textures also repeat vertically.

## 7. Screen List

| # | Screen | What's on it | Goes to | Status |
|---|---|---|---|---|
| 1 | Splash | LEAPLINE logo, tagline, loading bar | Main Menu (auto, after fade-out) | Done |
| 2 | Main Menu | Title, tagline, best score, spark wallet, glowing orb ("TAP THE ORB TO PLAY"), Play, Shop, Settings, Quit, version | Game, Shop, Settings | In Unity |
| 3 | Shop | Spark wallet, ORBS / GUITARS tabs, 6 orb cards and 6 guitar cards (preview, name, price / SELECT / EQUIPPED), Back | Main Menu | In Unity |
| 4 | Settings | Volume slider, music toggle, quality dropdown (Low / High), Back | Main Menu / Pause | Done |
| 5 | Game HUD | Score, timer, spark counter, 3 hearts, combo multiplier, magnet timer, Pause button; 3-2-1 countdown with a swipe hint, "!" broken-string warnings, "NEW STRING!" alert | Pause, Game Over | In Unity |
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
| 10 | Player orb | Squash and stretch on every hop, wobble at the edge, slow blink after a hit | Swipe / A-D / arrow keys | DOTween.To (OutQuad), DOPunchScale, SetLoops (Yoyo) | Done |
| 11 | Broken string hit | The guitar, strings and orb shake together, the broken ends jump, the string snaps hard | Broken string hit | DOShakePosition, DOPunchScale | Done |
| 12 | Pause panel | Fades in and pops; game time stops | Pause button / Esc | PanelAnimator, SetUpdate(true) | Done |
| 13 | Countdown | 3-2-1-GO! numbers shrink in with a beep, swipe hint fades out | Game start | Sequence, DOScale (OutBack), DOTween.To (alpha) | Done |
| 14 | Sparks, hits, power-ups | Particle burst of small squares flying out, spinning and shrinking | Spark / hit / power-up | Sequence, DOTween.To (position), DOScale, DORotate | Done |
| 15 | Combo text (HUD) | "x2" to "x5" slams in from big to normal, fades on reset | Multiplier changes | DOScale (OutBack), DOTween.To (alpha) | Done |
| 16 | Speed up | "SPEED UP!" banner pops, all strings are strummed one after another | Every 15 s | DOScale, DOVirtual.DelayedCall | Done |
| 17 | Shield / Magnet | Shield ring pops on and bursts when broken; magnet aura pulses, sparks fly to the orb | Power-up picked / used | DOScale, SetLoops (Yoyo), DOTween.To (position) | Done |
| 18 | Sound | Guitar sounds made in code (plucked-string synthesis): every string plays its own note on landing, sparks ring a harmonic that climbs the scale with the combo, chords for GO and Game Over, a string snap for a hit, plus a fingerpicked guitar music loop; all in A minor so everything fits together | Every action | AudioSource pool (Settings volume / music toggle) | Done |
| 19 | Menu to Game | Buttons drop away, title flies up, the side strings merge into the middle one, the orb hops and drops onto it, the string rings | Tap the orb / PLAY | Sequence, DOTween.To (position, alpha), DOPunchScale | Done |
| 20 | Game start | HUD fades in, the neck speeds up, on Restart the orb drops in; on GO the single string splits into 3 and they are strummed | Scene start / GO | DOTween.To (position, alpha, speed), SetEase(OutBack) | Done |
| 21 | New string | Track goes quiet, "NEW STRING!" banner, slow motion, the new string draws in from the top and is plucked, the other strings slide apart | 0:45, 2:00, 3:30 | Sequence, DOTween.To (time factor, x, reveal, colour) | Done |
| 22 | Broken string | The curled ends sway slowly and their tips glow with a slow pulse; a "!" pulses calmly before the break arrives | Always / break spawns | Update (sine), DOScale + SetLoops(-1, Yoyo) | Done |
| 23 | Shop | Previews float; buying bursts and pops the item and counts the wallet down; equipping pops it; too few sparks shakes the card, flashes its price and shakes the wallet pink; tabs pop their cards in | Card / tab tap | DOTween.To (position, int, color), DOPunchScale, DOPunchPosition, DOScale | Done |
| 24 | Game Over sparks | "+N  TOTAL M" line counts up | Game ends | DOTween.To (int) | Done |
| 25 | Strings | A string vibrates (a standing wave that fades out) when the orb lands on it, picks a spark on it, or bumps the edge | Landing / spark / edge | Mesh wave in GuitarString, DOVirtual.DelayedCall for strums | Done |
| 26 | Guitar neck | The frets scroll down at the track speed, so speed-ups are felt; in the menu it drifts slowly | Always | uvRect scroll in GuitarNeck | Done |
| 27 | Shop guitars | Equipping a guitar swaps the menu background at once and strums the strings in the new colours | Guitar card tap | GuitarNeck.Apply, LaneField.Strum | Done |

## 9. Playtest

(Filled in class on 17 December.)
- Tester:
- What confused them:
- What they liked:
- What I changed after the test:

## 10. AI Use

- **Claude, ChatGPT:** I received help from Claude and ChatGPT on how to set up certain in-game systems, and I used ChatGPT to generate visuals for the opening scene and the tutorial character.

## 11. Credits & Licences

| Asset | Source | Licence |
|---|---|---|
| DOTween (HOTween v2) by Demigiant | https://assetstore.unity.com/packages/tools/animation/dotween-hotween-v2-27676 | Free, Unity Asset Store EULA |
| Liberation Sans (via TextMesh Pro) | https://github.com/liberationfonts/liberation-fonts | SIL Open Font License 1.1 |
| UI sprites and guitar art (`UI_*.png`) | Generated by my editor scripts (`LeaplineSceneBuilder`, `LeaplineGuitarArt`) | Own work |
| Music and sound effects (`MUS_*.wav`, `SFX_*.wav`) | Synthesised in code by `LeaplineAudioBuilder` | Own work |
| Moodboard reference screenshots (Figma) | Official Steam store screenshots of Geometry Dash, Super Hexagon, Thumper, Mini Metro, Neon White, Tetris Effect: Connected, Celeste, Hades | Used for reference only, © their owners |
