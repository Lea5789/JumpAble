using Microsoft.Xna.Framework;

namespace JumpAbleMonoGame.Levels;

/// <summary>
/// Drittes Level: weite Abgründe, sehr schmale Tritte, lange Stachelfelder, nur ein Checkpoint.
/// Abgründe bis 210 px (Sprungweite ca. 230 px).
/// Leicht-Modus: Hilfsplattformen, kürzere Stachelfelder, breitere Tritte, extra Checkpoint.
/// </summary>
public class Level3 : Level
{
    public Level3(bool easy = false) : base(easy) { }

    public override string Name => "Abgrundtal";
    public override int Width => 5200;
    public override Vector2 PlayerStart => new(80, GroundY - 24);

    protected override void Build()
    {
        int step = Easy ? 110 : 50;

        // 1) Stacheln und schnelles Wildschwein gleich am Start
        Ground(0, 700);
        CoinRow(150, 600, 3);
        if (!Easy) Spikes(250, GroundY, 48);
        Boar(450, GroundY, 170, minX: 320, maxX: 700);

        // Abgrund 700–910
        CoinRow(790, 520);
        if (Easy) Ledge(770, 600, 80);

        // 2) Zwei Stachelfelder
        Ground(910, 560);
        Spikes(1020, GroundY, Easy ? 64 : 96);
        CoinRow(1050, 540);
        Spikes(1220, GroundY, Easy ? 64 : 96);
        CoinRow(1250, 540);

        // Abgrund 1470–1680
        if (Easy) Ledge(1540, 600, 80);

        // 3) Hohe Plattform über langem Stachelfeld, zwei Wildschweine dahinter
        Ground(1680, 760);
        Checkpoint(1700, GroundY);
        Block(1820, 540, 60, 100);
        Ledge(1960, 440, 140);
        CoinRow(1980, 400, 4, 30);
        Spikes(1900, GroundY, Easy ? 120 : 280);
        Boar(2250, GroundY, -170, minX: 2190, maxX: 2440);
        Boar(2350, GroundY, 170, minX: 2190, maxX: 2440);

        // Abgrund 2440–3100 mit sehr schmalen Trittplattformen
        Ledge(2600, 560, step);
        Ledge(2780, 480, step);
        Ledge(2950, 560, step);
        CoinRow(2617, 520);
        CoinRow(2797, 440);
        CoinRow(2967, 520);

        // 4) Endspurt ohne Checkpoint: Stacheln, Wildschweine, Säule
        Ground(3100, 2100);
        if (Easy) Checkpoint(3120, GroundY);
        Spikes(3250, GroundY, Easy ? 64 : 128);
        Boar(3500, GroundY, -180, minX: 3400, maxX: 3800);
        Ledge(3600, 520, 120);
        Boar(3640, 520, 100);
        CoinRow(3620, 480, 3);
        Spikes(3900, GroundY, Easy ? 96 : 160);
        Boar(4200, GroundY, 180, minX: 4100, maxX: 4500);
        Block(4600, 540, 60, 100);
        CoinRow(4622, 500);
        if (!Easy) Spikes(4660, GroundY, 160);
        Finish(5080, GroundY);
    }
}
