# NORMAL mod eşleştirme (match-3) — Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** NORMAL modu 8×8 nota eşleştirme bulmacasına çevirmek: güçlendirmeler, sahne perdesi engeli, hedefler, 50 bölüm ve can sistemi.

**Architecture:** Kurallar Unity'den bağımsız saf C# (`Match3Board`); her hamle animasyon adımları listesi (`ResolveStep`) döndürür, uGUI görünümü (`PuzzleBoardView`) sadece bu adımları canlandırır. Ayrı bir `Puzzle` sahnesi kod ile kurulur; menü, harita, bölüm kartı, yıldızlar ve Nota mevcut sistemden gelir. Canlar saf bir saat sınıfı (`LivesClock`) + PlayerPrefs sarmalayıcısıdır.

**Tech Stack:** Unity 6000.3.10f1, URP, uGUI, TMP, DOTween, Unity Test Framework 1.6 (NUnit, EditMode, Assembly-CSharp-Editor içinde).

**Spec:** `docs/superpowers/specs/2026-12-15-match3-regular-design.md`

## Global Constraints

- Kod ve dosya adlarında Türkçe karakter yok; PascalCase; görseller `UI_Tur_Amac.png` (örn. `UI_Piece_Note.png`). ASCII Türkçe yorumlar serbest.
- Ekrandaki her yazı `Loc.T` / `Loc.F` ile; yeni İngilizce anahtarlar ve Türkçeleri `Assets/Resources/Strings.txt`'e eklenir.
- Görseller kod ile üretilir (LeaplineUiKit tarzı), sahneler `Tools > LEAPLINE > Build All Scenes` ile kurulur.
- Başka oyunun görseli, karakteri, ismi ya da bölümü kopyalanmaz; taş ve engeller müzik temalı.
- Tahta asla oynanacak hamle kalmadan kalmaz (gerekirse karıştırılır).
- MACERA (koşu) bozulmaz.
- Canlar: en fazla 10, kayıpta -1, kazançta değişmez, her 45 dakikada +1; sadece NORMAL mod.
- Kullanıcı istemedikçe commit atılmaz; "Commit" adımları yerine "değişiklikleri bırak" geçerlidir.
- Unity'de test sonrası kullanıcının PlayerPrefs'i `prefs_before_test2.reg`'den geri yüklenir.

## Review Focus

- Zincirleme patlamada aynı anda iki güçlendirme tetiklenir (biri diğerinin alanında): ikisi de bir kez çalışmalı, sonsuz döngü olmamalı. → Task 3 `Cascade_TriggersSpecialInsideSpecialAreaOnce`.
- Delikli (oynanmayan) karelerin olduğu tahtada düşme: taşlar deliğin altına geçmemeli, delik boş kalmalı. → Task 3 `Gravity_SkipsHoles`.
- Son hamlede hedef tamamlanırsa: kazanılmalı, "hamle bitti" kaybı gelmemeli. → Task 4 `LastMoveCompletingGoal_IsWin`.
- Telefonun saati geri alınırsa ya da oyun günlerce kapalı kalırsa canlar 0..10 dışına çıkmamalı. → Task 6 `ClockGoesBackwards_DoesNotCreateOrLoseLives`, `LongAbsence_CapsAtMax`.
- Her bölüm dosyadan geçerli yüklenmeli ve başlangıçta oynanacak hamlesi olmalı. → Task 8 `AllLevels_LoadAndHaveMoves`.

---

## File Structure

- Create `Assets/Scripts/Puzzle/Match3Types.cs` — `GridPos`, `Special`, `Piece`, `ClearReason`, `ResolveStep`, `SwapResult`.
- Create `Assets/Scripts/Puzzle/Match3Board.cs` — tahta durumu ve kurallar (saf C#, `UnityEngine` yok).
- Create `Assets/Scripts/Puzzle/PuzzleLevel.cs` — bölüm verisi + `PuzzleGoal` + metin ayrıştırıcı.
- Create `Assets/Scripts/Puzzle/PuzzleCatalog.cs` — `Resources/PuzzleLevels.txt`'i yükler.
- Create `Assets/Scripts/Puzzle/PuzzleProgress.cs` — hedef sayaçları, puan, yıldız, kazan/kaybet.
- Create `Assets/Scripts/LivesClock.cs` — saf can hesabı; `Lives.cs` — PlayerPrefs sarmalayıcısı.
- Create `Assets/Scripts/Puzzle/PuzzleBoardView.cs`, `PieceView.cs`, `PuzzleGameController.cs`, `PuzzleHud.cs` — sahne tarafı.
- Create `Assets/Scripts/Editor/LeaplinePuzzleBuilder.cs` — `Puzzle` sahnesi ve taş görselleri (partial `LeaplineSceneBuilder`).
- Create `Assets/Scripts/Editor/LeaplineTestRunner.cs` — menüden EditMode testlerini çalıştırıp Editor.log'a yazar.
- Create `Assets/Scripts/Editor/Tests/*.cs` — NUnit testleri.
- Create `Assets/Resources/PuzzleLevels.txt` — 50 bölüm.
- Modify `LevelMap.cs`, `LevelPopup.cs`, `PlayerData.cs`, `MainMenuController.cs`, `ShopMenu.cs`, `GameSession.cs`, `Editor/LeaplineMenuBuilder.cs`, `Editor/LeaplineSceneBuilder.cs` (build listesi), `Strings.txt`.

---

### Task 1: Menüden test çalıştırma

**Files:**
- Create: `Assets/Scripts/Editor/LeaplineTestRunner.cs`
- Create: `Assets/Scripts/Editor/Tests/SmokeTests.cs`

**Interfaces:**
- Produces: menü `Tools/LEAPLINE/Run EditMode Tests`; Editor.log'a `LEAPLINE TESTS: <geçen> passed, <kalan> failed` ve her başarısız test için `LEAPLINE TEST FAIL: <ad> - <mesaj>` satırı.

- [ ] **Step 1:** `SmokeTests.Smoke_Passes` (`Assert.Pass()`) yaz.
- [ ] **Step 2:** `LeaplineTestRunner` — `TestRunnerApi.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode }))`, `ICallbacks.RunFinished` içinde sonuçları sayıp yukarıdaki satırları `Debug.Log` ile yaz.
- [ ] **Step 3:** Unity'de `Assets/Refresh`, menüden çalıştır. Beklenen log: `LEAPLINE TESTS: 1 passed, 0 failed`.

### Task 2: Tahta, doldurma ve eşleşme bulma

**Files:**
- Create: `Assets/Scripts/Puzzle/Match3Types.cs`, `Assets/Scripts/Puzzle/Match3Board.cs`
- Test: `Assets/Scripts/Editor/Tests/Match3BoardTests.cs`

**Interfaces:**
- Produces:
  - `struct GridPos { int X; int Y; }` (Y=0 alt satır), `GridPos(int x, int y)`, `bool IsAdjacent(GridPos other)`.
  - `enum Special { None, SpeakerRow, SpeakerColumn, Amp, Pick }`.
  - `struct Piece { int Color; Special Special; bool IsEmpty => Color < 0 && Special == Special.None; }` (Pick renksiz: `Color = -1`).
  - `class Match3Board`:
    - `Match3Board(int width, int height, int colors, bool[,] playable, int[,] curtains, int seed)` — tahtayı başlangıçta hazır eşleşme olmadan ve en az bir olası hamleyle doldurur.
    - `int Width, Height, Colors`; `Piece Get(GridPos p)`; `bool IsPlayable(GridPos p)`; `int CurtainAt(GridPos p)`.
    - `void SetForTest(string[] rows)` — test kurulumu: satırlar üstten alta; `0-5` renk, `#` delik, `.` boş, `h/v/a/p` sırasıyla SpeakerRow/SpeakerColumn/Amp/Pick (h/v/a renk 0).
    - `List<MatchGroup> FindMatches()` — `class MatchGroup { List<GridPos> Cells; Special Creates; GridPos Origin; }`.
    - `bool HasPossibleMove()` — her komşu takası deneyip eşleşme olup olmadığına bakar (Task 4 perdeyi ekler).
- Eşleşme kuralı: aynı renkte yatay/dikey ≥3. Kesişen yatay+dikey grup tek gruptur. Oluşan güçlendirme: 5+ düz → `Pick`; L/T (kesişen, toplam ≥5) → `Amp`; 4 yatay → `SpeakerColumn`; 4 dikey → `SpeakerRow` (dik yönü temizler); 3 → `None`. `Origin`: hamlede kaydırılan taş grupta ise o, değilse grubun ilk hücresi.

- [ ] **Step 1: Testler**
  - `NewBoard_HasNoMatches` — 20 farklı seed için `FindMatches().Count == 0`.
  - `NewBoard_HasPossibleMove` — 20 seed için `HasPossibleMove()` true.
  - `FindMatches_ThreeInRow_NoSpecial`, `FindMatches_FourHorizontal_CreatesSpeakerColumn`, `FindMatches_FiveInRow_CreatesPick`, `FindMatches_LShape_CreatesAmp` (tek grup, 5 hücre).
  - `FindMatches_IgnoresHoles` — `0#00` eşleşme değil.
- [ ] **Step 2:** Çalıştır (Task 1 menüsü), başarısız olduğunu gör.
- [ ] **Step 3:** Uygula. Doldururken her hücrede sol 2 ve alt 2 ile aynı rengi seçmekten kaçın; hamle yoksa yeniden doldur.
- [ ] **Step 4:** Çalıştır, hepsi geçer.

### Task 3: Hamle, güçlendirmeler, düşme ve zincirleme

**Files:**
- Modify: `Match3Board.cs`, `Match3Types.cs`
- Test: `Assets/Scripts/Editor/Tests/Match3ResolveTests.cs`

**Interfaces:**
- Consumes: Task 2.
- Produces:
  - `enum ClearReason { Match, Speaker, Amp, Pick, Combo }`.
  - `class ResolveStep { List<(GridPos pos, Piece piece, ClearReason reason)> Cleared; List<(GridPos pos, Piece piece)> Created; List<(GridPos from, GridPos to)> Falls; List<(GridPos pos, Piece piece)> Spawned; List<GridPos> CurtainHits; int Combo; }` (her zincir halkası bir adım).
  - `class SwapResult { bool Valid; List<ResolveStep> Steps; }`.
  - `SwapResult TrySwap(GridPos a, GridPos b)` — komşu değilse ya da eşleşme/güçlendirme yoksa `Valid=false`, tahta değişmez.
- Kurallar:
  - Hoparlör: satırı (`SpeakerRow`) ya da sütunu (`SpeakerColumn`) temizler. Amfi: 3×3. Pena: kaydırıldığı taşın rengindeki tüm taşlar (normal taşla kaydırılınca); tek başına zincirde patlarsa tahtadaki en çok bulunan renk.
  - Güçlendirme bir patlamanın alanına girerse kendisi de tetiklenir; her güçlendirme bir hamlede en fazla bir kez.
  - Birleşimler (iki güçlendirme kaydırılınca): hoparlör+hoparlör → artı (satır+sütun); hoparlör+amfi → 3 satır + 3 sütun; amfi+amfi → 5×5; pena+hoparlör/amfi → o rengin tüm taşları o güçlendirmeye dönüşüp patlar; pena+pena → tüm tahta.
  - Düşme sütun sütun aşağı; delik hücreler atlanır (deliğin üstündeki taş deliğin altındaki ilk oynanabilir boşluğa düşer), üstten yeni taş doğar.
  - Zincir halkası başına `Combo` 1, 2, 3...

- [ ] **Step 1: Testler**
  - `Swap_NotAdjacent_Invalid`, `Swap_NoMatch_InvalidAndBoardUnchanged`.
  - `Swap_MakesThree_ClearsThreeAndRefills` — adım 0'da `Cleared.Count == 3`, sonunda boş hücre yok.
  - `Swap_MakesFour_CreatesSpeakerAtSwappedCell`.
  - `Speaker_ClearsWholeRow`, `Amp_ClearsThreeByThree`, `Pick_WithColor_ClearsAllOfThatColor`.
  - `Combo_SpeakerSpeaker_ClearsCross`, `Combo_PickPick_ClearsBoard`.
  - `Gravity_SkipsHoles` — `#` hücreler hamleden sonra yine delik ve boş, taşlar delik altına düşmüş.
  - `Cascade_TriggersSpecialInsideSpecialAreaOnce` — amfi alanındaki hoparlör tam bir kez tetiklenir, sonuç sonlanır.
  - `Cascade_ComboCounterIncrements` — sabit seed ile ikinci adımda `Combo == 2`.
- [ ] **Step 2:** Çalıştır, başarısız.
- [ ] **Step 3:** Uygula (zincir döngüsü: bul → temizle (güçlendirme kuyruğu) → oluştur → düşür → doğur → tekrar bul; eşleşme kalmayınca dur).
- [ ] **Step 4:** Çalıştır, geçer.

### Task 4: Perde, hedefler, puan, yıldız, karıştırma

**Files:**
- Create: `Assets/Scripts/Puzzle/PuzzleProgress.cs`
- Modify: `Match3Board.cs`
- Test: `Assets/Scripts/Editor/Tests/PuzzleProgressTests.cs`

**Interfaces:**
- Produces:
  - Perde: `curtains[x,y]` katman sayısı (0–2). Perdeli hücredeki taş görünür ama kaydırılamaz ve düşmez; komşusunda (4 yön) eşleşme olduğunda ya da hücre bir güçlendirme alanında kaldığında 1 katman azalır (hamle başına hücre başına en fazla 1). 0 olunca açılır, taş serbest kalır. Her azalma `ResolveStep.CurtainHits`'e girer.
  - `bool HasPossibleMove()`; `List<(GridPos from, GridPos to)> Shuffle()` — perdeli olmayan taşları yeniden dağıtır, eşleşme olmadan ve hamle olacak şekilde.
  - `enum GoalType { Collect, Curtain }`; `class PuzzleGoal { GoalType Type; int Color; int Amount; }`.
  - `class PuzzleProgress`:
    - `PuzzleProgress(PuzzleLevel level)`; `int MovesLeft; int Score; int Remaining(int goalIndex);`
    - `void UseMove()`; `void Apply(ResolveStep step)` — temizlenen her taş: 60 × Combo puan; Collect hedefinde o renk sayılır; her `CurtainHits` 0'a inişi Curtain hedefini 1 düşürür; güçlendirme oluşumu +200.
    - `bool IsWon` (tüm hedefler 0), `bool IsLost` (`MovesLeft == 0 && !IsWon`), `int Stars` (puan ≥ level.StarScores[i] sayısı, kazanılmışsa en az 1).
    - `int FinaleBonusMoves => MovesLeft` (kazanınca kalan her hamle rastgele bir taşı hoparlöre çevirip patlatır; görünüm uygular, puan `Apply` ile gelir).

- [ ] **Step 1: Testler**
  - `Curtain_BlocksSwap`, `Curtain_OpensAfterAdjacentMatch`, `DoubleCurtain_NeedsTwoHits`, `Curtain_HitOncePerMovePerCell`.
  - `Shuffle_WhenNoMoves_ProducesMoveAndNoMatches`.
  - `Collect_CountsOnlyGoalColor`, `Score_MultipliesByCombo`.
  - `LastMoveCompletingGoal_IsWin` — `MovesLeft` 1 iken hedefi bitiren adım: `IsWon` true, `IsLost` false.
  - `Stars_ByThresholds` — eşikler {1000,2000,3000}, puan 2500 → 2.
- [ ] **Step 2:** Çalıştır, başarısız. **Step 3:** Uygula. **Step 4:** Çalıştır, geçer.

### Task 5: Bölüm dosyası ve katalog

**Files:**
- Create: `Assets/Scripts/Puzzle/PuzzleLevel.cs`, `Assets/Scripts/Puzzle/PuzzleCatalog.cs`, `Assets/Resources/PuzzleLevels.txt` (önce 3 bölüm)
- Modify: `LevelMap.cs`, `LevelPopup.cs`, `PlayerData.cs`, `GameSession.cs`
- Test: `Assets/Scripts/Editor/Tests/PuzzleLevelTests.cs`

**Interfaces:**
- Produces:
  - Dosya biçimi (bölümler `level` ile başlar, `#` yorum):
    ```
    level 1
    title FIRST CHORDS
    moves 22
    colors 4
    goal collect red 15
    goal curtain 6
    stars 1500 3000 4500
    reward 20
    intro curtain
    board
    ........
    ..CC....
    ...#....
    ```
    Tahta karakterleri: `.` normal, `#` delik, `C` perde (1 kat), `D` çift perde. Satırlar üstten alta, genişlik 8, yükseklik 6–9. Renk adları: red, blue, green, yellow, purple, orange (sıra = renk numarası 0–5). `intro <mekanik>` isteğe bağlı: karakterin anlatacağı yeni mekanik anahtarı (`speaker`, `amp`, `pick`, `curtain`).
  - `class PuzzleLevel { int Number; string Title; int Moves; int Colors; List<PuzzleGoal> Goals; int[] StarScores; int Reward; string Intro; int Width; int Height; bool[,] Playable; int[,] Curtains; string GoalText; List<string> Tags; Match3Board CreateBoard(int seed); static List<PuzzleLevel> Parse(string text, out List<string> errors); }`
  - `static class PuzzleCatalog { int Count; PuzzleLevel Get(int number); }`
  - `GoalText`: Loc ile, örn. `Loc.F("COLLECT {0} {1}", 15, Loc.T("RED"))` + satır başına bir hedef; perde için `Loc.F("OPEN {0} CURTAINS", n)`.
  - `PlayerData.UnlockedLevel`, `LevelMap`, `LevelPopup` artık `PuzzleCatalog`'u kullanır (`LevelCatalog` sadece eski koşu kodunda kalır). `LevelPopup`: boss şeridi kalkar; etiketler `Tags` (örn. "CURTAINS", "6 COLORS"); `ReplayReward` sabiti `PuzzleLevel.ReplayReward = 5`.
  - `GameSession.CurrentPuzzle => PuzzleCatalog.Get(Level)`.

- [ ] **Step 1: Testler** — `Parse_ReadsAllFields`, `Parse_BadLine_ReportsErrorWithLevelNumber`, `Parse_BoardWidthMustBe8`, `GoalText_IsLocalized` (Türkçede "TOPLA" içerir).
- [ ] **Step 2:** Çalıştır, başarısız. **Step 3:** Uygula + `Strings.txt`'e yeni anahtarlar. **Step 4:** Çalıştır, geçer; `Assets/Refresh` sonrası derleme hatası yok.

### Task 6: Canlar

**Files:**
- Create: `Assets/Scripts/LivesClock.cs`, `Assets/Scripts/Lives.cs`
- Test: `Assets/Scripts/Editor/Tests/LivesTests.cs`

**Interfaces:**
- Produces:
  - `struct LivesState { int Count; long RefillStartTicks; long UnlimitedUntilTicks; }`
  - `static class LivesClock { const int Max = 10; static readonly TimeSpan RefillTime = TimeSpan.FromMinutes(45); LivesState Update(LivesState s, DateTime nowUtc); LivesState Lose(LivesState s, DateTime nowUtc); LivesState RefillAll(LivesState s); LivesState AddUnlimited(LivesState s, DateTime nowUtc, TimeSpan duration); bool IsUnlimited(LivesState s, DateTime nowUtc); TimeSpan NextLifeIn(LivesState s, DateTime nowUtc); }`
  - `static class Lives { int Count; bool IsUnlimited; TimeSpan NextLifeIn; TimeSpan UnlimitedLeft; bool CanPlay; void Lose(); void RefillAll(); void AddUnlimitedHour(); }` — PlayerPrefs anahtarları `LivesCount`, `LivesRefillStart`, `LivesUnlimitedUntil` (ticks string olarak). İlk açılışta 10 can.
- Kurallar: sınırsız süre içinde `Lose` can düşürmez. Dolum sayacı can 10'un altına indiği anda başlar. Saat geri giderse (now < RefillStart) sayaç now'a çekilir, can değişmez.

- [ ] **Step 1: Testler** — `Lose_DecrementsAndStartsTimer`, `Refill_After45Minutes_AddsOne`, `Refill_After100Minutes_AddsTwoAndKeepsRemainder`, `LongAbsence_CapsAtMax`, `ClockGoesBackwards_DoesNotCreateOrLoseLives`, `Unlimited_LoseDoesNothing`, `Unlimited_ExpiresAfterOneHour`, `CannotGoBelowZero`.
- [ ] **Step 2:** Çalıştır, başarısız. **Step 3:** Uygula. **Step 4:** Çalıştır, geçer.

### Task 7: Puzzle sahnesi (görünüm ve oynanış)

**Files:**
- Create: `Assets/Scripts/Puzzle/PieceView.cs`, `PuzzleBoardView.cs`, `PuzzleHud.cs`, `PuzzleGameController.cs`, `Assets/Scripts/Editor/LeaplinePuzzleBuilder.cs`
- Modify: `Editor/LeaplineSceneBuilder.cs` (`BuildAll` Puzzle'ı da kurar; build listesine `Assets/Scenes/Puzzle.unity`), `Editor/LeaplineUiKit.cs` (taş çizimleri), `Strings.txt`

**Interfaces:**
- Consumes: Task 2–6.
- Produces:
  - Taş görselleri (256×256, kodla): 6 renkli nota taşı — her renk ayrı şekilli (kırmızı sekizlik nota, mavi çift nota, yeşil sol anahtarı, sarı yıldız nota, mor diyez, turuncu davul) yuvarlak parlak rozet üzerinde; `UI_Piece_Speaker` (yön oku ile), `UI_Piece_Amp`, `UI_Piece_Pick` (altın pena), `UI_Tile_Cell`, `UI_Tile_Curtain1`, `UI_Tile_Curtain2` (kırmızı kadife sahne perdesi).
  - `PuzzleBoardView.Play(SwapResult r, Action done)` — adımları sırayla canlandırır: swap 0.15 sn, patlama 0.18 sn (pop + parçacık), oluşum 0.2 sn, düşme hücre başına 0.06 sn (OutBounce), doğum üstten. Geçersiz hamle: gidip geri gelir.
  - Girdi: taşa basıp sürükleme (yön ≥ 40 px) ya da iki komşu taşa sırayla dokunma. Animasyon sırasında girdi kapalı.
  - `PuzzleHud`: üstte hamle sayacı, hedef kutuları (renk ikonu / perde ikonu + kalan sayı, bitince tik), puan çubuğu + 3 yıldız işareti; duraklat düğmesi (mevcut Pause/Settings paneli yeniden kullanılır).
  - `PuzzleGameController`: bölümü yükler, hamle sonrası `PuzzleProgress.Apply`; kazanınca kalan hamle bonusu → sonuç paneli (`LEVEL {0} CLEAR!`, yıldızlar, ödül `PlayerData.AddNotes`, `PlayerData.CompleteLevel`, NEXT/REPLAY/MAIN MENU); kaybedince `Lives.Lose()` + "OUT OF MOVES" paneli (RETRY can varsa, MAIN MENU). Hamle kalmazsa `Shuffle` + "SHUFFLE!" banner.
  - Sesler mevcut `Sfx` setinden: eşleşme `Pluck` benzeri (combo ile perde yükselir), güçlendirme `Chord`, perde açılma `Click`.

- [ ] **Step 1:** `Assets/Refresh`; derleme hatası yok (Editor.log'da `error CS` yok).
- [ ] **Step 2:** `Build All Scenes`; log `LEAPLINE: ... hazir` ve `Puzzle` sahnesi build listesinde.
- [ ] **Step 3:** Play → MainMenu → Seviye 1 kartı → OYNA: tahta görünür, bir hamle yapılır, hedef sayacı azalır, düşme/doğum doğru görünür (ekran görüntüsü ile kontrol).
- [ ] **Step 4:** 4'lü yapınca hoparlör oluşur ve patlar; perde komşu eşleşmede açılır.

### Task 8: 50 bölüm ve doğrulama

**Files:**
- Modify: `Assets/Resources/PuzzleLevels.txt`
- Test: `Assets/Scripts/Editor/Tests/PuzzleCatalogTests.cs`

**Interfaces:**
- Consumes: Task 5.
- Mekanik sırası: 1–3 sadece 3'lü (4 renk), 4 hoparlör tanıtımı (`intro speaker`), 7 amfi, 10 pena, 12 perde, 20 çift perde, 25+ 6 renk, delikli şekiller 15'ten sonra. Hamle 18–30; zorluk her 10 bölümde bir dalga (her onluğun son bölümü zor).

- [ ] **Step 1: Testler** — `AllLevels_LoadWithoutErrors` (`PuzzleCatalog.Count == 50`), `AllLevels_LoadAndHaveMoves` (her bölüm 5 seed ile `CreateBoard` → `HasPossibleMove`), `AllLevels_CurtainGoalNotMoreThanCurtains`, `AllLevels_StarScoresAscending`.
- [ ] **Step 2:** Dosyayı yaz. **Step 3:** Çalıştır, geçer.

### Task 9: Menü entegrasyonu (canlar, mağaza, karakter kancası)

**Files:**
- Modify: `MainMenuController.cs`, `ShopMenu.cs`, `Editor/LeaplineMenuBuilder.cs`, `LevelPopup.cs`, `Strings.txt`

**Interfaces:**
- Consumes: Task 5–7.
- Produces:
  - `MainMenuController.PlayLevel(int)` → `Lives.CanPlay` değilse "NO LIVES" paneli (sonraki can süresi + "MAĞAZA" düğmesi), değilse mevcut geçiş animasyonu ile `Puzzle` sahnesi.
  - Üst çubukta can rozeti: kalp + sayı + altında `mm:ss` (dolu ise "FULL", sınırsızsa "∞" ve kalan süre); saniyede bir güncellenir.
  - Mağazada üçüncü sekme `LIVES`: "REFILL LIVES" (150 Nota, can 10 ise pasif) ve "UNLIMITED LIVES 1 HOUR" (300 Nota).
  - `PuzzleLevel.Intro` doluysa bölüm başında `MechanicIntro.Show(string key)` çağrılır — bu task'ta sadece boş kanca (ilk açılış/karakter işi dolduracak).

- [ ] **Step 1:** Derle + sahneleri kur.
- [ ] **Step 2:** Play: canı 0'a indir (Lives.Lose ×10 test menüsü `Tools/LEAPLINE/Lives/Empty`), kartta OYNA → "NO LIVES" paneli; mağazadan doldur → oynanır.
- [ ] **Step 3:** Bölüm kaybet → can 9, üst çubukta sayaç `44:5x`.
- [ ] **Step 4:** PlayerPrefs'i geri yükle.

### Task 10: Uçtan uca doğrulama

- [ ] **Step 1:** Menüden tüm testler: `LEAPLINE TESTS: N passed, 0 failed`.
- [ ] **Step 2:** Play: Seviye 1, 4 (hoparlör), 12 (perde), 50'yi başlat; her biri açılır, hamle yapılır, kazanma/kaybetme paneli çalışır; Türkçe ve İngilizce yazılar.
- [ ] **Step 3:** MACERA'yı başlat: koşu eskisi gibi çalışır.
- [ ] **Step 4:** PlayerPrefs geri yükle; değişiklikleri commit'lemeden kullanıcıya özetle.
