using Content.Server._BW.Gulag;
using Content.Server.Chat.Managers;
using Content.Shared.Administration;
using Content.Shared.Players.RateLimiting; // BW: Rate-limit gulag OOC punishment
using Robust.Shared.Console;

namespace Content.Server.Chat.Commands
{
    [AnyCommand]
    internal sealed partial class OOCCommand : LocalizedCommands
    {
        [Dependency] private IChatManager _chatManager = default!;
        [Dependency] private IEntityManager _entityManager = default!; // BW: Resolve gulag systems for OOC checks

        public override string Command => "ooc";

        public override void Execute(IConsoleShell shell, string argStr, string[] args)
        {
            if (shell.Player is not { } player)
            {
                shell.WriteError(Loc.GetString($"shell-cannot-run-command-from-server"));
                return;
            }

            if (args.Length < 1)
                return;

            var message = string.Join(" ", args).Trim();
            if (string.IsNullOrEmpty(message))
                return;

            // BW start: Block global OOC for gulagged players and punish worn gulag collars
            var gulag = _entityManager.System<GulagSystem>();
            if (gulag.IsUserGulagged(player.UserId))
            {
                if (_chatManager.HandleRateLimit(player) != RateLimitStatus.Allowed)
                    return;

                if (player.AttachedEntity is { Valid: true } entity)
                {
                    var regulatingCollar = _entityManager.System<GulagRegulatingCollarSystem>();
                    regulatingCollar.TryPunishChatMessage(entity);
                }

                shell.WriteError(Loc.GetString("gulag-ooc-blocked"));
                return;
            }
            // BW end

            _chatManager.TrySendOOCMessage(player, message, OOCChatType.OOC);
        }
    }
}
