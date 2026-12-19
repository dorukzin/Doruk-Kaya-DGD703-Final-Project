using UnityEngine;

public enum Sfx
{
    Hop,
    Spark,
    Hit,
    Click,
    PowerUp,
    GameOver,
    Countdown,
    Go,
    SpeedUp,
    ShieldBreak,
    NewLane,
    Land,
    Buy,
    Deny,
    PianoNote,
    PianoHammer,
    PianoChord
}

// Oyundaki butun seslerin listesi. Assets/Resources/AudioLibrary.asset olarak durur,
// AudioManager oyun basinda buradan yukler. Sesler Tools > LEAPLINE > Build All Scenes ile uretilir.
[CreateAssetMenu(fileName = "AudioLibrary", menuName = "LEAPLINE/Audio Library")]
public class AudioLibrary : ScriptableObject
{
    public AudioClip music;
    [Tooltip("ADVENTURE kosusunda calan hizli rock.")]
    public AudioClip adventureMusic;
    [Tooltip("Sfx enum sirasiyla ayni sirada olmali.")]
    public AudioClip[] effects;

    public AudioClip Get(Sfx sfx)
    {
        int index = (int)sfx;
        return effects != null && index < effects.Length ? effects[index] : null;
    }
}
