using Microsoft.Xna.Framework;

namespace JumpAbleMonoGame.Levels;

/// <summary>
/// Fünftes Level, Finale: alles aus den Leveln davor. Treppe zur hohen Insel, zwei Aufzüge,
/// drei fahrende Inseln hintereinander, Wildschweine auf Inseln und am Boden.
/// Leicht-Modus: breitere, langsamere Inseln, Auffangtritt, weniger Stacheln, extra Checkpoint.
/// </summary>
public class Level5 : Level
{
    public Level5(bool easy = false) : base(easy) { }

    public override string Name => "Gipfelsturm";
    public override int Width => 6000;
    public override Vector2 PlayerStart => new(80, GroundY - 24);

    protected override void Build()
    {
        // 1) Start mit Stacheln und Wildschwein
        Ground(0, 800);
        CoinRow(160, 600, 3);
        if (!Easy) Spikes(320, GroundY, 64);
        Boar(560, GroundY, 150, minX: 420, maxX: 800);

        // Abgrund 800–1250: schnelle Insel
        MovingLedge(840, 560, 100, 250, 0, 110);
        CoinRow(960, 500, 3, 50);

        // 2) Treppe hoch zur Insel über dem Stachelfeld
        Ground(1250, 700);
        Checkpoint(1270, GroundY);
        Block(1450, 560, 80, 80);
        Block(1530, 480, 80, 160);
        CoinRow(1562, 440);
        Ledge(1700, 400, 120);
        CoinRow(1716, 360, 3, 36);
        Spikes(1620, GroundY, Easy ? 100 : 200);
        Boar(1880, GroundY, -140, minX: 1830, maxX: 1950);

        // Abgrund 1950–2700: Aufzug, Tritt, Insel
        MovingLedge(2000, 600, 100, 0, -200, 70);
        CoinRow(2042, 340);
        Ledge(2160, 380, 80);
        MovingLedge(2300, 420, 100, 240, 0, 100);
        CoinRow(2400, 380, 3, 60);

        // 3) Wildschwein auf der Insel, Stacheln darunter
        Ground(2700, 1000);
        Spikes(2850, GroundY, Easy ? 48 : 96);
        Ledge(3000, 520, 160);
        Boar(3060, 520, 80);
        CoinRow(3020, 480, 4, 36);
        Spikes(3200, GroundY, Easy ? 80 : 160);
        Boar(3500, GroundY, -170, minX: 3400, maxX: 3700);

        // Abgrund 3700–4500: Insel, Aufzug, Insel
        MovingLedge(3740, 560, 90, 200, 0, 120);
        CoinRow(3880, 500);
        if (Easy) Ledge(3990, 630, 70); // Auffangtritt
        MovingLedge(4080, 600, 90, 0, -160, 80);
        CoinRow(4117, 400);
        // Gleicher Takt wie der Aufzug (2 s je Richtung), startet aber am fernen Ende:
        // Kommt der Aufzug oben an, steht die Insel direkt daneben.
        MovingLedge(4380, 420, 90, -160, 0, 80);
        CoinRow(4300, 380, 2, 60);

        // 4) Endspurt mit zwei Wildschweinen und Säule
        Ground(4500, 1500);
        if (Easy) Checkpoint(4520, GroundY);
        Boar(4800, GroundY, -170, minX: 4700, maxX: 5150);
        Boar(5000, GroundY, 170, minX: 4700, maxX: 5150);
        CoinRow(4850, 560, 4);
        Block(5200, 560, 60, 80);
        CoinRow(5222, 520);
        if (!Easy) Spikes(5260, GroundY, 120);
        Spikes(5500, GroundY, Easy ? 48 : 96);
        Finish(5880, GroundY);
    }
}
