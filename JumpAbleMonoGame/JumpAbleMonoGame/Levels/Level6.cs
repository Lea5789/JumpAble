using Microsoft.Xna.Framework;

namespace JumpAbleMonoGame.Levels;

/// <summary>
/// Sechstes Level: bröckelnde Inseln. Sie wackeln, sobald man darauf steht, und brechen kurz danach weg,
/// also nicht stehen bleiben. Nach 3 Sekunden sind sie wieder da. Dazu fahrende Inseln und ein Aufzug.
/// Leicht-Modus: Inseln halten doppelt so lange und sind breiter, Auffangtritt, weniger Stacheln, extra Checkpoint.
/// </summary>
public class Level6 : Level
{
    public Level6(bool easy = false) : base(easy) { }

    public override string Name => "Bröckelbrücke";
    public override int Width => 5400;
    public override Vector2 PlayerStart => new(80, GroundY - 24);

    protected override void Build()
    {
        // 1) Anlauf
        Ground(0, 700);
        CoinRow(160, 600, 3);
        Boar(450, GroundY, 150, minX: 300, maxX: 700);

        // Abgrund 700–1300: drei bröckelnde Inseln hintereinander
        Hint(560, "Bröckelnde Inseln: nicht stehen bleiben!");
        CrumblingLedge(760, 580, 100);
        CrumblingLedge(940, 580, 100);
        CrumblingLedge(1120, 580, 100);
        CoinRow(802, 540);
        CoinRow(982, 540);
        CoinRow(1162, 540);
        if (Easy) Ledge(960, 630, 60); // Auffangtritt

        // 2) Stacheln und Wildschwein
        Ground(1300, 700);
        Checkpoint(1320, GroundY);
        Spikes(1500, GroundY, Easy ? 48 : 96);
        CoinRow(1520, 560, 2);
        Boar(1750, GroundY, -150, minX: 1620, maxX: 2000);

        // Abgrund 2000–2700: fahrende Insel, dann bröckelnde
        MovingLedge(2040, 560, 100, 260, 0, 90);
        CoinRow(2200, 500, 2, 60);
        CrumblingLedge(2460, 520, 100);
        CoinRow(2502, 480);

        // 3) Oben über die bröckelnde Treppe oder unten durch die Stacheln
        Ground(2700, 900);
        Block(2850, 560, 80, 80);
        CrumblingLedge(3000, 470, 90);
        CrumblingLedge(3150, 390, 90);
        Ledge(3300, 390, 120);
        CoinRow(3032, 430);
        CoinRow(3182, 350);
        CoinRow(3320, 350, 3, 36);
        Spikes(3000, GroundY, Easy ? 120 : 280);
        Boar(3500, GroundY, -150, minX: 3440, maxX: 3600);

        // Abgrund 3600–4200: bröckelnd, Aufzug, bröckelnd
        CrumblingLedge(3660, 580, 90);
        MovingLedge(3820, 600, 100, 0, -160, 70);
        CrumblingLedge(3990, 440, 90);
        CoinRow(3697, 540);
        CoinRow(3862, 400);

        // 4) Endspurt
        Ground(4200, 1200);
        if (Easy) Checkpoint(4220, GroundY);
        Boar(4500, GroundY, -170, minX: 4400, maxX: 4800);
        Boar(4700, GroundY, 170, minX: 4400, maxX: 4800);
        CoinRow(4520, 560, 4);
        if (!Easy) Spikes(4900, GroundY, 96);
        Spikes(5080, GroundY, Easy ? 48 : 96);
        Finish(5280, GroundY);
    }
}
