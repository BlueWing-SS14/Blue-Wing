using System.Collections.Generic;
using Content.IntegrationTests.Fixtures;
using Content.Server.Database;
using Content.Shared._BW.Economy;
using Content.Shared.Preferences;
using Robust.Shared.Network;

namespace Content.IntegrationTests.Tests._BW.Economy;

[TestFixture]
public sealed class BankDatabaseTest : GameTest
{
    private IServerDbManager Db => Server.ResolveDependency<IServerDbManager>();

    [Test]
    public async Task EachCharacterHasOwnAccount()
    {
        var user = await CreateUser(2);

        Assert.That(await Db.GetOrCreateBankAccount(user, 5), Is.Null, "Created an account without a character");

        var first = await GetAccount(user, 0);
        var second = await GetAccount(user, 1);
        Assert.That(first.Balance, Is.Zero);
        Assert.That(second.Balance, Is.Zero);
        Assert.That(first.Id, Is.Not.EqualTo(second.Id));

        Assert.That(await Db.DepositToBankAccount(first.Id, 500), Is.EqualTo(500));
        await Db.SaveCharacterSlotAsync(user, new HumanoidCharacterProfile(), 0);

        Assert.That(await GetAccount(user, 0), Is.EqualTo(new BankAccountRecord(first.Id, 500)), "Editing a character changed its account");
        Assert.That((await GetAccount(user, 1)).Balance, Is.Zero);
    }

    [Test]
    public async Task DeletedCharacterLosesAccount()
    {
        var user = await CreateUser(2);
        var account = await GetAccount(user, 1);
        await Db.DepositToBankAccount(account.Id, 500);

        await Db.SaveCharacterSlotAsync(user, null, 1);
        Assert.That(await Db.GetBankAccount(account.Id), Is.Null);

        await Db.SaveCharacterSlotAsync(user, new HumanoidCharacterProfile(), 1);
        var recreated = await GetAccount(user, 1);
        Assert.That(recreated.Balance, Is.Zero);
        Assert.That(recreated.Id, Is.Not.EqualTo(account.Id), "Reused an account number");
    }

    [Test]
    public async Task BalancesAreListedPerPlayer()
    {
        var user = await CreateUser(3);
        var other = await CreateUser(1);
        var first = await GetAccount(user, 0);
        var second = await GetAccount(user, 2);
        var foreign = await GetAccount(other, 0);
        await Db.DepositToBankAccount(first.Id, 100);
        await Db.DepositToBankAccount(second.Id, 200);
        await Db.DepositToBankAccount(foreign.Id, 300);

        Assert.That(await Db.GetCharacterBankBalances(user), Is.EquivalentTo(new Dictionary<int, int> { [0] = 100, [2] = 200 }));
        Assert.That(await Db.GetCharacterBankBalances(new NetUserId(Guid.NewGuid())), Is.Empty);
        Assert.That(await Db.GetBankAccountOwner(foreign.Id), Is.EqualTo(other));
        Assert.That(await Db.GetBankAccountOwner(int.MaxValue), Is.Null);
    }

    [Test]
    public async Task BalanceStaysWithinLimits()
    {
        var user = await CreateUser(1);
        var id = (await GetAccount(user, 0)).Id;

        foreach (var invalid in new[] { int.MinValue, -1, 0, int.MaxValue })
        {
            Assert.That(await Db.DepositToBankAccount(id, invalid), Is.Null, $"Deposited {invalid}");
            Assert.That(await Db.WithdrawFromBankAccount(id, invalid), Is.Null, $"Withdrew {invalid}");
        }

        Assert.That(await Db.WithdrawFromBankAccount(id, 1), Is.Null);
        Assert.That(await Db.DepositToBankAccount(id, 100), Is.EqualTo(100));
        Assert.That(await Db.WithdrawFromBankAccount(id, 101), Is.Null);
        Assert.That(await Db.WithdrawFromBankAccount(id, 60), Is.EqualTo(40));
        Assert.That(await Db.DepositToBankAccount(id, BankLimits.MaxBalance), Is.Null, "Exceeded the maximum balance");
        Assert.That((await GetAccount(user, 0)).Balance, Is.EqualTo(40));
    }

    [Test]
    public async Task TransferKeepsTotalBalance()
    {
        var user = await CreateUser(2);
        var first = (await GetAccount(user, 0)).Id;
        var second = (await GetAccount(user, 1)).Id;
        await Db.DepositToBankAccount(first, 100);

        foreach (var invalid in new[] { int.MinValue, -50, 0 })
        {
            Assert.That((await Db.TransferBankBalance(first, second, invalid)).Status, Is.EqualTo(BankTransferStatus.InvalidRequest));
        }

        Assert.That((await Db.TransferBankBalance(first, first, 50)).Status, Is.EqualTo(BankTransferStatus.InvalidRequest));
        Assert.That((await Db.TransferBankBalance(first, second, 101)).Status, Is.EqualTo(BankTransferStatus.InsufficientFunds));
        Assert.That((await Db.TransferBankBalance(second, first, 1)).Status, Is.EqualTo(BankTransferStatus.InsufficientFunds));
        Assert.That((await Db.TransferBankBalance(first, int.MaxValue, 50)).Status, Is.EqualTo(BankTransferStatus.TargetUnavailable));
        Assert.That((await Db.TransferBankBalance(first, -1, 50)).Status, Is.EqualTo(BankTransferStatus.TargetUnavailable));
        Assert.That((await GetAccount(user, 0)).Balance, Is.EqualTo(100));
        Assert.That((await GetAccount(user, 1)).Balance, Is.Zero);

        Assert.That(await Db.TransferBankBalance(first, second, 70),
            Is.EqualTo(new BankTransferResult(BankTransferStatus.Success, 30, 70)));
        Assert.That(await Db.TransferBankBalance(second, first, 20),
            Is.EqualTo(new BankTransferResult(BankTransferStatus.Success, 50, 50)));
    }

    [Test]
    public async Task TransferFeeIsPaidBySender()
    {
        var user = await CreateUser(2);
        var first = (await GetAccount(user, 0)).Id;
        var second = (await GetAccount(user, 1)).Id;
        await Db.DepositToBankAccount(first, 100);
        await Db.DepositToBankAccount(second, 100);

        Assert.That((await Db.TransferBankBalance(first, second, 50, -1)).Status, Is.EqualTo(BankTransferStatus.InvalidRequest));
        Assert.That((await Db.TransferBankBalance(first, second, 95, 10)).Status, Is.EqualTo(BankTransferStatus.InsufficientFunds));
        Assert.That((await Db.TransferBankBalance(second, first, 95, 10)).Status, Is.EqualTo(BankTransferStatus.InsufficientFunds));
        Assert.That(await Db.TransferBankBalance(first, second, 90, 10),
            Is.EqualTo(new BankTransferResult(BankTransferStatus.Success, 0, 190)));
        Assert.That(await Db.TransferBankBalance(second, first, 50, 5),
            Is.EqualTo(new BankTransferResult(BankTransferStatus.Success, 135, 50)));
    }

    [Test]
    public async Task TaxIsNeverHigherThanSalary()
    {
        var user = await CreateUser(1);
        var id = (await GetAccount(user, 0)).Id;
        var salaries = new Dictionary<int, int> { [id] = 450 };
        await Db.DepositToBankAccount(id, 2000);

        Assert.That(await Db.PayBankSalaries(1, salaries, (balance, _) => balance / 10),
            Is.EqualTo(new Dictionary<int, BankSalaryResult> { [id] = new(2250, 200) }));
        Assert.That(await Db.PayBankSalaries(1, salaries, (balance, _) => balance), Is.Empty);
        Assert.That(await Db.PayBankSalaries(2, salaries, (balance, _) => balance),
            Is.EqualTo(new Dictionary<int, BankSalaryResult> { [id] = new(2250, 450) }));
        Assert.That(await Db.PayBankSalaries(3, salaries, (_, _) => -100),
            Is.EqualTo(new Dictionary<int, BankSalaryResult> { [id] = new(2700) }));
    }

    [Test]
    public async Task SalaryIsPaidOncePerRound()
    {
        var user = await CreateUser(1);
        var id = (await GetAccount(user, 0)).Id;
        var salaries = new Dictionary<int, int> { [id] = 450 };

        Assert.That(await Db.PayBankSalaries(1, salaries), Is.EqualTo(new Dictionary<int, BankSalaryResult> { [id] = new(450) }));
        Assert.That(await Db.PayBankSalaries(1, salaries), Is.Empty);
        Assert.That(await Db.PayBankSalaries(2, salaries), Is.EqualTo(new Dictionary<int, BankSalaryResult> { [id] = new(900) }));
        Assert.That(await Db.PayBankSalaries(3, new Dictionary<int, int> { [id] = -100 }), Is.Empty);
        Assert.That((await GetAccount(user, 0)).Balance, Is.EqualTo(900));
    }

    private async Task<NetUserId> CreateUser(int characters)
    {
        var user = new NetUserId(Guid.NewGuid());
        await Db.InitPrefsAsync(user, new HumanoidCharacterProfile(), default);

        for (var slot = 1; slot < characters; slot++)
        {
            await Db.SaveCharacterSlotAsync(user, new HumanoidCharacterProfile(), slot);
        }

        return user;
    }

    private async Task<BankAccountRecord> GetAccount(NetUserId user, int slot)
    {
        var account = await Db.GetOrCreateBankAccount(user, slot);
        Assert.That(account, Is.Not.Null);
        return account!.Value;
    }
}
