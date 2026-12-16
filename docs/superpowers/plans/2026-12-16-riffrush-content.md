# RIFF RUSH İçerik (Engeller, Özel Güçler, 10.000 Bölüm) – Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Eşleştirme tahtasına 8 engel ve 3 özel güç eklemek, 51–10.000 arası bölümleri otomatik üretmek, her yeni öğe için tutorial ve sayfalı harita yapmak.

**Architecture:** Kurallar saf C#'ta kalır (`Match3Board` partial'ları, yeni `PuzzleGenerator`), NUnit ile çevrimdışı test edilir. Görünüm (`PuzzleBoardView` partial'ları) yeni `ResolveStep` alanlarını canlandırır. Görseller kodla çizilir (`LeaplineUiKitPuzzle`), varsa Painted resimlerle değiştirilir.

**Tech Stack:** Unity 6000.3, C#, uGUI, DOTween, NUnit (çevrimdışı koşturucu `scratchpad/ut/ut.sh`).

**Spec:** `docs/superpowers/specs/2026-12-16-riffrush-content-economy-design.md` (Parça 1, §4 ve §6.1)

## Global Constraints

- Kodda ve dosya adlarında Türkçe karakter yok; PascalCase. Yorumlar Türkçe ve ASCII (mevcut stil).
- Arayüz metni İngilizce anahtar olarak yazılır ve `Resources/Strings.txt` dosyasına `ANAHTAR = TÜRKÇE` satırı eklenir (CRLF).
- Saf mantık dosyaları `UnityEngine`'e bağlanmaz (`Match3*`, `PuzzleLevel` hariç Loc, `PuzzleGenerator`).
- Yeni saf dosyalar `ut.sh` dosya listesine eklenir.
- Commit/push yok (repo git değil, kullanıcı kendisi pushlar). "Commit" adımları yerine: `cc.sh` → `exit 0` ve `ut.sh` → tüm testler geçer.
- Elle yazılmış 1–50 bölümleri davranış olarak değişmez (mevcut 81 test yeşil kalır, sayım testleri hariç; bkz. Task 5).
- Açılış bölümleri: kutu 60, buz 80, zincir+Süper Pena 100, havai fişek 120, duman 140, kasa 160, davul 200, kablo 250, bant 300, teleport 350.

## Review Focus

1. Çok hücreli kasa: aynı hamlede iki hücresine patlama + eşleşme gelse bile 1 kat kaybetmeli; kasa yok olunca hücreleri oynanabilir boş hücre olur ve yukarıdan taş dolmalı.
2. Zincirli taş eşleşmeye girince taş **yerinde kalmalı**, zincir kopmalı; aynı hamlede ikinci vuruşta taş temizlenebilir (zincir olmadan).
3. Üretilen bölümler: her numara için tahtada en az bir olası hamle; hedefler tahtada gerçekten var olan engellere/renklere bağlı (ör. buz hedefi ≤ buz hücre sayısı).
4. Bant/teleport sonrası oluşan eşleşmeler çözülmeli ve hamle sonrası "olası hamle yok" karıştırması bozulmamalı.
5. Harita sayfası değişince işaretçi (top) ve kilit durumu doğru bölümde olmalı; 51+ bölüm açılışında `PuzzleCatalog.Get(n)` her çağrıda aynı bölümü vermeli (önbellek).

---

### Task 1: Tahta katmanları – buz, zincir, bloklar (kutu, kasa, davul)

**Files:**
- Create: `Assets/Scripts/Puzzle/Match3Obstacles.cs` (partial `Match3Board`: katman verisi + vuruş kuralları)
- Modify: `Match3Types.cs`, `Match3Board.cs`, `Match3BoardResolve.cs`, `PuzzleProgress.cs`, `PuzzleLevel.cs` (yalnızca `GoalType` ve `GoalText`)
- Test: `Assets/Scripts/Editor/Tests/Match3ObstacleTests.cs`

**Interfaces – Produces:**
- `enum BlockType { Box, Crate, Drum }`
- `class Block { public int Id; public BlockType Type; public int Hp; public List<GridPos> Cells; }`
- `Match3Board`: `int IceAt(GridPos)`, `bool ChainAt(GridPos)`, `Block BlockAt(GridPos)` (null yoksa), `IReadOnlyList<Block> Blocks`,
  `void SetIce(GridPos,int)`, `void SetChain(GridPos,bool)`, `Block AddBlock(BlockType,int hp,params GridPos[] cells)` (hücrelerdeki taşı siler).
- `ResolveStep` yeni listeler: `IceHits (pos,left)`, `ChainBreaks (pos)`, `BlockHits (int id, int left)`, `BlockGone (Block)`.
- `GoalType { Collect, Curtain, Ice, Chain, Box }`; `PuzzleProgress.Apply` buz 0'a inince Ice, zincir kopunca Chain, blok yok olunca (Box/Crate) Box sayar. Davul Box sayılmaz.

**Kurallar (spec §4.1, §6.1):**
- `IsFree` = oynanabilir && perde yok && blok yok && zincir yok (kaydırma ve düşme için). Eşleşme için `Matchable` = oynanabilir && perde yok && blok yok && renkli taş (zincirli taş eşleşebilir).
- `CanSwapCell` zincirliyi reddeder. `Collapse` blok ve zincirli hücreleri perde gibi atlar (taş üstünden geçip aşağı düşer).
- `Hit(p)`: blok varsa → `HitBlock`; perde varsa → perde; zincir varsa → zinciri kır (`ChainBreaks`), taş kalır, başka işlem yok; değilse taş temizlenir ve `IceAt>0` ise buz bir kat (hücre başına hamlede bir kez).
- Eşleşme hücresinin 4 komşusu: perde + blok vurulur (zincir/buz komşudan vurulmaz).
- `HitBlock`: blok başına hamlede bir kez; Hp-- ; 0 olunca hücreler boşalır (`BlockGone`), Drum ise merkez hücresinde 3×3 `HitRect` (ClearReason.Amp).
- Hoparlör çizgisi bloğun içinden geçer (HitRect zaten tüm hücreleri dolaşır).

- [ ] **Step 1: Failing tests** — `Match3ObstacleTests`:
  `Ice_BreaksWhenPieceOnTopCleared` (buzlu hücrede eşleşme → IceAt 1→0, IceHits 1 kayıt),
  `DoubleIce_LosesOneLayerPerMove`,
  `Chain_PieceCannotSwap` (TrySwap Valid=false),
  `Chain_MatchBreaksChainButPieceStays` (eşleşme sonrası ChainAt false, Get(p).Color aynı),
  `Chain_BlocksFallingThrough_PieceAboveFallsPast`,
  `Box_AdjacentMatchHitsOnce_TwoLayerBoxSurvives`,
  `Crate_TwoCellsHitSameMove_LosesOneHp`,
  `Crate_Destroyed_CellsRefill` (Hp 1 kasa yok olur, 4 hücre dolu ve Blocks.Count 0),
  `Speaker_PassesThroughBox_ClearsCellsBeyond`,
  `Drum_ExplodesAtZero_Clears3x3`,
  `Progress_CountsIceChainBoxGoals`.
  Kurulum `SetForTest` + yeni setter'larla.
- [ ] **Step 2:** `ut.sh` → derleme hatası/FAIL.
- [ ] **Step 3:** Uygula.
- [ ] **Step 4:** `ut.sh` → tümü PASS; `cc.sh` → `exit 0`.

### Task 2: Kablo, bant, teleport

**Files:** Create `Assets/Scripts/Puzzle/Match3Movers.cs` (partial); Modify `Match3BoardResolve.cs`, `Match3Board.cs`; Test `Editor/Tests/Match3MoverTests.cs`

**Interfaces – Produces:**
- `void SetWallRight(GridPos p, bool on)`, `bool WallRight(GridPos p)` — p ile (p.X+1,p.Y) arasında kablo; aradaki kaydırma geçersiz, düşmeyi/eşleşmeyi etkilemez.
- `void AddConveyor(List<GridPos> loop)`; `IReadOnlyList<List<GridPos>> Conveyors` — her geçerli hamle çözüldükten sonra döngüdeki taşlar bir adım ilerler (son → ilk), sonra zincir çözümü yeniden çalışır. Blok/zincirli hücre bantta olamaz (kurucu reddeder).
- `void AddTeleport(GridPos a, GridPos b)`; `IReadOnlyList<(GridPos a, GridPos b)> Teleports` — **Ruling (spec'ten sapma):** her geçerli hamle çözüldükten sonra iki kapıdaki taşlar yer değiştirir (düşme yeniden yönlendirmesi yerine). Neden: düşme mantığını bozmadan aynı "taş ışınlanır" hissini verir; maliyeti: klasik teleport değil.
- `ResolveStep.Moves (from,to)` bant/teleport kaydırmaları için; `SwapResult` sonuna bir "mover" adımı eklenir.

- [ ] **Step 1: Failing tests:** `Cable_BlocksSwapAcross`, `Cable_DoesNotBlockMatchAcross`, `Conveyor_ShiftsLoopAfterMove`, `Conveyor_MatchAfterShiftResolves`, `Teleport_SwapsPiecesAfterMove`, `Movers_NoMoveOnInvalidSwap`.
- [ ] **Step 2:** `ut.sh` → FAIL. **Step 3:** Uygula. **Step 4:** `ut.sh` PASS, `cc.sh` exit 0.

### Task 3: Süper Pena, Havai fişek, Duman

**Files:** Modify `Match3Types.cs`, `Match3Board.cs` (FindMatches), `Match3BoardResolve.cs` (Activate, ApplyCombo, TrySwap); Test `Editor/Tests/Match3NewSpecialTests.cs`

**Interfaces – Produces:**
- `Special` sonuna: `SuperPick, Firework, Smoke` (mevcut sayısal değerler değişmez).
- `Match3Board.Unlocks` : `[Flags] enum SpecialUnlock { None=0, SuperPick=1, Firework=2, Smoke=4 }` (varsayılan None → eski davranış).
- `ResolveStep.Flights (from,to)` havai fişek uçuşu için.

**Kurallar:** 
- Oluşum: en uzun düz koşu ≥6 ve SuperPick açık → SuperPick (değilse ≥5 → Pick). T şekli (kesişim hücresi koşulardan birinin ortasında) ve Smoke açık → Smoke; L → Amp. 2×2 kare ve Firework açık → Firework (değilse Amp).
- SuperPick dokunma: `PickColor()` ile 1. renk, sonra o renk hariç en çok gerekli/kalabalık 2. renk temizlenir. Notayla kaydırma: o renk + en kalabalık diğer renk. SuperPick+Pick ya da SuperPick+SuperPick: tüm tahta 2 kez `HitRect` (blok/perdelere 2 vuruş; aynı hamle sınırı için kombo özel bayrak: blok başına hamlede 2 vuruşa izin).
- Firework: hedef seçimi sırası: blok hücresi, perde, zincir, buzlu hücre, `GoalColors` rengindeki taş, rastgele boş-olmayan hücre (kendisi hariç); hedef + 4 komşu `Hit`. `Flights` kaydı.
- Smoke: 3×3 `HitRect`; ek olarak 5×5 alanda yalnızca blok/perde/zincir/buz katmanlarına bir vuruş (taşları temizlemeden).
- Diğer özel güçlerle kombo: Firework+X → X'in etkisi hedefte; Smoke+X → 5×5 `HitRect`. Pick+yeni güç → mevcut "renk → o güce dönüşür" kuralı.

- [ ] **Step 1: Failing tests:** `Line6_MakesSuperPick_WhenUnlocked`, `Line6_MakesPick_WhenLocked`, `Square_MakesFirework_WhenUnlocked`, `Square_MakesAmp_WhenLocked`, `TShape_MakesSmoke_LShape_MakesAmp`, `SuperPick_Tap_ClearsTwoColors`, `Firework_TargetsBlockFirst`, `Smoke_HitsObstaclesIn5x5_PiecesIn3x3`.
- [ ] **Step 2–4:** FAIL → uygula → PASS, `cc.sh` exit 0.

### Task 4: Bölüm metni biçimi

**Files:** Modify `PuzzleLevel.cs`; Test `Editor/Tests/PuzzleLevelObstacleTests.cs`

**Interfaces – Produces:**
- Tahta karakterleri: `I` buz, `J` çift buz, `Z` zincirli taş, `B` kutu, `K` çift kutu, `X` kasa (2×2 `X` bitişik dört hücre = bir kasa, Hp 3), `R` davul (Hp 4).
- Ek anahtarlar: `overlay` + satırlar (tahta ile aynı boyut; `.` yok, `I/J` buz, `Z` zincir — aynı hücrede buz+zincir için), `wall x y` (WallRight), `conveyor x1 y1 x2 y2 ...` (döngü), `teleport x1 y1 x2 y2`, `place <special> x y`, `goal ice n`, `goal chain n`, `goal box n`, `unlock superpick|firework|smoke` (birden çok olabilir).
- `PuzzleLevel` alanları: `int[,] Ice; bool[,] Chain; List<(BlockType type,int hp,List<GridPos> cells)> BlockDefs; List<GridPos> Walls; List<List<GridPos>> ConveyorDefs; List<(GridPos,GridPos)> TeleportDefs; List<(Special,GridPos)> Places; SpecialUnlock Unlocks`.
- `CreateBoard(seed)` bunları tahtaya uygular (Places, FillFresh'ten sonra `SetPiece`).
- Doğrulama hataları: buz hedefi > buz hücresi, zincir hedefi > zincir sayısı, box hedefi > Box+Crate sayısı, kasa 2×2 değil, teleport/conveyor oynanamaz hücrede.
- `Tags` yeni etiketler: "ICE", "CHAINS", "BOXES".
- `GoalText`: `"BREAK {0} ICE"`, `"BREAK {0} CHAINS"`, `"BREAK {0} BOXES"` (+Strings.txt TR).

- [ ] **Step 1: Failing tests:** `Parse_IceChainBoxCrateDrum`, `Parse_OverlayIceAndChainSameCell`, `Parse_CrateMustBe2x2_Error`, `Parse_GoalIceTooLarge_Error`, `Parse_WallConveyorTeleportPlaceUnlock`, `CreateBoard_AppliesLayers`.
- [ ] **Step 2–4:** FAIL → uygula → PASS (eski PuzzleLevel testleri de), `cc.sh` exit 0.

### Task 5: Bölüm üretici ve katalog

**Files:** Create `Assets/Scripts/Puzzle/PuzzleGenerator.cs`, `Assets/Scripts/Puzzle/PuzzleIntroLevels.cs` (açılış şablonları, metin biçiminde string sabitleri); Modify `PuzzleCatalog.cs`, `PuzzleLevel.cs` (`PuzzleLocations` döngü), Tests `Editor/Tests/PuzzleGeneratorTests.cs`, `Editor/Tests/PuzzleBotTests.cs`, `PuzzleCatalogTests.cs`, `PuzzleLevelsFileTests.cs`.

**Interfaces – Produces:**
- `public static class PuzzleGenerator { public const int MaxLevel = 10000; public static PuzzleLevel Generate(int number); public static string IntroKeyAt(int number); public static SpecialUnlock UnlocksAt(int number); }`
- `PuzzleCatalog.Count` = 10000; `Get(n)` ≤50 dosyadan, >50 üreticiden; son 64 üretilen bölüm önbellekte.
- `PuzzleCatalog.StageName(n)`: ilk 5 ad aynı; 51+ için 12 adlık ek liste döngüsü + `" " + stageNo` (EN anahtar; TR'si Strings.txt).
- `PuzzleLocations.Index` mekanlar arasında döngü (`% Names.Length`) — 51+ için.
- Bot: `public static class PuzzleBot { public static bool Play(PuzzleLevel level, int seed); }` (test klasöründe, test derlemesinde).

**Üretim (spec §4.5):** tohum = numara. Açılış numaralarında `PuzzleIntroLevels` şablonu (yeni öğe + `intro` anahtarı, kolay). Diğerlerinde: 16 hazır şekil, renk 4 (51–99) → 5 (100–499) → 6 (500+); açık öğelerden 1–2 seçim (kümeler: zincir 4–5 bitişik hücre, buz 2×2…3×3 yamalar, kasa 2×2); hedef 1–2 (engel hedefi + gerekirse renk); hamle = taban + yoğunluk; `IsHard` (n%10==0) hamle −%15; yıldız eşikleri formül; ödül 20 (+10 zor). Çözülürken geçersiz çıkarsa (Parse/doğrulama hatası ya da olası hamle yok) aynı numara + deneme sayacıyla yeniden üretir (en fazla 20 deneme).

- [ ] **Step 1: Failing tests:** `Generate_IsDeterministic`, `Generate_AllLevelsValid_51to2000` (doğrulama hatası yok, CreateBoard olası hamleli), `Generate_Sample_To10000_Valid` (her 37. numara), `Generate_IntroLevelsHaveIntroKey`, `Generate_NoObstacleBeforeUnlock`, `Catalog_CountIs10000_AndCaches`, `StageName_After50_NotEmpty`.
  `PuzzleBotTests.WinRates_ByBand` — 51–650 + rastgele 200 numara, 3 tohum; 50'lik gruplarda kolay ortalaması ≥%60, zor ortalaması %15–60 (ayar bu teste göre yapılır).
- [ ] **Step 2:** FAIL. **Step 3:** Uygula; katsayıları bot testine göre ayarla. **Step 4:** PASS; mevcut sayım testleri: `PuzzleLevelsFileTests` 50 (dosya) kalır, `PuzzleCatalogTests` 10000'e güncellenir. `cc.sh` exit 0.

### Task 6: Görünüm ve görseller

**Files:** Create `Assets/Scripts/Puzzle/PuzzleBoardViewObstacles.cs` (partial); Modify `PuzzleBoardView.cs` (Build/SyncAll/PlaySteps/girdi), `PuzzleArt.cs`, `PuzzleHud.cs`, `PieceView.cs` (gerekirse), `Editor/LeaplineUiKitPuzzle.cs`, `Editor/LeaplineUiKitPainted.cs`, `Editor/LeaplinePuzzleBuilder.cs`.

**Interfaces – Consumes:** Task 1–3 `ResolveStep` alanları ve tahta sorguları.
**Produces:** `PuzzleArt` yeni sprite alanları: `Ice1, Ice2, Chain, Box1, Box2, Crate1, Crate2, Crate3, Drum, Cable, ConveyorArrow, Teleport, SuperPick, Firework, Smoke`; `SpecialSprite` yeni güçler; `GoalSprite(GoalType)`.

- Katman sırası: hücre çerçevesi → **buz** (taş altı) → taşlar → **zincir**, **bloklar** (kasa 2×2 tek resim), kablo çizgileri, bant okları, teleport halkaları → perde → efekt.
- Animasyon: buz kırılma çatlağı + parçacık, zincir kopma (iki yarım düşer), blok vuruş sarsıntısı + kat sprite değişimi, yok olma patlaması, davul patlaması (Amp efekti), havai fişek uçuşu (yay eğrisi `Flights`), duman bulutu (5×5 yarı saydam), bant/teleport kayması (`Moves`).
- Görseller kodla çizilir (mevcut `DrawCurtain` tarzı); `Painted("UI_Tile_Ice1", …)` vb. ile değiştirilebilir. Zincir sarmaşık görünümü: komşu zincirli hücreye doğru dal çizgisi (görünümde komşuya göre ek bağlantı resmi).
- HUD hedef ikonları `GoalSprite`.
- Doğrulama: Unity'de derleme hatası yok; Build All Scenes; 60, 80, 100, 120, 140, 160, 200, 250, 300, 350 bölümleri açılıp oynanır (Tools > LEAPLINE ile seviye atlatma menüsü varsa o kullanılır, yoksa `PuzzleCatalog` testi + editör menüsü "Open Level N" eklenir).

### Task 7: Tutorial

**Files:** Modify `MascotGuide.cs`, `Puzzle/PuzzleGameController.cs` (StartPractice), `Match3Board.cs` (`FindMoveTouching`), `Resources/Strings.txt`; Test `Editor/Tests/Match3ObstacleTests.cs` (ek)

**Interfaces – Produces:** `public (GridPos a, GridPos b)? FindMoveTouching(Func<GridPos,bool> target)` (FindCurtainMove bunu kullanacak şekilde yeniden yazılır).
- Anahtarlar ve 2 sayfa metin: `box, ice, chain, superpick, firework, smoke, crate, drum, cable, conveyor, teleport` (+ `PracticeTip`). Engel anahtarlarında pratik: hedef engeli vuran hamle (`FindMoveTouching`), bulunamazsa 40 kez `Reroll`. Güç anahtarlarında: gücü tahtaya koyup dokundurma (mevcut yol).
- [ ] Test: `FindMoveTouching_FindsMoveHittingIce`, `FindCurtainMove_StillWorks`. Strings TR satırları eklendi; `MascotGuideSmokeTests` Unity'de.

### Task 8: Sayfalı harita

**Files:** Modify `LevelMap.cs`, `Editor/LeaplineMenuBuilder.cs` (sayfa okları), Strings.

- `PageSize = 50`; `page = (current-1)/50`; `Build(page)` sadece o sayfanın düğüm/nokta/etiketlerini kurar, eskileri yok eder. Yukarı/aşağı ok düğmeleri (ilk/son sayfada gizli), sayfa başlığı `"LEVELS {0}-{1}"`.
- Bölüm kazanınca 50'nin katını geçtiyse sonraki sayfa kurulur.
- Doğrulama: Unity'de oynayarak (1. sayfa, ileri/geri, 51. bölüm sayfa 2'de işaretçi).

---

## Son kontroller

- `ut.sh` tüm testler PASS; `cc.sh` exit 0.
- Unity: derleme temiz, Build All Scenes, EditMode testleri (Test Runner) yeşil.
- Oynanış: her açılış bölümünde tutorial görünür ve pratik adımı çalışır.
