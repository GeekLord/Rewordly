using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Rewordly.Core;
using Rewordly.Desktop.Platform;

namespace Rewordly.Desktop.Views;

/// <summary>Offline read-aloud with the system's own voices.</summary>
internal sealed class SpeechWindow : Window
{
    private readonly ITts _tts = AppController.Instance.Tts;
    private readonly TextBox _box;
    private readonly ComboBox _voices;
    private readonly Slider _rate;
    private readonly Button _play;
    private readonly TextBlock _info;
    private ISpeaking? _speaking;
    private bool _paused;

    public SpeechWindow(string text)
    {
        Ui.Prepare(this, "Rewordly – Listen", 640, 440);
        // Chat and Preview are topmost. Keep the playback controls visible above them.
        Topmost = true;
        _box = Ui.Area(TextUtil.NormalizeBlankLines(text), readOnly: true);
        _box.IsInactiveSelectionHighlightEnabled = true;
        _box.ClearSelectionOnLostFocus = false;
        _voices = new ComboBox { MinWidth = 300, Margin = new Thickness(0, 0, 8, 6) };
        _rate = new Slider { Minimum = -5, Maximum = 5, Value = 0, Width = 160, TickFrequency = 1, IsSnapToTickEnabled = true, Margin = new Thickness(0, 0, 12, 0) };
        Avalonia.Automation.AutomationProperties.SetName(_box, "Text to read aloud");
        Avalonia.Automation.AutomationProperties.SetName(_voices, "Voice");
        Avalonia.Automation.AutomationProperties.SetName(_rate, "Speed");
        _rate.TemplateApplied += (_, e) =>
        {
            if (e.NameScope.Find<Button>("PART_DecreaseButton") is { } down)
                Avalonia.Automation.AutomationProperties.SetName(down, "Decrease speed");
            if (e.NameScope.Find<Button>("PART_IncreaseButton") is { } up)
                Avalonia.Automation.AutomationProperties.SetName(up, "Increase speed");
        };
        _play = Ui.Btn("Play", PlayPause, primary: true, icon: "Play");
        var stop = Ui.Btn("Stop", Stop, icon: "Stop", hue: "Muted");
        _info = Ui.Text("", muted: true);
        var more = Ui.Btn("Get more voices", icon: "PersonVoice", hue: "Orange", onClick: () => { if (_tts.MoreVoicesLink != null) Os.Open(_tts.MoreVoicesLink); else _info.Text = _tts.MoreVoicesHint; });
        ToolTip.SetTip(more, _tts.MoreVoicesHint);

        IReadOnlyList<Voice> voices = Array.Empty<Voice>();
        try { voices = _tts.Voices(); } catch (Exception ex) { Log.Error("tts.voices", ex); }
        _voices.ItemsSource = voices;
        var culture = LanguageGuess.GuessCulture(text);
        var pick = Tts.Pick(voices, culture);
        if (pick != null) _voices.SelectedItem = pick;
        else if (voices.Count > 0) { _voices.SelectedIndex = 0; _info.Text = $"No voice for {culture} found; using {voices[0]}."; }
        if (voices.Count == 0) { _play.IsEnabled = false; _info.Text = _tts.MoreVoicesHint; }

        var speed = Ui.Text("Normal", muted: true);
        speed.MinWidth = 60;
        _rate.PropertyChanged += (_, e) =>
        {
            if (e.Property != Slider.ValueProperty) return;
            var v = (int)_rate.Value;
            speed.Text = v == 0 ? "Normal" : v > 0 ? $"Faster (+{v})" : $"Slower ({v})";
        };
        ToolTip.SetTip(_rate, "Changes apply the next time you press Play.");
        ToolTip.SetTip(_play, "Play or pause (Space).");
        _box.Margin = new Thickness(0, 0, 0, 6);
        var root = Ui.Rows("*,Auto,Auto,Auto", _box,
            Ui.Row(_play, stop, Ui.Text("Voice:", muted: true), _voices),
            Ui.Row(Ui.Text("Speed:", muted: true), _rate, speed, more),
            Ui.Row(Ui.Hint($"Speech engine: {_tts.EngineName}"), _info));
        root.Margin = new Thickness(14, 12);
        Content = Ui.Framed(Ui.Header("Listen", "Read the text aloud with your computer's own voices (offline)", "Speaker2", compact: true), root);

        AddHandler(KeyDownEvent, (object? _, KeyEventArgs e) =>
        {
            if (_voices.IsDropDownOpen) return;
            if (e.Key == Key.Escape) Close();
            else if (e.Key == Key.Space && _play.IsEnabled && e.Source is not (Button or ComboBox))
            {
                e.Handled = true;
                PlayPause();
            }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        Closed += (_, _) => _speaking?.Stop();
        Opened += (_, _) => { _box.Focus(); if (_play.IsEnabled) PlayPause(); };
    }

    private void PlayPause()
    {
        try
        {
            if (_speaking == null)
            {
                var s = _tts.Speak(_box.Text ?? "", _voices.SelectedItem as Voice, (int)_rate.Value);
                s.Completed += () => Dispatcher.UIThread.Post(() => { if (_speaking == s) Finished(); });
                s.Progress += (pos, len) => Dispatcher.UIThread.Post(() => { if (_speaking == s) Highlight(pos, len); });
                _speaking = s; _paused = false; SetPlay(_tts.CanPause ? "Pause" : "Playing…", _tts.CanPause ? "Pause" : "Speaker2");
            }
            else if (!_tts.CanPause) return;
            else if (_paused) { _speaking.Resume(); _paused = false; SetPlay("Pause", "Pause"); }
            else { _speaking.Pause(); _paused = true; SetPlay("Resume", "Play"); }
        }
        catch (Exception ex) { Log.Error("tts", ex); _info.Text = "Could not start speech: " + ex.Message; _speaking = null; }
    }

    private void SetPlay(string text, string icon) => Ui.SetButtonContent(_play, text, icon, null);

    private void Stop()
    {
        _speaking?.Stop();
        Finished();
    }

    private void Finished()
    {
        _speaking = null; _paused = false; SetPlay("Play", "Play");
        _box.SelectionStart = _box.SelectionEnd = 0;
    }

    private void Highlight(int start, int length)
    {
        var t = _box.Text ?? "";
        if (start < 0 || start + length > t.Length) return;
        _box.SelectionStart = start;
        _box.SelectionEnd = start + length;
    }
}
