// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Client.Stylesheets;

/// <summary>
///     Style classes for parts of a device face, for windows that are laid out as equipment rather than forms.
/// </summary>
public static class DeviceClass
{
    /// <summary>Painted metal body with a bevel and screws, padded inside.</summary>
    public const string Housing = "DeviceHousing";

    /// <summary>A raised plate on a housing.</summary>
    public const string Plate = "DevicePlate";

    /// <summary>A display set into the panel, with scanlines.</summary>
    public const string Screen = "DeviceScreen";

    /// <summary>A plain recess.</summary>
    public const string Well = "DeviceWell";

    /// <summary>A dark title strip.</summary>
    public const string Nameplate = "DeviceNameplate";

    /// <summary>Small pixel lettering printed on the panel.</summary>
    public const string Marking = "DeviceMarking";

    /// <summary>Steel pixel text, for values on a screen.</summary>
    public const string Readout = "DeviceReadout";

    /// <summary>Green phosphor pixel text.</summary>
    public const string ReadoutGreen = "DeviceReadoutGreen";

    /// <summary>Large steel pixel text.</summary>
    public const string ReadoutBig = "DeviceReadoutBig";

    /// <summary>Large green phosphor pixel text.</summary>
    public const string ReadoutGreenBig = "DeviceReadoutGreenBig";

    /// <summary>A button that is a line of a list and not a key.</summary>
    public const string Row = "DeviceRow";

    /// <summary>A list without a screen of its own, for one that already lies on a screen.</summary>
    public const string Bare = "DeviceBare";

    // Bodies: what kind of thing the window is. Set on a FancyWindow, the plain housing is used without one.

    /// <summary>A steel wall box: power, valves, pumps, ovens.</summary>
    public const string Cabinet = "DeviceCabinet";

    /// <summary>A heavy workshop machine.</summary>
    public const string Machine = "DeviceMachine";

    /// <summary>Something held in the hand.</summary>
    public const string Handheld = "DeviceHandheld";

    /// <summary>A dark handheld, for devices that are nearly all screen.</summary>
    public const string Slate = "DeviceSlate";

    /// <summary>The plastic shell of office equipment.</summary>
    public const string Office = "DeviceOffice";

    /// <summary>Lacquered wood, for a jukebox.</summary>
    public const string Lacquer = "DeviceLacquer";

    /// <summary>Sewn cloth, for the inside of a bag.</summary>
    public const string Canvas = "DeviceCanvas";

    /// <summary>White enamel gone grey, for a fridge. Letter it with the ink classes, light text does not read on it.</summary>
    public const string Enamel = "DeviceEnamel";

    /// <summary>A polished rim around a window in a body.</summary>
    public const string Chrome = "DeviceChrome";

    /// <summary>A button that is a typed title card behind glass.</summary>
    public const string TitleStrip = "DeviceTitleStrip";

    /// <summary>A button that is a thing standing on a shelf.</summary>
    public const string ShelfItem = "DeviceShelfItem";

    /// <summary>A paper tag on the edge of a shelf.</summary>
    public const string Tag = "DeviceTag";

    /// <summary>A text field that is a strip of paper in a frame.</summary>
    public const string PaperField = "DevicePaperField";

    /// <summary>A small riveted metal plate with the model and the number of a machine.</summary>
    public const string MakerPlate = "DeviceMakerPlate";

    /// <summary>Letters stamped into a <see cref="MakerPlate"/>.</summary>
    public const string Engraving = "DeviceEngraving";

    /// <summary>A button in the shape of a grooved tab that is pulled out.</summary>
    public const string PullTab = "DevicePullTab";

    /// <summary>Holes over a loudspeaker.</summary>
    public const string Grille = "DeviceGrille";

    /// <summary>The side rail of an equipment rack.</summary>
    public const string RackRail = "DeviceRackRail";

    /// <summary>A bare circuit board.</summary>
    public const string Board = "DeviceBoard";

    /// <summary>The edge connector of a circuit board.</summary>
    public const string Contacts = "DeviceContacts";

    /// <summary>A cardboard folder with paper in it.</summary>
    public const string Folder = "DeviceFolder";

    /// <summary>A sheet of paper, for what lies in a folder.</summary>
    public const string Sheet = "DeviceSheet";

    /// <summary>Set on the text field of a sheet that is dark, so that the writing on it is light.</summary>
    public const string PaperDark = "PaperDark";

    /// <summary>A button that is a paper card.</summary>
    public const string Card = "DeviceCard";

    /// <summary>A button that is a line of a list printed on a sheet.</summary>
    public const string PaperRow = "DevicePaperRow";

    /// <summary>Printed text on a sheet.</summary>
    public const string Ink = "DeviceInk";

    /// <summary>Small print on a sheet, for the names of its fields.</summary>
    public const string InkDim = "DeviceInkDim";

    /// <summary>A heading printed on a sheet.</summary>
    public const string InkHeading = "DeviceInkHeading";

    /// <summary>A painted band that tells whose equipment it is. Goes together with one of the classes below.</summary>
    public const string Band = "DeviceBand";

    public const string BandEngineering = "BandEngineering";
    public const string BandAtmos = "BandAtmos";
    public const string BandMedical = "BandMedical";
    public const string BandScience = "BandScience";
    public const string BandService = "BandService";

    /// <summary>Darkens the part of a panel that does not work now.</summary>
    public const string Shade = "DeviceShade";

    /// <summary>Warning stripes around something dangerous.</summary>
    public const string Hazard = "DeviceHazard";
}
