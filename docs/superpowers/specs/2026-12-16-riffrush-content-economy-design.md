# RIFF RUSH – 10.000 bölüm, engeller, Altın Plak ve Şöhret Yolu (tasarım)

Tarih: 16 Aralık 2026. Teslim: 3–4 gün içinde final. Onaylanan yol: **B** (oyun tam çalışır, gerçek para ödemesi ve sunucu bakiyesi yayından sonra açılır).

## 1. Amaç ve neden

RIFF RUSH mağazaya çıktıktan sonra oyuncuyu aylarca tutmalı. Bunun üç ayağı var:
- **İçerik:** 10.000 bölüm, her yeni bölgede yeni bir engel ya da özel güç ve onu ROKO'nun öğrettiği bir tutorial.
- **Ekonomi:** TL ile satılan ikinci para birimi **Altın Plak**. Oyunu kolaylaştıran her şey Altın Plak ile alınır. Nota yalnızca görünüş (top, gitar) için kullanılır.
- **Sezon:** 2 ayda bir sıfırlanan **Şöhret Yolu** (bedava) ve **Superstar Yolu** (TL ile açılır).

**Başarı ölçütü:** final teslimde bütün bu sistemler oynanabilir ve test edilmiş olmalı; mağaza tarafı yalnızca satıcı hesabı ve sunucu bağlantısını bekler hâlde olmalı.

**Hedef dışı (bu teslimde yok):**
- Gerçek ödemenin canlıya açılması.
- Ödeme makbuzunun sunucuda doğrulanması.
- Bakiyenin sunucuda tutulması (Cloud Save / Economy).
- Google ile giriş.
- Oyun içi (bölüm sırasında kullanılan) güçlendirici çubuğu: Davul Sopası, Mikrofon vb.
- Kalan 9 engel.

**Anti-hedef:**
- Bölüm üretici çözülemeyen ya da 1 hamlede biten bölüm üretirse, 10.000 bölüm kazanç değil zarar olur.
- Harita 10.000 düğümle kasılırsa oyun bozulmuş sayılır.

## 2. Mevcut durum (kod)

- **Bölümler:** 50 elle yazılmış bölüm `Resources/PuzzleLevels.txt` içinde. `PuzzleLevel.Parse` metin biçimini okuyor. Hedef türleri `Collect` ve `Curtain`.
- **Tahta:** `Match3Board` + `Match3BoardResolve` Unity'den bağımsız ve testli.
  - Özel taşlar: `SpeakerRow`, `SpeakerColumn`, `Amp`, `Pick`.
  - Perde: hücrede taş durur, hareket etmez, düşmez. Yanındaki eşleşme bir katını açar (1–2 kat).
- **Öğretici:**
  - Bölümün `intro <anahtar>` satırı `MascotGuide.Pages(key)` ile ROKO'nun anlatımını açar.
  - Ardından `StartPractice` ile oyuncu bir hamleyi kendisi yapar. Bu hamle hamle sayısından düşülmez.
  - Görülen anahtarlar `GuideSeen_<key>` ile hatırlanır.
- **Harita:** `LevelMap.Build` her bölüm için ayrı bir düğüm ve noktalar oluşturuyor. 10.000 bölümde kullanılamaz.
- **Görseller:** kodla çizilir (`LeaplineUiKit`). `Assets/Art/Painted/<ad>.png` varsa çizimin yerine o resim kullanılır.
- **Ekonomi:**
  - Nota (`PlayerData.Notes`) ve can (`Lives`) cihazda tutuluyor.
  - Reklamla +5 hamle (oyun başına 2 kez), reklamla +2 can (günde 5 kez) var.

## 3. Yaklaşımlar

| Yol | Ne | Sonuç |
|---|---|---|
| A | Her şey tam: gerçek ödeme, sunucu bakiyesi, 17 engel | 3–4 güne sığmaz. **Elendi.** |
| **B** | Oyun tam, ödeme test mağazasıyla çalışır, bakiye cihazda tek bir sınıfta tutulur, 8 engel | **Seçildi** |
| C | Yalnızca içerik | Ekonomi ve sezon finalde olmaz. **Elendi.** |

## 4. Parça 1 – Oyun içerikleri (Gün 1–2)

### 4.1 Engel modeli

Kullanıcı isteği: engeller tek kareye bağlı kalmasın; sarmaşık gibi 4–5 kareye yayılsın, bazıları büyük olsun.

Tahtaya üç yeni katman eklenir:

**Zemin (taşın altında)**
- **Buz**, 1–2 katlı.
- Bir taş üstünde temizlenince buz bir kat kırılır.
- Taşlar buzun üstünde normal hareket eder.
- Buz **yamalar** hâlinde yerleştirilir: 2×2, 2×3, 3×3 ya da düzensiz 4–6 kare.

**Kilit (taşın üstünde)**
- **Zincir.** Zincirli taş kaydırılamaz ve düşmez, ama eşleşmeye katılabilir.
- Taş eşleşmeye girince ya da patlama alanında kalınca zincir kopar ve taş yerinde kalır.
- Zincirler **sarmaşık kümeleri** olarak yerleştirilir: birbirine bitişik 4–5 kare, görselde dallarıyla birbirine bağlı.

**Blok (hücrede taş yok)**
- Taş üstünden düşmez, blok kendisi de kaymaz.
- Yanındaki eşleşme ya da patlama blok başına bir hamlede bir kat kırar.
- Bloklar 1×1 ya da **çok hücreli** olabilir. Çok hücreli blok tek bir nesnedir: tek can sayacı vardır, hangi hücresine vurulursa vurulsun aynı sayaç düşer, bir hamlede en fazla bir kez.
- Blok türleri:

| Tür | Boyut | Kat |
|---|---|---|
| Hoparlör kutusu | 1×1 | 1–2 |
| Kasa | 2×2 | 3 |
| Davul (Gün 2) | 1×1 | 4 vuruşta patlar ve 3×3 alanı temizler |

Var olan **Perde** olduğu gibi kalır.

### 4.2 Yeni hedef türleri

Bölüm metninde yeni hedef satırları:
- `goal ice n`
- `goal chain n`
- `goal box n` (hoparlör kutusu ve kasa birlikte sayılır)

Hedef ikonları HUD'da gösterilir.

### 4.3 Bölüm metni biçimi (eklemeler)

Tahta karakterleri:
- `I` buz, `J` çift buz.
- `Z` zincirli taş.
- `B` hoparlör kutusu, `K` çift kutu.
- `X` kasa. 2×2'lik `X` bloğu tek kasa sayılır.
- `R` davul.

Özel taş yerleştirme satırı: `place <special> x y`. Değerler `superpick`, `firework`, `smoke`, `speakerrow`, `speakercolumn`, `amp`, `pick`.

Bir hücrede hem buz hem zincir olabilir. Bunun için iki ayrı katman satırı kullanılır: tahta (`board`) ve ek katman (`overlay`). Ayrıntı planda.

### 4.4 Yeni özel güçler

| Güç | Açılış | Nasıl oluşur | Etkisi |
|---|---|---|---|
| **Süper Pena** | 100 | 6 ya da daha uzun düz sıra (100. bölümden önce 6'lı sıra normal Pena verir) | Dokununca hedefteki en gerekli 2 rengi temizler. Bir notayla kaydırılınca o rengi ve tahtadaki en kalabalık ikinci rengi temizler. Pena ile birleşince tahtayı 2 kez temizler. |
| **Havai fişek** | 120 | 2×2 kare (120'den önce kare Amfi verir; L/T her zaman Amfi verir) | Uçar ve bir hücreye çarpar. Öncelik sırası: hedef engel, hedef renkteki taş, rastgele. Çarptığı hücreyi ve 4 komşusunu (artı şeklinde) vurur. |
| **Duman silahı** | 140 | T şekli (140'tan önce T Amfi verir) | 3×3 alandaki taşları temizler, 5×5 alandaki **engellere** birer kat vurur. |

Bu üç güç:
- bölüm metnindeki `place` satırıyla tahtaya önceden konabilir;
- Gün 3'te bölüm öncesi güçlendirme olarak seçilebilir.

### 4.5 Bölüm üretici

- 1–50 arası bölümler elle yazılmış hâlleriyle kalır.
- 51–10.000 arası bölümler `PuzzleGenerator.Generate(int number)` ile üretilir. Aynı numara her zaman aynı bölümü verir (tohum = numara).
- Üretici aşağıdaki kurallara göre bölüm kurar:
  - **Açılan içerik:**

| Bölüm | Açılan |
|---|---|
| 60 | Hoparlör kutusu |
| 80 | Buz |
| 100 | Zincir ve Süper Pena |
| 120 | Havai fişek |
| 140 | Duman |
| 160 | Kasa |
| 200 | Davul |
| 250 | Kablo |
| 300 | Bant |
| 350 | Teleport |

  - Açılış bölümü elle ayarlanmış "tanıtım şablonu"ndan gelir: kolay bir tahta, `intro` anahtarı ve yeni öğenin net bir örneği.
  - Diğer bölümler o ana kadar açılmış öğelerden 1–2 tanesini seçer.
  - **Zorluk eğrisi:** testere dişi. Her onluğun 10. bölümü zor bölümdür (mevcut `IsHard`). Ortalama zorluk 1000. bölüme kadar yavaşça artar, sonra yatay gider.
  - Ayarlanan değerler: renk sayısı (4→6), hamle sayısı, hedef miktarı ve engel yoğunluğu.
  - **Tahta şekilleri:** 12–20 hazır şekil (simetrik delikli tahtalar) arasından seçilir.
  - **Yıldız eşikleri ve ödül:** formülle hesaplanır.
- **Güvence:** editör testinde açgözlü (greedy) bir bot ilk 600 bölümü ve rastgele 200 bölümü oynar.
  - Kolay bölümlerde kazanma oranı en az %60, zor bölümlerde %15–%60 olmalı.
  - Hiçbir bölüm 0 olası hamleyle başlamamalı.
  - Eşikler bu teste göre ayarlanır.

### 4.6 Harita ve etap adları

- Harita 50'şer bölümlük **sayfalar** gösterir: "1–50", "51–100" ve devamı.
- Oyuncunun bulunduğu sayfa açılır. Yukarı ve aşağı oklarla diğer sayfalara geçilir.
- Bir anda en fazla 50 düğüm vardır.
- **Etap adları:** her 10 bölüm bir etaptır. Mevcut 5 ad + yeni ad listesi döngüyle kullanılır, numara eklenir (ör. "ARENA TOUR 12").
- **Mekan arka planları:** mevcut 2 arka plan sırayla döner.

### 4.7 Tutorial

- Her yeni öğe kendi açılış bölümünde iki aşamada öğretilir:
  1. ROKO'nun 2 sayfalık anlatımı (İngilizce ve Türkçe `Strings.txt`).
  2. Uygulamalı adım.
- Uygulamalı adım engeller için: `FindMoveTouching(predicate)` ile o engeli vuran bir hamle bulunur ve parlatılarak yaptırılır.
- Uygulamalı adım özel güçler için: güç tahtaya konur ve oyuncuya dokunarak kullandırılır.
- Anahtarlar: `box`, `ice`, `chain`, `superpick`, `firework`, `smoke`, `crate`, `drum`, `cable`, `conveyor`, `teleport`.

### 4.8 Gün 2 engelleri (kısa)

- **Kablo:** iki yan yana sütun arasındaki dikey duvar. İki hücre arasında kaydırma yapılamaz. Taş düşmesini etkilemez.
- **Bant:** her hamle bittikten sonra işaretli hücrelerdeki taşlar bir yol boyunca bir adım kayar. Ardından yeni eşleşmeler çözülür.
- **Teleport:** bir sütunun altındaki giriş, başka bir sütunun tepesindeki çıkışa bağlanır. Düşen taşlar girişten çıkışa geçer.
- **Davul:** 4.1'deki tabloya bakın.

### 4.9 Görseller

- Her yeni öğe için önce kodla çizilmiş bir görsel yapılır; oyun bununla her zaman çalışır.
- Zaman kalırsa mevcut "Painted" tarzında yapay zekayla resim üretilip `Assets/Art/Painted` altına konur.

## 5. Parça 2 – Altın Plak ekonomisi (Gün 3)

**Bakiye**
- Bakiye `GoldWallet` sınıfında, şimdilik cihazda (PlayerPrefs) tutulur.
- Kodda bakiyeye tek bir yerden erişilir; ileride sunucuya taşınması tek yerde değişiklik demek.
- İlk açılışta 100 Altın Plak verilir.

**Üst çubuk:** `❤ can  🎵 nota  💿 plak`.

**Kaybedince devam etme ekranı**
- Reklam: +5 hamle, oyun başına en fazla 2 kez.
- Plak: +5 hamle; fiyat 25, sonra 40, sonra 60 (60'tan sonra hep 60). Sınır yok.

**Bölüm öncesi güçlendirme**
- Bölüm açılış penceresinde Süper Pena, Havai fişek ve Duman seçilir.
- Seçilen güç envanterden düşer ve bölüm başında tahtaya konur.
- Envanterde yoksa plakla satın alınır.

**Mağaza (plak ile)**
- Sınırsız can: 1 saat, 3 saat ve 24 saat.
- Güçlendiriciler: tek tek ve paket.
- Sandık. Sandık ekranında içerik olasılıkları yazılı olur (Google Play kuralı).

**Mağaza (TL ile)**
- Plak paketleri ve Superstar Yolu.
- Unity IAP ile kurulur; editörde ve test mağazasında çalışır.
- Fiyatlar şimdilik yer tutucudur: Superstar ₺79,99. Paket fiyatlarını kullanıcı belirleyecek.

**Nota:** yalnızca top ve gitar satın almak için kullanılır. Can satışı nota ile kaldırılır, plak ile yapılır.

**Sandık:** sadece yoldan ve ödül olarak kazanılır, doğrudan parayla satılmaz (plakla alınabilir).

## 6. Parça 3 – Şöhret Yolu (Gün 4)

**Ana ekran baloncuğu**
- Sağ üstte **ŞÖHRET YOLU** baloncuğu bulunur.
- Baloncuk üzerinde alınmayı bekleyen ödül sayısı gösterilir.

**SP kazanımı**
- Kazanılan bölüm: 25 SP + yıldız başına 5 SP.
- Kaybedilen bölüm: 5 SP.

**Sezon yapısı**
- Sezon 60 gün sürer.
- 50 basamak vardır, basamak başına 360 SP gerekir.
- 50. basamaktan sonra her 1000 SP'de bir bonus sandık verilir.

**Ödüller**
- Bedava yol: her 5 basamakta bir sandık; 25. ve 50. basamakta büyük sandık. Diğer basamaklarda güçlendirici, nota, can ya da az miktarda plak.
- Superstar yolu: her basamakta plak ve daha iyi sandıklar.
- 50. basamağın Superstar ödülü sezona özel bir gitar skini.

**Superstar satın alma**
- Tek seferlik satın almadır.
- Sonradan alan oyuncu geçtiği basamakların Superstar ödüllerini hemen alır.

**Sezon verisi**
- Basamak listesi `Resources/Seasons.txt` dosyasında tutulur.
- İleride Remote Config'e taşınır; yeni sezon güncelleme göndermeden açılır.
- Sezon başlangıcı UTC tarihine göre sabittir: 1 Ocak 2027'den itibaren her 60 gün.

**Sezon sonu:** SP sıfırlanır. Alınmamış ödüller kaybolur; bitişe 3 gün kala bunun için bir uyarı gösterilir.

## 6.1 Netleştirmeler (kontrol sonrası)

- **Sezon başlangıcı [benim kararım]:** 1. sezon 1 Aralık 2026 UTC'de başlar, böylece final gösteriminde bir sezon açık olur. Sonraki sezonlar 60 günde bir gelir. Test için editör menüsüne "sezon saatini ileri al" seçeneği eklenir.
- **Superstar her sezon ayrı satın alınır** (kullanıcı sezonlu modeli seçti). IAP ürünü tüketilebilir (consumable) olur. Satın alma, sezon numarasıyla birlikte saklanır.
- **Bot testi [benim kararım]:**
  - Kazanma oranı tek tek bölümler için değil, 50'lik gruplar için kontrol edilir: kolay bölümlerin ortalaması en az %60, zor bölümlerin ortalaması %15–60 arasında olmalı.
  - Yeni taşlar bölüm tohumundan üretilir; bot her bölümü 3 farklı tohumla oynar.
  - Oyun sırasında ayrıca bir çözülebilirlik kontrolü yapılmaz. Mevcut karıştırma (`Match3Shuffle`) ve "en az bir olası hamle" garantisi yeterli kabul edilir.
- **Patlamalar ve bloklar [benim kararım]:**
  - Patlama alanındaki blok bir kat hasar alır.
  - Hoparlör çizgisi bloğun içinden geçip devam eder, blokta durmaz.
  - Çok hücreli kasa, bir hamlede kaç hücresine vurulursa vurulsun en fazla 1 kat kaybeder.
  - Zincir de patlama alanında kalınca kopar.
- **Süper Pena oluşumu [uygulamada karar]:** Tek hamlede düz 6'lı sıra oluşamıyor (boşluğun bir yanında her zaman hazır 3'lü kalıyor). Bu yüzden Süper Pena **5'li sıra + çapraz kesen 3'lü** (5+3, en az 7 taş) eşleşmeden çıkar. Kilitliyken bu şekil normal Pena verir.
- **Teleport [uygulamada karar]:** Düşen taşı başka sütuna aktarmak yerine, her hamleden sonra iki kapıdaki taşlar yer değiştirir. Düşme kuralları bozulmuyor; oyuncu yine "taş ışınlandı" hissini alıyor.
- **Takvim:** kullanıcı "günlere bölme, bitmeden yayınlamayız" dedi. Hiçbir parça kesilmeyecek; hepsi sırayla yapılacak.
- **Şekil kuralı:** 140. bölümden itibaren T şekli Duman verir. L şekli her zaman Amfi verir.

## 7. Sabit kurallar

- Kod ve dosya adlarında Türkçe karakter kullanılmaz; adlar PascalCase olur.
- Arayüz metinleri `Strings.txt` üzerinden gider: İngilizce anahtar, Türkçe karşılık.
- Saf mantık (tahta, üretici, cüzdan kuralları, sezon kuralları) Unity'den bağımsız yazılır ve NUnit ile test edilir.
- Sahneler kodla kurulur (`Build All Scenes`). Yeni arayüz parçaları ilgili `Editor/*Builder.cs` dosyasına eklenir.
- Commit ve push yapılmaz; kullanıcı kendisi pushlar.
- README'nin §10 bölümüne dokunulmaz.

## 8. Uygulayıcıya bırakılanlar

- Tahta görsellerinin tam boyut ve renkleri.
- Üretici formüllerinin katsayıları. Bot testiyle ayarlanacak.
- Hazır tahta şekillerinin çizimi.
- Sandık içerik tabloları.
- Pre-level seçim penceresinin yerleşimi.
