using Content.Client.Stylesheets; // BW
using Content.Shared.StationTeleporter;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Map;
using static Robust.Client.UserInterface.Controls.BoxContainer;

namespace Content.Client.StationTeleporter;

/// <summary>
/// A single row in <see cref="StationTeleporterConsoleWindow"/>'s teleporter list: the name label plus the
/// locate/link buttons for one <see cref="StationTeleporterStatus"/>.
/// </summary>
public sealed class TeleporterRowControl : PanelContainer
{
    public readonly NetEntity TeleporterUid;
    public readonly EntityCoordinates? Coordinates;
    public readonly TeleporterButton LocateButton;
    public readonly TeleporterButton LinkButton;

    public TeleporterRowControl(StationTeleporterStatus teleporter, bool selected, EntityCoordinates? coordinates)
    {
        TeleporterUid = teleporter.TeleporterUid;
        Coordinates = coordinates;

        var linked = teleporter.LinkCoordinates is not null;

        // BW start: name on top, both keys under it in one line
        HorizontalExpand = true;
        AddStyleClass(TerminalClass.Block);

        var mainBox = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = 6,
        };
        AddChild(mainBox);

        var nameLabel = new Label
        {
            Text = teleporter.Name,
            ClipText = true,
        };

        if (selected)
            nameLabel.AddStyleClass(TerminalClass.Warning);
        else if (linked)
            nameLabel.AddStyleClass(TerminalClass.Title);

        mainBox.AddChild(nameLabel);

        var rightBox = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            SeparationOverride = 4,
        };
        mainBox.AddChild(rightBox);
        // BW end

        // Locating button
        LocateButton = new TeleporterButton
        {
            Text = Loc.GetString("teleporter-console-user-interface-locate"),
            TeleporterUid = teleporter.TeleporterUid,
            Coordinates = coordinates,
            HorizontalExpand = true, // BW
        };
        rightBox.AddChild(LocateButton);

        // Link/Unlink button
        var buttonLoc = "teleporter-console-user-interface-start-connection";
        if (!teleporter.Powered)
            buttonLoc = "teleporter-console-user-interface-no-power";
        else if (linked)
            buttonLoc = "teleporter-console-user-interface-cut-connection";

        LinkButton = new TeleporterButton
        {
            Text = Loc.GetString(buttonLoc),
            TeleporterUid = teleporter.TeleporterUid,
            Coordinates = coordinates,
            HorizontalExpand = true, // BW
            Disabled = !teleporter.Powered,
        };
        rightBox.AddChild(LinkButton);
    }
}

public sealed class TeleporterButton : Button
{
    public int IndexInTable;
    public NetEntity TeleporterUid;
    public EntityCoordinates? Coordinates;
}
