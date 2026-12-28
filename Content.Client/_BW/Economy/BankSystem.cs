using System.Globalization;
using Content.Shared._BW.Economy;
using Content.Shared.Cargo.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Stacks;
using Robust.Client.Player;

namespace Content.Client._BW.Economy;

public sealed partial class BankSystem : EntitySystem
{
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private SharedHandsSystem _hands = default!;

    private static readonly NumberFormatInfo CreditsFormat = new() { NumberGroupSeparator = " " };

    public BankAccountInfo? Account { get; private set; }

    public event Action? AccountUpdated;

    public event Action? CharacterBalancesUpdated;

    private Dictionary<int, int>? _characterBalances;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeNetworkEvent<BankAccountInfoEvent>(OnAccountInfo);
        SubscribeNetworkEvent<BankCharacterBalancesEvent>(OnCharacterBalances);
    }

    public int? GetCharacterBalance(int slot)
    {
        return _characterBalances?.GetValueOrDefault(slot);
    }

    public void ForgetCharacter(int slot)
    {
        _characterBalances?.Remove(slot);
    }

    public int GetHeldCash()
    {
        if (_player.LocalEntity is not { } user)
            return 0;

        foreach (var held in _hands.EnumerateHeld(user))
        {
            if (HasComp<CashComponent>(held) && TryComp<StackComponent>(held, out var stack))
                return stack.Count;
        }

        return 0;
    }

    public string FormatCredits(int amount)
    {
        return Loc.GetString("bank-ui-credits", ("amount", amount.ToString("#,0", CreditsFormat)));
    }

    private void OnAccountInfo(BankAccountInfoEvent ev)
    {
        Account = ev.Account;
        AccountUpdated?.Invoke();
    }

    private void OnCharacterBalances(BankCharacterBalancesEvent ev)
    {
        _characterBalances = ev.Balances;
        CharacterBalancesUpdated?.Invoke();
    }
}
