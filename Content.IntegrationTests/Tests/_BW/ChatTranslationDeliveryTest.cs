using System.Linq;
using Content.Client.UserInterface.Systems.Chat;
using Content.Shared.Chat;
using Robust.Client.UserInterface;
using Robust.Shared.Network;

namespace Content.IntegrationTests.Tests._BW;

public sealed class ChatTranslationDeliveryTest : GameTest
{
    [SidedDependency(Side.Server)] private IServerNetManager _net = default!;
    [SidedDependency(Side.Client)] private IUserInterfaceManager _ui = default!;

    [Test]
    public async Task OutOfOrderAndDeletedMessages()
    {
        const int sender = -123456;
        await Server.WaitAssertion(() =>
        {
            foreach (var id in new[] { 101, 102 })
            {
                _net.ServerSendMessage(new MsgChatMessage
                {
                    TranslationId = id,
                    Message = new ChatMessage(ChatChannel.OOC, "Привет", "Привет", default, sender),
                }, ServerSession!.Channel);
            }

            _net.ServerSendMessage(new MsgChatTranslation { Id = 102, Text = "Hello [test]" }, ServerSession!.Channel);
        });
        await Pair.RunTicksSync(10);

        await Client.WaitAssertion(() =>
        {
            var chat = _ui.GetUIController<ChatUIController>();
            var lines = chat.History.Where(h => h.Msg.SenderKey == sender).ToList();
            Assert.That(lines, Has.Count.EqualTo(2));
            Assert.That(lines[0].Msg.Translation, Is.Null);
            Assert.That(lines[1].Msg.Translation, Is.EqualTo("Hello [test]"));
            Assert.That(lines[1].Msg.WrappedMessage, Is.EqualTo("Привет"));
            chat.Repopulate();
        });

        await Server.WaitAssertion(() =>
        {
            _net.ServerSendMessage(new MsgDeleteChatMessagesBy { Key = sender, Entities = new() }, ServerSession!.Channel);
            _net.ServerSendMessage(new MsgChatTranslation { Id = 101, Text = "Late" }, ServerSession.Channel);
        });
        await Pair.RunTicksSync(10);

        await Client.WaitAssertion(() =>
        {
            var chat = _ui.GetUIController<ChatUIController>();
            Assert.That(chat.History.Any(h => h.Msg.SenderKey == sender || h.Msg.Translation == "Late"), Is.False);
        });
    }
}
