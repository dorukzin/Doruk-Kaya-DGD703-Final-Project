using UnityEngine;

// Odul ikonlari (sahnede bir tane; Sohret Yolu, sandik ekrani ve magaza kullanir).
public class RewardIcons : MonoBehaviour
{
    public static RewardIcons Instance { get; private set; }

    [SerializeField] private Sprite notes;
    [SerializeField] private Sprite plates;
    [SerializeField] private Sprite lives;
    [SerializeField] private Sprite unlimited;
    [SerializeField] private Sprite superPick;
    [SerializeField] private Sprite firework;
    [SerializeField] private Sprite smoke;
    [SerializeField] private Sprite chestSmall;
    [SerializeField] private Sprite chestBig;
    [SerializeField] private Sprite chestSuper;
    [SerializeField] private Sprite guitar;

    private void Awake() => Instance = this;

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public Sprite Plate => plates;

    public Sprite Chest(ChestType t) => t == ChestType.Small ? chestSmall : t == ChestType.Big ? chestBig : chestSuper;

    public Sprite For(Reward r) => r.Kind == RewardKind.Chest ? Chest((ChestType)r.Amount) : For(r.Kind);

    public Sprite For(RewardKind k)
    {
        switch (k)
        {
            case RewardKind.Notes: return notes;
            case RewardKind.Plates: return plates;
            case RewardKind.Lives: return lives;
            case RewardKind.Unlimited: return unlimited;
            case RewardKind.SuperPick: return superPick;
            case RewardKind.Firework: return firework;
            case RewardKind.Smoke: return smoke;
            case RewardKind.Chest: return chestSmall;
            default: return guitar;
        }
    }
}
