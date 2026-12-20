namespace Content.Server._BW.Gulag;

public sealed class GulagChatMessageAttemptEvent(bool isInGameOoc = false) : CancellableEntityEventArgs
{
    public readonly bool IsInGameOoc = isInGameOoc;
}
