namespace Content.Shared.DeviceLinking.Events
{
    public sealed class PortDisconnectedEvent : EntityEventArgs
    {
        public readonly string Port;
        public readonly EntityUid? RemovedPortUid; // BW: entity on the other end of the removed link

        public PortDisconnectedEvent(string port, EntityUid? removedPortUid = null) // BW: optional other endpoint
        {
            Port = port;
            RemovedPortUid = removedPortUid; // BW: optional other endpoint
        }
    }
}
