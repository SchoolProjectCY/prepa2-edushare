using System.Collections.ObjectModel;

namespace MacroRecorder.Models;

/// <summary>Une macro : un nom et la séquence d'actions qui la compose.</summary>
public sealed class Macro
{
    public string Name { get; set; } = "Nouvelle macro";

    public ObservableCollection<MacroAction> Actions { get; set; } = new();
}
