# JumpAble

**JumpAble** ist ein 2D-Jump-and-Run-Spiel, das im Rahmen eines Schulprojekts an der HTL Krems entwickelt wird. Das Spiel wird mit dem MonoGame-Framework und der Programmiersprache C# umgesetzt.

Ein besonderer Schwerpunkt des Projekts liegt auf der **Barrierefreiheit (Accessibility)**. Das Spiel soll möglichst vielen Menschen ein angenehmes und zugängliches Spielerlebnis ermöglichen.

## 🎮 Features

- 2D-Jump-and-Run mit 5 spielbaren Leveln (Erste Schritte, Stachelpfad, Abgrundtal, Fahrende Inseln, Gipfelsturm), nacheinander oder über „Level wählen“
- Fahrende Inseln und Aufzüge (Level 4 und 5): wer darauf steht, fährt mit; seitlich wird man weggeschoben statt eingeklemmt
- Levelname wird beim Start eingeblendet, Level 1 und 4 erklären die Steuerung mit kurzen Tipps (abschaltbar, zeigen die aktuelle Tastenbelegung)
- Meldungen im HUD für Checkpoint, Treffer, Kombo und Bonus: jeder wichtige Ton ist auch als Text sichtbar
- Alle Münzen eines Levels gesammelt: +1 Leben
- Mehrere Wildschweine ohne Landung besiegt: Kombo-Meldung
- Spielzeit im HUD, Bestzeit je Level (Levelende, Levelauswahl, Siegbildschirm mit Summe aller Bestzeiten)
- Game Over nach erreichtem Checkpoint: „Ab Checkpoint weiterspielen“ mit vollen Leben (zählt nicht als Bestzeit)
- Pausemenü: „Level überspringen“, falls man an einer Stelle nicht weiterkommt
- Hauptmenü: Seite „Steuerung“ mit der aktuellen Belegung
- Kamera folgt weich und schaut etwas in Blickrichtung voraus
- Hilfsmodus „Unverwundbar“ (Einstellungen): Gegner und Stacheln schaden nicht, Stürze führen ohne Lebensverlust zum Checkpoint (Lauf zählt nicht als Bestzeit)
- Analogstick stufenlos: leicht gedrückt = gehen (eigene Geh-Animation), ganz gedrückt = laufen; Totzone gegen Zittern
- Hauptmenü, Levelauswahl, Pause-Menü, Einstellungen, Game-Over- und Levelende-Bildschirm
- Checkpoint-Fahnen: ein Sturz in den Abgrund kostet ein Leben, weiter geht es am letzten Checkpoint
- Kurzer Druck auf Springen = kleiner Sprung, gedrückt halten = voller Sprung
- Komplett per Tastatur (oder Controller) bedienbar, sichtbarer Fokusring mit `> <`-Markierung
- Anpassbare Tastenbelegung (nur für die laufende Sitzung, wird nicht gespeichert)
- UI-Farben mit mindestens 7:1 Kontrast (wird per Test geprüft), große Schrift
- Leben, Münzen, Level und Zeit stehen als Text im HUD, nicht nur als Farbe
- Physik- und Kollisionssystem, Lebenssystem (3, 5 oder 9 Leben einstellbar)
- Spieltempo 100 %, 75 % oder 50 % (Barrierefreiheit, das Zeitlimit läuft mitverlangsamt)
- Vollbild ein/aus (Einstellungen): das Spiel füllt den ganzen Bildschirm, skaliert mit gleichem Seitenverhältnis
- Leicht-Modus (Einstellungen): Hilfsplattformen in Abgründen, breitere Tritte, weniger Stacheln, langsamere Wildschweine, zusätzliche Checkpoints und nachsichtigere Sprungsteuerung. Gilt ab dem nächsten Levelstart.
- Münzen sammeln, Wildschweine (Draufspringen besiegt sie, seitlich kostet ein Leben), Stacheln
- Soundeffekte (abschaltbar)
- Zeitlimit pro Level: Aus, 60, 120, 180 oder 300 Sekunden
- Nach Tod oder Ziel bleibt das Level 1 Sekunde sichtbar, bevor das Menü kommt
- Siegbildschirm zeigt die gesammelten Münzen aller Level (bester Lauf je Level)
- Pausenhinweis nach 30 Minuten Spielzeit
- Pausiert automatisch, wenn das Fenster den Fokus verliert

Noch offen (Grafik/Audio-Design): Sprites, Animationen, Hintergründe und echte Sounds.
Bis dahin zeichnet das Spiel einfache Formen (Kreis-Münzen, Dreieck-Stacheln, Fahnen, schwarze Umrisse),
nutzt Arial als Schrift und erzeugte Pieptöne.

## 🕹️ Steuerung

| Taste | Funktion |
|---|---|
| A | Nach links bewegen |
| D | Nach rechts bewegen |
| Leertaste | Springen |
| Esc | Pause / Zurück |
| Pfeiltasten oder W/S | Im Menü auswählen |
| Enter oder Leertaste | Im Menü bestätigen |
| F1 | Physik-Umrisse anzeigen (Entwicklung) |

Entwicklung: `JumpAbleMonoGame.exe --shot bild.png <level 1-5> <x> <y> <frames> [pause|controls|settings]` startet ein Level,
stellt den Spieler auf (x, y), lässt die angegebene Zahl an Bildern laufen, speichert ein Bildschirmfoto und beendet sich.

Links, Rechts und Springen lassen sich unter **Einstellungen** umbelegen: Eintrag wählen, Enter drücken,
dann die neue Taste drücken (Esc bricht ab). Ist die Taste schon belegt, werden die beiden Belegungen getauscht.

Controller: Steuerkreuz oder linker Stick (stufenlos) laufen, A springt und bestätigt, Start pausiert, B geht zurück.

## 🗂️ Projektstruktur

| Datei/Ordner | Inhalt |
|---|---|
| `GameJumpAble.cs` | Spiellogik ohne Grafik: Bildschirme, Levelwechsel, Zeitlimit, Pausenhinweis, Sound-Auslöser |
| `Game1.cs` | MonoGame-Hülle: Eingabe lesen, zeichnen, Töne abspielen |
| `Input.cs` | Tastatur- und Controllerzustand (dieser und letzter Frame) |
| `Player/PlayerMovementKeys.cs` | Tastenbelegung |
| `UI/Menu.cs`, `UI/Palette.cs` | Menüs mit Fokus, UI-Farben mit Kontrastprüfung |
| `Levels/` | `Level` (Bausteine, Tipps, fahrende Inseln) und `Level1`–`Level5` |
| `Physics/` | Eigene Physik-Engine und Spielregeln (`PlatformerPhysics`) |
| `JumpAbleMonoGame.Tests/` | Automatische Tests (xUnit) |

Neues Level: Klasse von `Level` ableiten, in `Build()` mit `Ground`, `Ledge`, `Block`, `CoinRow`, `Boar`,
`Spikes`, `Checkpoint` und `Finish` bauen und in `GameJumpAble.Levels` eintragen.

## 🧪 Tests

```bash
cd JumpAbleMonoGame
dotnet test
```

Die Tests prüfen Physik, Menüs, Tastenbelegung, Pause, Zeitlimit, Pausenhinweis, Levelwechsel, Levelauswahl,
Checkpoints, Sprunghöhe, Spieltempo, Leben-Einstellung, Game Over, Sound an/aus, Controller und den Farbkontrast. Ob die Level gut spielbar sind, muss weiterhin durch Spielen
getestet werden (Pflichtenheft 10.3).

## 🛠️ Verwendete Technologien

- **Programmiersprache:** C#
- **Framework:** MonoGame
- **Versionsverwaltung:** Git
- **Entwicklungsumgebung:** JetBrains Rider / Visual Studio Code
- **Zielplattform:** Windows

## 💻 Voraussetzungen

Für die Entwicklung und Ausführung werden folgende Voraussetzungen benötigt:

- Windows 10 oder neuer
- .NET SDK (passende Version für das Projekt)
- MonoGame
- JetBrains Rider oder Visual Studio Code (für die Entwicklung)

## 🚀 Installation und Start

1. Repository herunterladen oder klonen:

   ```bash
   git clone <REPOSITORY-URL>
   ```

2. Das Projekt in JetBrains Rider oder Visual Studio Code öffnen.

3. Sicherstellen, dass das benötigte .NET SDK und MonoGame installiert sind.

4. Das Projekt starten:

   ```bash
   cd JumpAbleMonoGame/JumpAbleMonoGame
   dotnet run
   ```

## 👥 Projektteam

Das Projekt wird von folgenden Personen entwickelt:

- **Alina Diwald** – Projektleitung und Leveldesign
- **Paul Kranzer** – Physik- und Kollisionssystem
- **Lea Müller** – Grafikdesign

**Betreuung:** MSc. BEd. Florian Johannes Stanek

**Schule:** HTL Krems

## 📌 Projektstatus

JumpAble befindet sich aktuell in Entwicklung und ist ein schulisches Projekt im Rahmen des Schuljahres 2026/27.

## 📄 Lizenz

Dieses Projekt wurde im Rahmen eines Schulprojekts erstellt. Eine separate Lizenz ist derzeit nicht festgelegt.
