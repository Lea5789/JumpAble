using Microsoft.Xna.Framework;

namespace JumpAbleMonoGame.Levels;

/// <summary>
/// Erstes Level, 5 Abschnitte getrennt durch Abgründe.
/// Sprungweite des Spielers: ca. 140 px hoch, ca. 230 px weit (auf gleicher Höhe).
/// Normal: Abgründe bis 200 px, schmale Trittplattformen, Stacheln, schnelle Wildschweine.
/// Leicht-Modus: Hilfsplattformen in den Abgründen, breitere Tritte, keine Zusatzstacheln, extra Checkpoint.
/// </summary>
public class Level1 : Level
{
    public Level1(bool easy = false) : base(easy) { }

    public override string Name => "Erste Schritte";
    public override int Width => 5500;
    public override Vector2 PlayerStart => new(80, GroundY - 24);

    protected override void Build()
    {
        int step = Easy ? 120 : 60; // Breite der Trittplattformen

        Hint(140, "Laufen: {left} / {right}    Springen: {jump}");
        Hint(240, "Springen gedrückt halten = hoher Sprung");
        Hint(500, "Spring von oben auf das Wildschwein!");
        Hint(820, "Spring über den Abgrund");
        Hint(2380, "Checkpoint: nach einem Sturz geht es hier weiter");

        // 1) Start: erste Plattform, schnelles Wildschwein, Stacheln vor dem Abgrund
        Ground(0, 900);
        CoinRow(200, 600, 3);
        Ledge(320, 540, 140);
        CoinRow(350, 500, 3, 30);
        Boar(620, GroundY, 140, maxX: 740);
        if (!Easy) Spikes(760, GroundY, 48);

        // Abgrund 900–1100
        CoinRow(980, 520, 2);
        if (Easy) Ledge(960, 600, 80);

        // 2) Plattform mit Münzen, Wildschwein, Stacheln an der Kante
        Ground(1100, 600);
        Ledge(1270, 520, 120);
        CoinRow(1295, 480, 3);
        Boar(1450, GroundY, -150, minX: 1300, maxX: 1540);
        if (!Easy) Spikes(1560, GroundY, 48);

        // Abgrund 1700–2400 mit schmalen Trittplattformen
        Ledge(1850, 580, step);
        Ledge(2030, 510, step);
        Ledge(2210, 580, step);
        CoinRow(1872, 540);
        CoinRow(2052, 470);
        CoinRow(2232, 540);

        // 3) Treppe hoch auf eine hohe Plattform, darunter Stacheln und ein Wildschwein
        Ground(2400, 850);
        Checkpoint(2420, GroundY);
        // Stufen ohne Lücken: eine Lücke neben einer Stufe über 138 px (max. Sprunghöhe) wäre eine Falle
        Block(2600, 580, 100, 60);
        Block(2700, 500, 100, 140);
        Block(2800, 420, 100, 220);
        Ledge(2980, 360, 160);
        CoinRow(3000, 320, 4);
        Spikes(2900, GroundY, Easy ? 60 : 200);
        Boar(3170, GroundY, 150, minX: 3110, maxX: 3250);

        // Abgrund 3250–3450 (weiter Sprung)
        CoinRow(3340, 520);
        if (Easy) Ledge(3310, 580, 80);

        // 4) Plattformen nach oben, danach zwei schnelle Wildschweine
        Ground(3450, 850);
        if (!Easy) Spikes(3720, GroundY, 64);
        Ledge(3600, 520, 100);
        Ledge(3780, 420, 100);
        CoinRow(3790, 380, 3, 30);
        Boar(3950, GroundY, -160, minX: 3900, maxX: 4300);
        Boar(4150, GroundY, 160, minX: 3900, maxX: 4300);

        // Abgrund 4300–4720 mit einer kleinen Insel
        Ledge(Easy ? 4420 : 4460, 560, Easy ? 150 : 70);
        CoinRow(4480, 520);

        // 5) Säule, Stacheln, letztes Wildschwein, Ziel
        Ground(4720, 780);
        if (Easy) Checkpoint(4740, GroundY);
        Boar(4950, GroundY, -160, minX: 4800, maxX: 5150);
        Block(5150, 560, 60, 80);
        CoinRow(5172, 520);
        if (!Easy) Spikes(5210, GroundY, 80);
        Finish(5380, GroundY);
    }
}
