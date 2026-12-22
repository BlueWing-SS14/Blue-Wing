using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Humanoid;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Random;
using Content.Shared.Random.Helpers;
using Robust.Shared.Configuration;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._BW.PostManifestMassacre;

public sealed partial class PostManifestMassacreSystem : EntitySystem
{
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private IRobustRandom _robustRandom = default!;
    [Dependency] private IPrototypeManager _prototypeManager = default!;

    private static readonly ProtoId<WeightedRandomEntityPrototype> WeaponsPrototypeId = "PostManifestMassacreWeapons";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<RoundEndMessageEvent>(OnRoundEnded);
    }

    private void OnRoundEnded(RoundEndMessageEvent ev)
    {
        if (!_cfg.GetCVar(BWCVars.PMMEnabled) || !_prototypeManager.TryIndex(WeaponsPrototypeId, out var prototype))
            return;

        var players = EntityQueryEnumerator<HumanoidProfileComponent, ActorComponent, MobStateComponent>();

        while (players.MoveNext(out var uid, out _, out _, out var mob))
        {
            if (!_mobState.IsAlive(uid, mob))
                continue;

            var weapon = SpawnAtPosition(prototype.Pick(_robustRandom), Transform(uid).Coordinates);
            _hands.TryPickup(uid, weapon);
        }
    }
}
