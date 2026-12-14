using UnityEngine;
using UnityEngine.UI;

// Lazer engelin canli gorunmesi: isinin beyaz cekirdegi hizli titrer,
// pembe isin hafifce kalinlasip incelir, etraftaki glow nabiz gibi atar.
public class LaserBeam : MonoBehaviour
{
    [SerializeField] private Graphic core;
    [SerializeField] private RectTransform beam;
    [SerializeField] private Graphic glow;
    [SerializeField] private float flickerSpeed = 18f;

    private float seed;
    private float beamHeight;
    private float coreAlpha;
    private float glowAlpha;

    private void Awake()
    {
        seed = Random.value * 100f;
        beamHeight = beam.sizeDelta.y;
        coreAlpha = core.color.a;
        glowAlpha = glow.color.a;
    }

    private void Update()
    {
        float t = Time.time * flickerSpeed;
        float flicker = Mathf.PerlinNoise(t, seed);
        SetAlpha(core, coreAlpha * (0.6f + 0.4f * flicker));
        SetAlpha(glow, glowAlpha * (0.7f + 0.6f * flicker));
        beam.sizeDelta = new Vector2(beam.sizeDelta.x, beamHeight * (0.75f + 0.5f * Mathf.PerlinNoise(seed, t * 0.6f)));
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
