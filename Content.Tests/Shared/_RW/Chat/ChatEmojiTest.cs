using Content.Shared.Chat;
using NUnit.Framework;

namespace Content.Tests.Shared._RW.Chat;

[TestFixture]
[TestOf(typeof(ChatEmoji))]
public sealed class ChatEmojiTest
{
    [Test]
    public void ParseAllowedChannels()
    {
        var expected =
            ChatSelectChannel.Local |
            ChatSelectChannel.Radio |
            ChatSelectChannel.OOC;

        Assert.That(ChatEmoji.ParseAllowedChannels("Local, radio | OOC"), Is.EqualTo(expected));
        Assert.That(ChatEmoji.ParseAllowedChannels("all"), Is.EqualTo(ChatEmoji.AllAllowedChannels));
        Assert.That(ChatEmoji.ParseAllowedChannels("all, none"), Is.EqualTo(ChatEmoji.AllAllowedChannels));
        Assert.That(ChatEmoji.ParseAllowedChannels("none"), Is.EqualTo(ChatSelectChannel.None));
        Assert.That(ChatEmoji.ParseAllowedChannels("Local, none"), Is.EqualTo(ChatSelectChannel.None));
        Assert.That(ChatEmoji.ParseAllowedChannels("123"), Is.EqualTo(ChatEmoji.DefaultAllowedChannels));
        Assert.That(ChatEmoji.ParseAllowedChannels("invalid"), Is.EqualTo(ChatEmoji.DefaultAllowedChannels));
    }

    [Test]
    public void ReplaceAliasesPreservesCursorPosition()
    {
        Assert.That(ChatEmoji.TryGet("smile", out var smile), Is.True);
        Assert.That(ChatEmoji.TryGet("grin", out var grin), Is.True);

        const string singleInput = "before :smile: after";
        var singleResult = ChatEmoji.ReplaceAliases(
            singleInput,
            singleInput.Length,
            null,
            out var singleCursor);
        var singleExpected = $"before {smile.Value} after";

        const string multiInput = ":smile: :grin: foo";
        var multiEndResult = ChatEmoji.ReplaceAliases(
            multiInput,
            multiInput.Length,
            null,
            out var multiEndCursor);
        var multiExpected = $"{smile.Value} {grin.Value} foo";

        ChatEmoji.ReplaceAliases(multiInput, 16, null, out var multiTailCursor);
        ChatEmoji.ReplaceAliases(multiInput, 10, null, out var multiInsideCursor);
        ChatEmoji.ReplaceAliases("hi :smile: :grin:", 1, null, out var beforeCursor);
        ChatEmoji.ReplaceAliases(":smile: ok :grin:", 9, null, out var betweenCursor);

        Assert.Multiple(() =>
        {
            Assert.That(singleResult, Is.EqualTo(singleExpected));
            Assert.That(singleCursor, Is.EqualTo(singleExpected.Length));
            Assert.That(multiEndResult, Is.EqualTo(multiExpected));
            Assert.That(multiEndCursor, Is.EqualTo(multiExpected.Length));
            Assert.That(multiTailCursor, Is.EqualTo($"{smile.Value} {grin.Value} f".Length));
            Assert.That(multiInsideCursor, Is.EqualTo($"{smile.Value} {grin.Value}".Length));
            Assert.That(beforeCursor, Is.EqualTo(1));
            Assert.That(betweenCursor, Is.EqualTo($"{smile.Value} o".Length));
        });
    }

    [Test]
    public void ReplaceAliasesSkipsMarkupTags()
    {
        Assert.That(ChatEmoji.TryGet("smile", out var smile), Is.True);

        const string input = "[cmdlink=\":x:\" command=\":v:\"/] :smile:";
        var result = ChatEmoji.ReplaceAliases(input, skipMarkup: true);

        Assert.That(result, Is.EqualTo($"[cmdlink=\":x:\" command=\":v:\"/] {smile.Value}"));
    }

    [Test]
    public void StripDirectEmojiPreservesText()
    {
        Assert.That(ChatEmoji.TryGet("smile", out var smile), Is.True);

        var input = $"before {smile.Value} after";
        Assert.That(ChatEmoji.StripDirectEmoji(input), Is.EqualTo("before  after"));
    }

    [Test]
    public void ApplyPolicyIgnoresUnmappedServerChannel()
    {
        Assert.That(ChatEmoji.TryGet("smile", out var smile), Is.True);

        var input = $"server {smile.Value} notice";
        var result = ChatEmoji.ApplyPolicy(input, ChatChannel.Server, ChatSelectChannel.None);

        Assert.That(result, Is.EqualTo(input));
    }
}
