using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

// Oyun acilisi: ZINGAMES intro videosu bir kez oynar, sonra yukleme (Splash) sahnesi acilir.
// Ekrana dokununca atlanir; video yoksa ya da takilirsa en gec birkac saniyede gecer.
public class IntroVideo : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private VideoPlayer player;
    [SerializeField] private RawImage screen;
    [SerializeField] private string nextSceneName = "Splash";
    [SerializeField] private float maxWait = 6f;

    private RenderTexture target;
    private bool leaving;
    private float started;

    private void Start()
    {
        started = Time.unscaledTime;
        if (player == null || player.clip == null) { Leave(); return; }
        var clip = player.clip;
        target = new RenderTexture((int)clip.width, (int)clip.height, 0);
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = target;
        if (screen != null)
        {
            screen.texture = target;
            screen.color = Color.white;
            var fit = screen.GetComponent<AspectRatioFitter>();
            if (fit != null) fit.aspectRatio = (float)clip.width / clip.height;
        }
        player.isLooping = false;
        player.loopPointReached += _ => Leave();
        player.errorReceived += (_, __) => Leave();
        player.Play();
    }

    private void Update()
    {
        if (!leaving && Time.unscaledTime - started > Mathf.Max(maxWait, player != null && player.clip != null ? (float)player.clip.length + 1.5f : 0f))
            Leave();
    }

    public void OnPointerClick(PointerEventData e) => Leave();

    private void Leave()
    {
        if (leaving) return;
        leaving = true;
        SceneManager.LoadScene(nextSceneName);
    }

    private void OnDestroy()
    {
        if (target != null) target.Release();
    }
}
