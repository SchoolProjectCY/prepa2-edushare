namespace MacroRecorder.Models;

/// <summary>Une action unique capturée pendant l'enregistrement (clic ou molette).</summary>
public sealed class MacroAction
{
    public int Index { get; set; }

    public MacroActionType Type { get; set; }

    public MouseButtonType Button { get; set; }

    public int X { get; set; }

    public int Y { get; set; }

    public int WheelDelta { get; set; }

    /// <summary>Délai en millisecondes écoulé depuis l'action précédente.</summary>
    public long DelayMs { get; set; }

    public string DisplayAction => Type switch
    {
        MacroActionType.MouseDown => $"Clic {DisplayButton} - Appui",
        MacroActionType.MouseUp => $"Clic {DisplayButton} - Relâchement",
        MacroActionType.MouseWheel => WheelDelta > 0 ? "Molette - Haut" : "Molette - Bas",
        _ => Type.ToString()
    };

    private string DisplayButton => Button switch
    {
        MouseButtonType.Left => "gauche",
        MouseButtonType.Right => "droit",
        MouseButtonType.Middle => "milieu",
        _ => "-"
    };
}
