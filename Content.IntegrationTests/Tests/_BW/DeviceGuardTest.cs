// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Client._BW.Device;
using Content.IntegrationTests.Fixtures;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Input;

namespace Content.IntegrationTests.Tests._BW;

[TestFixture]
[TestOf(typeof(DeviceGuard))]
public sealed class DeviceGuardTest : GameTest
{
    /// <summary>
    ///     The cover takes the first click and lets the next ones through, until it is not needed at all.
    /// </summary>
    [Test]
    public async Task CoverTakesFirstClick()
    {
        var client = Pair.Client;
        var pressed = 0;
        Button key = default!;
        DeviceGuard guard = default!;
        BaseButton cover = default!;

        await client.WaitAssertion(() =>
        {
            key = new Button();
            key.OnPressed += _ => pressed++;
            guard = new DeviceGuard();
            guard.AddChild(key);

            cover = (BaseButton) guard.Children.Last();
            Assert.That(cover, Is.Not.EqualTo(key), "The cover has to be above the key");
            Assert.That(cover.MouseFilter, Is.EqualTo(Control.MouseFilterMode.Stop));
        });

        await Click(cover);
        Assert.That(cover.MouseFilter, Is.EqualTo(Control.MouseFilterMode.Ignore), "A raised cover must not take clicks");
        Assert.That(pressed, Is.Zero);

        await Click(key);
        Assert.That(pressed, Is.EqualTo(1));

        await client.WaitAssertion(() =>
        {
            guard.Guarded = false;
            Assert.That(cover.MouseFilter, Is.EqualTo(Control.MouseFilterMode.Ignore));
            guard.Guarded = true;
            Assert.That(cover.MouseFilter, Is.EqualTo(Control.MouseFilterMode.Stop), "The cover has to fall when there is something to guard again");
        });
    }

    private async Task Click(Control control)
    {
        foreach (var state in new[] { BoundKeyState.Down, BoundKeyState.Up })
        {
            var args = new GUIBoundKeyEventArgs(EngineKeyFunctions.UIClick, state, default, default, default, default);
            await Pair.Client.DoGuiEvent(control, args);
        }
    }
}
