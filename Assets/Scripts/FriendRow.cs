using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Arkadas listesinde bir satir. Gelen istekte KABUL / RET, arkadasta cevrimici noktasi ve SIL butonu gorunur.
public class FriendRow : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI playerName;
    [SerializeField] private TextMeshProUGUI note;
    [SerializeField] private Image onlineDot;
    [SerializeField] private Button acceptButton;
    [SerializeField] private Button declineButton;
    [SerializeField] private Button removeButton;
    [SerializeField] private Color onlineColor = new Color(0.64f, 0.93f, 0.37f);
    [SerializeField] private Color offlineColor = new Color(1f, 1f, 1f, 0.25f);

    // Satirlar her yenilemede bastan uretilir; bu yuzden dinleyiciler bir kez eklenir.
    public void Show(FriendInfo info, bool isRequest, FriendsPanel owner)
    {
        playerName.text = OnlineService.ShortName(info.Name);
        if (note != null) note.text = Loc.T(isRequest ? "WANTS TO BE FRIENDS" : info.Online ? "ONLINE" : "OFFLINE");
        if (onlineDot != null)
        {
            onlineDot.gameObject.SetActive(!isRequest);
            onlineDot.color = info.Online ? onlineColor : offlineColor;
        }

        acceptButton.gameObject.SetActive(isRequest);
        declineButton.gameObject.SetActive(isRequest);
        removeButton.gameObject.SetActive(!isRequest);

        string id = info.Id;
        acceptButton.onClick.AddListener(() => owner.Accept(id));
        declineButton.onClick.AddListener(() => owner.Decline(id));
        removeButton.onClick.AddListener(() => owner.Remove(id));
    }
}
