using Microsoft.Xna.Framework;

namespace JumpAbleMonoGame.Levels;

/// <summary>
/// Erstes Level, 5 Abschnitte getrennt durch Abgründe.
/// Sprungweite des Spielers: ca. 140 px hoch, ca. 230 px weit (auf gleicher Höhe).
/// </summary>
public class Level1 : Level
{
    public override int Width => 5500;
    public override Vector2 PlayerStart => new(80, GroundY - 24);

    protected override void Build()
    {
        // 1) Start: erste Plattform, erstes Wildschwein
        Ground(0, 900);
        CoinRow(200, 600, 3);
        Ledge(320, 540, 140);
        CoinRow(350, 500, 3, 30);
        Boar(620, GroundY, 80);

        // Abgrund 900–1060
        CoinRow(960, 520, 2);

        // 2) Plattform mit Münzen, Wildschwein in festem Bereich
        Ground(1060, 700);
        Ledge(1270, 520, 160);
        CoinRow(1300, 480, 3);
        Boar(1500, GroundY, -90, minX: 1420, maxX: 1760);

        // Abgrund 1760–2340 mit Trittplattformen
        Ledge(1880, 580, 100);
        Ledge(2050, 520, 100);
        Ledge(2220, 580, 100);
        CoinRow(1915, 540);
        CoinRow(2085, 480);
        CoinRow(2255, 540);

        // 3) Treppe hoch auf eine hohe Plattform, Wildschwein darunter
        Ground(2340, 900);
        Block(2560, 580, 80, 60);
        Block(2640, 520, 80, 120);
        Block(2720, 460, 80, 180);
        Ledge(2880, 400, 220);
        CoinRow(2910, 360, 5);
        Boar(2950, GroundY, 100);

        // Abgrund 3240–3410 (weiter Sprung)
        CoinRow(3315, 520);

        // 4) Plattformen nach oben, danach zwei Wildschweine
        Ground(3410, 900);
        Ledge(3560, 520, 160);
        Ledge(3800, 420, 160);
        CoinRow(3830, 380, 4);
        Boar(4000, GroundY, -110, minX: 3930, maxX: 4310);
        Boar(4150, GroundY, 110, minX: 3930, maxX: 4310);

        // Abgrund 4310–4690 mit einer Insel
        Ledge(4440, 580, 120);
        CoinRow(4480, 540, 2);

        // 5) Säule, letztes Wildschwein, Ziel
        Ground(4690, 810);
        Boar(4900, GroundY, -100, minX: 4750, maxX: 5150);
        Block(5150, 560, 60, 80);
        CoinRow(5172, 520);
        Finish(5380, GroundY);
    }
}
