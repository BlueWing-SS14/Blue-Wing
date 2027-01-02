using System.Linq;
using Content.Server.Power.Components;
using Content.Server.Spawners.Components;
using Content.Server.Station.Events;
using Content.Shared._BW.Economy;
using Content.Shared.Doors.Components;
using Content.Shared.Physics;
using Content.Shared.Station.Systems;
using Content.Shared.Tag;
using Content.Shared.Wall;
using Content.Trauma.Shared.Areas;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics.Components;
using Robust.Shared.Timing;

namespace Content.Trauma.Server._BW.Economy;

/// <summary>
/// Hangs ATMs on corridor walls of a loaded station, so the map files don't need any.
/// Walls are picked one by one to shorten the walk from all public tiles to the nearest ATM the most.
/// </summary>
public sealed partial class StationAtmSystem : EntitySystem
{
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private StationSystem _station = default!;
    [Dependency] private TagSystem _tag = default!;
    [Dependency] private EntityQuery<ConditionalSpawnerComponent> _conditionalSpawnerQuery = default!;
    [Dependency] private EntityQuery<DoorComponent> _doorQuery = default!;
    [Dependency] private EntityQuery<EntityTableSpawnerComponent> _tableSpawnerQuery = default!;
    [Dependency] private EntityQuery<FirelockComponent> _firelockQuery = default!;
    [Dependency] private EntityQuery<OccluderComponent> _occluderQuery = default!;
    [Dependency] private EntityQuery<PhysicsComponent> _physicsQuery = default!;
    [Dependency] private EntityQuery<RandomSpawnerComponent> _randomSpawnerQuery = default!;

    private static readonly ProtoId<TagPrototype> DiagonalTag = "Diagonal";
    private static readonly Direction[] Directions = [Direction.South, Direction.East, Direction.North, Direction.West];

    private const int SolidMask = (int) (CollisionGroup.Impassable | CollisionGroup.MidImpassable);

    /// <summary>
    /// Anything further away than this counts as this far.
    /// </summary>
    private const int MaxWalk = 60;

    private const int PowerRange = 3;

    private readonly Dictionary<Vector2i, TileContent> _tiles = new();
    private readonly HashSet<Vector2i> _wallMounts = new();
    private readonly HashSet<EntityUid> _intersecting = new();

    // At round start the map is still paused here and its random spawners haven't spawned anything yet.
    [SubscribeLocalEvent]
    private void OnStationPostInit(Entity<StationAtmsComponent> ent, ref StationPostInitEvent args)
    {
        if (_station.GetLargestGrid(args.Station.AsNullable()) is not { } uid || !TryComp<MapGridComponent>(uid, out var grid))
            return;

        var timer = new Stopwatch();
        timer.Start();
        var placed = PlaceAtms(ent, (uid, grid));
        _tiles.Clear();
        _wallMounts.Clear();
        Log.Debug($"Placed {placed} ATMs on {ToPrettyString(uid)} in {timer.Elapsed}");
    }

    private int PlaceAtms(StationAtmsComponent comp, Entity<MapGridComponent> grid)
    {
        // direction signs aren't anchored
        var wallMounts = AllEntityQuery<WallMountComponent, TransformComponent>();
        while (wallMounts.MoveNext(out _, out var xform))
        {
            if (xform.GridUid == grid.Owner)
                _wallMounts.Add(_map.TileIndicesFor(grid, xform.Coordinates));
        }

        var corridors = new HashSet<Vector2i>();
        var publicTiles = GetPublicTiles(comp, grid, corridors);
        if (publicTiles.Count == 0)
            return 0;

        var walk = publicTiles.ToDictionary(tile => tile, _ => MaxWalk);
        var placed = new List<Vector2i>();
        var query = AllEntityQuery<BankAtmComponent, TransformComponent>();
        while (query.MoveNext(out _, out var xform))
        {
            if (xform.GridUid == grid.Owner)
                AddAtm(_map.TileIndicesFor(grid, xform.Coordinates));
        }

        var mapped = placed.Count;
        var spots = GetSpots(grid, corridors, publicTiles);
        var count = Math.Clamp((int) MathF.Round((float) publicTiles.Count / comp.TilesPerAtm), 1, comp.MaxAtms);
        while (placed.Count < count)
        {
            spots.RemoveAll(spot => placed.Any(tile => (tile - spot.Front).Length < comp.Spacing));
            if (spots.Count == 0)
                break;

            var best = spots.MaxBy(GetScore)!;
            var atm = SpawnAttachedTo(comp.Atm, _map.GridTileToLocal(grid, grid, best.Wall), rotation: best.Direction.ToAngle());
            DebugTools.Assert(Transform(atm).Anchored);
            AddAtm(best.Front);
        }

        return placed.Count - mapped;

        void AddAtm(Vector2i tile)
        {
            placed.Add(tile);
            foreach (var (other, distance) in GetDistances(grid, tile, publicTiles, MaxWalk))
            {
                if (walk.TryGetValue(other, out var old) && distance < old)
                    walk[other] = distance;
            }
        }

        // how many steps an average public tile saves
        float GetScore(Spot spot)
        {
            var saved = 0;
            foreach (var (tile, distance) in spot.Distances)
            {
                if (walk.TryGetValue(tile, out var old) && distance < old)
                    saved += old - distance;
            }

            return (float) saved / publicTiles.Count - spot.Penalty;
        }
    }

    /// <summary>
    /// Gets walkable public tiles, without the small zones that are cut off from the rest.
    /// </summary>
    private HashSet<Vector2i> GetPublicTiles(StationAtmsComponent comp, Entity<MapGridComponent> grid, HashSet<Vector2i> corridors)
    {
        var tiles = new HashSet<Vector2i>();
        var query = AllEntityQuery<AreaComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.GridUid != grid.Owner || Prototype(uid)?.ID is not { } id)
                continue;

            var corridor = comp.Corridors.Contains(id);
            if (!corridor && !comp.PublicAreas.Contains(id))
                continue;

            var tile = _map.TileIndicesFor(grid, xform.Coordinates);
            if (!IsFloor(grid, tile))
                continue;

            tiles.Add(tile);
            if (corridor)
                corridors.Add(tile);
        }

        var zones = new List<List<Vector2i>>();
        var left = new HashSet<Vector2i>(tiles);
        while (left.Count > 0)
        {
            var zone = GetDistances(grid, left.First(), tiles, int.MaxValue).Keys.Where(left.Remove).ToList();
            zones.Add(zone);
        }

        var largest = zones.Count == 0 ? 0 : zones.Max(zone => zone.Count);
        return zones
            .Where(zone => zone.Count == largest || zone.Count >= comp.TilesPerAtm / 2)
            .SelectMany(zone => zone)
            .ToHashSet();
    }

    private List<Spot> GetSpots(Entity<MapGridComponent> grid, HashSet<Vector2i> corridors, HashSet<Vector2i> publicTiles)
    {
        var powered = new HashSet<Vector2i>();
        var query = AllEntityQuery<ExtensionCableProviderComponent, TransformComponent>();
        while (query.MoveNext(out _, out var xform))
        {
            if (xform.GridUid == grid.Owner && xform.Anchored)
                powered.Add(_map.TileIndicesFor(grid, xform.Coordinates));
        }

        var spots = new List<Spot>();
        // sorted so that equal spots are always picked the same way
        foreach (var front in corridors.Where(publicTiles.Contains).OrderBy(tile => tile.X).ThenBy(tile => tile.Y))
        {
            if (GetContent(grid, front) != TileContent.None || IsObstructed(grid, front))
                continue;

            foreach (var direction in Directions)
            {
                var wall = front - direction.ToIntVec();
                if (GetContent(grid, wall) != TileContent.Wall || !IsPowered(wall, powered))
                    continue;

                spots.Add(new Spot(wall, front, direction, GetPenalty(grid, front, direction), GetDistances(grid, front, publicTiles, MaxWalk)));
            }
        }

        return spots;
    }

    /// <summary>
    /// How bad a wall looks or how much an ATM would be in the way there, in the steps it's worth walking for a better one.
    /// </summary>
    private float GetPenalty(Entity<MapGridComponent> grid, Vector2i front, Direction direction)
    {
        const float cramped = 4f;
        var penalty = 0f;
        var facing = direction.ToIntVec();
        var side = new Vector2i(-facing.Y, facing.X);
        foreach (var offset in new[] { side, -side })
        {
            var wall = GetContent(grid, front - facing + offset);
            var floor = GetContent(grid, front + offset);
            if (!wall.HasFlag(TileContent.Wall) || !IsOpen(grid, front + offset))
                penalty += cramped;
            else if (wall != TileContent.Wall || floor != TileContent.None)
                penalty += 0.2f;
        }

        if (!IsOpen(grid, front + facing))
            penalty += cramped;
        else if (!IsOpen(grid, front + facing * 2))
            penalty += cramped / 2;

        for (var x = -2; x <= 2; x++)
        {
            for (var y = -2; y <= 2; y++)
            {
                if (GetContent(grid, front + new Vector2i(x, y)).HasFlag(TileContent.Door))
                    return penalty + 0.6f;
            }
        }

        return penalty;
    }

    private Dictionary<Vector2i, int> GetDistances(Entity<MapGridComponent> grid, Vector2i start, HashSet<Vector2i> publicTiles, int range)
    {
        var distances = new Dictionary<Vector2i, int> { [start] = 0 };
        var queue = new Queue<Vector2i>();
        queue.Enqueue(start);
        while (queue.TryDequeue(out var tile))
        {
            var distance = distances[tile] + 1;
            if (distance > range)
                break;

            foreach (var direction in Directions)
            {
                var next = tile + direction.ToIntVec();
                if (distances.ContainsKey(next))
                    continue;

                // doors usually have no public area of their own
                if (!publicTiles.Contains(next) && (!GetContent(grid, next).HasFlag(TileContent.Door) || !IsFloor(grid, next)))
                    continue;

                distances[next] = distance;
                queue.Enqueue(next);
            }
        }

        return distances;
    }

    private static bool IsPowered(Vector2i wall, HashSet<Vector2i> powered)
    {
        for (var x = -PowerRange; x <= PowerRange; x++)
        {
            for (var y = -PowerRange; y <= PowerRange; y++)
            {
                var offset = new Vector2i(x, y);
                if (offset.Length <= PowerRange && powered.Contains(wall + offset))
                    return true;
            }
        }

        return false;
    }

    private bool IsFloor(Entity<MapGridComponent> grid, Vector2i tile)
        => _map.TryGetTileRef(grid, grid, tile, out var tileRef) && !tileRef.Tile.IsEmpty && !GetContent(grid, tile).HasFlag(TileContent.Solid);

    private bool IsOpen(Entity<MapGridComponent> grid, Vector2i tile)
        => IsFloor(grid, tile) && !GetContent(grid, tile).HasFlag(TileContent.Door);

    /// <summary>
    /// Checks for lockers, crates and such that aren't anchored.
    /// </summary>
    private bool IsObstructed(Entity<MapGridComponent> grid, Vector2i tile)
    {
        _intersecting.Clear();
        _lookup.GetLocalEntitiesIntersecting(grid, tile, _intersecting, gridComp: grid);
        foreach (var uid in _intersecting)
        {
            if (_physicsQuery.TryComp(uid, out var physics) && physics.CanCollide && physics.Hard && (physics.CollisionLayer & SolidMask) != 0)
                return true;
        }

        return false;
    }

    private TileContent GetContent(Entity<MapGridComponent> grid, Vector2i tile)
    {
        if (_tiles.TryGetValue(tile, out var content))
            return content;

        if (_wallMounts.Contains(tile))
            content |= TileContent.Other;

        var anchored = _map.GetAnchoredEntities(grid, tile);
        while (anchored.MoveNext(out var uid))
        {
            content |= GetContent(uid.Value);
        }

        return _tiles[tile] = content;
    }

    private TileContent GetContent(EntityUid uid)
    {
        if (_firelockQuery.HasComp(uid) || _tableSpawnerQuery.HasComp(uid) || _randomSpawnerQuery.HasComp(uid) || _conditionalSpawnerQuery.HasComp(uid))
            return TileContent.Other;

        if (_doorQuery.HasComp(uid))
            return TileContent.Door;

        if (!_physicsQuery.TryComp(uid, out var physics) || !physics.CanCollide || !physics.Hard)
            return TileContent.None;

        if ((physics.CollisionLayer & SolidMask) == 0)
            return (physics.CollisionLayer & ~(int) CollisionGroup.DoorPassable) == 0 ? TileContent.None : TileContent.Other;

        return _occluderQuery.HasComp(uid) && !_tag.HasTag(uid, DiagonalTag) &&
            (physics.CollisionLayer & (int) CollisionGroup.WallLayer) == (int) CollisionGroup.WallLayer
            ? TileContent.Wall
            : TileContent.Solid | TileContent.Other;
    }

    /// <param name="Front">Tile to stand on when using the ATM.</param>
    /// <param name="Distances">Steps from the front to the public tiles around.</param>
    private sealed record Spot(Vector2i Wall, Vector2i Front, Direction Direction, float Penalty, Dictionary<Vector2i, int> Distances);

    [Flags]
    private enum TileContent : byte
    {
        None = 0,
        Solid = 1 << 0,
        Wall = 1 << 1 | Solid,
        Door = 1 << 2,
        Other = 1 << 3,
    }
}
