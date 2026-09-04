using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using MacroRecorder.Models;
using static MacroRecorder.Services.NativeMethods;

namespace MacroRecorder.Services;

public sealed class MouseActionRecordedEventArgs : EventArgs
{
    public MacroAction Action { get; }

    public MouseActionRecordedEventArgs(MacroAction action) => Action = action;
}

/// <summary>Capture les clics et la molette de la souris à l'échelle du système via un crochet Windows bas niveau.</summary>
public sealed class MouseHookService : IDisposable
{
    private readonly LowLevelMouseProc _proc;
    private readonly Stopwatch _stopwatch = new();
    private nint _hookHandle;
    private long _lastEventTicks;

    public bool IsRecording { get; private set; }

    public event EventHandler<MouseActionRecordedEventArgs>? ActionRecorded;

    public MouseHookService()
    {
        // Le délégué doit rester référencé pendant toute la durée de vie du crochet,
        // sinon le garbage collector pourrait le libérer alors que Windows l'appelle encore.
        _proc = HookCallback;
    }

    public void Start()
    {
        if (IsRecording)
        {
            return;
        }

        _hookHandle = SetWindowsHookEx(WH_MOUSE_LL, _proc, GetModuleHandle(null), 0);
        if (_hookHandle == 0)
        {
            int error = Marshal.GetLastWin32Error();
            throw new InvalidOperationException($"Impossible d'installer le crochet souris global (code erreur {error}).");
        }

        _stopwatch.Restart();
        _lastEventTicks = 0;
        IsRecording = true;
    }

    public void Stop()
    {
        if (!IsRecording)
        {
            return;
        }

        if (_hookHandle != 0)
        {
            UnhookWindowsHookEx(_hookHandle);
            _hookHandle = 0;
        }

        IsRecording = false;
        _stopwatch.Stop();
    }

    private nint HookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode >= 0 && IsRecording)
        {
            var data = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);

            MacroAction? action = (int)wParam switch
            {
                WM_LBUTTONDOWN => CreateClickAction(MacroActionType.MouseDown, MouseButtonType.Left, data),
                WM_LBUTTONUP => CreateClickAction(MacroActionType.MouseUp, MouseButtonType.Left, data),
                WM_RBUTTONDOWN => CreateClickAction(MacroActionType.MouseDown, MouseButtonType.Right, data),
                WM_RBUTTONUP => CreateClickAction(MacroActionType.MouseUp, MouseButtonType.Right, data),
                WM_MBUTTONDOWN => CreateClickAction(MacroActionType.MouseDown, MouseButtonType.Middle, data),
                WM_MBUTTONUP => CreateClickAction(MacroActionType.MouseUp, MouseButtonType.Middle, data),
                WM_MOUSEWHEEL => CreateWheelAction(data),
                _ => null
            };

            if (action is not null)
            {
                ActionRecorded?.Invoke(this, new MouseActionRecordedEventArgs(action));
            }
        }

        return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private MacroAction CreateClickAction(MacroActionType type, MouseButtonType button, MSLLHOOKSTRUCT data)
    {
        return new MacroAction
        {
            Type = type,
            Button = button,
            X = data.pt.X,
            Y = data.pt.Y,
            DelayMs = ConsumeElapsedDelay()
        };
    }

    private MacroAction CreateWheelAction(MSLLHOOKSTRUCT data)
    {
        int wheelDelta = unchecked((short)(data.mouseData >> 16));
        return new MacroAction
        {
            Type = MacroActionType.MouseWheel,
            Button = MouseButtonType.None,
            X = data.pt.X,
            Y = data.pt.Y,
            WheelDelta = wheelDelta,
            DelayMs = ConsumeElapsedDelay()
        };
    }

    private long ConsumeElapsedDelay()
    {
        long now = _stopwatch.ElapsedMilliseconds;
        long delay = Math.Max(0, now - _lastEventTicks);
        _lastEventTicks = now;
        return delay;
    }

    public void Dispose() => Stop();
}
