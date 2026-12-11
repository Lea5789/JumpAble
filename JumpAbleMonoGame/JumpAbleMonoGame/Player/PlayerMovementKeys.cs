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

    /// <summary>-1 links, 0 stehen, 1 rechts.</summary>
    public float Move(Input input)
    {
        float move = 0f;
        if (input.Down(this[MoveAction.Left]) || input.Down(Buttons.DPadLeft) || input.Down(Buttons.LeftThumbstickLeft)) move -= 1f;
        if (input.Down(this[MoveAction.Right]) || input.Down(Buttons.DPadRight) || input.Down(Buttons.LeftThumbstickRight)) move += 1f;
        return move;
    }

    public bool JumpPressed(Input input) => input.Pressed(this[MoveAction.Jump]) || input.Pressed(Buttons.A);
    public bool JumpHeld(Input input) => input.Down(this[MoveAction.Jump]) || input.Down(Buttons.A);
}
