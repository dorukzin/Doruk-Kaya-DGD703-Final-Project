using System.Collections.Generic;

// Yeni ogenin tanitildigi bolumler: elle ayarlanmis kolay tahtalar (bolum metni bicimi; level/unlock satirlarini uretici ekler).
public static class PuzzleIntroLevels
{
    public static readonly Dictionary<int, string> Templates = new Dictionary<int, string>
    {
        { 60,
            "title SPEAKER STACK\nmoves 24\ncolors 4\ngoal box 6\nintro box\nboard\n" +
            "........\n........\n........\n..B..B..\n........\n.B.KK.B.\n........\n........\n" },
        { 80,
            "title COLD STAGE\nmoves 24\ncolors 4\ngoal ice 12\nintro ice\nboard\n" +
            "........\n........\n........\n..IIII..\n..IJJI..\n..IIII..\n........\n........\n" },
        { 100,
            "title CHAINED UP\nmoves 26\ncolors 5\ngoal chain 10\nintro chain\nboard\n" +
            "........\n........\n.ZZ..ZZ.\n..Z..Z..\n..ZZZZ..\n........\n........\n........\n" },
        { 101,
            "title SUPER PICK\nmoves 22\ncolors 5\ngoal collect red 30\ngoal collect blue 30\nintro superpick\nplace superpick 3 3\nboard\n" +
            "........\n........\n........\n........\n........\n........\n........\n........\n" },
        { 120,
            "title FIREWORKS\nmoves 22\ncolors 5\ngoal box 4\nintro firework\nplace firework 3 3\nboard\n" +
            ".B....B.\n........\n........\n........\n........\n........\n........\n.B....B.\n" },
        { 140,
            "title SMOKE SHOW\nmoves 22\ncolors 5\ngoal curtain 12\nintro smoke\nplace smoke 3 3\nboard\n" +
            "........\n........\n..CCCC..\n..C..C..\n..C..C..\n..CCCC..\n........\n........\n" },
        { 160,
            "title ROAD CASE\nmoves 24\ncolors 5\ngoal box 3\nintro crate\nboard\n" +
            "........\n........\n.B....B.\n...XX...\n...XX...\n........\n........\n........\n" },
        { 200,
            "title DRUM ROLL\nmoves 22\ncolors 5\ngoal collect yellow 26\nintro drum\nboard\n" +
            "........\n........\n........\n...R....\n........\n....R...\n........\n........\n" },
        { 250,
            "title LIVE WIRE\nmoves 22\ncolors 5\ngoal collect red 26\nintro cable\nwall 3 2\nwall 3 3\nwall 3 4\nwall 3 5\nboard\n" +
            "........\n........\n........\n........\n........\n........\n........\n........\n" },
        { 300,
            "title MOVING STAGE\nmoves 22\ncolors 5\ngoal collect blue 26\nintro conveyor\nconveyor 0 3 1 3 2 3 3 3 4 3 5 3 6 3 7 3\nboard\n" +
            "........\n........\n........\n........\n........\n........\n........\n........\n" },
        { 350,
            "title BACKSTAGE DOOR\nmoves 22\ncolors 5\ngoal collect green 26\nintro teleport\nteleport 0 0 7 7\nteleport 7 0 0 7\nboard\n" +
            "........\n........\n........\n........\n........\n........\n........\n........\n" },
    };
}
