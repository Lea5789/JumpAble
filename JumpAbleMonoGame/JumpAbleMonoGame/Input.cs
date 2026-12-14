using System.Linq;
using Microsoft.Xna.Framework.Input;

namespace JumpAbleMonoGame;

/// <summary>Tastatur und Controller von diesem und dem letzten Frame. In Tests einfach selbst erzeugen.</summary>
public readonly struct Input
{
    private readonly KeyboardState _keys, _prevKeys;
    private readonly GamePadState _pad, _prevPad;

    public Input(KeyboardState keys, KeyboardState previousKeys, GamePadState pad = default, GamePadState previousPad = default)
    {
        _keys = keys;
        _prevKeys = previousKeys;
        _pad = pad;
        _prevPad = previousPad;
    }

    public bool Down(Keys key) => _keys.IsKeyDown(key);
    public bool Pressed(Keys key) => _keys.IsKeyDown(key) && _prevKeys.IsKeyUp(key);
    public bool Down(Buttons b) => _pad.IsButtonDown(b);
    public bool Pressed(Buttons b) => _pad.IsButtonDown(b) && _prevPad.IsButtonUp(b);
    /// <summary>Linker Stick waagrecht, -1 bis 1.</summary>
    public float StickX => _pad.ThumbSticks.Left.X;

    /// <summary>Erste Taste, die in diesem Frame neu gedrückt wurde (für das Umbelegen).</summary>
    public Keys? FirstPressedKey()
    {
        var prev = _prevKeys;
        return _keys.GetPressedKeys().Where(prev.IsKeyUp).Select(k => (Keys?)k).FirstOrDefault();
    }

    // Menüs: Pfeile, W/S, Steuerkreuz. Bestätigen: Enter, Leertaste, Controller-A. Zurück: Esc, Start, B.
    public bool MenuUp => Pressed(Keys.Up) || Pressed(Keys.W) || Pressed(Buttons.DPadUp);
    public bool MenuDown => Pressed(Keys.Down) || Pressed(Keys.S) || Pressed(Buttons.DPadDown);
    public bool MenuConfirm => Pressed(Keys.Enter) || Pressed(Keys.Space) || Pressed(Buttons.A);
    public bool Back => Pressed(Keys.Escape) || Pressed(Buttons.Start) || Pressed(Buttons.B);
}
