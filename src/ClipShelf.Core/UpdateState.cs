namespace ClipShelf.Core;

public enum UpdateState
{
    Idle,
    Checking,
    Downloading,
    WaitingForTransfers,
    Restarting,
}
