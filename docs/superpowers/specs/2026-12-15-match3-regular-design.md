# NORMAL mod: nota eşleştirme (match-3) — tasarım

Tarih: 2026-12-15. Durum: kullanıcı onayladı ("Aynen öyle").

## Neden

NORMAL moddaki koşu bölümleri bir süre sonra birbirine benziyor ve sıkıyor. Oyuncunun MACERA'nın
yanında her gün dönüp oynayacağı, bölüm bölüm ilerlenen bir mod istiyoruz. İlham kaynağı türün
kendisi (Candy Crush, Royal Match): eşleştirme tatmini, harita, hamle sınırı, engeller. Taşlar,
engeller, karakterler ve isimler tamamen LEAPLINE'a ait ve müzik temalı; başka oyunun görseli,
karakteri ya da bölümü kopyalanmaz.

## Hedefler

- 8×8 tahtada renkli nota taşları; yan yana iki taşı kaydırıp yer değiştirme, 3+ aynı renk patlar,
  üstten yenileri düşer, zincirleme patlamalar.
- Güçlendirmeler:
  - 4'lü düz eşleşme → **hoparlör**: eşleşmenin yönüne göre bir satırı ya da sütunu temizler.
  - L / T eşleşme → **amfi**: 3×3 patlatır.
  - 5'li düz eşleşme → **altın pena**: kaydırıldığı taşın rengindeki tüm taşları siler.
  - İki güçlendirme birbirine kaydırılınca birleşik, daha büyük etki.
- Bölüm hedefi + hamle sınırı. Hedef türleri: **renk toplama** ("20 kırmızı nota") ve **engel kırma**.
- İlk engel: **sahne perdesi** — bir karenin üstünü kapatır, yanında eşleşme/patlama olunca açılır.
  Sonradan müzikle ilgili başka engeller eklenebilecek şekilde genel bir engel yapısı.
- Bölüm bitince kalan hamleler bonus patlamalara dönüşür; yıldızlar puan eşiklerine göre (1–3).
- Hamle kalmazsa ve olası hamle yoksa tahta karıştırılır (hiç kilitlenmez).
- **Canlar**: en fazla 10; kaybedince 1 gider, kazanınca gitmez; her 45 dakikada 1 dolar.
  Üst çubukta can + dolma süresi. Mağazada "canları doldur" ve "1 saat sınırsız can" (Nota ile).
  Can yoksa NORMAL bölüm başlamaz, mağazaya yönlendirir. Canlar sadece NORMAL modda; MACERA serbest.
- 50 yeni bölüm, bir yazı dosyasında elle ayarlanır (tahta şekli, renk sayısı, hedef, hamle,
  engeller, yıldız eşikleri). Yeni mekanikler sırayla gelir.
- Mevcut bölüm haritası, bölüm kartı, yıldızlar, Nota parası, dil sistemi aynen kullanılır.

## Hedef dışı (şimdilik)

- Alttan düşen eşya hedefleri, ek engeller (sonradan eklenecek; yapı buna açık olacak).
- Karakterin yeni özellik anlatımı (ilk açılış/öğretici adımında yapılacak; bu iş sadece bir
  "yeni mekanik geldi" kancası bırakır).
- Hikâye sekmesi ve piyanonun oraya taşınması.
- Gerçek para ile satış.

## Olmaması gerekenler

- Başka bir oyunun görselini, karakterini, ismini ya da bölümlerini tekrar etmek.
- Tahtanın oynanacak hamle kalmadan takılı kalması.
- MACERA modunun bozulması (koşu kodu MACERA için kalır).

## Kısıtlar

- Unity 6, URP, uGUI, TMP, DOTween; 1080×1920 dikey ekran; tüm sahneler kod ile kurulur
  (Tools > LEAPLINE > Build All Scenes); görseller kodla üretilir.
- Kod ve dosya adlarında Türkçe karakter yok; PascalCase; görseller `UI_Tur_Amac.png`.
- Yazılar dil tablosundan (Loc / Strings.txt).
- Kayıtlar PlayerPrefs (PlayerData).

## Yaklaşımlar

1. **Eşleştirme mantığı saf C# sınıfında, görünüm ayrı (seçilen).** Tahta kuralları (eşleşme bulma,
   güçlendirme üretme, düşme, karıştırma) Unity'den bağımsız bir sınıfta; uGUI görünümü sadece
   sonuçları canlandırır. Kurallar editörde test edilebilir, animasyon kurallardan ayrı ayarlanır.
2. Her taş kendi MonoBehaviour'unda mantık + görünüm. Hızlı başlar ama zincirleme patlamalarda
   zamanlama hataları ve test zorluğu doğurur.
3. Hazır bir match-3 paketi. İndirme gerektirir, görünüm ve kurallar bize uymaz.

Seçim 1: kurallar test edilebilir, sonradan engel ve güçlendirme eklemek kolay.

## Kullanıcının kararları

- NORMAL mod tamamen eşleştirme oyunu olur; eski 50 şarkılı bölüm kullanımdan çıkar.
- Hedef türleri: toplama + engel kırma (seçenek B).
- Güçlendirme isimleri: pena, amfi, hoparlör.
- Can sistemi: 10 can, kayıpta -1, 45 dakikada dolum, mağazada dolum ve 1 saat sınırsız.
- İlk engel fikri: sahne perdesi, yanında patlama olunca açılır; sonra müzikle ilgili başkaları.

## Uygulayıcıya kalanlar

- Taş görselleri, renkler, animasyon süreleri, puan değerleri.
- Mağaza fiyatları (Nota), bölüm sayıları ve zorluk eğrisi.
- Eski şarkı bölümü kodunun ne kadarının silineceği (MACERA'yı bozmadan).
