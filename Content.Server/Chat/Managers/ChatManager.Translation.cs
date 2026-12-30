using System.Net.Http;
using System.Threading.Tasks;
using Content.Server._BW.Translation;
using Content.Shared.CCVar;
using Content.Shared.Chat;
using Robust.Shared.Network;
using Robust.Shared.Player;

namespace Content.Server.Chat.Managers;

internal sealed partial class ChatManager
{
    private static readonly HttpClient TranslationClient = new(new HttpClientHandler
    {
        UseProxy = false,
        AllowAutoRedirect = false,
        MaxConnectionsPerServer = 4,
    })
    {
        Timeout = TimeSpan.FromSeconds(4),
        MaxResponseContentBufferSize = 16_384,
    };

    private ChatTranslator? _translator;

    public void SendWithTranslation(ChatMessage msg, INetChannel client, EntityUid source, NetUserId? author = null)
    {
        string? target = null;
        if (!msg.HideChat && _configurationManager.GetCVar(BWCVars.ChatTranslationEnabled))
        {
            ICommonSession? sender;
            if (author is { } id)
                _player.TryGetSessionById(id, out sender);
            else
                _player.TryGetSessionByEntity(source, out sender);

            if (sender != null)
            {
                var incoming = _netConfigManager.GetClientCVar(client, BWCVars.TranslateIncoming);
                var outgoing = _netConfigManager.GetClientCVar(sender.Channel, BWCVars.TranslateOutgoing);
                target = ChatTranslator.Target(msg.Channel, msg.Message, incoming, outgoing);
            }
        }

        var packet = new MsgChatMessage { Message = msg };
        if (target != null)
            packet.TranslationId = Random.Shared.NextInt64(1, long.MaxValue);

        _netManager.ServerSendMessage(packet, client);
        if (target != null)
            _ = SendTranslationAsync(client, packet.TranslationId, msg.Message, target);
    }

    private async Task SendTranslationAsync(INetChannel client, long id, string text, string target)
    {
        _translator ??= new ChatTranslator(TranslationClient, warning => _sawmill?.Warning(warning));
        var result = await _translator.TranslateAsync(text, target);
        // Await resumes on Robust's game thread. Never resolve a new channel after reconnect.
        if (result != null && client.IsConnected && _configurationManager.GetCVar(BWCVars.ChatTranslationEnabled))
            _netManager.ServerSendMessage(new MsgChatTranslation { Id = id, Text = result }, client);
    }
}
