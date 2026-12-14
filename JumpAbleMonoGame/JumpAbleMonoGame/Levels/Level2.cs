using Microsoft.Xna.Framework;

namespace JumpAbleMonoGame.Levels;

/// <summary>
/// Zweites Level: viele Stacheln, Wildschwein auf einer schwebenden Plattform.
/// Abgründe bis 210 px (Sprungweite ca. 230 px).
/// Leicht-Modus: Hilfsplattformen, schmalere Stachelfelder, breitere Tritte, extra Checkpoint.
/// </summary>
public class Level2 : Level
{
    public Level2(bool easy = false) : base(easy) { }

    public override string Name => "Stachelpfad";
    public override int Width => 4600;
    public override Vector2 PlayerStart => new(80, GroundY - 24);

    protected override void Build()
    {
        int step = Easy ? 120 : 60;

        // 1) Stachelfeld unter einer Plattform, schnelles Wildschwein
        Ground(0, 800);
        CoinRow(200, 600, 3);
        Spikes(380, GroundY, Easy ? 48 : 96);
        Ledge(520, 520, 100);
        CoinRow(540, 480, 2, 40);
        Boar(650, GroundY, 150, minX: 500, maxX: 800);

        // Abgrund 800–1000
        CoinRow(880, 520, 2);
        if (Easy) Ledge(860, 600, 80);

        // 2) Breites Stachelfeld, Wildschwein an der Kante
        Ground(1000, 640);
        Ledge(1120, 520, 120);
        CoinRow(1140, 480, 3);
        Spikes(1250, GroundY, Easy ? 80 : 150);
        Boar(1500, GroundY, -160, minX: 1420, maxX: 1640);

        // Abgrund 1640–2300 mit schmalen Trittplattformen auf und ab
        Ledge(1800, 560, step);
        Ledge(1980, 470, step);
        Ledge(2140, 560, step);
        CoinRow(1822, 520);
        CoinRow(2002, 430);
        CoinRow(2162, 520);

        // 3) Säule, dahinter Stacheln, Wildschwein bis zur Kante
        Ground(2300, 700);
        Checkpoint(2320, GroundY);
        Block(2480, 560, 60, 80);
        CoinRow(2502, 520);
        Spikes(2540, GroundY, Easy ? 70 : 140);
        Boar(2800, GroundY, 170, minX: 2700, maxX: 3000);

        // Abgrund 3000–3210
        CoinRow(3090, 520);
        if (Easy) Ledge(3070, 600, 80);

        // 4) Endspurt: Wildschwein auf der Plattform, Stacheln am Boden
        Ground(3210, 1390);
        if (Easy) Checkpoint(3230, GroundY);
        Ledge(3400, 520, 140);
        Boar(3460, 520, 90);
        CoinRow(3420, 480, 3);
        if (!Easy) Spikes(3570, GroundY, 64);
        Spikes(3700, GroundY, Easy ? 48 : 96);
        Boar(3950, GroundY, -170, minX: 3850, maxX: 4250);
        CoinRow(4000, 560, 3);
        if (!Easy) Spikes(4300, GroundY, 64);
        Finish(4480, GroundY);
    }
}
