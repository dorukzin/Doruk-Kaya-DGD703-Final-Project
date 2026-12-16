using DG.Tweening;
using UnityEngine;

// Bulmaca efektleri (dusme, dans, kalp atisi) ayni anda yuzlerce tween acabiliyor.
// Kapasiteyi oyun basinda ayarla: oyun ortasinda buyutme takilmasi ve uyarisi olmasin.
public static class TweenSetup
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        DOTween.SetTweensCapacity(800, 200);
    }
}
