// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Configuration;

namespace Content.Inky.Common.CCVar;

[CVarDefs]
public sealed partial class InkyCVars
{
    public static readonly CVarDef<bool> ConcussionSound =
        CVarDef.Create("inky.concussion_sound", true, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<bool> ComplexRespiratorEnabled =
        CVarDef.Create("inky.med_complex_respirator_enabled", true, CVar.SERVER);
}
