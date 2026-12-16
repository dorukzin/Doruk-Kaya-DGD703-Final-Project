using System;
using UnityEngine;

// ALTIN PLAK kasasi (premium para birimi). Bakiyeye sadece buradan erisilir: ileride sunucuya tasimak tek yerde degisiklik.
// Ilk acilista GoldRules.StartGold (100) plak verilir.
public static class GoldWallet
{
    private const string Key = "GoldPlates";
    private const string GrantedKey = "GoldPlatesGranted";

    public static event Action Changed;

    public static int Plates
    {
        get
        {
            if (PlayerPrefs.GetInt(GrantedKey, 0) == 0)
            {
                PlayerPrefs.SetInt(GrantedKey, 1);
                PlayerPrefs.SetInt(Key, PlayerPrefs.GetInt(Key, 0) + GoldRules.StartGold);
                PlayerPrefs.Save();
            }
            return PlayerPrefs.GetInt(Key, 0);
        }
    }

    public static void Add(int amount)
    {
        if (amount <= 0) return;
        PlayerPrefs.SetInt(Key, Plates + amount);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public static bool TrySpend(int amount)
    {
        if (amount < 0 || Plates < amount) return false;
        PlayerPrefs.SetInt(Key, Plates - amount);
        PlayerPrefs.Save();
        Changed?.Invoke();
        return true;
    }
}

// Guclendirici envanteri (Super Pena, Havai Fisek, Duman) ve bolum oncesi secim.
public static class Boosters
{
    private const string Prefix = "Booster_";

    public static event Action Changed;

    public static int Count(RewardKind kind) => PlayerPrefs.GetInt(Prefix + kind, 0);

    public static void Add(RewardKind kind, int n)
    {
        if (n <= 0) return;
        PlayerPrefs.SetInt(Prefix + kind, Count(kind) + n);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public static bool TryUse(RewardKind kind)
    {
        if (Count(kind) <= 0) return false;
        PlayerPrefs.SetInt(Prefix + kind, Count(kind) - 1);
        PlayerPrefs.Save();
        Changed?.Invoke();
        return true;
    }

    // Bolum karti acikken secilenler; bolum basinda tahtaya konur ve envanterden duser.
    private static readonly bool[] selected = new bool[3];

    public static bool IsSelected(RewardKind kind) => selected[Index(kind)];

    public static void SetSelected(RewardKind kind, bool on) => selected[Index(kind)] = on;

    public static void ClearSelection() { for (int i = 0; i < selected.Length; i++) selected[i] = false; }

    private static int Index(RewardKind kind) => kind == RewardKind.SuperPick ? 0 : kind == RewardKind.Firework ? 1 : 2;

    // Bolum basinda cagrilir: secili ve envanterde olanlari dusurur, tahtaya konacak guclendirmeleri verir.
    public static System.Collections.Generic.List<Special> TakeSelected()
    {
        var list = new System.Collections.Generic.List<Special>();
        foreach (RewardKind kind in GoldRules.Boosters)
            if (IsSelected(kind) && TryUse(kind)) list.Add(ToSpecial(kind));
        ClearSelection();
        return list;
    }

    public static Special ToSpecial(RewardKind kind) =>
        kind == RewardKind.SuperPick ? Special.SuperPick : kind == RewardKind.Firework ? Special.Firework : Special.Smoke;

    // Guclendirici o oyuncu icin acildi mi (ilgili bolume gelmis olmali).
    public static bool IsUnlocked(RewardKind kind, int unlockedLevel) => unlockedLevel >= UnlockLevel(kind);

    public static int UnlockLevel(RewardKind kind) =>
        kind == RewardKind.SuperPick ? 101 : kind == RewardKind.Firework ? 120 : 140;
}
