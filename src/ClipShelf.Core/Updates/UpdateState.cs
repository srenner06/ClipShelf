namespace ClipShelf.Core.Updates;

public enum UpdateState
{
    Idle,
    Checking,
    Downloading,
    WaitingForTransfers,
    Restarting,
}
