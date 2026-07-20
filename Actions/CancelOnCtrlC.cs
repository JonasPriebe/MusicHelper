namespace musicHelper.Actions;

internal sealed class CancelOnCtrlC : IDisposable
{
    private CancellationTokenSource Cts { get; } = new();

    private readonly ConsoleCancelEventHandler _handler;
    private bool _disposed;

    public CancelOnCtrlC()
    {
        _handler = (sender, eventArgs) =>
        {
            eventArgs.Cancel = true;
            Cts.Cancel();
        };
        Console.CancelKeyPress += _handler;
    }

    public CancellationToken Token => Cts.Token;

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;

        Console.CancelKeyPress -= _handler;
        Cts.Dispose();
    }
}