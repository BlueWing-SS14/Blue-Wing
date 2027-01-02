using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server._BW.Economy;
using Content.Server.Administration;
using Content.Server.Cloning;
using Content.Server.Database;
using Content.Server.GameTicking;
using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Shared._BW.Economy;
using Content.Shared.Administration;
using Content.Shared.Afk.Events;
using Content.Shared.CartridgeLoader;
using Content.Shared.CCVar;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.NukeOps;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Content.Shared.Silicons.StationAi;
using Content.Shared.Stacks;
using Content.Shared.Storage.EntitySystems;
using Robust.Server.Player;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Network;
using ClientBankSystem = Content.Client._BW.Economy.BankSystem;

namespace Content.IntegrationTests.Tests._BW.Economy;

[TestFixture]
public sealed class BankTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, DummyTicker = false, Dirty = true };

    public const string WarRule = "BankTestWarRule";

    [TestPrototypes]
    private const string TestPrototypes = $@"
- type: entity
  id: {WarRule}
  components:
  - type: GameRule
  - type: NukeopsRule
    warDeclarationMinOps: 0
";

    private IServerDbManager Db => Server.ResolveDependency<IServerDbManager>();
    private BankSystem Bank => Server.System<BankSystem>();
    private EntityUid User => Server.ResolveDependency<IPlayerManager>().Sessions.Single().AttachedEntity!.Value;
    private EntityCoordinates Coordinates => SEntMan.GetComponent<TransformComponent>(User).Coordinates;

    [Test]
    public async Task CashIsDepositedOnce()
    {
        var atm = await SpawnAtm();
        await Server.WaitAssertion(() =>
        {
            var cash = SpawnHeld("BWCrown1000");

            Assert.That(Bank.TryDeposit(User, atm, cash), Is.True);
            Assert.That(SEntMan.EntityExists(cash), Is.True, "The replay has to happen before the cash is deleted");
            Assert.That(SEntMan.GetComponent<StackComponent>(cash).Count, Is.Zero);

            ResetCooldown();
            for (var i = 0; i < 10; i++)
            {
                Assert.That(Bank.TryDeposit(User, atm, cash), Is.False);
                Assert.That(Bank.TryDepositHeld(User, atm, 1000), Is.False);
                RaiseRequest(atm, new BankRequest(BankOperation.Deposit, 1000));
                RaiseInteractUsing(atm, cash);
            }
        });
        await Pair.RunTicksSync(5);

        Assert.That(await GetBalance(), Is.EqualTo(1000));
        Assert.That(GetCashInHands(), Is.Zero);
    }

    [Test]
    public async Task CashQueuedForDeletionIsRejected()
    {
        var atm = await SpawnAtm();
        await Server.WaitAssertion(() =>
        {
            var cash = SpawnHeld("BWCrown1000");
            SEntMan.QueueDeleteEntity(cash);

            Assert.That(Bank.TryDeposit(User, atm, cash), Is.False);
            Assert.That(Bank.TryDepositHeld(User, atm, 1000), Is.False);
        });

        Assert.That(await GetBalance(), Is.Zero);
    }

    [Test]
    public async Task OnlyRealCashIsAccepted()
    {
        var atm = await SpawnAtm();
        await Server.WaitAssertion(() =>
        {
            foreach (var prototype in new[] { "SpaceCash100", "SpaceCash1000", "SpaceCashCounterfeit250", "SheetSteel" })
            {
                var item = SpawnHeld(prototype);
                var stack = SEntMan.GetComponent<StackComponent>(item);
                var count = stack.Count;

                Assert.That(Bank.TryDeposit(User, atm, item), Is.False, $"Deposited {prototype}");
                Assert.That(Bank.TryDepositHeld(User, atm, 1), Is.False, $"Deposited held {prototype}");
                RaiseInteractUsing(atm, item);
                Assert.That(stack.Count, Is.EqualTo(count), $"Used up {prototype}");
            }

            var cash = SpawnHeld("BWCrown100");
            foreach (var invalid in new[] { int.MinValue, -1, 0, 101, int.MaxValue })
            {
                Assert.That(Bank.TryDeposit(User, atm, cash, invalid), Is.False, $"Deposited {invalid}");
            }

            Assert.That(SEntMan.GetComponent<StackComponent>(cash).Count, Is.EqualTo(100));
        });

        Assert.That(await GetBalance(), Is.Zero);
    }

    [Test]
    public async Task CashIsNotDuplicatedByCloning()
    {
        await Server.WaitAssertion(() =>
        {
            var cloning = Server.System<CloningSystem>();
            var cash = SpawnHeld("BWCrown1000");
            var bag = SEntMan.SpawnAtPosition("ClothingBackpack", Coordinates);
            var stored = SEntMan.SpawnAtPosition("BWCrown100", Coordinates);
            Assert.That(Server.System<SharedStorageSystem>().Insert(bag, stored, out _, playSound: false), Is.True);

            var speso = cloning.CopyItem(SEntMan.SpawnAtPosition("SpaceCash100", Coordinates), Coordinates);
            Assert.That(speso, Is.Not.Null);
            Assert.That(SEntMan.GetComponent<StackComponent>(speso!.Value).Count, Is.EqualTo(100));

            Assert.That(cloning.CopyItem(bag, Coordinates), Is.Not.Null);
            cloning.CopyItem(cash, Coordinates);
            Assert.That(CountCash(), Is.EqualTo(1100));
        });
        await Pair.RunTicksSync(5);

        await Server.WaitAssertion(() => Assert.That(CountCash(), Is.EqualTo(1100)));
    }

    [Test]
    [TestCase("BWCrown100", 100)]
    [TestCase("SpaceCash100", 0)]
    public async Task ClientSeesOnlyAcceptedCash(string prototype, int expected)
    {
        await Server.WaitPost(() => SpawnHeld(prototype));
        await Pair.RunTicksSync(10);

        await Client.WaitAssertion(() => Assert.That(Client.System<ClientBankSystem>().GetHeldCash(), Is.EqualTo(expected)));
    }

    [Test]
    public async Task WithdrawalsInOneTickCannotOverdraw()
    {
        await SetBalance(1000);

        var atm = await SpawnAtm();
        await Server.WaitAssertion(() =>
        {
            for (var i = 0; i < 10; i++)
            {
                RaiseRequest(atm, new BankRequest(BankOperation.Withdraw, 400));
            }
        });
        await Pair.RunTicksSync(5);
        Assert.That(await GetBalance(), Is.EqualTo(580), "The cooldown did not stop repeated requests");
        Assert.That(GetCashInHands(), Is.EqualTo(400));

        await Server.WaitAssertion(() =>
        {
            for (var i = 0; i < 10; i++)
            {
                ResetCooldown();
                RaiseRequest(atm, new BankRequest(BankOperation.Withdraw, 400));
            }
        });
        await Pair.RunTicksSync(5);
        Assert.That(await GetBalance(), Is.EqualTo(160));
        Assert.That(GetCashInHands(), Is.EqualTo(800));
    }

    [Test]
    public async Task UnpoweredAtmDoesNothing()
    {
        await SetBalance(1000);

        var atm = await SpawnAtm(powered: false);
        await Server.WaitAssertion(() =>
        {
            var cash = SpawnHeld("BWCrown100");
            RaiseRequest(atm, new BankRequest(BankOperation.Withdraw, 400));
            RaiseInteractUsing(atm, cash);
        });
        await Pair.RunTicksSync(5);

        Assert.That(await GetBalance(), Is.EqualTo(1000));
        Assert.That(GetCashInHands(), Is.EqualTo(100));
    }

    [Test]
    public async Task PdaDepositsAndTransfersButDoesNotWithdraw()
    {
        var target = await CreateOtherAccount();

        await Server.WaitAssertion(() =>
        {
            var pda = SEntMan.SpawnAtPosition("PassengerPDA", Coordinates);
            var loader = Server.System<CartridgeLoaderSystem>();
            var bank = loader.TryGetProgram<BankCartridgeComponent>(pda);
            Assert.That(bank, Is.Not.Null);
            loader.ActivateProgram((pda, SEntMan.GetComponent<CartridgeLoaderComponent>(pda)), bank!.Value);

            RaiseInteractUsing(pda, SpawnHeld("BWCrown1000"));
            ResetCooldown();
            RaiseCartridgeRequest(pda, new BankRequest(BankOperation.Withdraw, 100));
            ResetCooldown();
            RaiseCartridgeRequest(pda, new BankRequest(BankOperation.Transfer, 300, target));
        });
        await Pair.RunTicksSync(5);

        Assert.That(await GetBalance(), Is.EqualTo(670));
        Assert.That((await Db.GetBankAccount(target))!.Value.Balance, Is.EqualTo(300));
        Assert.That(GetCashInHands(), Is.Zero);
    }

    [Test]
    public async Task TransferToOwnCharacterIsRejected()
    {
        var user = Server.ResolveDependency<IPlayerManager>().Sessions.Single().UserId;
        var account = await GetAccountId();
        var slot = (await Db.GetCharacterBankBalances(user)).Keys.Single() + 1;
        await Db.SaveCharacterSlotAsync(user, new HumanoidCharacterProfile(), slot);
        var other = (await Db.GetOrCreateBankAccount(user, slot))!.Value.Id;
        Assert.That(other, Is.Not.EqualTo(account));
        await SetBalance(1000);

        await Server.WaitPost(() => Bank.TryTransfer(User, other, 300));
        await Pair.RunTicksSync(5);

        Assert.That(await GetBalance(), Is.EqualTo(1000));
        Assert.That((await Db.GetBankAccount(other))!.Value.Balance, Is.Zero);
    }

    [Test]
    public async Task WarRaisesTransferFee()
    {
        var other = await CreateOtherAccount();
        await SetBalance(1000);
        await Server.WaitPost(() => Server.System<ServerGameTicker>().StartGameRule(WarRule));

        await Server.WaitPost(() => Bank.TryTransfer(User, other, 100));
        await Pair.RunTicksSync(5);
        Assert.That(await GetBalance(), Is.EqualTo(890));
        Assert.That(Client.System<ClientBankSystem>().Account?.War, Is.False);

        await Server.WaitPost(() =>
        {
            var declarator = SEntMan.SpawnAtPosition("NukeOpsDeclarationOfWar", Coordinates);
            for (var i = 0; i < 2; i++)
            {
                SEntMan.EventBus.RaiseLocalEvent(declarator, new WarDeclaratorActivateMessage(string.Empty) { Actor = User });
            }
        });
        await Pair.RunTicksSync(5);
        Assert.That(Client.System<ClientBankSystem>().Account?.War, Is.True);

        var atm = await SpawnAtm();
        await Server.WaitPost(() =>
        {
            ResetCooldown();
            Bank.TryTransfer(User, other, 100);
        });
        await Pair.RunTicksSync(5);
        Assert.That(await GetBalance(), Is.EqualTo(768));

        await Server.WaitPost(() =>
        {
            ResetCooldown();
            Bank.TryWithdraw(User, atm, 100);
        });
        await Pair.RunTicksSync(5);
        Assert.That(await GetBalance(), Is.EqualTo(663));
        Assert.That((await Db.GetBankAccount(other))!.Value.Balance, Is.EqualTo(200));
    }

    [Test]
    public async Task PostRoundBankOperationsAreRejected()
    {
        var atm = await SpawnAtm();
        await Server.WaitAssertion(() =>
        {
            var cash = SpawnHeld("BWCrown1000");
            Server.System<ServerGameTicker>().EndRound();
            Assert.That(Bank.TryDeposit(User, atm, cash), Is.False);
            Assert.That(Bank.TryWithdraw(User, atm, 1), Is.False);
            Assert.That(Bank.TryTransfer(User, 123, 1), Is.False);
            Assert.That(GetCashInHands(), Is.EqualTo(1000));
        });
    }

    [Test]
    public async Task SalaryIsTaxed()
    {
        await SetBalance(2000);
        var salary = 0;
        await Server.WaitAssertion(() =>
        {
            Assert.That(Server.System<SharedMindSystem>().TryGetMind(User, out var mind, out _), Is.True);
            salary = Bank.GetSalary(mind);
            Assert.That(salary, Is.GreaterThan(100));

            SetJoinedAt(TimeSpan.Zero);
            Server.System<ServerGameTicker>().EndRound();
        });
        await Pair.RunTicksSync(5);

        Assert.That(await GetBalance(), Is.EqualTo(2000 + GetNetSalary(salary) - 100));
    }

    [Test]
    public async Task ClientReceivesOwnAccount()
    {
        await SetBalance(250);
        var atm = await SpawnAtm();
        await Server.WaitPost(() =>
        {
            Server.System<SharedUserInterfaceSystem>().OpenUi(atm, BankAtmUiKey.Key, User);
        });
        await Pair.RunTicksSync(10);

        var account = Client.System<ClientBankSystem>().Account;
        Assert.That(account, Is.Not.Null);
        Assert.That(account!.Value.Balance, Is.EqualTo(250));
        Assert.That(account.Value.Salary, Is.GreaterThan(0));
    }

    [Test]
    [TestCase(MobState.Alive, true)]
    [TestCase(MobState.Critical, true)]
    [TestCase(MobState.Dead, false)]
    public async Task SalaryRequiresLivingCharacter(MobState state, bool paid)
    {
        var salary = 0;
        await Server.WaitAssertion(() =>
        {
            Assert.That(Server.System<SharedMindSystem>().TryGetMind(User, out var mind, out _), Is.True);
            salary = Bank.GetSalary(mind);
            Assert.That(salary, Is.GreaterThan(0));
            SetJoinedAt(TimeSpan.Zero);

            Server.System<MobStateSystem>().ChangeMobState(User, state);
        });
        Assert.That(await GetBalance(), Is.Zero);

        await Server.WaitPost(() => Server.System<ServerGameTicker>().EndRound());
        await Pair.RunTicksSync(5);

        Assert.That(await GetBalance(), Is.EqualTo(paid ? GetNetSalary(salary) : 0));
    }

    [Test]
    [TestCase("PlayerBorgBattery", "Borg", false, true)]
    [TestCase("PlayerBorgBattery", "Borg", true, false)]
    [TestCase("PlayerStationAi", "StationAi", false, true)]
    [TestCase("PlayerStationAi", "StationAi", true, false)]
    public async Task SalaryRequiresWorkingSilicon(string prototype, string job, bool dead, bool paid)
    {
        var account = await GetAccountId();
        var salary = 0;
        EntityUid silicon = default;

        await Server.WaitPost(() => silicon = SEntMan.SpawnAtPosition(prototype, Coordinates));
        await Pair.RunTicksSync(5);
        await Server.WaitAssertion(() =>
        {
            var minds = Server.System<SharedMindSystem>();
            Assert.That(minds.TryGetMind(User, out var mindId, out var mind), Is.True);

            var body = silicon;
            if (SEntMan.HasComponent<StationAiHolderComponent>(silicon))
            {
                var containers = Server.System<SharedContainerSystem>();
                body = SEntMan.SpawnAtPosition("StationAiBrain", Coordinates);
                Assert.That(containers.Insert(body, containers.GetContainer(silicon, StationAiHolderComponent.Container)), Is.True);
            }

            Server.System<SharedRoleSystem>().MindAddJobRole(mindId, mind, true, job);
            minds.TransferTo(mindId, body, mind: mind);

            salary = Bank.GetSalary(mindId);
            Assert.That(salary, Is.EqualTo(Server.System<SalarySystem>().GetSalary(job)));
            SetJoinedAt(TimeSpan.Zero);

            if (dead)
                Server.System<MobStateSystem>().ChangeMobState(body, MobState.Dead);

            Server.System<ServerGameTicker>().EndRound();
        });
        await Pair.RunTicksSync(5);

        Assert.That((await Db.GetBankAccount(account))!.Value.Balance, Is.EqualTo(paid ? GetNetSalary(salary) : 0));
    }

    [Test]
    public async Task AfkTimeIsExcludedFromSalary()
    {
        await Pair.RunSeconds(2);
        var started = TimeSpan.Zero;
        var expected = 0;
        await Server.WaitAssertion(() =>
        {
            SetJoinedAt(TimeSpan.Zero);
            started = Server.System<ServerGameTicker>().RoundDuration();
            var ev = new AfkEvent(ServerSession!);
            SEntMan.EventBus.RaiseEvent(EventSource.Local, ref ev);
        });
        await Pair.RunSeconds(2);
        await Server.WaitAssertion(() =>
        {
            var ticker = Server.System<ServerGameTicker>();
            Assert.That(Bank.TryGetAccount(User, out var account), Is.True);
            expected = (int) Math.Round(Bank.GetSalary(account.Owner) * (started / ticker.RoundDuration()));
            ticker.EndRound();
        });
        await Pair.RunTicksSync(5);
        Assert.That(await GetBalance(), Is.EqualTo(GetNetSalary(expected)));
    }

    [Test]
    public async Task SalaryIsProportionalToWorkedTime()
    {
        var salary = 0;
        await Pair.RunSeconds(2);
        await Server.WaitAssertion(() =>
        {
            Assert.That(Server.System<SharedMindSystem>().TryGetMind(User, out var mind, out _), Is.True);
            salary = Bank.GetSalary(mind);

            var ticker = Server.System<ServerGameTicker>();
            SetJoinedAt(ticker.RoundDuration() / 2);
            ticker.EndRound();
        });
        await Pair.RunTicksSync(5);

        Assert.That(await GetBalance(), Is.EqualTo(GetNetSalary(salary / 2)).Within(1));
    }

    [Test]
    public async Task LateJoinIsNotPaidForMissedTime()
    {
        await Pair.RunSeconds(2);
        await Server.WaitAssertion(() =>
        {
            var ticker = Server.System<ServerGameTicker>();
            ticker.Respawn(Server.ResolveDependency<IPlayerManager>().Sessions.Single());

            Assert.That(Bank.TryGetAccount(User, out var account), Is.True);
            Assert.That(account.Comp.JoinedAt, Is.GreaterThan(TimeSpan.FromSeconds(1)));
            Assert.That(account.Comp.JoinedAt, Is.EqualTo(ticker.RoundDuration()));
        });
    }

    [Test]
    public async Task PoorCharacterGetsAdvanceOncePerRound()
    {
        var account = await GetAccountId();
        Assert.That(await GetBalance(), Is.Zero);
        await Server.WaitPost(() => Server.CfgMan.SetCVar(BWCVars.BankAdvance, 25));

        await Respawn();
        Assert.That(await GetAccountId(), Is.EqualTo(account));
        Assert.That(await GetBalance(), Is.EqualTo(25));

        await Db.WithdrawFromBankAccount(account, 20);
        await Respawn();
        Assert.That(await GetBalance(), Is.EqualTo(5), "The advance was paid twice in one round");

        var salary = 0;
        await Server.WaitAssertion(() =>
        {
            Assert.That(Server.System<SharedMindSystem>().TryGetMind(User, out var mind, out _), Is.True);
            salary = Bank.GetSalary(mind);
            SetJoinedAt(TimeSpan.Zero);
            Server.System<ServerGameTicker>().EndRound();
        });
        await Pair.RunTicksSync(5);

        Assert.That(await GetBalance(), Is.EqualTo(5 + GetNetSalary(salary - 25)));
    }

    [Test]
    public async Task WealthyCharacterGetsNoAdvance()
    {
        await SetBalance(30);
        await Server.WaitPost(() => Server.CfgMan.SetCVar(BWCVars.BankAdvance, 25));
        await Respawn();
        Assert.That(await GetBalance(), Is.EqualTo(30));
    }

    [Test]
    public async Task AdvanceCannotLeaveAccount()
    {
        var account = await GetAccountId();
        var other = await CreateOtherAccount();
        var atm = await SpawnAtm();
        await Server.WaitPost(() => Server.CfgMan.SetCVar(BWCVars.BankAdvance, 25));
        await Respawn();
        Assert.That(await GetBalance(), Is.EqualTo(25));

        await Server.WaitAssertion(() =>
        {
            ResetCooldown();
            Assert.That(Bank.TryWithdraw(User, atm, 10), Is.False);
            ResetCooldown();
            Assert.That(Bank.TryTransfer(User, other, 10), Is.False);
        });
        await Pair.RunTicksSync(5);
        Assert.That(await GetBalance(), Is.EqualTo(25));

        // Own money on top of the advance is free to take.
        await Db.DepositToBankAccount(account, 100);
        await Server.WaitPost(() => Bank.ShowAccount(User));
        await Pair.RunTicksSync(5);
        await Server.WaitAssertion(() =>
        {
            ResetCooldown();
            Assert.That(Bank.TryWithdraw(User, atm, 80), Is.True);
        });
        await Pair.RunTicksSync(5);
        Assert.That(await GetBalance(), Is.EqualTo(41));
    }

    [Test]
    public async Task ShortRoundPaysAlmostNothing()
    {
        await Server.WaitAssertion(() =>
        {
            Server.CfgMan.SetCVar(BWCVars.BankFullShift, 600);
            SetJoinedAt(TimeSpan.Zero);
            Server.System<ServerGameTicker>().EndRound();
        });
        await Pair.RunTicksSync(5);

        Assert.That(await GetBalance(), Is.LessThan(10));
    }

    [Test]
    public async Task GiveMoneyIsForHostOnly()
    {
        var flags = typeof(GiveMoneyCommand).GetCustomAttributes(typeof(AdminCommandAttribute), false)
            .Cast<AdminCommandAttribute>()
            .Select(x => x.Flags);
        Assert.That(flags, Is.EqualTo(new[] { AdminFlags.Host }));

        var name = ServerSession!.Name;
        await Server.WaitPost(() =>
        {
            Server.ConsoleHost.ExecuteCommand($"givemoney \"{name}\" 500");
        });
        await Pair.RunTicksSync(5);
        Assert.That(await GetBalance(), Is.EqualTo(500));
        await Server.WaitAssertion(() =>
        {
            Assert.That(Bank.TryGetAccount(User, out var account), Is.True);
            Assert.That(account.Comp.Balance, Is.EqualTo(500));
        });
    }

    private async Task Respawn()
    {
        await Server.WaitPost(() =>
        {
            var ticker = Server.System<ServerGameTicker>();
            var session = Server.ResolveDependency<IPlayerManager>().Sessions.Single();
            ticker.Respawn(session);
            if (session.AttachedEntity == null)
                ticker.MakeJoinGame(session, EntityUid.Invalid);
        });
        await Pair.RunTicksSync(10);
    }

    private int GetNetSalary(int salary)
    {
        return salary - SProtoMan.Index(BankTariffPrototype.Default).GetTax(0, salary);
    }

    private async Task<EntityUid> SpawnAtm(bool powered = true)
    {
        EntityUid atm = default;
        await Server.WaitPost(() =>
        {
            atm = SEntMan.SpawnAtPosition("BankAtm", Coordinates);
            SEntMan.GetComponent<ApcPowerReceiverComponent>(atm).NeedsPower = !powered;
        });
        await Pair.RunTicksSync(5);

        Assert.That(Server.System<PowerReceiverSystem>().IsPowered(atm), Is.EqualTo(powered));
        return atm;
    }

    private EntityUid SpawnHeld(string prototype)
    {
        var item = SEntMan.SpawnAtPosition(prototype, Coordinates);
        var hands = Server.System<SharedHandsSystem>();
        foreach (var held in hands.EnumerateHeld(User).ToArray())
        {
            hands.TryDrop(User, held, checkActionBlocker: false);
        }

        Assert.That(hands.TryPickupAnyHand(User, item, checkActionBlocker: false), Is.True);
        return item;
    }

    private void RaiseRequest(EntityUid atm, BankRequest request)
    {
        var message = new BankAtmRequestMessage(request) { Actor = User };
        SEntMan.EventBus.RaiseLocalEvent(atm, message);
    }

    private void RaiseCartridgeRequest(EntityUid pda, BankRequest request)
    {
        var message = new CartridgeUiMessage(new BankCartridgeRequestEvent(request)) { Actor = User };
        SEntMan.EventBus.RaiseLocalEvent(pda, message);
    }

    private void RaiseInteractUsing(EntityUid target, EntityUid used)
    {
        SEntMan.EventBus.RaiseLocalEvent(target, new InteractUsingEvent(User, used, target, Coordinates));
    }

    private void SetJoinedAt(TimeSpan time)
    {
        Assert.That(Bank.TryGetAccount(User, out var account), Is.True);
#pragma warning disable RA0002
        account.Comp.JoinedAt = time;
#pragma warning restore RA0002
    }

    private void ResetCooldown()
    {
        Assert.That(Bank.TryGetAccount(User, out var account), Is.True);
#pragma warning disable RA0002
        account.Comp.NextRequest = TimeSpan.Zero;
#pragma warning restore RA0002
    }

    private int GetCashInHands()
    {
        return Server.System<SharedHandsSystem>()
            .EnumerateHeld(User)
            .Where(uid => SEntMan.TryGetComponent(uid, out StackComponent stack) && stack.StackTypeId == BankCurrency.Stack)
            .Sum(uid => SEntMan.GetComponent<StackComponent>(uid).Count);
    }

    private int CountCash()
    {
        var total = 0;
        var query = SEntMan.AllEntityQueryEnumerator<StackComponent>();
        while (query.MoveNext(out _, out var stack))
        {
            if (stack.StackTypeId == BankCurrency.Stack)
                total += stack.Count;
        }

        return total;
    }

    private async Task<int> GetAccountId()
    {
        int? id = null;
        await Server.WaitAssertion(() =>
        {
            Assert.That(Bank.TryGetAccount(User, out var account), Is.True);
            id = account.Comp.AccountId;
        });

        Assert.That(id, Is.Not.Null);
        return id!.Value;
    }

    private async Task<int> GetBalance()
    {
        return (await Db.GetBankAccount(await GetAccountId()))!.Value.Balance;
    }

    private async Task SetBalance(int balance)
    {
        Assert.That(await Db.DepositToBankAccount(await GetAccountId(), balance), Is.EqualTo(balance));
    }

    private async Task<int> CreateOtherAccount()
    {
        var user = new NetUserId(Guid.NewGuid());
        await Db.InitPrefsAsync(user, new HumanoidCharacterProfile(), default);
        return (await Db.GetOrCreateBankAccount(user, 0))!.Value.Id;
    }
}
