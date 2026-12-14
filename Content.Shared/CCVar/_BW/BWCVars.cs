using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

[CVarDefs]
public sealed class BWCVars
{
    /// <summary>
    /// Scale for how dark the out-of-vision blind spot is, 0 is no darkening and 1 is completely black.
    /// </summary>
    public static readonly CVarDef<float> VisionDarknessScale =
        CVarDef.Create("trauma.vision_darkness_scale", 0.25f, CVar.CLIENTONLY | CVar.ARCHIVE);
}
