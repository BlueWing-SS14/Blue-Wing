using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

[CVarDefs]
public sealed class BWCVars
{
    /// <summary>
    /// Number of gulag ore points required to reduce a temporary ban by one second.
    /// </summary>
    public static readonly CVarDef<double> GulagPointsToTimeRatio =
        CVarDef.Create("bw.gulag.points_to_time", 1d, CVar.SERVERONLY);

    /// <summary>
    /// Scale for how dark the out-of-vision blind spot is, 0 is no darkening and 1 is completely black.
    /// </summary>
    public static readonly CVarDef<float> VisionDarknessScale =
        CVarDef.Create("trauma.vision_darkness_scale", 0.25f, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<bool> GraphicsSunShadows =
        CVarDef.Create("graphics.sun_shadows", true, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<bool> GraphicsDecals =
        CVarDef.Create("graphics.decals", true, CVar.CLIENTONLY | CVar.ARCHIVE);
}
