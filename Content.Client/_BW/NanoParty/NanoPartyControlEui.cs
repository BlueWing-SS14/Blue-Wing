using Content.Client.Eui;
using Content.Shared._BW.NanoParty;
using Content.Shared.Eui;
using JetBrains.Annotations;

namespace Content.Client._BW.NanoParty;

[UsedImplicitly]
public sealed class NanoPartyControlEui : BaseEui
{
    private readonly NanoPartyControlWindow _window = new();
    private bool _closing;

    public NanoPartyControlEui()
    {
        _window.OnClose += () =>
        {
            if (!_closing)
                SendMessage(new CloseEuiMessage());
        };
        _window.OnStart += (users, tests, conditions) => SendMessage(new NanoPartyControlStartMessage(users, tests, conditions));
        _window.OnStop += () => SendMessage(new NanoPartyControlStopMessage());
        _window.OnRefresh += () => SendMessage(new NanoPartyControlRefreshMessage());
    }

    public override void Opened()
    {
        base.Opened();
        _window.OpenCentered();
    }

    public override void Closed()
    {
        base.Closed();
        _closing = true;
        _window.Close();
    }

    public override void HandleState(EuiStateBase state)
    {
        base.HandleState(state);

        if (state is NanoPartyControlState control)
            _window.SetState(control);
    }

    public override void HandleMessage(EuiMessageBase msg)
    {
        base.HandleMessage(msg);

        if (msg is NanoPartyControlReplyMessage reply)
            _window.SetReply(reply.Text, reply.Failed);
    }
}
