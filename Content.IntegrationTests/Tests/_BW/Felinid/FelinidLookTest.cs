using Content.IntegrationTests.Tests.Interaction;
using Content.Shared.Inventory;
using Robust.Client.GameObjects;

namespace Content.IntegrationTests.Tests._BW.Felinid;

public sealed class FelinidLookTest : InteractionTest
{
    private const string OuterEar = "FelinidEarsBasic-basic_outer";
    private const string InnerEar = "FelinidEarsBasic-basic_inner";
    private const string TailTip = "FelinidTailBasic-basic_tail_tip";

    protected override string PlayerPrototype => "MobFelinid";

    [Test]
    public async Task HelmetHidesEarsButNotTail()
    {
        await RunTicks(20);
        await AssertVisible(ears: true);

        await SpawnTarget("ClothingHeadHelmetEVA");
        await Server.WaitAssertion(() =>
        {
            var inventory = SEntMan.System<InventorySystem>();
            Assert.That(inventory.TryEquip(SPlayer, STarget!.Value, "head", force: true));
        });
        await RunTicks(20);
        await AssertVisible(ears: false);

        await Server.WaitPost(() => SEntMan.DeleteEntity(STarget));
        await RunTicks(20);
        await AssertVisible(ears: true);
    }

    private async Task AssertVisible(bool ears)
    {
        await Client.WaitAssertion(() =>
        {
            var sprites = CEntMan.System<SpriteSystem>();
            var sprite = CEntMan.GetComponent<SpriteComponent>(CPlayer);
            Assert.Multiple(() =>
            {
                Assert.That(sprite[sprites.LayerMapGet(CPlayer, OuterEar)].Visible, Is.EqualTo(ears), OuterEar);
                Assert.That(sprite[sprites.LayerMapGet(CPlayer, InnerEar)].Visible, Is.EqualTo(ears), InnerEar);
                Assert.That(sprite[sprites.LayerMapGet(CPlayer, TailTip)].Visible, TailTip);
            });
        });
    }
}
