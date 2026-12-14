using System;
using System.Collections.Generic;

namespace JumpAbleMonoGame.UI;

/// <summary>Menüeintrag. Label ist eine Funktion, damit z. B. "Sound: An/Aus" immer aktuell ist.</summary>
public record MenuItem(Func<string> Label, Action Activate);

/// <summary>
/// Tastatur-Menü: Hoch/Runter bewegt den Fokus (springt am Ende herum), Bestätigen löst den Eintrag aus.
/// Hauptmenü, Pause, Einstellungen, Game Over und Levelende sind alles Instanzen davon.
/// </summary>
public class Menu
{
    public string Title { get; }
    public List<MenuItem> Items { get; } = new();
    public int Focus { get; set; }

    /// <summary>Wird bei jedem Fokuswechsel/Auslösen aufgerufen (Soundeffekt).</summary>
    public event Action Navigated;

    public Menu(string title) => Title = title;

    public Menu Add(string label, Action activate) => Add(() => label, activate);

    public Menu Add(Func<string> label, Action activate)
    {
        Items.Add(new MenuItem(label, activate));
        return this;
    }

    public void Update(Input input)
    {
        if (Items.Count == 0) return;
        if (input.MenuUp) Move(-1);
        else if (input.MenuDown) Move(1);
        else if (input.MenuConfirm)
        {
            Navigated?.Invoke();
            Items[Focus].Activate();
        }
    }

    private void Move(int delta)
    {
        Focus = (Focus + delta + Items.Count) % Items.Count;
        Navigated?.Invoke();
    }
}
