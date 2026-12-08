using System.Diagnostics;
using System.IO;
using System.Windows.Threading;

namespace PoeHelper.Collector.ViewModels;

internal sealed partial class CollectorViewModel(CorpusStore store, SampleRecorder recorder, GuideTracker guide)
    : ObservableObject, IDisposable
{
    private KeyboardHook? _keyboard;
    private string? _lastGameId;
    private ChecklistRow? _currentStep;

    [ObservableProperty]
    private string _gameStatus = "Ожидание окна игры…";

    [ObservableProperty]
    private string _captureStatus = "";

    [ObservableProperty]
    private GuideStep _step = GuideStep.Empty;

    [ObservableProperty]
    private string _result =
        "Переключитесь в игру и следуйте подсказке. Ctrl+Alt+C — снимок предмета, F8 — предмет на земле, " +
        "F9 — снимок без предмета, F10 — пропустить шаг.";

    [ObservableProperty]
    private Severity _resultSeverity = Severity.Info;

    [ObservableProperty]
    private GameColumn _poe1 = GameColumn.Empty;

    [ObservableProperty]
    private GameColumn _poe2 = GameColumn.Empty;

    [ObservableProperty]
    private int _gameOverride;

    [ObservableProperty]
    private string _selectedTag = "";

    [ObservableProperty]
    private int _overlayIndex;

    [ObservableProperty]
    private bool _canReject;

    [ObservableProperty]
    private bool _canSkip;

    [ObservableProperty]
    private bool _canUnskip;

    public event Action<Report>? Reported;

    public IReadOnlyList<TagOption> Tags { get; } = Checklist.Tags;

    public OverlayPosition OverlayPosition => (OverlayPosition)Math.Max(0, OverlayIndex);

    private string GuideGame => Override ?? _lastGameId ?? Games.Poe1;

    private string? Override => GameOverride switch
    {
        1 => Games.Poe1,
        2 => Games.Poe2,
        _ => null,
    };

    public void Start()
    {
        UpdateGuide();
        if (!WindowCapture.IsSupported())
        {
            Show(new Report("Windows.Graphics.Capture не поддерживается в этой системе.", null, Severity.Error));
            return;
        }

        var dispatcher = Dispatcher.CurrentDispatcher;
        _keyboard = new KeyboardHook();
        _keyboard.HotkeyPressed += vk => dispatcher.BeginInvoke(() => OnHotkey(vk, Stopwatch.GetTimestamp()));
    }

    public GameWindow? WatchGameWindow()
    {
        var window = GameWindow.FromForeground();
        if (window == null)
        {
            GameStatus = "PoE не в фокусе";
            CaptureStatus = recorder.IsCaptureActive ? "Захват: сессия активна (последнее окно игры)" : "Захват: не запущен";
            return null;
        }

        if (window.Game != _lastGameId)
        {
            _lastGameId = window.Game;
            UpdateGuide();
        }

        GameStatus = $"В фокусе: {Games.Label(Override ?? window.Game)} — {Path.GetFileName(window.ExePath ?? "?")}, " +
                     $"{window.Width}×{window.Height}";
        if (Native.IsIconic(window.Hwnd))
            return window;

        try
        {
            recorder.KeepSession(window);
            CaptureStatus = "Захват: сессия активна";
        }
        catch (Exception ex)
        {
            CaptureStatus = "Захват: ошибка запуска — " + ex.Message;
        }
        return window;
    }

    public Task OnClipboardUpdateAsync(long timestamp) =>
        GameWindow.FromForeground() is { } window
            ? RecordAsync(recorder.RecordCopiedAsync(Request(window, timestamp), _keyboard?.CopyBefore(timestamp)))
            : Task.CompletedTask;

    public void Dispose()
    {
        _keyboard?.Dispose();
        recorder.Dispose();
    }

    partial void OnGameOverrideChanged(int value) => UpdateGuide();

    private void OnHotkey(uint vk, long timestamp)
    {
        if (GameWindow.FromForeground() is not { } window)
            return;

        if (vk == Native.VK_F8)
            _ = RecordAsync(recorder.RecordGroundAsync(Request(window, timestamp)));
        else if (vk == Native.VK_F9)
            _ = RecordAsync(recorder.RecordNegativeAsync(Request(window, timestamp)));
        else if (vk == Native.VK_F10)
            SkipStep();
    }

    private SampleRequest Request(GameWindow window, long timestamp) =>
        new(window, Override ?? window.Game, SelectedTag, timestamp);

    private async Task RecordAsync(Task<RecordResult?> recording)
    {
        var step = _currentStep;
        var stepGame = GuideGame;
        if (await recording is not { } result)
            return;

        var rows = (IReadOnlyList<ChecklistRow>)[];
        if (result is SampleSaved)
        {
            CanReject = true;
            rows = UpdateGuide();
        }
        Show(SampleReport.Of(result, new StepContext(step, stepGame, rows), store.Root));
    }

    [RelayCommand]
    private void Reject()
    {
        if (recorder.RejectLast() is not { } rejected)
            return;

        CanReject = false;
        UpdateGuide();
        Show(new Report($"Снимок {rejected.Id} перенесён в {CorpusStore.RejectedDir} и больше не считается.",
            "Последний снимок убран", Severity.Warning, Beep: false));
    }

    [RelayCommand]
    private void SkipStep()
    {
        if (_currentStep is not { } step)
            return;

        guide.Skip(GuideGame, step);
        UpdateGuide();
        Show(new Report($"Шаг «{step.Label}» пропущен.", $"Шаг «{step.Label}» пропущен", Severity.Warning, Beep: false));
    }

    [RelayCommand]
    private void Unskip()
    {
        guide.Unskip(GuideGame);
        UpdateGuide();
    }

    [RelayCommand]
    private void OpenCorpus() => Process.Start(new ProcessStartInfo("explorer.exe", store.Root) { UseShellExecute = true });

    private IReadOnlyList<ChecklistRow> UpdateGuide()
    {
        var game = GuideGame;
        var state = guide.Evaluate(game);
        Poe1 = GameColumn.From("PoE 1", state.Poe1, guide.SampleCount(Games.Poe1));
        Poe2 = GameColumn.From("PoE 2", state.Poe2, guide.SampleCount(Games.Poe2));
        Step = state.Step;
        CanSkip = state.Current != null;
        CanUnskip = guide.HasSkipped(game);
        // The situation follows the step only when the step changes, so a manual choice is kept.
        if (state.StepChanged)
        {
            var tag = state.Current?.Entry.Tag ?? "";
            SelectedTag = Tags.Any(t => t.Value == tag) ? tag : "";
        }
        _currentStep = state.Current;
        return state.Rows;
    }

    private void Show(Report report)
    {
        Result = report.Message;
        ResultSeverity = report.Severity;
        Reported?.Invoke(report);
    }
}
