// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using Robust.Shared.Serialization.Manager;
using Robust.Shared.Serialization.Markdown.Validation;
using Robust.Shared.Serialization.Markdown.Value;
using Robust.Shared.Serialization.TypeSerializers.Interfaces;

namespace Content.Lavaland.Shared.Megafauna.NumberSelectors;

[TypeSerializer]
public sealed class MegafaunaNumberSelectorTypeSerializer :
    ITypeReader<MegafaunaNumberSelector, ValueDataNode>
{
    public ValidationNode Validate(ISerializationManager serializationManager,
        ValueDataNode node,
        IDependencyCollection dependencies,
        ISerializationContext? context = null)
    {
        // ConstantMegafaunaNumberSelector validation
        if (TryParseNumber(node.Value, out _))
            return new ValidatedValueNode(node);

        // RangeMegafaunaNumberSelector validation
        if (TryParseRange(node.Value, out _))
        {
            return new ValidatedValueNode(node);
        }

        return new ErrorNode(node, "Custom validation not supported! Please specify the type manually!");
    }

    public MegafaunaNumberSelector Read(ISerializationManager serializationManager,
        ValueDataNode node,
        IDependencyCollection dependencies,
        SerializationHookContext hookCtx,
        ISerializationContext? context = null,
        ISerializationManager.InstantiationDelegate<MegafaunaNumberSelector>? instanceProvider = null)
    {
        if (TryParseNumber(node.Value, out var result))
            return new MegafaunaConstantNumberSelector(result);

        if (TryParseRange(node.Value, out var range))
            return new MegafaunaRangeNumberSelector(range);

        throw new InvalidOperationException($"Cannot parse MegafaunaNumberSelector from value: {node.Value}");
    }

    // A comma separates range bounds; it must not be accepted as a thousands separator.
    private static bool TryParseNumber(string value, out float number)
        => float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number);

    private static bool TryParseRange(string value, out Vector2 range)
    {
        range = default;
        if (!VectorSerializerUtility.TryParseArgs(value, 2, out var args)
            || !TryParseNumber(args[0], out var min)
            || !TryParseNumber(args[1], out var max))
            return false;

        range = new Vector2(min, max);
        return true;
    }
}
