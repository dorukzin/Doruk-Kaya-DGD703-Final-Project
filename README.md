# RIFF RUSH

> A cozy music-shop puzzle game for phones: match notes across 50 levels, unlock ROKO's story and piano stage shows, and chase a high score on a guitar neck in ADVENTURE.

Name: Doruk Kaya · Student No: 240404040 · GitHub: [dorukzin](https://github.com/dorukzin)
Unity version: 6000.3.10f1
Figma board: [LEAPLINE - DGD703 UI Board](https://www.figma.com/design/GlZMuGucrP3caIBMkuZ2tu/LEAPLINE---DGD703-UI-Board) (made when the game was still called LEAPLINE)
Gameplay video: `Video/Doruk-Kaya-Gameplay.mp4`

---

## 1. Concept

RIFF RUSH (formerly LEAPLINE) is a portrait-mode mobile game with two modes, set in a warm, wooden music shop. ROKO, a rock-and-roll mascot, guides the player through everything.

- **REGULAR** is the main mode: 50 hand-made match-3 levels on a level map. You swap music notes to make rows of three or more, reach the level's goals within a limited number of moves, and earn up to 3 stars. Bigger matches create special items: a speaker, an amp or a golden pick.
- **ADVENTURE** is the endless high-score mode: a one-thumb runner on a guitar neck that never slows down. You leap between the strings, collect notes, and dodge broken strings. The further you get, the higher your score; your best score goes onto an online leaderboard.
- **STORY:** every 5 levels unlock a new chapter (10 in total) of ROKO's story. Each chapter ends with a **Stage Show**, a short piano rhythm game played to a well-known tune.

Notes are the currency. You earn them in every mode and spend them in the Shop on new orbs, new guitars and lives.

## 2. Core Mechanic

**REGULAR (match-3)**
- **Moves:** swap two neighbouring notes by dragging or tapping. A swap that makes no match is undone. Matched notes pop and the notes above fall down; new matches chain into combos.
- **Goals:** each level has 1–2 goals, such as "collect 12 red notes" or "clear 10 curtains", plus a move limit (20–30). Six note colours, with 3 to 6 of them used in a level.
- **Specials:**
  - 4 in a row makes a **Speaker** that clears its whole row or column.
  - An L or T shape, or a 2×2 square, makes an **Amp** that blasts the area around it.
  - 5 in a row makes a **Golden Pick** that clears every note of one colour. It picks a colour you still need for a goal; with no goal left, it picks a random colour on the board.
  - Tap a special to fire it. Swap two specials together for a bigger combo.
- **Obstacles:** curtains cover cells and take one (or two, for double curtains) nearby matches to remove. A curtain goal is never lower than the number of curtains on the board.
- **Win / lose:** reach every goal before your moves run out. Leftover moves turn into bonus points in the finale. A score bar gives 1–3 stars. Losing costs a life.
- **Lives:** up to 10, and one refills every 45 minutes. In the Shop you can refill them all (150 notes) or play with unlimited lives for a while (300 notes).
- **Teaching:** new mechanics are introduced on their first level: the pick on level 2, the speaker on level 3, the amp on level 7 and curtains on level 12. ROKO also gives a short tip the first time you make each special yourself.

**ADVENTURE (endless runner)**
- **The player:** leaps the orb left or right between the guitar strings while the neck scrolls and keeps speeding up ("SPEED UP!" every 15 s). The run never slows down: there is no timer and no slow motion, and speed gained from a streak is kept. Every landing plucks that string's note.
- **Notes:** one note comes on every row and collecting it is required: a missed note costs a life. Early notes come on or next to your string, so you can learn the controls in the first seconds.
- **Broken strings:** gaps in a string with curled, glowing ends. Landing in one costs a life; a "!" warns before one arrives.
- **More strings:** the run starts with 3 strings and gains one at 0:45, 2:00 and 3:30, up to six.
- **Score:** points come from distance: the further the orb travels, the higher the score. A streak word appears every 10 notes in a row.
- **Notes = money:** every collected note is added to your wallet, up to **500 notes a day** from ADVENTURE. After that a "DAILY NOTES FULL" banner appears and you keep running for the high score only. The result screen shows today's total (e.g. "TODAY 320 / 500").
- **Power-ups:** the **Shield** absorbs one hit; the **Magnet** pulls in notes from other strings for 7 seconds.
- **Lose when:** all 3 lives are gone. Your best score is saved and sent to the leaderboard.

**Shop:** 5 orbs (Sky 40, Frost 80, Ember 150, Nova 250, Prism 400), 5 guitars that restyle the menu and the run (Campfire 60, Sunburst 120, Cherry 200, Arctic 300, Latte 450; Midnight is free) and the life offers.

**Stage Show:** notes fall onto 5 piano keys and you press them in time. Hits are rated PERFECT or GOOD; too many misses stop the show. You earn 1–3 stars and notes.

## 3. Controls

| Key / Input | Action |
|---|---|
| Drag a note onto a neighbour / tap two neighbours (REGULAR) | Swap them |
| Tap a special (REGULAR) | Fire it |
| Swipe left / A / ← (ADVENTURE) | Leap one string left |
| Swipe right / D / → (ADVENTURE) | Leap one string right (a long swipe crosses two strings) |
| Tap a key / S D F J K (Stage Show) | Play that piano key |
| Swipe left / right or tap a tab (Main Menu) | Change page |
| Tap during a level finale | Speed it up |
| Pause button (top-right) / ESC / Android back | Pause |

## 4. UI Vision

- **Feel:** warm, cozy and juicy (on phones, buttons, switches and swaps also give a short vibration, which can be turned off in Settings), like a small music shop at night: wood, cream and honey colours instead of neon. Every action answers with a pop, a bounce or a musical note. Big wins get big words ("PERFECT!"), but the motion stays smooth and nothing flashes fast.
- **Inspirations:**
  - *Royal Match* / *Candy Crush Saga*: the level map, goal panel, move counter and special pieces of a modern match-3; I took the clear goal-and-moves HUD and the chunky glossy buttons.
  - *Guitar Hero*: a guitar neck scrolling toward the player; I took the fretboard as the track and the strings as lanes (ADVENTURE).
  - *Piano Tiles*: falling notes onto keys; I took it for the Stage Show.
  - *Super Hexagon*: a tiny corner HUD that leaves the centre free during play.
  - *Mini Metro*: flat, colour-coded information; every colour has one meaning.
  - *Hades*: pause and result screens as cards over a dimmed game.
- **How the UI helps the player:** the goal and moves always sit in the top panel, so you never lose track of what you need. **Honey/gold = notes, score and rewards**, **terracotta red = danger and lives**, **green = go / play**. ROKO teaches every mechanic, every menu tab and the first steps (first level → first ADVENTURE run → first Shop purchase → leaderboard) the first time they come up, so new players are never left guessing. Main buttons are large and low on the screen for one-thumb play, and every tab is one swipe away.

## 5. Style Guide

| | |
|---|---|
| **Font(s)** | Lilita One (titles, buttons and body), with Paytone One as a fallback for missing Turkish letters, via TextMesh Pro |
| **Colours** | `#1E0D08` Espresso (background) · `#45261E` Walnut (panels) · `#E9C98F` Cream (interactive, player) · `#F2C35A` Honey (notes, score, rewards) · `#D8674C` Terracotta (danger, lives) · `#FC977E` Coral (accents) · `#F6FEFD` Soft White (text). Note pieces: red, blue, green, yellow, purple, orange, each with its own icon. ADVENTURE notes use earthy cream, sage, honey, terracotta, rose clay and caramel |
| **Button style** | Painted, glossy rounded buttons, 9-sliced: green = primary (PLAY, NEXT), purple = secondary (REPLAY), dark = back / menu. Wooden ribbon titles and cream panels with a brown outline |
| **Reference resolution** | 1080 × 1920 (portrait), Scale With Screen Size, Match = 0 (width) |
| **Languages** | English and Turkish (`Resources/Strings.txt`) |

## 6. Project Structure

```
Assets/
  Scenes/    Splash, MainMenu, Puzzle (REGULAR), Game (ADVENTURE), StageShow
  Scripts/   Menu: MainMenuController, MenuPager, MenuNavBar, LevelMap, LevelNode, LevelPopup, ShopMenu, ShopCard,
             SettingsMenu, LeaderboardPage, FriendsPanel, StoryPage, MascotGuide (ROKO), MechanicIntro
             ADVENTURE: GameManager, GameHud, PlayerOrb, LaneField, GuitarString, GuitarNeck, BrokenString, SwipeInput
             Shared: AudioManager, AudioLibrary, PlayerData, Lives, LivesClock, Loc, LocText, OnlineService,
             ComboCallout, UIBurst, ButtonPunch, PanelAnimator, TitleBreathe, SplashLoader, StageShowController
    Puzzle/  Match3Board, Match3BoardResolve, Match3Shuffle, Match3Types (game logic, no Unity),
             PuzzleBoardView, PieceView, PuzzleHud, PuzzleGameController, PuzzleLevel, PuzzleCatalog,
             PuzzleProgress, StoryBook, StageShow
    Editor/  LeaplineSceneBuilder (+ Menu, Puzzle, Stage builders; Tools > LEAPLINE > Build All Scenes),
             LeaplineUiKit, LeaplineAudioBuilder, LeaplineGuitarArt, LeaplineTestTools, Tests/ (EditMode tests)
  Art/       Painted/ (UI_Piece_*, UI_Power_*, UI_Tile_*, UI_Nav_*, UI_Icon_*, UI_Bg_*, UI_Note_*),
             Mascot/ (UI_Mascot_*), Branding/ (UI_App_Icon, UI_Splash_*), Guitar/ (UI_Neck_*, UI_Body_*,
             UI_Guitar_*, UI_String_*, UI_Piano_*), UI/
  Fonts/     Lilita One, Paytone One (+ licences)
  Audio/     SFX/ (SFX_Spark, SFX_Hit, SFX_PianoNote, ...), Music/ (MUS_Guitar_Loop)
  Prefabs/   ButtonPrimary, ButtonSecondary, ButtonInfo, ButtonDanger, PopupPanel, SwitchRow (saved by the scene builder)
  Resources/ PuzzleLevels.txt (all 50 levels as text), Strings.txt (Turkish), AudioLibrary, SkinLibrary,
             GuitarLibrary, DOTweenSettings
  Plugins/   DOTween (Demigiant)
Video/       Doruk-Kaya-Gameplay.mp4
```

- Scenes in build order: 0 Splash · 1 MainMenu · 2 Game · 3 Puzzle · 4 StageShow
- Every scene is built from code (Tools > LEAPLINE > Build All Scenes), so the layout can be rebuilt at any time.
- Levels are plain text in `PuzzleLevels.txt` (moves, colours, goals, star scores, board shape) and are checked by tests.
- Naming: PascalCase, no spaces, no Turkish characters (e.g. `UI_Piece_Red.png`, `PuzzleGameController.cs`). Every script's file name matches its class name.
- Import settings: UI images are Sprite (2D and UI), PNG, mipmaps off; Max Size matches the image (a 256 px icon gets 256, never 2048); stretching buttons and panels use 9-slice borders. Guitar necks are Default textures on a RawImage (Wrap V = Repeat) so they can scroll.

## 7. Screen List

How the 6 required screens map to the game:

| Required screen | In RIFF RUSH |
|---|---|
| 1 Splash | Splash (#1) |
| 2 Main Menu (Play, Settings, Quit) | Main Menu (#2–7): PLAY on the Home and Adventure pages, the gear button opens Settings, QUIT is in the main-menu Settings window (and the Android back key quits from Home) |
| 3 Settings | Settings (#9) |
| 4 Game Play | Puzzle (#11) and ADVENTURE (#13) |
| 5 Pause | Pause (#15) |
| 6 Game Over / Win | Puzzle result: win / out of moves (#12), ADVENTURE Game Over (#14) |

| # | Screen | What's on it | Goes to | Status |
|---|---|---|---|---|
| 1 | Splash | RIFF RUSH artwork, loading bar | Main Menu | Done |
| 2 | Main Menu – Home | 50-level map on a guitar neck, current level, note wallet, lives, friends and settings buttons, bottom tab bar | Level popup, other tabs | Done |
| 3 | Level popup | Level number and title, goals, stars, PLAY | Puzzle | Done |
| 4 | Main Menu – Adventure | Best score, world rank, PLAY | Game | Done |
| 5 | Main Menu – Shop | Orbs, guitars, life refill / unlimited lives | — | Done |
| 6 | Main Menu – Leaderboard | Global and friends tables, your rank | Friends | Done |
| 7 | Main Menu – Story | 10 chapter cards (locked / open), story panel with ROKO, START SHOW | Stage Show | Done |
| 8 | Friends | Your name#tag, add friend, requests, friend list | Main Menu | Done |
| 9 | Settings | Music, sound effects and vibration switches, graphics quality, language (main menu also: cloud save account, QUIT), BACK | Main Menu / Pause | Done |
| 10 | ROKO guide | Talk box with ROKO's changing faces, tap to continue, tips during play | Any screen | Done |
| 11 | Puzzle (REGULAR) | Framed top panel: moves, level label, one box per goal symbol with the count still needed, star bar with 3 stars (no score text), board, pause | Pause, Result | Done |
| 12 | Puzzle result | "LEVEL n COMPLETE" / "OUT OF MOVES", happy or sad ROKO, score, reward, NEXT / REPLAY / MAIN MENU | Puzzle, Main Menu | Done |
| 13 | Game (ADVENTURE) | Distance score, notes, 3 hearts, power-up timer, pause, countdown, warnings | Pause, Game Over | Done |
| 14 | Game Over | Sad ROKO (happy on a new best), score, NEW BEST, best, today's notes "x / 500", notes earned, PLAY AGAIN, MAIN MENU | Game, Main Menu | Done |
| 15 | Pause | Resume, Settings, Main Menu | Game / Puzzle, Settings, Main Menu | Done |
| 16 | Stage Show | Piano with 5 keys, falling notes, PERFECT / GOOD, stars and result | Main Menu | Done |

Status: Planned / Wireframed / In Unity / Done

## 8. Juice List

| # | Where | Effect | Trigger | DOTween | Status |
|---|---|---|---|---|---|
| 1 | All buttons | Punch scale + hover grow, click sound | Click / pointer enter | DOPunchScale, DOScale | Done |
| 2 | Splash | Art fades in, bar fills and punches, screen fades out | Scene start | Sequence, DOTween.To, DOPunchScale | Done |
| 3 | Panels (settings, pause, results, popups) | Fade in and pop open; shrink faster on close | Open / close | PanelAnimator, DOScale (OutBack / InBack) | Done |
| 4 | Main menu pages | Pages slide and snap; tab icons pop | Swipe / tab tap | DOTween.To (position), DOPunchScale | Done |
| 5 | Level map | Map scrolls to the next level, its lock pops open, the marker bounces | Back from a won level | Sequence, DOScale, SetLoops (Yoyo) | Done |
| 6 | Match pop | Matched notes grow and shrink away; coloured particles and a ring burst from each cell | Match | Sequence, DOScale (InBack), DOFade | Done |
| 7 | Combo words | "GOOD! → GREAT! → EXCELLENT! → PERFECT! → AMAZING! → INCREDIBLE!" slam in tilted with a colour gradient, rays spin behind the big ones, the board shakes | Chain combos / big clears | ComboCallout: Sequence, DOScale, DOLocalRotate, DOShakeAnchorPos | Done |
| 8 | Specials | Speaker sends a sound wave down its line, Amp pushes out a ring, Golden Pick fires golden beams at its targets; the board shakes | Special fired | Sequence, DOScale, DOFade, DOShakeAnchorPos | Done |
| 9 | Falling notes | Notes fall with a small bounce when they land | After every match | DOAnchorPos (OutBounce) | Done |
| 10 | Puzzle HUD | Moves and goal counters punch, score counts up and bounces, stars pop when reached | Move / goal / score change | DOPunchScale, DOTween.To (int), DOFillAmount | Done |
| 11 | Level finale | Leftover moves turn into specials one by one with a soft rising melody, then they fire; tap to speed up | Level won | DOVirtual.DelayedCall, Sequence | Done |
| 12 | ROKO and tutorials | Talk box slides in, ROKO blinks and changes face; in hands-on tutorials the rest of the board dims and the cells to use glow | Tutorials / tips | Sequence, DOFade, SetLoops | Done |
| 13 | ADVENTURE orb | Squash and stretch on every leap, wobble at the edge, blink after a hit | Swipe / keys | DOTween.To, DOPunchScale | Done |
| 14 | Note collect (ADVENTURE) | Particle burst, string vibrates, note plays in the scale; streak word every 10 notes | Note collected | UIBurst, DOScale | Done |
| 15 | Hits and hearts | Guitar, strings and orb shake; a heart shakes and fades | Broken string / missed note | DOShakePosition, DOShakeScale, DOFade | Done |
| 16 | Countdown and new string | 3-2-1-GO with beeps; a new string is drawn in (no slow motion, the run never slows down) | Game start / 0:45, 2:00, 3:30 | Sequence, DOTween.To (reveal) | Done |
| 17 | Shield / Magnet | Shield ring pops and bursts when broken; magnet aura pulses and notes fly to the orb | Power-up | DOScale, SetLoops (Yoyo), DOTween.To | Done |
| 18 | Shop | Previews float; buying bursts and counts the wallet down; too few notes shakes the card and flashes the price | Card tap | DOTween.To, DOPunchScale, DOPunchPosition | Done |
| 19 | Results / Game Over | Panel pops, score and notes count up, stars land one by one, "NEW BEST!" pulses; ROKO pops in, then bounces (happy) or sways (sad) | Level / run ends | PanelAnimator, DOTween.To (int), DOScale (OutBack), DOLocalMoveY / DOLocalRotate + Yoyo | Done |
| 20 | Stage Show | Keys light up and press down, PERFECT / GOOD pops, notes burst on hit | Key press | DOScale, DOFade | Done |
| 21 | Sound | Every sound is synthesised in code: plucked guitar strings, piano notes and chords, combo notes that climb a pentatonic scale, a guitar music loop. Separate music and effects volumes; repeated sounds are throttled so nothing gets harsh | Every action | AudioSource pool | Done |

## 9. Playtest

(Filled in class on 17 December.)
- Tester: my teachers and classmates (in-class playtest)
- What confused them: the ADVENTURE mode, display problems in the Shop and the tutorial, and the goal panel next to the moves counter in REGULAR mode.
- What they liked: most of all, that the game has three different modes (REGULAR match-3, ADVENTURE and the Stage Show); they found all three very fun.
- What I changed after the test:
  - **ADVENTURE was completely redesigned:** no timer anymore; the score comes from distance, every collected note is money (up to 500 notes a day, then you keep running for the high score), and the run never slows down.
  - **Shop and tutorial:** fixed the display problems (icon backgrounds that were not fully removed, layout issues).
  - **REGULAR HUD:** the goal panel next to the moves counter was rebuilt: it sits in a frame, each symbol to collect has its own box with the count still needed, and only the star bar fills up (no score text).

## 10. AI Use

- **Claude, ChatGPT:** I received help from Claude and ChatGPT on how to set up certain in-game systems, and I used ChatGPT to generate visuals for the opening scene and the tutorial character.

## 11. Credits & Licences

| Asset | Source | Licence |
|---|---|---|
| DOTween (HOTween v2) by Demigiant | https://assetstore.unity.com/packages/tools/animation/dotween-hotween-v2-27676 | Free, Unity Asset Store EULA |
| Unity Gaming Services (Authentication, Leaderboards) | Unity packages | Unity Terms of Service |
| Lilita One by Juan Montoreano | https://fonts.google.com/specimen/Lilita+One | SIL Open Font License 1.1 (`Assets/Fonts/LilitaOneLicense.txt`) |
| Paytone One by Vernon Adams | https://fonts.google.com/specimen/Paytone+One | SIL Open Font License 1.1 (`Assets/Fonts/PaytoneOneLicense.txt`) |
| Painted art, ROKO mascot, splash and app icon (`Art/Painted`, `Art/Mascot`, `Art/Branding`) | Made with AI image generation, then cut and edited by me (see §10) | Own use |
| Shield and magnet icons (`UI_Power_Shield`, `UI_Power_Magnet`), guitar and string art, generated UI sprites | Drawn by my scripts (`LeaplineGuitarArt`, `LeaplineSceneBuilder`, Python/PIL) | Own work |
| Music and sound effects (`MUS_*.wav`, `SFX_*.wav`) | Synthesised in code by `LeaplineAudioBuilder` | Own work |
| Stage Show tunes (Hot Cross Buns, Mary Had a Little Lamb, Twinkle Twinkle Little Star, Ode to Joy, Frère Jacques, London Bridge, Row Row Row Your Boat, Jingle Bells) | Traditional melodies, re-entered as notes in `StageShow.cs` | Public domain |
| Moodboard reference screenshots (Figma) | Official store screenshots of Geometry Dash, Super Hexagon, Thumper, Mini Metro, Neon White, Tetris Effect: Connected, Celeste, Hades | Used for reference only, © their owners |
