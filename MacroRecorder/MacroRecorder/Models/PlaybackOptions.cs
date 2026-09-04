namespace MacroRecorder.Models;

/// <summary>Options contrôlant la façon dont une macro est rejouée.</summary>
public sealed class PlaybackOptions
{
    /// <summary>Nombre de répétitions demandé (ignoré si <see cref="RepeatForever"/> est vrai).</summary>
    public int RepeatCount { get; set; } = 1;

    /// <summary>Si vrai, la macro se répète indéfiniment jusqu'à l'arrêt manuel.</summary>
    public bool RepeatForever { get; set; }

    /// <summary>Pause supplémentaire (ms) insérée entre deux répétitions.</summary>
    public int DelayBetweenIterationsMs { get; set; }

    /// <summary>Multiplicateur appliqué aux délais enregistrés (1 = vitesse normale).</summary>
    public double SpeedMultiplier { get; set; } = 1.0;
}
