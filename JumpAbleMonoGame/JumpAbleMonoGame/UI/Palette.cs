using System;
using Microsoft.Xna.Framework;

namespace JumpAbleMonoGame.UI;

/// <summary>
/// UI-Farben. Jede Text-/Fokusfarbe muss zum Hintergrund mindestens 7:1 Kontrast haben (WCAG AAA, Pflichtenheft 3.3).
/// Ein Test prüft das, also hier ändern und Tests laufen lassen.
/// </summary>
public static class Palette
{
    public static readonly Color Background = Color.Black;
    public static readonly Color Text = Color.White;
    public static readonly Color Focus = new(255, 221, 0);      // Gelb, Fokusring und Fokustext
    public static readonly Color Hint = new(200, 200, 200);     // Hinweise / Untertitel

    /// <summary>Kontrastverhältnis nach WCAG 2.x, 1..21.</summary>
    public static double ContrastRatio(Color a, Color b)
    {
        double la = Luminance(a), lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Luminance(Color c) => 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);

    private static double Channel(byte v)
    {
        double s = v / 255.0;
        return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
    }
}
