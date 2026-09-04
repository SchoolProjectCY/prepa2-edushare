using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MacroRecorder.Models;
using static MacroRecorder.Services.NativeMethods;

namespace MacroRecorder.Services;

public sealed class PlaybackProgressEventArgs : EventArgs
{
    public int CurrentIteration { get; }
    public int? TotalIterations { get; }
    public int ActionIndex { get; }
    public int TotalActions { get; }

    public PlaybackProgressEventArgs(int currentIteration, int? totalIterations, int actionIndex, int totalActions)
    {
        CurrentIteration = currentIteration;
        TotalIterations = totalIterations;
        ActionIndex = actionIndex;
        TotalActions = totalActions;
    }
}

/// <summary>Rejoue une séquence d'actions enregistrées en pilotant le curseur et les boutons de la souris.</summary>
public sealed class MacroPlaybackService
{
    private CancellationTokenSource? _cts;

    public bool IsPlaying { get; private set; }

    public event EventHandler<PlaybackProgressEventArgs>? ProgressChanged;
    public event EventHandler? PlaybackFinished;

    public async Task PlayAsync(IReadOnlyList<MacroAction> actions, PlaybackOptions options)
    {
        if (IsPlaying || actions.Count == 0)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        IsPlaying = true;

        try
        {
            int iteration = 0;
            while (!token.IsCancellationRequested && (options.RepeatForever || iteration < options.RepeatCount))
            {
                iteration++;

                for (int i = 0; i < actions.Count; i++)
                {
                    token.ThrowIfCancellationRequested();

                    var action = actions[i];
                    double speed = options.SpeedMultiplier <= 0 ? 1.0 : options.SpeedMultiplier;
                    int delay = (int)Math.Min(int.MaxValue, Math.Max(0, action.DelayMs / speed));

                    if (delay > 0)
                    {
                        await Task.Delay(delay, token).ConfigureAwait(true);
                    }

                    Execute(action);
                    ProgressChanged?.Invoke(this, new PlaybackProgressEventArgs(
                        iteration, options.RepeatForever ? null : options.RepeatCount, i + 1, actions.Count));
                }

                bool willRepeatAgain = options.RepeatForever || iteration < options.RepeatCount;
                if (!token.IsCancellationRequested && willRepeatAgain && options.DelayBetweenIterationsMs > 0)
                {
                    await Task.Delay(options.DelayBetweenIterationsMs, token).ConfigureAwait(true);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Lecture arrêtée volontairement par l'utilisateur : rien à faire.
        }
        finally
        {
            IsPlaying = false;
            _cts?.Dispose();
            _cts = null;
            PlaybackFinished?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Stop() => _cts?.Cancel();

    private static void Execute(MacroAction action)
    {
        SetCursorPos(action.X, action.Y);

        switch (action.Type)
        {
            case MacroActionType.MouseDown:
                mouse_event((uint)ButtonDownFlag(action.Button), 0, 0, 0, 0);
                break;
            case MacroActionType.MouseUp:
                mouse_event((uint)ButtonUpFlag(action.Button), 0, 0, 0, 0);
                break;
            case MacroActionType.MouseWheel:
                mouse_event(MOUSEEVENTF_WHEEL, 0, 0, unchecked((uint)action.WheelDelta), 0);
                break;
        }
    }

    private static int ButtonDownFlag(MouseButtonType button) => button switch
    {
        MouseButtonType.Left => MOUSEEVENTF_LEFTDOWN,
        MouseButtonType.Right => MOUSEEVENTF_RIGHTDOWN,
        MouseButtonType.Middle => MOUSEEVENTF_MIDDLEDOWN,
        _ => 0
    };

    private static int ButtonUpFlag(MouseButtonType button) => button switch
    {
        MouseButtonType.Left => MOUSEEVENTF_LEFTUP,
        MouseButtonType.Right => MOUSEEVENTF_RIGHTUP,
        MouseButtonType.Middle => MOUSEEVENTF_MIDDLEUP,
        _ => 0
    };
}
