using System;
using Microsoft.Xna.Framework.Input;

namespace JumpAbleMonoGame.Player;

public enum MoveAction { Left, Right, Jump }

/// <summary>
/// Anpassbare Tastenbelegung (Standard A / D / Leertaste). Nur im Speicher, wird nicht gespeichert (Pflichtenheft 10.5).
/// Controller geht immer zusätzlich: Steuerkreuz/linker Stick laufen, A springt.
/// </summary>
public class PlayerMovementKeys
{
    private readonly Keys[] _keys = { Keys.A, Keys.D, Keys.Space };

    public Keys this[MoveAction action] => _keys[(int)action];

    /// <summary>
    /// Belegt eine Aktion neu. Ist die Taste schon einer anderen Aktion zugeordnet, werden die beiden getauscht,
    /// damit nie zwei Aktionen auf derselben Taste liegen. Esc ist für Pause/Zurück reserviert.
    /// </summary>
    public bool Rebind(MoveAction action, Keys key)
    {
        if (key == Keys.Escape) return false;
        int other = Array.IndexOf(_keys, key);
        if (other >= 0) _keys[other] = _keys[(int)action];
        _keys[(int)action] = key;
        return true;
    }

    /// <summary>Unterhalb dieser Auslenkung zählt der Stick als losgelassen (Zittern, abgenutzte Sticks).</summary>
    public const float StickDeadZone = 0.2f;

    /// <summary>-1 links, 0 stehen, 1 rechts. Tasten und Steuerkreuz geben volles Tempo,
    /// der Analogstick stufenlos: leicht gedrückt = gehen, ganz gedrückt = laufen.</summary>
    public float Move(Input input)
    {
        float move = 0f;
        if (input.Down(this[MoveAction.Left]) || input.Down(Buttons.DPadLeft)) move -= 1f;
        if (input.Down(this[MoveAction.Right]) || input.Down(Buttons.DPadRight)) move += 1f;
        if (move != 0f) return move;
        float stick = input.StickX;
        if (Math.Abs(stick) < StickDeadZone) return 0f;
        // Nach der Totzone wieder bei 0 anfangen, damit auch langsames Gehen möglich ist
        float amount = (Math.Abs(stick) - StickDeadZone) / (1f - StickDeadZone);
        return Math.Sign(stick) * Math.Clamp(0.25f + 0.75f * amount, 0f, 1f);
    }

    public bool JumpPressed(Input input) => input.Pressed(this[MoveAction.Jump]) || input.Pressed(Buttons.A);
    public bool JumpHeld(Input input) => input.Down(this[MoveAction.Jump]) || input.Down(Buttons.A);
}
