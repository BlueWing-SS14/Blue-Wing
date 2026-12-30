using Lidgren.Network;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared.Chat;

/// <summary>Plain text supplement for a previously delivered chat line.</summary>
public sealed class MsgChatTranslation : NetMessage
{
    public override MsgGroups MsgGroup => MsgGroups.Command;

    public long Id;
    public string Text = string.Empty;

    public override void ReadFromBuffer(NetIncomingMessage buffer, IRobustSerializer serializer)
    {
        Id = buffer.ReadInt64();
        Text = buffer.ReadString();
    }

    public override void WriteToBuffer(NetOutgoingMessage buffer, IRobustSerializer serializer)
    {
        buffer.Write(Id);
        buffer.Write(Text);
    }
}
