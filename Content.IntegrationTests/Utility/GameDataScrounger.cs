#nullable enable
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using Content.Trauma.Shared.Entry;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.Manager;
using Robust.Shared.Utility;
using YamlDotNet.RepresentationModel;

namespace Content.IntegrationTests.Utility;

/// <summary>
///     A helper class for when you need prototype or VFS data particularly early, like for test source lists.
/// </summary>
/// <remarks>
/// <para>
///     This does not include engine prototypes, nor anything generated at runtime, as it's made to be simple and fast
///     for usage during test framework startup where we cannot afford to initialize all of <see cref="ISerializationManager"/>.
/// </para>
/// <para>
///     No initialization is required, it initializes itself on usage and all methods can be called immediately.
/// </para>
/// </remarks>
/// <example>
/// <code>
///     public static readonly string[] Maps = GameDataScrounger.PrototypesOfKind&lt;GameMapPrototype&gt;();
/// </code>
/// </example>
public static partial class GameDataScrounger // BW: rewritten to apply partial prototypes
{
    /// <summary>
    /// <para>
    ///     YAML Linter, for Reasons, depends on the entirety of the test suite.
    ///     As such, scrounging erroring out due to bad YAML can make the linter fail spectacularly.
    ///     We do not want that, so the linter sets this, and we refuse to do any yaml-ing ourselves so the nicer set of
    ///     errors get to it.
    /// </para>
    /// <para>
    ///     Also, this means obviously bad YAML causes the main test suite to exit early. This is probably a pro, honestly.
    /// </para>
    /// </summary>
    /// <remarks>
    ///     This should not be set mid-run, as some methods will return data and others will not depending on their implementation.
    ///     Set it before any operations that would call into GameDataScrounger.
    /// </remarks>
    public static bool NoScrounging = false;

    /// <summary>
    ///     Prototype type to ID index.
    /// </summary>
    private static Dictionary<string, List<string>>? _prototypeIndex = null;

    /// <summary>
    ///     Component type to prototype ID index.
    /// </summary>
    private static Dictionary<string, List<string>>? _entitiesWithComponentIndex = null;

    /// <summary>
    ///     A prototype after all of its partials were applied.
    /// </summary>
    private sealed class PrototypeMetadata(string kind, string id)
    {
        public readonly string Kind = kind;
        public readonly string Id = id;
        public readonly HashSet<string> Components = new();
        public readonly List<string> Parents = new();
        public bool ParentsAreSequence;
        public bool Abstract;
    }

    /// <summary>
    ///     A prototype as written in one file. Partials only contain what they change.
    /// </summary>
    private sealed record PrototypeEntry(
        string Kind,
        string Id,
        bool? Abstract,
        ListChange? Parents,
        ListChange? Components);

    /// <param name="Clear">Discard what was there before.</param>
    /// <param name="IsSequence">False for a single scalar, like <c>parent: BaseItem</c>.</param>
    private sealed record ListChange(bool Clear, bool IsSequence, List<(string Value, bool Remove)> Items);

    /// <summary>
    ///     Lock used to synchronize access to the prototype index.
    /// </summary>
    private static readonly Lock DataLock = new();

    /// <summary>
    ///     Gets all prototypes of the given type kind.
    /// </summary>
    public static string[] PrototypesOfKind<T>()
        where T : IPrototype
    {
        if (typeof(T).GetCustomAttribute<PrototypeAttribute>() is { Type: { } ty })
            return PrototypesOfKind(ty);

        return PrototypesOfKind(PrototypeUtility.CalculatePrototypeName(typeof(T).Name));
    }

    /// <summary>
    ///     Gets all prototypes of the given string kind.
    /// </summary>
    public static string[] PrototypesOfKind(string kind)
    {
        if (NoScrounging)
            return [];

        lock (DataLock)
        {
            Scrounge();

            return _prototypeIndex[kind].ToArray();
        }
    }

    /// <summary>
    ///     Returns all entities with the given component.
    /// </summary>
    /// <remarks>
    ///     This does not accept components by type due to a non-public engine API that needs unsealed.
    ///     When that is done, this will be removed and usages of it upstream will be refactored to go by type.
    /// </remarks>
    /// <param name="componentId">The name (like one would put in YAML) of the component to look for.</param>
    /// <returns>A list of entity prototype IDs that have the given component.</returns>
    public static string[] EntitiesWithComponent(string componentId)
    {
        if (NoScrounging)
            return [];

        lock (DataLock)
        {
            Scrounge();
            return _entitiesWithComponentIndex[componentId].ToArray();
        }
    }

    [MemberNotNull(nameof(_prototypeIndex))]
    [MemberNotNull(nameof(_entitiesWithComponentIndex))]
    private static void Scrounge()
    {
        if (_prototypeIndex != null && _entitiesWithComponentIndex != null)
            return;

        var resDir = ContentResources();
        var ignoreList = GetIgnoredPrototypes(resDir);
        var partialDirs = EntryPoint.PartialDirectories
            .Select(dir => Path.GetFullPath($"{resDir}{dir}") + Path.DirectorySeparatorChar)
            .ToArray();

        // The engine applies partials last, by directory and then by path.
        // Sorted to keep the test order stable.
        var files = Directory.EnumerateFiles($"{resDir}/Prototypes", "*.yml", SearchOption.AllDirectories)
            .Select(file => Path.GetFullPath(file))
            .Select(file => (Path: file, PartialIndex: Array.FindIndex(partialDirs, dir => file.StartsWith(dir, StringComparison.Ordinal))))
            .OrderBy(file => file.PartialIndex)
            .ThenBy(file => file.Path, StringComparer.Ordinal)
            .ToArray();

        var parsed = files
            .AsParallel()
            .AsOrdered()
            .Select(file => (
                IsPartial: file.PartialIndex >= 0,
                Entries: ReadPrototypes(file.Path,
                    ignoreList.Contains(file.Path) || ignoreList.Contains(Path.GetDirectoryName(file.Path)!)).ToArray()));

        var prototypes = new Dictionary<(string Kind, string Id), PrototypeMetadata>();
        foreach (var (isPartial, entries) in parsed)
        {
            foreach (var entry in entries)
            {
                var key = (entry.Kind, entry.Id);
                if (isPartial)
                {
                    // Not found if it modifies a generated prototype.
                    if (prototypes.TryGetValue(key, out var original))
                        Apply(original, entry);
                    continue;
                }

                var prototype = new PrototypeMetadata(entry.Kind, entry.Id);
                Apply(prototype, entry);
                prototypes[key] = prototype;
            }
        }

        var byKind = new Dictionary<string, List<string>>();
        var entities = new Dictionary<string, PrototypeMetadata>();
        foreach (var prototype in prototypes.Values)
        {
            if (!prototype.Abstract)
                byKind.GetOrNew(prototype.Kind).Add(prototype.Id);

            if (prototype.Kind == EntityKind)
                entities.Add(prototype.Id, prototype);
        }

        _entitiesWithComponentIndex = PushInheritanceAndIndex(entities);
        _prototypeIndex = byKind;
    }

    /// <summary>
    ///     Merges prototypes like PrototypeManager.CombineMapNode and CombineSeqNode do.
    /// </summary>
    private static void Apply(PrototypeMetadata prototype, PrototypeEntry entry)
    {
        prototype.Abstract = entry.Abstract ?? prototype.Abstract;

        if (entry.Components is { } components)
        {
            if (components.Clear)
                prototype.Components.Clear();

            foreach (var (component, remove) in components.Items)
            {
                if (remove)
                    prototype.Components.Remove(component);
                else
                    prototype.Components.Add(component);
            }
        }

        if (entry.Parents is not { } parents)
            return;

        // Only a scalar replacing another scalar isn't combined.
        if (parents.Clear || !parents.IsSequence && !prototype.ParentsAreSequence)
            prototype.Parents.Clear();

        prototype.ParentsAreSequence |= parents.IsSequence;
        foreach (var (parent, remove) in parents.Items)
        {
            if (remove)
                prototype.Parents.Remove(parent);
            else
                prototype.Parents.Add(parent);
        }
    }

    private const string EntityKind = "entity";
    private const string RemoveTag = "!Remove";
    private const string ClearTag = "!Clear";
    private static readonly YamlScalarNode IdNode = new("id");
    private static readonly YamlScalarNode TypeNode = new("type");

    private static IEnumerable<PrototypeEntry> ReadPrototypes(string file, bool ignored)
    {
        using var reader = File.OpenText(file);
        var stream = new YamlStream();

        stream.Load(reader);

        foreach (var document in stream)
        {
            if (document.RootNode is not YamlSequenceNode node)
                throw new InvalidDataException($"Expected a prototype list in {file}.");

            foreach (var entry in node.Children)
            {
                if (entry is not YamlMappingNode entryMapping)
                    throw new InvalidDataException($"Expected a prototype mapping in {file} at {entry.Start}.");

                var id = entryMapping[IdNode];

                // TODO: Add handling for prototype variants
                if (id is YamlMappingNode)
                    continue;

                var kind = ((YamlScalarNode) entryMapping[TypeNode]).Value!;

                // TODO: This technically will exclude prototypes that use the abstract field for their own stuff,
                //       and not for parenting. However no such prototype exists in the game as of writing and solving
                //       this is mildly nontrivial.
                // We use exact equality to match what serialization does.
                bool? isAbstract = null;
                if (ignored)
                    isAbstract = true;
                else if (entryMapping.TryGetNode("abstract", out YamlScalarNode? abstractNode))
                    isAbstract = abstractNode.Value == "true";

                ListChange? parents = null;
                ListChange? components = null;
                if (kind == EntityKind)
                {
                    if (entryMapping.TryGetNode("parent", out var parentNode))
                        parents = ReadList(parentNode, ReadScalar);
                    if (entryMapping.TryGetNode("components", out var componentsNode))
                        components = ReadList(componentsNode, ReadComponent);
                }

                yield return new PrototypeEntry(kind, ((YamlScalarNode) id).Value!, isAbstract, parents, components);
            }
        }
    }

    private static ListChange ReadList(YamlNode node, Func<YamlNode, (string Value, bool Remove)?> read)
    {
        var sequence = node as YamlSequenceNode;
        var items = new List<(string Value, bool Remove)>();
        foreach (var child in sequence?.Children ?? [node])
        {
            if (read(child) is { } item)
                items.Add(item);
        }

        return new ListChange(HasTag(node, ClearTag), sequence != null, items);
    }

    private static (string Value, bool Remove)? ReadScalar(YamlNode node)
        => node is YamlScalarNode { Value: { Length: > 0 } value } ? (value, HasTag(node, RemoveTag)) : null;

    private static (string Value, bool Remove)? ReadComponent(YamlNode node)
    {
        if (node is not YamlMappingNode mapping)
            return null;

        // Either "- !Remove type: Foo" or "- type: !Remove Foo". Tagged keys can't be looked up.
        foreach (var (key, value) in mapping.Children)
        {
            if (key is YamlScalarNode { Value: "type" } && value is YamlScalarNode { Value: { } type })
                return (type, HasTag(key, RemoveTag) || HasTag(value, RemoveTag));
        }

        return null;
    }

    private static bool HasTag(YamlNode node, string tag)
        => !node.Tag.IsEmpty && string.Equals(node.Tag.Value, tag, StringComparison.OrdinalIgnoreCase);

    private static Dictionary<string, List<string>> PushInheritanceAndIndex(Dictionary<string, PrototypeMetadata> entities)
    {
        var index = new Dictionary<string, List<string>>();
        var visitedEntities = new HashSet<string>();

        foreach (var entity in entities.Values)
        {
            VisitEntity(entity, visitedEntities, entities);
            if (entity.Abstract)
                continue;

            foreach (var component in entity.Components)
                index.GetOrNew(component).Add(entity.Id);
        }

        return index;
    }

    /// <summary>
    ///     Visits the given entity, potentially recursively in order to discover all of its components.
    /// </summary>
    /// <param name="entity">The entity to 'visit' and gather metadata on.</param>
    /// <param name="visitedEntities">The set of all visited entities.</param>
    /// <param name="entities">Metadata for resolving parent prototypes.</param>
    private static void VisitEntity(PrototypeMetadata entity,
        HashSet<string> visitedEntities,
        Dictionary<string, PrototypeMetadata> entities)
    {
        // Return if we've visited already.
        if (!visitedEntities.Add(entity.Id))
            return;

        foreach (var parent in entity.Parents)
        {
            // <Trauma> - skip generated prototypes instead of throwing and breaking the whole thing
            if (!entities.TryGetValue(parent, out var parentMeta))
                continue;
            // </Trauma>
            VisitEntity(parentMeta, visitedEntities, entities);

            entity.Components.UnionWith(parentMeta.Components);
        }
    }

    // Did you know there's no way to find the resources folder in the real filesystem
    // from content? Makes sense, but ough. So this is unfortunately copy-pasted from engine.
    // I don't think it's worth it to add an API for this to engine due to the security implications for sandboxed
    // content.

    // This is indeed, unfortunately, a replica of Content.Shared/Entry/EntryPoint.cs:129
    // That code relies on engine tools we can't use here, because we can't even spin up engine.
    private static HashSet<string> GetIgnoredPrototypes(string resDir)
    {
        var ignores = new HashSet<string>();
        var ignoredProtosPath = $"{resDir}/IgnoredPrototypes";

        if (!Directory.Exists(ignoredProtosPath))
            return ignores; // Nothing to do.

        foreach (var path in Directory.EnumerateFiles($"{resDir}/IgnoredPrototypes"))
        {
            var stream = new YamlStream();

            using var reader = File.OpenText(path);
            stream.Load(reader);

            foreach (var document in stream)
            {
                if (document.RootNode is not YamlSequenceNode seq)
                    throw new Exception($"The ignored prototypes file at {path} isn't a valid yaml sequence/list.");

                foreach (var entry in seq)
                {
                    if (entry is not YamlScalarNode { Value: {} value })
                        throw new Exception($"An entry in {path} is not a valid YAML scalar/string literal. Entry: {entry}");

                    ignores.Add(Path.GetFullPath($"{resDir}{value}"));
                }
            }
        }

        return ignores;
    }
}
