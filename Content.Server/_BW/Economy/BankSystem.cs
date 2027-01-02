using System.Threading.Tasks;
using Content.Server.Administration.Logs;
using Content.Server.Chat.Managers;
using Content.Server.Database;
using Content.Server.GameTicking;
using Content.Server.Power.EntitySystems;
using Content.Server.Preferences.Managers;
using Content.Server.Stack;
using Content.Shared._BW.Economy;
using Content.Shared.Database;
using Content.Shared.GameTicking;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Mind;
using Content.Shared.Popups;
using Content.Shared.Roles.Jobs;
using Robust.Server.Player;
using Robust.Shared.Asynchronous;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Server._BW.Economy;

public sealed partial class BankSystem : EntitySystem
{
    [Dependency] private IAdminLogManager _adminLog = default!;
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IServerDbManager _db = default!;
    [Dependency] private IServerPreferencesManager _preferences = default!;
    [Dependency] private ITaskManager _task = default!;
    [Dependency] private PowerReceiverSystem _power = default!;
    [Dependency] private SalarySystem _salary = default!;
    [Dependency] private ServerGameTicker _ticker = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedJobSystem _jobs = default!;
    [Dependency] private SharedMindSystem _mind = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private StackSystem _stack = default!;

    private static readonly TimeSpan RequestCooldown = TimeSpan.FromSeconds(0.5);
    private static readonly TimeSpan RefreshCooldown = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(5);

    private readonly HashSet<Task> _pending = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawnComplete);
        SubscribeLocalEvent<GameRunLevelChangedEvent>(OnRunLevelChanged);

        InitializeAdvance();
        InitializeAttendance();
        InitializeCash();
        InitializeTerminals();
        InitializeLobby();
        InitializeWar();

        EntityManager.AfterEntityFlush += WaitForOperations;
    }

    public override void Shutdown()
    {
        base.Shutdown();

        _player.PlayerStatusChanged -= OnSessionStatus;
        EntityManager.AfterEntityFlush -= WaitForOperations;
        WaitForOperations();
    }

    private void WaitForOperations()
    {
        if (_pending.Count == 0)
            return;

        _task.BlockWaitOnTask(Task.WhenAny(Task.WhenAll(_pending), Task.Delay(ShutdownTimeout)));
    }

    public bool TryGetAccount(EntityUid user, out Entity<BankAccountComponent> account)
    {
        account = default;

        if (!_mind.TryGetMind(user, out var mindId, out _) || !TryComp<BankAccountComponent>(mindId, out var comp))
            return false;

        account = (mindId, comp);
        return true;
    }

    private void OnPlayerSpawnComplete(PlayerSpawnCompleteEvent ev)
    {
        if (!_mind.TryGetMind(ev.Player, out var mindId, out _) ||
            _preferences.GetPreferencesOrNull(ev.Player.UserId) is not { } preferences)
        {
            return;
        }

        var account = EnsureComp<BankAccountComponent>(mindId);
        account.UserId = ev.Player.UserId;
        account.CharacterSlot = preferences.SelectedCharacterIndex;
        account.AccountId = null;
        account.Balance = 0;
        account.JoinedAt = _ticker.RoundDuration();
        account.InactiveTime = TimeSpan.Zero;
        account.InactiveSince = null;
        account.Revision++;

        Track(OpenAccount((mindId, account)));
    }

    private async Task OpenAccount(Entity<BankAccountComponent> account)
    {
        await RefreshAccount(account);
        await PayAdvance(account);
    }

    private async Task RefreshAccount(Entity<BankAccountComponent> account)
    {
        var revision = ++account.Comp.Revision;
        var record = account.Comp.AccountId is { } id
            ? await _db.GetBankAccount(id)
            : await _db.GetOrCreateBankAccount(account.Comp.UserId, account.Comp.CharacterSlot);

        if (record is not { } loaded || account.Comp.Busy || revision != account.Comp.Revision)
            return;

        account.Comp.AccountId = loaded.Id;
        account.Comp.Balance = loaded.Balance;
        SendAccountInfo(account);
    }

    private void OpenTerminal(EntityUid user)
    {
        if (!_player.TryGetSessionByEntity(user, out var session))
            return;

        if (!TryGetAccount(user, out var account))
        {
            RaiseNetworkEvent(new BankAccountInfoEvent(null), session);
            return;
        }

        SendAccountInfo(account);

        if (account.Comp.Busy || _timing.CurTime < account.Comp.NextRefresh)
            return;

        account.Comp.NextRefresh = _timing.CurTime + RefreshCooldown;
        Track(RefreshAccount(account));
    }

    private void SendAccountInfo(Entity<BankAccountComponent> account)
    {
        if (TerminatingOrDeleted(account) ||
            !TryComp<MindComponent>(account, out var mind) ||
            !_player.TryGetSessionById(mind.UserId, out var session))
        {
            return;
        }

        BankAccountInfo? info = account.Comp.AccountId is { } id
            ? new BankAccountInfo(id, account.Comp.Balance, GetAdvance(account), GetSalary(account), IsWar())
            : null;

        RaiseNetworkEvent(new BankAccountInfoEvent(info), session);
    }

    private bool TryBeginOperation(
        EntityUid user,
        int amount,
        out Entity<BankAccountComponent> account,
        out int accountId)
    {
        account = default;
        accountId = default;
        if (_ticker.RunLevel != GameRunLevel.InRound)
            return false;

        if (!TryGetAccount(user, out account) || account.Comp.AccountId is not { } id)
        {
            _popup.PopupEntity(Loc.GetString("bank-no-account"), user, user, PopupType.SmallCaution);
            return false;
        }

        if (!BankLimits.IsValidAmount(amount))
        {
            _popup.PopupEntity(Loc.GetString("bank-invalid-amount"), user, user, PopupType.SmallCaution);
            return false;
        }

        if (account.Comp.Busy || _timing.CurTime < account.Comp.NextRequest)
        {
            _popup.PopupEntity(Loc.GetString("bank-busy"), user, user, PopupType.SmallCaution);
            return false;
        }

        accountId = id;
        account.Comp.Revision++;
        account.Comp.Busy = true;
        account.Comp.NextRequest = _timing.CurTime + RequestCooldown;
        return true;
    }

    private void EndOperation(Entity<BankAccountComponent> account, int? balance)
    {
        account.Comp.Busy = false;
        if (account.Comp.RefreshAfterOperation)
        {
            account.Comp.RefreshAfterOperation = false;
            Track(RefreshAccount(account));
            return;
        }

        if (balance is { } value)
            account.Comp.Balance = value;

        SendAccountInfo(account);
    }

    private void Notify(EntityUid user, string message, PopupType type = PopupType.Small)
    {
        if (!TerminatingOrDeleted(user))
            _popup.PopupEntity(message, user, user, type);
    }

    private async void Track(Task task)
    {
        _pending.Add(task);

        try
        {
            await task;
        }
        catch (Exception e)
        {
            Log.Error($"Bank operation failed: {e}");
        }
        finally
        {
            _pending.Remove(task);
        }
    }
}
