using System.Collections.Generic;

// Odul turleri (sandik, Sohret Yolu, magaza).
public enum RewardKind { Notes, Plates, Lives, Unlimited, SuperPick, Firework, Smoke, Chest, Guitar }

// Sandik boyu: kucuk (bedava yol), buyuk (25. ve 50. basamak), super (Superstar yolu).
public enum ChestType { Small = 1, Big = 2, Super = 3 }

public struct Reward
{
    public RewardKind Kind;
    public int Amount;   // Chest icin ChestType, Guitar icin gitar numarasi, Unlimited icin dakika

    public Reward(RewardKind kind, int amount) { Kind = kind; Amount = amount; }

    public override string ToString() => Kind + ":" + Amount;
}

// Altin Plak ekonomisinin saf kurallari (Unity'siz, testli). Fiyatlar tek yerde durur.
public static class GoldRules
{
    public const int StartGold = 100;

    // Kaybedince plakla devam: 25, 40, sonra hep 60.
    public static int ContinuePrice(int platesContinuesUsed) =>
        platesContinuesUsed <= 0 ? 25 : platesContinuesUsed == 1 ? 40 : 60;

    public const int RefillPrice = 20;

    public static readonly int[] UnlimitedHours = { 1, 3, 24 };
    public static int UnlimitedPrice(int hours) => hours <= 1 ? 30 : hours <= 3 ? 70 : 200;

    public static int BoosterPrice(RewardKind kind) =>
        kind == RewardKind.SuperPick ? 40 : kind == RewardKind.Smoke ? 30 : 25;

    // Bes'li paket dort fiyatina.
    public static int BoosterPackPrice(RewardKind kind) => BoosterPrice(kind) * 4;
    public const int BoosterPackSize = 5;

    public static int ChestPrice(ChestType type) => type == ChestType.Small ? 50 : type == ChestType.Big ? 120 : 250;

    // TL ile satilan plak paketleri (fiyatlar yer tutucu; magaza fiyati Play Console'dan gelir).
    public struct PlatePack
    {
        public string ProductId;
        public int Plates;
        public string PriceLabel;
    }

    public static readonly PlatePack[] PlatePacks =
    {
        new PlatePack { ProductId = "plates_120", Plates = 120, PriceLabel = "₺29,99" },
        new PlatePack { ProductId = "plates_350", Plates = 350, PriceLabel = "₺79,99" },
        new PlatePack { ProductId = "plates_800", Plates = 800, PriceLabel = "₺159,99" },
        new PlatePack { ProductId = "plates_2000", Plates = 2000, PriceLabel = "₺349,99" },
    };

    public const string SuperstarProductId = "superstar_pass";
    public const string SuperstarPriceLabel = "₺79,99";

    // Ayni sezonda Superstar zaten acikken (iki cihaz / gec teslim) odenen tutar bos gitmesin: plak olarak verilir.
    public const int SuperstarRefundPlates = 350;

    public static readonly RewardKind[] Boosters = { RewardKind.SuperPick, RewardKind.Firework, RewardKind.Smoke };
}
