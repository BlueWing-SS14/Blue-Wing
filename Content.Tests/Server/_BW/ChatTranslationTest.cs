#nullable enable
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Content.Server._BW.Translation;
using Content.Shared.Chat;
using NUnit.Framework;

namespace Content.Tests.Server._BW;

[TestFixture]
public sealed class ChatTranslationTest
{
    [TestCase(ChatChannel.Local, "Помогите!", true, false, "en")]
    [TestCase(ChatChannel.Radio, "Help in medbay!", false, true, "ru")]
    [TestCase(ChatChannel.Whisper, "Ёж", true, true, "en")]
    [TestCase(ChatChannel.LOOC, "hello", true, true, "ru")]
    [TestCase(ChatChannel.OOC, "Где ATM?", true, true, "en")]
    [TestCase(ChatChannel.Local, "Hello", true, false, null)]
    [TestCase(ChatChannel.Local, "Привет", false, true, null)]
    [TestCase(ChatChannel.Local, "Привет", false, false, null)]
    [TestCase(ChatChannel.Radio, "123!?...", true, true, null)]
    [TestCase(ChatChannel.AdminChat, "Hello", true, true, null)]
    [TestCase(ChatChannel.Server, "Hello", true, true, null)]
    [TestCase(ChatChannel.Dead, "Hello", true, true, null)]
    [TestCase(ChatChannel.Emotes, "Hello", true, true, null)]
    public void Direction(ChatChannel channel, string text, bool incoming, bool outgoing, string? target)
    {
        Assert.That(ChatTranslator.Target(channel, text, incoming, outgoing), Is.EqualTo(target));
    }

    [Test]
    public async Task SharePendingRequestAndCache()
    {
        var handler = new Handler();
        using var http = new HttpClient(handler);
        var translator = new ChatTranslator(http, Assert.Fail);
        var first = translator.TranslateAsync("Привет", "en");
        var second = translator.TranslateAsync("Привет", "en");
        Assert.That(handler.Count, Is.EqualTo(1));
        handler.Response.SetResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { translatedText = "Hello\nthere!" }),
        });
        Assert.That(await first, Is.EqualTo("Hello there!"));
        Assert.That(await second, Is.EqualTo("Hello there!"));
        Assert.That(await translator.TranslateAsync("Привет", "en"), Is.EqualTo("Hello there!"));
        Assert.That(handler.Count, Is.EqualTo(1));
        Assert.That(handler.Url, Is.EqualTo("http://127.0.0.1:5005/translate"));
        Assert.That(handler.Body.GetProperty("q").GetString(), Is.EqualTo("Привет"));
        Assert.That(handler.Body.GetProperty("source").GetString(), Is.EqualTo("ru"));
        Assert.That(handler.Body.GetProperty("target").GetString(), Is.EqualTo("en"));
    }

    [Test]
    public async Task OutgoingEnglishUsesRussianTarget()
    {
        var handler = new Handler();
        using var http = new HttpClient(handler);
        var translator = new ChatTranslator(http, Assert.Fail);
        handler.Response.SetResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { translatedText = " Нужен врач! " }),
        });
        Assert.That(await translator.TranslateAsync("Need a doctor!", "ru"), Is.EqualTo("Нужен врач!"));
        Assert.That(handler.Body.GetProperty("source").GetString(), Is.EqualTo("en"));
        Assert.That(handler.Body.GetProperty("target").GetString(), Is.EqualTo("ru"));
    }

    [Test]
    public async Task TimeoutKeepsOriginalAndDoesNotRetryImmediately()
    {
        var handler = new Handler();
        using var http = new HttpClient(handler);
        var translator = new ChatTranslator(http, _ => { });
        handler.Response.SetCanceled();
        Assert.That(await translator.TranslateAsync("Привет", "en"), Is.Null);
        Assert.That(await translator.TranslateAsync("Другая строка", "en"), Is.Null);
        Assert.That(handler.Count, Is.EqualTo(1));
    }

    [TestCase(HttpStatusCode.ServiceUnavailable)]
    [TestCase(HttpStatusCode.OK)]
    public async Task InvalidResponseBacksOff(HttpStatusCode status)
    {
        var handler = new Handler();
        using var http = new HttpClient(handler);
        var warnings = 0;
        var translator = new ChatTranslator(http, _ => warnings++);
        handler.Response.SetResult(new HttpResponseMessage(status) { Content = JsonContent.Create(new { }) });
        Assert.That(await translator.TranslateAsync("hello", "ru"), Is.Null);
        Assert.That(await translator.TranslateAsync("another", "ru"), Is.Null);
        Assert.That(handler.Count, Is.EqualTo(1));
        Assert.That(warnings, Is.EqualTo(1));
    }

    private sealed class Handler : HttpMessageHandler
    {
        public readonly TaskCompletionSource<HttpResponseMessage> Response = new();
        public int Count;
        public string? Url;
        public JsonElement Body;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Count++;
            Url = request.RequestUri?.AbsoluteUri;
            Body = await request.Content!.ReadFromJsonAsync<JsonElement>(token);
            return await Response.Task;
        }
    }
}
