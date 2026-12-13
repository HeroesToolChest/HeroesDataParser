using Spectre.Console;
using Spectre.Console.Rendering;

namespace HeroesDataParser.Tests.TestHelpers;

/// <summary>
/// A <see cref="TestConsole"/> that cancels a token once a given text has been written, so a test can cancel at a point that is only marked by console output
/// (such as between a service's own cancellation check and its next load).
/// </summary>
public sealed class CancelOnOutputConsole : IAnsiConsole
{
    private readonly TestConsole _testConsole = new();
    private readonly string _text;
    private readonly CancellationTokenSource _cancellationTokenSource;

    public CancelOnOutputConsole(string text, CancellationTokenSource cancellationTokenSource)
    {
        _text = text;
        _cancellationTokenSource = cancellationTokenSource;
    }

    public string Output => _testConsole.Output;

    public Profile Profile => _testConsole.Profile;

    public IAnsiConsoleCursor Cursor => _testConsole.Cursor;

    public IAnsiConsoleInput Input => _testConsole.Input;

    public IExclusivityMode ExclusivityMode => _testConsole.ExclusivityMode;

    public RenderPipeline Pipeline => _testConsole.Pipeline;

    public void Clear(bool home) => _testConsole.Clear(home);

    public void WriteAnsi(Action<AnsiWriter> action) => _testConsole.WriteAnsi(action);

    public void Write(IRenderable renderable)
    {
        _testConsole.Write(renderable);

        if (!_cancellationTokenSource.IsCancellationRequested && _testConsole.Output.Contains(_text, StringComparison.Ordinal))
            _cancellationTokenSource.Cancel();
    }
}
