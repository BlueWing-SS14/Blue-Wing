using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

[CVarDefs]
public sealed class BWCVars
{
    public static readonly CVarDef<string> Language =
        CVarDef.Create("bw.language", "ru-RU", CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<bool> ChatTranslationEnabled =
        CVarDef.Create("bw.translation.enabled", false, CVar.SERVER | CVar.REPLICATED);

    public static readonly CVarDef<bool> TranslateIncoming =
        CVarDef.Create("bw.translation.incoming", false, CVar.CLIENT | CVar.ARCHIVE | CVar.REPLICATED);

    public static readonly CVarDef<bool> TranslateOutgoing =
        CVarDef.Create("bw.translation.outgoing", false, CVar.CLIENT | CVar.ARCHIVE | CVar.REPLICATED);

    /// <summary>
    /// Scale for how dark the out-of-vision blind spot is, 0 is no darkening and 1 is completely black.
    /// </summary>
    public static readonly CVarDef<float> VisionDarknessScale =
        CVarDef.Create("trauma.vision_darkness_scale", 0.25f, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<bool> GraphicsSunShadows =
        CVarDef.Create("graphics.sun_shadows", true, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<bool> GraphicsDecals =
        CVarDef.Create("graphics.decals", true, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<bool> PMMEnabled =
        CVarDef.Create("pmm.enabled", true, CVar.SERVER | CVar.ARCHIVE);

    public static readonly CVarDef<bool> MoodEnabled =
        CVarDef.Create("mood.enabled", true, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Whether a ban that lists several user IDs can be worked off in the gulag by any of them.
    /// Bans that don't list the player's user ID can never be worked off.
    /// </summary>
    public static readonly CVarDef<bool> GulagCreditSharedBans =
        CVarDef.Create("gulag.credit_shared_bans", true, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// A character with less money than this gets the difference at the start of the shift.
    /// It is withheld from the salary.
    /// </summary>
    public static readonly CVarDef<int> BankAdvance =
        CVarDef.Create("bank.advance", 25, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Minutes of work for a full salary. A shorter round pays proportionally less.
    /// </summary>
    public static readonly CVarDef<int> BankFullShift =
        CVarDef.Create("bank.full_shift", 60, CVar.SERVERONLY | CVar.ARCHIVE);
}
