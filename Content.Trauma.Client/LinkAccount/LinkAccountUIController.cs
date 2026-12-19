// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Info;
using Content.Client.Lobby;
using Content.Client.Lobby.UI;
using Content.Client.Message;
using Content.Client.UserInterface.Systems.EscapeMenu;
using Content.Goobstation.Common.CCVar;
using System.Linq;
using System.Numerics;
using System.Text;
using Content.Trauma.Common.LinkAccount;
using Content.Trauma.Common.Patrons;
using Content.Trauma.Shared.GhostColor;
using Content.Trauma.Shared.GhostCosmetics;
using Content.Trauma.Shared.Maecenas;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controllers;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Timing;
using static Robust.Client.UserInterface.Controls.BaseButton;
using static Robust.Client.UserInterface.Controls.TabContainer;

namespace Content.Trauma.Client.LinkAccount;

public sealed partial class LinkAccountUIController : UIController, IOnSystemChanged<LinkAccountSystem>
{
    [Dependency] private EscapeUIController _escape = default!;
    [Dependency] private IClipboardManager _clipboard = default!;
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IEntityManager _entityManager = default!;
    [Dependency] private IEntityNetworkManager _entityNet = default!;
    [Dependency] private IPrototypeManager _prototype = default!;
    [Dependency] private LinkAccountManager _linkAccount = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IUriOpener _uriOpener = default!;

    private LinkAccountWindow? _window;
    private PatronPerksWindow? _patronPerksWindow;
    private EntityUid? _ghostPreview;
    private string? _selectedOocIcon;
    private TimeSpan _disableUntil;

    private Guid _code;

    public override void Initialize()
    {
        _linkAccount.CodeReceived += OnCode;
        _linkAccount.Updated += OnUpdated;

        LinkBanner.OnLinkBanner += HookFunctions;
        LobbyState.OnCreated += HookFunctionsLobby;
        _escape.OnTogglePatronPerksWindow = () => TogglePatronPerksWindow();
        _escape.OnOpenGhostSelection = OpenGhostSelection;
        _escape.CanOpenGhostSelection = CanOpenGhostSelection;
    }

    private void HookFunctions(LinkBanner banner)
    {
        banner.OnToggleWindow = () => ToggleWindow();
    }

    private void HookFunctionsLobby(LobbyState lobby)
    {
        lobby.OnTogglePatronPerksWindow = () => TogglePatronPerksWindow();
    }

    private void OnCode(Guid code)
    {
        _code = code;

        if (_window == null)
            return;

        _window.CopyButton.Disabled = false;
    }

    private void OnUpdated()
    {
        if (_escape.Window is { } window)
        {
            window.PatronPerksButton.Visible = _linkAccount.CanViewPatronPerks();
            window.GhostSelectionButton.Visible = CanOpenGhostSelection();
        }

        if (UIManager.ActiveScreen is not LobbyGui gui)
            return;

        gui.CharacterPreview.PatronPerks.Visible = _linkAccount.CanViewPatronPerks();
    }

    private void OnLobbyMessageReceived(SharedRMCDisplayLobbyMessageEvent message)
    {
        if (UIManager.ActiveScreen is not LobbyGui gui)
            return;

        var user = FormattedMessage.EscapeText(message.User);
        var msg = FormattedMessage.EscapeText(message.Message);
        gui.LobbyMessageLabel.SetMarkupPermissive($"[font size=20]Lobby message by: {user}\n{msg}[/font]");
    }

    public void ToggleWindow()
    {
        if (_window is { } window)
        {
            window.Close();
            _window = null;
            return;
        }

        _window = new LinkAccountWindow();
        _window.OnClose += () => _window = null;
        _window.Label.SetMarkupPermissive($"{Loc.GetString("rmc-ui-link-discord-account-text")}");
        if (_linkAccount.Linked)
            _window.Label.SetMarkupPermissive($"{Loc.GetString("rmc-ui-link-discord-account-already-linked")}\n\n{Loc.GetString("rmc-ui-link-discord-account-text")}");

        _window.CopyButton.OnPressed += _ =>
        {
            _clipboard.SetText(_code.ToString());
            _window.CopyButton.Text = Loc.GetString("rmc-ui-link-discord-account-copied");
            _window.CopyButton.Disabled = true;
            _disableUntil = _timing.RealTime.Add(TimeSpan.FromSeconds(3));
        };

        var messageLink = _config.GetCVar(GoobCVars.RMCDiscordAccountLinkingMessageLink);
        if (string.IsNullOrEmpty(messageLink))
        {
            _window.LinkButton.Visible = false;
            _window.CopyButton.RemoveStyleClass("OpenRight");
        }
        else
        {
            _window.LinkButton.Visible = true;
            _window.LinkButton.OnPressed += _ => _uriOpener.OpenUri(messageLink);
            _window.CopyButton.AddStyleClass("OpenRight");
        }

        _window.OpenCentered();

        if (_code == default)
            _window.CopyButton.Disabled = true;

        _net.ClientSendMessage(new LinkAccountRequestMsg());
    }

    private bool CanOpenGhostSelection()
    {
        return _linkAccount.Tier is { GhostColor: true } or { GhostCosmetics: true } or { GhostParticles: true } ||
               _linkAccount.GetAvailableGhosts().Count > 0;
    }

    /// <summary>
    /// Opens the maecenas menu on the ghost tab, for the ghost selection button.
    /// </summary>
    public void OpenGhostSelection()
    {
        if (_patronPerksWindow == null)
            TogglePatronPerksWindow();

        if (_patronPerksWindow is not { } window || !window.GhostTab.GetValue(TabVisibleProperty))
            return;

        window.Tabs.CurrentTab = window.GhostTab.GetPositionInParent();
        window.MoveToFront();
    }

    public void TogglePatronPerksWindow()
    {
        if (_patronPerksWindow is { } window)
        {
            window.Close();
            _patronPerksWindow = null;
            return;
        }

        _patronPerksWindow = new PatronPerksWindow();
        _patronPerksWindow.OnClose += () =>
        {
            _patronPerksWindow = null;
            DeleteGhostPreview();
        };

        var tier = _linkAccount.Tier;
        var ckey = _linkAccount.Ckey ?? string.Empty;
        var tierIds = _linkAccount.GetTierIds();
        var personalIcons = MaecenasPersonal.GetPersonalOocIcons(_prototype, ckey);
        var availableGhosts = _linkAccount.GetAvailableGhosts();

        SetupMainTab(ckey, tierIds);

        SetTabTitle(_patronPerksWindow.LobbyMessageTab, Loc.GetString("rmc-ui-lobby-message"));
        SetTabVisible(_patronPerksWindow.LobbyMessageTab, tier is { LobbyMessage: true });
        _patronPerksWindow.LobbyMessageSaveButton.OnPressed += OnLobbyMessageSave;

        if (_linkAccount.LobbyMessage?.Message is { } lobbyMessage)
            _patronPerksWindow.LobbyMessage.Text = lobbyMessage;

        SetTabTitle(_patronPerksWindow.ShoutoutTab, Loc.GetString("rmc-ui-shoutout"));
        SetTabVisible(_patronPerksWindow.ShoutoutTab, tier is { RoundEndShoutout: true });
        _patronPerksWindow.NTShoutoutSaveButton.OnPressed += OnNTShoutoutSave;

        if (_linkAccount.RoundEndShoutout?.NT is { } ntShoutout)
            _patronPerksWindow.NTShoutout.Text = ntShoutout;

        var ghostColor = tier is { GhostColor: true };
        var ghostCosmetics = tier is { GhostCosmetics: true } or { GhostParticles: true };
        SetTabTitle(_patronPerksWindow.GhostTab, Loc.GetString("maecenas-ui-ghost-tab"));
        SetTabVisible(_patronPerksWindow.GhostTab, ghostColor || ghostCosmetics || availableGhosts.Count > 0);

        _patronPerksWindow.GhostColorLabel.Visible = ghostColor;
        _patronPerksWindow.GhostColorSliders.Visible = ghostColor;
        _patronPerksWindow.GhostColorClearButton.Visible = ghostColor;
        _patronPerksWindow.GhostColorSaveButton.Visible = ghostColor;
        _patronPerksWindow.GhostColorSliders.Color = _linkAccount.GhostColor ?? Color.White;
        _patronPerksWindow.GhostColorSliders.OnColorChanged += OnGhostColorChanged;
        _patronPerksWindow.GhostColorClearButton.OnPressed += OnGhostColorClear;
        _patronPerksWindow.GhostColorSaveButton.OnPressed += OnGhostColorSave;

        var cosmetics = _linkAccount.GhostCosmetics;
        _patronPerksWindow.GhostCosmeticsLabel.Visible = ghostCosmetics;
        _patronPerksWindow.GhostParticlesRow.Visible = tier is { GhostParticles: true };
        _patronPerksWindow.GhostHatRow.Visible = tier is { GhostCosmetics: true };
        _patronPerksWindow.GhostMaskRow.Visible = tier is { GhostCosmetics: true };
        _patronPerksWindow.GhostCosmeticsSaveButton.Visible = ghostCosmetics || availableGhosts.Count > 0;
        _patronPerksWindow.PersonalGhostRow.Visible = availableGhosts.Count > 0;
        PopulatePersonalGhosts(availableGhosts, ckey, tierIds);
        PopulateGhostCosmetics(_patronPerksWindow.GhostParticlesButton, GhostCosmeticCategory.Particles, cosmetics?.Particles);
        PopulateGhostCosmetics(_patronPerksWindow.GhostHatButton, GhostCosmeticCategory.Hat, cosmetics?.Hat);
        PopulateGhostCosmetics(_patronPerksWindow.GhostMaskButton, GhostCosmeticCategory.Mask, cosmetics?.Mask);
        _patronPerksWindow.GhostCosmeticsSaveButton.OnPressed += OnGhostCosmeticsSave;
        SetupGhostPreview();

        SetTabTitle(_patronPerksWindow.OocIconTab, Loc.GetString("goob-ui-ooc-icon"));
        SetTabVisible(_patronPerksWindow.OocIconTab, tier is { OocIcons: true } || personalIcons.Count > 0);
        if (tier is { OocIcons: true } || personalIcons.Count > 0)
            PopulateOocIcons(personalIcons, tierIds);

        UpdateExamples();

        for (var i = 0; i < _patronPerksWindow.Tabs.ChildCount; i++)
        {
            var child = _patronPerksWindow.Tabs.GetChild(i);
            if (!child.GetValue(TabVisibleProperty))
                continue;

            _patronPerksWindow.Tabs.CurrentTab = i;
            break;
        }

        _patronPerksWindow.OpenCentered();
    }

    /// <summary>
    /// Lists the perks of the player's tiers, the ones other tiers unlock and their personal perks.
    /// </summary>
    private void SetupMainTab(string ckey, List<ProtoId<PatronTierPrototype>> tierIds)
    {
        if (_patronPerksWindow == null)
            return;

        var tier = _linkAccount.Tier;
        var personalLines = MaecenasPersonal.GetPersonalLines(_prototype, ckey);

        SetTabTitle(_patronPerksWindow.MainTab, Loc.GetString("rmc-ui-lobby-main"));
        SetTabVisible(_patronPerksWindow.MainTab, tier != null || personalLines.Count > 0);

        var text = new StringBuilder();
        if (tier != null)
        {
            var tierNames = _linkAccount.Tiers.Count > 0
                ? string.Join(", ", _linkAccount.Tiers.Select(t => t.Tier))
                : tier.Tier;
            text.Append(Loc.GetString("maecenas-ui-main-description", ("tier", FormattedMessage.EscapeText(tierNames))));

            var allTiers = _prototype.EnumeratePrototypes<PatronTierPrototype>().ToList();
            var unlocked = new StringBuilder();
            var locked = new StringBuilder();

            void AddPerk(bool has, Func<PatronTierPrototype, bool> anyTier, string loc)
            {
                if (has)
                    unlocked.Append('\n').Append(Loc.GetString(loc));
                else if (allTiers.Any(anyTier))
                    locked.Append('\n').Append(Loc.GetString(loc));
            }

            var tierGhosts = _prototype.EnumeratePrototypes<PersonalGhostPrototype>().Where(ghost => ghost.Tiers.Count > 0).ToList();
            var unlockedTierGhosts = tierGhosts.Count(ghost => ghost.Tiers.Any(tierIds.Contains));

            AddPerk(tier.OocIcons, t => _prototype.GetAvailableOocIcons(t).Any(), "rmc-ui-lobby-main-ooc-icons");
            AddPerk(tier.ShowOnCredits, t => t.ShowOnCredits, "rmc-ui-lobby-main-credits");
            AddPerk(tier.LobbyMessage, t => t.LobbyMessage, "rmc-ui-lobby-main-lobby-message");
            AddPerk(tier.RoundEndShoutout, t => t.RoundEndShoutout, "rmc-ui-lobby-main-shoutout");
            AddPerk(unlockedTierGhosts > 0, t => tierGhosts.Any(ghost => ghost.Tiers.Contains(t.ID)), "rmc-ui-lobby-main-ghosts");
            AddPerk(tier.GhostColor, t => t.GhostColor, "rmc-ui-lobby-main-ghost-color");
            AddPerk(tier.GhostCosmetics, t => t.GhostCosmetics, "rmc-ui-lobby-main-ghost-cosmetics");
            AddPerk(tier.GhostParticles, t => t.GhostParticles, "rmc-ui-lobby-main-ghost-particles");
            AddPerk(tier.GhostCosmetics, t => t.GhostCosmetics, "rmc-ui-lobby-main-sprite-export");

            // More of what the player already has.
            if (tier.OocIcons && _prototype.EnumeratePrototypes<OocIconPrototype>().Any(icon => icon.Tier != null && !CanUseOocIcon(tierIds, icon)))
                locked.Append('\n').Append(Loc.GetString("rmc-ui-lobby-main-ooc-icons-more"));
            if (unlockedTierGhosts > 0 && unlockedTierGhosts < tierGhosts.Count)
                locked.Append('\n').Append(Loc.GetString("rmc-ui-lobby-main-ghosts-more"));

            if (unlocked.Length > 0)
                text.Append('\n').Append(Loc.GetString("maecenas-ui-main-unlocked")).Append(unlocked);
            if (locked.Length > 0)
                text.Append('\n').Append(Loc.GetString("rmc-ui-lobby-main-locked-perks")).Append(locked);
        }

        if (personalLines.Count > 0)
        {
            if (text.Length > 0)
                text.Append("\n\n");

            text.Append($"[bold]{Loc.GetString("maecenas-personal-title")}[/bold]\n")
                .Append(string.Join("\n", personalLines.Select(FormattedMessage.EscapeText)));
        }

        _patronPerksWindow.MainTabLabel.SetMarkupPermissive(text.ToString());
    }

    private bool CanUseOocIcon(List<ProtoId<PatronTierPrototype>> tierIds, OocIconPrototype icon)
    {
        foreach (var tierId in tierIds)
        {
            if (_prototype.TryIndex(tierId, out var tier) && tier.CanUse(icon))
                return true;
        }

        return false;
    }

    private void OnLobbyMessageSave(ButtonEventArgs args)
    {
        var text = _patronPerksWindow?.LobbyMessage.Text;
        if (text == null)
            return;

        if (text.Length > SharedRMCLobbyMessage.CharacterLimit)
        {
            text = text[..SharedRMCLobbyMessage.CharacterLimit];
            _patronPerksWindow?.LobbyMessage.SetText(text, false);
        }

        _net.ClientSendMessage(new RMCChangeLobbyMessageMsg { Text = text });
        _linkAccount.LobbyMessage = new SharedRMCLobbyMessage(text);
    }

    private void OnNTShoutoutSave(ButtonEventArgs args)
    {
        var text = _patronPerksWindow?.NTShoutout.Text;
        if (text == null)
            return;

        if (text.Length > SharedRMCRoundEndShoutouts.CharacterLimit)
        {
            text = text[..SharedRMCRoundEndShoutouts.CharacterLimit];
            _patronPerksWindow?.NTShoutout.SetText(text, false);
        }

        _net.ClientSendMessage(new RMCChangeNTShoutoutMsg { Name = text });
        _linkAccount.RoundEndShoutout = new SharedRMCRoundEndShoutouts(text);
        UpdateExamples();
    }

    private void OnGhostColorChanged(Color color)
    {
        if (_patronPerksWindow is not { IsOpen: true })
            return;

        _patronPerksWindow.GhostColorSaveButton.Disabled = false;
    }

    private void OnGhostColorClear(ButtonEventArgs args)
    {
        if (_patronPerksWindow is not { IsOpen: true })
            return;

        _patronPerksWindow.GhostColorSliders.Color = Color.White;
        _net.ClientSendMessage(new RMCClearGhostColorMsg());
        _linkAccount.GhostColor = null;
        SetupGhostPreview();
    }

    private void OnGhostColorSave(ButtonEventArgs args)
    {
        if (_patronPerksWindow is not { IsOpen: true })
            return;

        _net.ClientSendMessage(new RMCChangeGhostColorMsg { Color = _patronPerksWindow.GhostColorSliders.Color });
        _linkAccount.GhostColor = _patronPerksWindow.GhostColorSliders.Color;
        _patronPerksWindow.GhostColorSaveButton.Disabled = true;
        SetupGhostPreview();
    }

    private void PopulateGhostCosmetics(OptionButton button, GhostCosmeticCategory category, string? current)
    {
        button.Clear();
        button.AddItem(Loc.GetString("goob-ui-ghost-cosmetics-none"), 0);

        var cosmetics = _prototype.EnumeratePrototypes<GhostCosmeticPrototype>()
            .Where(cosmetic => cosmetic.Category == category)
            .OrderBy(cosmetic => Loc.GetString(cosmetic.Name))
            .ToList();

        for (var i = 0; i < cosmetics.Count; i++)
        {
            var cosmetic = cosmetics[i];
            button.AddItem(Loc.GetString(cosmetic.Name), i + 1);
            button.SetItemMetadata(button.ItemCount - 1, cosmetic.ID);

            if (cosmetic.ID == current)
                button.Select(button.ItemCount - 1);
        }

        button.OnItemSelected += args =>
        {
            button.SelectId(args.Id);
            UpdateGhostPreview();
            if (_patronPerksWindow != null)
                _patronPerksWindow.GhostCosmeticsSaveButton.Disabled = false;
        };
    }

    private void PopulatePersonalGhosts(List<PersonalGhostPrototype> ghosts, string ckey, List<ProtoId<PatronTierPrototype>> tiers)
    {
        if (_patronPerksWindow == null)
            return;

        var button = _patronPerksWindow.PersonalGhostButton;
        button.Clear();
        if (ghosts.Count == 0)
            return;

        button.AddItem(Loc.GetString("maecenas-personal-ghost-default"), 0);
        var current = MaecenasPersonal.ResolveGhost(_prototype, ckey, tiers, _linkAccount.PersonalGhost, _linkAccount.RequirementsMet);

        for (var i = 0; i < ghosts.Count; i++)
        {
            var ghost = ghosts[i];
            button.AddItem(Loc.GetString(ghost.Name), i + 1);
            button.SetItemMetadata(button.ItemCount - 1, ghost.ID);

            if (ghost.ID == current?.ID)
                button.Select(button.ItemCount - 1);
        }

        button.OnItemSelected += args =>
        {
            button.SelectId(args.Id);
            UpdateGhostPreview();
            if (_patronPerksWindow != null)
                _patronPerksWindow.GhostCosmeticsSaveButton.Disabled = false;
        };
    }

    private void SetupGhostPreview()
    {
        DeleteGhostPreview();

        if (_patronPerksWindow == null)
            return;

        _ghostPreview = _entityManager.Spawn("GhostCosmeticsPreviewDummy", MapCoordinates.Nullspace);
        if (_entityManager.TryGetComponent(_ghostPreview.Value, out GhostColorComponent? previewColor))
            previewColor.Color = _linkAccount.GhostColor;

        _patronPerksWindow.GhostCosmeticsPreview.SetEntity(_ghostPreview);
        UpdateGhostPreview();
    }

    private void UpdateGhostPreview()
    {
        if (_patronPerksWindow == null || _ghostPreview is not { } ghost)
            return;

        _entityManager.RemoveComponent<GhostCosmeticsComponent>(ghost);
        _entityManager.AddComponent(ghost, new GhostCosmeticsComponent
        {
            Particles = ToCosmeticProto(_patronPerksWindow.GhostParticlesButton.SelectedMetadata as string),
            Hat = ToCosmeticProto(_patronPerksWindow.GhostHatButton.SelectedMetadata as string),
            Mask = ToCosmeticProto(_patronPerksWindow.GhostMaskButton.SelectedMetadata as string),
        });

        _entityManager.RemoveComponent<PersonalGhostComponent>(ghost);
        if (_patronPerksWindow.PersonalGhostRow.Visible &&
            _patronPerksWindow.PersonalGhostButton.SelectedMetadata is string personalGhost)
        {
            _entityManager.AddComponent(ghost, new PersonalGhostComponent { Ghost = personalGhost });
        }
    }

    private void DeleteGhostPreview()
    {
        _entityManager.DeleteEntity(_ghostPreview);
        _ghostPreview = null;
    }

    private void OnGhostCosmeticsSave(ButtonEventArgs args)
    {
        if (_patronPerksWindow is not { IsOpen: true })
            return;

        _patronPerksWindow.GhostCosmeticsSaveButton.Disabled = true;
        if (_patronPerksWindow.PersonalGhostRow.Visible)
        {
            var personalGhost = _patronPerksWindow.PersonalGhostButton.SelectedMetadata as string;
            _entityNet.SendSystemNetworkMessage(new ChangePersonalGhostEvent
            {
                Ghost = personalGhost == null ? null : (ProtoId<PersonalGhostPrototype>?) personalGhost,
            });
            _linkAccount.PersonalGhost = personalGhost ?? MaecenasPersonal.DefaultGhost;
        }

        if (_linkAccount.Tier is not ({ GhostCosmetics: true } or { GhostParticles: true }))
            return;

        var particles = ToCosmeticProto(_patronPerksWindow.GhostParticlesButton.SelectedMetadata as string);
        var hat = ToCosmeticProto(_patronPerksWindow.GhostHatButton.SelectedMetadata as string);
        var mask = ToCosmeticProto(_patronPerksWindow.GhostMaskButton.SelectedMetadata as string);
        _entityNet.SendSystemNetworkMessage(new ChangeGhostCosmeticsEvent
        {
            Particles = particles,
            Hat = hat,
            Mask = mask,
        });
        _linkAccount.GhostCosmetics = new SharedRMCGhostCosmetics(particles?.Id, hat?.Id, mask?.Id);
    }

    private void PopulateOocIcons(List<OocIconPrototype> personalIcons, List<ProtoId<PatronTierPrototype>> tierIds)
    {
        if (_patronPerksWindow == null)
            return;

        var window = _patronPerksWindow;
        window.OocIconList.RemoveAllChildren();
        window.OocIconPreview.DisplayRect.Stretch = TextureRect.StretchMode.Scale;
        _selectedOocIcon = _linkAccount.OocIcon;

        var group = new ButtonGroup();
        string? defaultIcon = personalIcons.FirstOrDefault()?.ID;
        var allowedIconTiers = new List<ProtoId<PatronTierPrototype>>();
        foreach (var tierId in tierIds)
        {
            if (!_prototype.TryIndex(tierId, out var tierProto))
                continue;

            defaultIcon ??= tierProto.Icon?.Id;
            foreach (var iconTier in tierProto.OocIconTiers)
            {
                if (!allowedIconTiers.Contains(iconTier))
                    allowedIconTiers.Add(iconTier);
            }
        }

        AddOocIconCategory(Loc.GetString("maecenas-personal-ooc-icons-category"), personalIcons, group, defaultIcon);

        var icons = _prototype.EnumeratePrototypes<OocIconPrototype>()
            .Where(icon => icon.Tier is { } iconTier && allowedIconTiers.Contains(iconTier))
            .ToList();

        foreach (var iconTier in allowedIconTiers)
        {
            var tierIcons = icons
                .Where(icon => icon.Tier == iconTier)
                .OrderBy(icon => Loc.GetString(icon.Name))
                .ToList();

            var heading = _prototype.TryIndex(iconTier, out var iconTierProto)
                ? Loc.GetString(iconTierProto.Name)
                : iconTier.Id;

            AddOocIconCategory(heading, tierIcons, group, defaultIcon);
        }

        window.OocIconDefaultButton.OnPressed += _ =>
        {
            _selectedOocIcon = null;
            foreach (var button in group.Buttons)
            {
                button.Pressed = false;
            }

            UpdateOocIconPreview(defaultIcon);
        };

        window.OocIconSaveButton.OnPressed += _ =>
        {
            _entityNet.SendSystemNetworkMessage(new ChangePatronOocIconEvent
            {
                Icon = _selectedOocIcon == null ? null : (ProtoId<OocIconPrototype>?) _selectedOocIcon,
            });
            _linkAccount.OocIcon = _selectedOocIcon;
            window.OocIconSaveButton.Disabled = true;
        };

        UpdateOocIconPreview(defaultIcon, false);
    }

    private void AddOocIconCategory(string heading, List<OocIconPrototype> categoryIcons, ButtonGroup group, string? defaultIcon)
    {
        if (_patronPerksWindow == null || categoryIcons.Count == 0)
            return;

        var window = _patronPerksWindow;
        window.OocIconList.AddChild(new Label { Text = heading, StyleClasses = { "LabelHeading" }, Margin = new Thickness(0, 5, 0, 2) });
        var grid = new GridContainer { Columns = 12 };
        window.OocIconList.AddChild(grid);

        foreach (var icon in categoryIcons)
        {
            var button = new Button
            {
                ToggleMode = true,
                Group = group,
                SetSize = new Vector2(40, 40),
                ToolTip = Loc.GetString(icon.Name),
                Pressed = icon.ID == _selectedOocIcon,
            };

            var iconRect = new AnimatedTextureRect
            {
                SetSize = new Vector2(24, 24),
                HorizontalAlignment = Control.HAlignment.Center,
                VerticalAlignment = Control.VAlignment.Center,
            };
            iconRect.DisplayRect.Stretch = TextureRect.StretchMode.Scale;
            iconRect.SetFromSpriteSpecifier(icon.Icon);
            button.AddChild(iconRect);

            var id = icon.ID;
            button.OnPressed += _ =>
            {
                _selectedOocIcon = id;
                UpdateOocIconPreview(defaultIcon);
            };

            grid.AddChild(button);
        }
    }

    private void UpdateOocIconPreview(string? defaultIcon, bool changed = true)
    {
        if (_patronPerksWindow == null)
            return;

        var iconId = _selectedOocIcon ?? defaultIcon;
        if (iconId != null && _prototype.TryIndex<OocIconPrototype>(iconId, out var icon))
        {
            _patronPerksWindow.OocIconPreview.Visible = true;
            _patronPerksWindow.OocIconPreview.SetFromSpriteSpecifier(icon.Icon);
            _patronPerksWindow.OocIconSelectedName.Text = _selectedOocIcon == null
                ? Loc.GetString("goob-ui-ooc-icon-default-name", ("name", Loc.GetString(icon.Name)))
                : Loc.GetString(icon.Name);
        }
        else
        {
            _patronPerksWindow.OocIconPreview.Visible = false;
            _patronPerksWindow.OocIconSelectedName.Text = Loc.GetString("goob-ui-ooc-icon-none");
        }

        if (changed)
            _patronPerksWindow.OocIconSaveButton.Disabled = false;
    }

    private static ProtoId<GhostCosmeticPrototype>? ToCosmeticProto(string? id)
    {
        if (string.IsNullOrEmpty(id))
            return null;

        return new ProtoId<GhostCosmeticPrototype>(id);
    }

    private void UpdateExamples()
    {
        if (_patronPerksWindow == null)
            return;

        var nt = _patronPerksWindow.NTShoutout.Text.Trim();
        _patronPerksWindow.NTShoutoutExample.SetMarkupPermissive(string.IsNullOrWhiteSpace(nt)
            ? " "
            : $"{Loc.GetString("rmc-ui-shoutout-example")} {Loc.GetString("rmc-ui-shoutout-nt", ("name", FormattedMessage.EscapeText(nt)))}");
    }

    public void OnSystemLoaded(LinkAccountSystem system)
    {
        system.LobbyMessageReceived += OnLobbyMessageReceived;
    }

    public void OnSystemUnloaded(LinkAccountSystem system)
    {
        system.LobbyMessageReceived -= OnLobbyMessageReceived;
    }

    public override void FrameUpdate(FrameEventArgs args)
    {
        if (_window == null)
            return;

        var time = _timing.RealTime;
        if (_disableUntil != default && time > _disableUntil)
        {
            _disableUntil = default;
            _window.CopyButton.Text = Loc.GetString("rmc-ui-link-discord-account-copy");
            _window.CopyButton.Disabled = false;
        }
    }
}
