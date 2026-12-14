using var game = new JumpAbleMonoGame.Game1();
// Entwicklung: JumpAbleMonoGame.exe --shot bild.png <level 1-4> <x> <y> <frames> [pause|controls|settings]
// startet das Level, stellt den Spieler auf (x, y), lässt frames Bilder laufen, speichert ein Bildschirmfoto und beendet sich.
if (args.Length >= 6 && args[0] == "--shot")
    game.Shot = new JumpAbleMonoGame.ShotRequest(args[1], int.Parse(args[2]) - 1, float.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture), float.Parse(args[4], System.Globalization.CultureInfo.InvariantCulture),
        int.Parse(args[5]), args.Length > 6 ? args[6] : null);
game.Run();
