// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Map;

namespace Content.Trauma.Common.Radio;

/// <summary>
/// Broadcast when a message goes through telecoms, so listeners can change what everyone hears.
/// </summary>
[ByRefEvent]
public record struct DistortRadioMessageEvent(MapId Map, string Channel, string Message);
