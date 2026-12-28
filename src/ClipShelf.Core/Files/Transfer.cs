namespace ClipShelf.Core.Files;

public sealed class Transfer
{
    private readonly Action<Transfer> _onFinished;
    private readonly CancellationTokenSource _cancellation = new();
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Transfer(string sourcePath, string targetPath, bool isUndo, Action<Transfer> onFinished)
    {
        SourcePath = sourcePath;
        TargetPath = targetPath;
        IsUndo = isUndo;
        _onFinished = onFinished;
    }

    public string SourcePath { get; }

    public string TargetPath { get; }

    public bool IsUndo { get; }

    public string? IdenticalPath { get; init; }

    public bool KeepsSource { get; init; }

    public bool NeedsOwnCopy { get; init; }

    public string FileName => Path.GetFileName(SourcePath);

    public TransferState State { get; internal set; }

    public int Percent { get; internal set; }

    public string? Error { get; internal set; }

    public Exception? Exception { get; internal set; }

    public bool IsBlocked { get; internal set; }

    public Task Completion => _completion.Task;

    internal CancellationToken CancellationToken => _cancellation.Token;

    internal void Cancel() => _cancellation.Cancel();

    internal void RunFinished() => _onFinished(this);

    internal void Complete() => _completion.TrySetResult();
}
