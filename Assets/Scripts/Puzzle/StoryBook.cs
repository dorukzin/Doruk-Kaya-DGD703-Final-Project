using System;

// Hikaye: 10 perde. Her 5 bolumde (seviye) bir perde acilir; ilk okuyuşta Nota odulu verir.
// Metinler Ingilizce anahtardir, Turkcesi Strings.txt'de.
public static class StoryBook
{
    public const int ActCount = 10;
    public const int LevelsPerAct = 5;

    private static readonly string[] Titles =
    {
        "THE OLD SHOP",
        "FIRST CHORD",
        "THE BROKEN AMP",
        "THE RIVAL BAND",
        "THE POSTER",
        "A NEW STAGE",
        "STAGE FRIGHT",
        "ENCORE!",
        "THE GOLDEN LETTER",
        "ON THE ROAD",
    };

    private static readonly string[] Texts =
    {
        "Rain is pouring, so you duck into a dusty old music shop. Behind the counter, ROKO is tuning a guitar. \"Hey boss! You look like you can play. Want to try?\"",
        "ROKO hands you a beat-up guitar. \"The notes in here are all tangled up. Line them up three in a row and this place will sing again!\"",
        "The old amp in the corner coughs, crackles and roars back to life. People stop at the window. ROKO grins: \"Told you, boss. Music pulls people in.\"",
        "A shiny band walks in and laughs at your old guitar. ROKO cracks his knuckles: \"No fighting, boss. Let the strings do the talking.\"",
        "A poster flutters on the door: MINI CONCERT HALL - OPEN STAGE NIGHT! ROKO pins it on the wall. \"Boss, this one has our name on it.\"",
        "The Mini Concert Hall smells of velvet and popcorn. The curtains are shut tight. ROKO whispers: \"Let's open them, one chord at a time.\"",
        "Your hands shake before the first song. ROKO taps your shoulder: \"Everyone shakes, boss. Then the first note lands and you forget all about it.\"",
        "The crowd claps along and someone shouts ENCORE! ROKO is dancing behind the speakers like nobody is watching.",
        "A golden envelope arrives: an invitation to the BIG SUMMER FESTIVAL. ROKO reads it three times. \"Boss... we're going big.\"",
        "You pack the guitar, ROKO packs way too many snacks. The road to the festival starts tomorrow. \"New stages are coming, boss. Keep playing!\"",
    };

    public static int UnlockAt(int act) => act * LevelsPerAct;
    public static bool IsUnlocked(int act, int levelsBeaten) => levelsBeaten >= UnlockAt(act);
    public static int LevelsToGo(int act, int levelsBeaten) => Math.Max(0, UnlockAt(act) - levelsBeaten);
    public static int Reward(int act) => 50 + 25 * act;
    public static string Title(int act) => Titles[act];
    public static string Text(int act) => Texts[act];
}
