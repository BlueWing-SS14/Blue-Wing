using Content.Client._RW.UserInterface.Systems.Chat.RichText;
using Robust.Shared.Prototypes;

namespace Content.Client.UserInterface.Systems.Chat.Widgets;

public partial class ChatBox
{
    [Dependency] private readonly IPrototypeManager _emojiPrototypeManager = default!;

    private bool _suppressEmojiAliasRewrite;

    private string PrepareEmojiMarkup(string markup, bool allowAliases)
    {
        return ChatEmojiRichText.ReplaceEmojiMarkup(markup, allowAliases, _emojiPrototypeManager);
    }

    private bool RewriteEmojiAliases()
    {
        if (!_controller.IsEmojiAllowed(_controller.ResolveEffectiveInputChannel(this)))
            return false;

        return ChatEmojiRichText.RewriteEmojiAliases(
            ChatInput.Input,
            _emojiPrototypeManager,
            ref _suppressEmojiAliasRewrite);
    }
}
