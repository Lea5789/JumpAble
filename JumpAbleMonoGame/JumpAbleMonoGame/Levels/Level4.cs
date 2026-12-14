using Microsoft.Xna.Framework;

namespace JumpAbleMonoGame.Levels;

/// <summary>
/// Viertes Level: fahrende Inseln über breiten Abgründen, ein Aufzug nach oben, Wildschweine dazwischen.
/// Wer auf einer fahrenden Insel steht, fährt mit. Die Abgründe sind ohne Insel zu breit zum Springen.
/// Leicht-Modus: breitere, langsamere Inseln, weniger Stacheln, extra Checkpoint.
/// </summary>
public class Level4 : Level
{
    public Level4(bool easy = false) : base(easy) { }

    public override string Name => "Fahrende Inseln";
    public override int Width => 5200;
    public override Vector2 PlayerStart => new(80, GroundY - 24);

    protected override void Build()
    {
        // 1) Anlauf mit Wildschwein
        Ground(0, 700);
        CoinRow(180, 600, 3);
        Boar(450, GroundY, 140, minX: 320, maxX: 700);

        // Abgrund 700–1300: fahrende Insel nach rechts
        Hint(560, "Stell dich auf die fahrende Insel, sie nimmt dich mit");
        MovingLedge(740, 560, 120, 320, 0, 90);
        CoinRow(900, 500, 3, 60);

        // 2) Stacheln und Wildschwein
        Ground(1300, 600);
        Checkpoint(1320, GroundY);
        Spikes(1500, GroundY, Easy ? 48 : 96);
        CoinRow(1520, 560, 2);
        Boar(1750, GroundY, -150, minX: 1620, maxX: 1900);

        // Abgrund 1900–2600: Aufzug nach oben, feste Insel, fahrende Insel zurück zum Boden
        MovingLedge(1950, 600, 100, 0, -180, 60);
        CoinRow(1992, 360);
        Ledge(2110, 400, 110);
        CoinRow(2130, 360, 3);
        MovingLedge(2280, 440, 100, 200, 0, 80);
        CoinRow(2420, 400);

        // 3) Säule, Wildschwein auf der Insel, Stacheln am Boden
        Ground(2600, 900);
        Block(2760, 560, 60, 80);
        CoinRow(2782, 520);
        if (!Easy) Spikes(2820, GroundY, 120);
        Ledge(3020, 520, 160);
        Boar(3080, 520, 80);
        CoinRow(3040, 480, 4, 36);
        Spikes(3260, GroundY, Easy ? 48 : 96);
        Boar(3420, GroundY, -160, minX: 3360, maxX: 3500);

        // Abgrund 3500–4100: zwei fahrende Inseln hintereinander
        MovingLedge(3540, 560, 100, 220, 0, 100);
        CoinRow(3700, 500);
        if (Easy) Ledge(3780, 620, 80); // Auffangtritt unter den Inseln
        MovingLedge(3910, 600, 100, 0, -140, 70);
        CoinRow(3952, 420);

        // 4) Endspurt
        Ground(4100, 1100);
        if (Easy) Checkpoint(4120, GroundY);
        Spikes(4300, GroundY, Easy ? 48 : 128);
        Boar(4600, GroundY, 170, minX: 4480, maxX: 4900);
        CoinRow(4640, 560, 3);
        if (!Easy) Spikes(4950, GroundY, 64);
        Finish(5080, GroundY);
    }
}
