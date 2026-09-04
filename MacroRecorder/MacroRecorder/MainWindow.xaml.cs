using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using MacroRecorder.Models;
using MacroRecorder.Services;
using Microsoft.Win32;

namespace MacroRecorder;

public partial class MainWindow : Window
{
    private const int HotkeyIdRecord = 0x2301;
    private const int HotkeyIdPlay = 0x2302;
    private const uint VkF6 = 0x75;
    private const uint VkF7 = 0x76;

    private readonly MouseHookService _hookService = new();
    private readonly MacroPlaybackService _playbackService = new();

    private Macro _macro = new();
    private string? _currentFilePath;

    public MainWindow()
    {
        InitializeComponent();

        ActionsDataGrid.ItemsSource = _macro.Actions;

        _hookService.ActionRecorded += HookService_ActionRecorded;
        _playbackService.ProgressChanged += PlaybackService_ProgressChanged;
        _playbackService.PlaybackFinished += PlaybackService_PlaybackFinished;

        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;

        UpdateWindowTitle();
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        var helper = new WindowInteropHelper(this);
        var hwndSource = HwndSource.FromHwnd(helper.Handle);
        hwndSource?.AddHook(WndProc);

        bool recordHotkeyOk = NativeMethods.RegisterHotKey(helper.Handle, HotkeyIdRecord, 0, VkF6);
        bool playHotkeyOk = NativeMethods.RegisterHotKey(helper.Handle, HotkeyIdPlay, 0, VkF7);

        if (!recordHotkeyOk || !playHotkeyOk)
        {
            StatusTextBlock.Text = "Les raccourcis globaux F6/F7 sont peut-être déjà utilisés par une autre application. " +
                                    "Utilisez les boutons de la barre d'outils à la place.";
        }
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        var helper = new WindowInteropHelper(this);
        NativeMethods.UnregisterHotKey(helper.Handle, HotkeyIdRecord);
        NativeMethods.UnregisterHotKey(helper.Handle, HotkeyIdPlay);

        _hookService.Dispose();
        _playbackService.Stop();
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY)
        {
            int id = (int)wParam;
            if (id == HotkeyIdRecord)
            {
                ToggleRecording();
                handled = true;
            }
            else if (id == HotkeyIdPlay)
            {
                _ = TogglePlaybackAsync();
                handled = true;
            }
        }

        return 0;
    }

    // --- Enregistrement ---

    private void ToggleRecording_Click(object sender, RoutedEventArgs e) => ToggleRecording();

    private void ToggleRecording()
    {
        if (_playbackService.IsPlaying)
        {
            StatusTextBlock.Text = "Impossible d'enregistrer pendant la lecture d'une macro.";
            return;
        }

        if (_hookService.IsRecording)
        {
            _hookService.Stop();
            RecordButton.Content = "⏺ Enregistrer (F6)";
            RecordMenuItem.Header = "_Démarrer l'enregistrement";
            PlayButton.IsEnabled = true;
            StatusTextBlock.Text = $"Enregistrement arrêté. {_macro.Actions.Count} action(s) capturée(s).";
        }
        else
        {
            try
            {
                _hookService.Start();
                RecordButton.Content = "⏹ Arrêter (F6)";
                RecordMenuItem.Header = "_Arrêter l'enregistrement";
                PlayButton.IsEnabled = false;
                StatusTextBlock.Text = "Enregistrement en cours... cliquez où vous voulez, y compris hors de cette fenêtre. Appuyez sur F6 pour arrêter.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void HookService_ActionRecorded(object? sender, MouseActionRecordedEventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            e.Action.Index = _macro.Actions.Count + 1;
            _macro.Actions.Add(e.Action);
            ActionCountTextBlock.Text = $"{_macro.Actions.Count} action(s)";
        });
    }

    // --- Lecture ---

    private async void TogglePlayback_Click(object sender, RoutedEventArgs e) => await TogglePlaybackAsync();

    private async Task TogglePlaybackAsync()
    {
        if (_hookService.IsRecording)
        {
            StatusTextBlock.Text = "Impossible de lire une macro pendant l'enregistrement.";
            return;
        }

        if (_playbackService.IsPlaying)
        {
            _playbackService.Stop();
            return;
        }

        if (_macro.Actions.Count == 0)
        {
            StatusTextBlock.Text = "Aucune action à lire. Enregistrez une macro d'abord.";
            return;
        }

        var options = ReadPlaybackOptions();
        if (options is null)
        {
            return;
        }

        PlayButton.Content = "⏹ Arrêter (F7)";
        PlayMenuItem.Header = "_Arrêter la lecture";
        RecordButton.IsEnabled = false;

        var actionsSnapshot = new List<MacroAction>(_macro.Actions);
        await _playbackService.PlayAsync(actionsSnapshot, options);
    }

    private PlaybackOptions? ReadPlaybackOptions()
    {
        bool infinite = InfiniteLoopCheckBox.IsChecked == true;
        int repeatCount = 1;

        if (!infinite)
        {
            if (!int.TryParse(RepeatCountTextBox.Text, out repeatCount) || repeatCount < 1)
            {
                MessageBox.Show(this, "Le nombre de répétitions doit être un entier positif (1 ou plus).",
                    "Valeur invalide", MessageBoxButton.OK, MessageBoxImage.Warning);
                return null;
            }
        }

        if (!int.TryParse(LoopDelayTextBox.Text, out int loopDelay) || loopDelay < 0)
        {
            loopDelay = 0;
        }

        double speed = (SpeedComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() switch
        {
            "x0.5" => 0.5,
            "x2" => 2,
            "x5" => 5,
            _ => 1.0
        };

        return new PlaybackOptions
        {
            RepeatCount = repeatCount,
            RepeatForever = infinite,
            DelayBetweenIterationsMs = loopDelay,
            SpeedMultiplier = speed
        };
    }

    private void PlaybackService_ProgressChanged(object? sender, PlaybackProgressEventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            string total = e.TotalIterations is null ? "∞" : e.TotalIterations.Value.ToString();
            StatusTextBlock.Text = $"Lecture en cours - boucle {e.CurrentIteration}/{total} - action {e.ActionIndex}/{e.TotalActions}";
        });
    }

    private void PlaybackService_PlaybackFinished(object? sender, EventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            PlayButton.Content = "▶ Lire (F7)";
            PlayMenuItem.Header = "_Lancer la lecture";
            RecordButton.IsEnabled = true;
            StatusTextBlock.Text = "Lecture terminée.";
        });
    }

    // --- Gestion des fichiers ---

    private void NewMacro_Click(object sender, RoutedEventArgs e)
    {
        if (_hookService.IsRecording || _playbackService.IsPlaying)
        {
            return;
        }

        _macro = new Macro();
        _currentFilePath = null;
        ActionsDataGrid.ItemsSource = _macro.Actions;
        ActionCountTextBlock.Text = "0 action(s)";
        StatusTextBlock.Text = "Nouvelle macro créée.";
        UpdateWindowTitle();
    }

    private void OpenMacro_Click(object sender, RoutedEventArgs e)
    {
        if (_hookService.IsRecording || _playbackService.IsPlaying)
        {
            return;
        }

        var dialog = new OpenFileDialog
        {
            Filter = "Fichiers macro (*.macro.json)|*.macro.json|Tous les fichiers (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) == true)
        {
            try
            {
                _macro = MacroFileService.Load(dialog.FileName);
                _currentFilePath = dialog.FileName;
                ActionsDataGrid.ItemsSource = _macro.Actions;
                ActionCountTextBlock.Text = $"{_macro.Actions.Count} action(s)";
                StatusTextBlock.Text = $"Macro chargée : {Path.GetFileName(dialog.FileName)}";
                UpdateWindowTitle();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Impossible de charger le fichier : {ex.Message}", "Erreur",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void SaveMacro_Click(object sender, RoutedEventArgs e)
    {
        if (_currentFilePath is null)
        {
            SaveMacroAs_Click(sender, e);
            return;
        }

        SaveToFile(_currentFilePath);
    }

    private void SaveMacroAs_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Fichiers macro (*.macro.json)|*.macro.json|Tous les fichiers (*.*)|*.*",
            FileName = string.IsNullOrWhiteSpace(_macro.Name) ? "macro.macro.json" : _macro.Name + ".macro.json"
        };

        if (dialog.ShowDialog(this) == true)
        {
            SaveToFile(dialog.FileName);
        }
    }

    private void SaveToFile(string path)
    {
        try
        {
            _macro.Name = Path.GetFileNameWithoutExtension(path);
            MacroFileService.Save(path, _macro);
            _currentFilePath = path;
            StatusTextBlock.Text = $"Macro enregistrée : {Path.GetFileName(path)}";
            UpdateWindowTitle();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Impossible d'enregistrer le fichier : {ex.Message}", "Erreur",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ClearActions_Click(object sender, RoutedEventArgs e)
    {
        if (_hookService.IsRecording || _playbackService.IsPlaying)
        {
            return;
        }

        _macro.Actions.Clear();
        ActionCountTextBlock.Text = "0 action(s)";
        StatusTextBlock.Text = "Actions effacées.";
    }

    private void Quit_Click(object sender, RoutedEventArgs e) => Close();

    private void About_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(this,
            "Macro Recorder\n" +
            "Enregistreur et lecteur de macros de clics souris.\n\n" +
            "Raccourcis globaux :\n" +
            "F6 - Démarrer / arrêter l'enregistrement\n" +
            "F7 - Lancer / arrêter la lecture",
            "À propos", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void NumericTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = !e.Text.All(char.IsDigit);
    }

    private void InfiniteLoopCheckBox_CheckedChanged(object sender, RoutedEventArgs e)
    {
        RepeatCountTextBox.IsEnabled = InfiniteLoopCheckBox.IsChecked != true;
    }

    private void UpdateWindowTitle()
    {
        string fileName = _currentFilePath is null ? "Nouvelle macro" : Path.GetFileName(_currentFilePath);
        Title = $"Macro Recorder - {fileName}";
    }
}
