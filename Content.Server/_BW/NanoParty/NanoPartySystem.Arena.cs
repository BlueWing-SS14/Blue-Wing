using System.Numerics;
using Content.Server.Atmos.EntitySystems;
using Content.Shared._BW.NanoParty;
using Content.Shared.Atmos;
using Content.Shared.Gravity;
using Content.Shared.Light.Components;
using Content.Shared.Maps;
using Content.Shared.Parallax;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Server._BW.NanoParty;

public sealed partial class NanoPartySystem
{
    public const char Wall = '#';
    public const char SpawnMark = 'S';
    private const float CameraSpeed = 3f;

    private static readonly EntProtoId CameraId = "BWNanoPartyCamera";
    private static readonly EntProtoId WallId = "BWNanoPartyWall";
    private static readonly ProtoId<ContentTileDefinition> DefaultFloor = "FloorDark";

    [Dependency] private AtmosphereSystem _atmosphere = default!;
    [Dependency] private ITileDefinitionManager _tiles = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private Entity<NanoPartyTestComponent, NanoPartyArenaComponent> BuildArena(EntProtoId id)
    {
        var map = _map.CreateMap(out var mapId, runMapInit: false);
        _meta.SetEntityName(map, Loc.GetString("nanoparty-arena-name"));

        var gas = new GasMixture(Atmospherics.CellVolume) { Temperature = Atmospherics.T20C };
        gas.AdjustMoles(Gas.Nitrogen, Atmospherics.MolesCellStandard);
        _atmosphere.SetMapAtmosphere(map, false, gas);

        var backdrop = EnsureComp<ParallaxComponent>(map);
        backdrop.Parallax = "Blank";
        Dirty(map, backdrop);

        var grid = _map.CreateGridEntity(mapId);
        RemComp<ImplicitRoofComponent>(grid);
        _meta.SetEntityName(grid, Loc.GetString("nanoparty-arena-name"));
        foreach (var uid in new[] { map, grid.Owner })
        {
            var gravity = EnsureComp<GravityComponent>(uid);
            gravity.Enabled = true;
            gravity.Inherent = true;
            Dirty(uid, gravity);
        }

        var rule = SpawnAtPosition(id, new EntityCoordinates(grid, Vector2.Zero));
        var test = Comp<NanoPartyTestComponent>(rule);
        var arena = EnsureComp<NanoPartyArenaComponent>(rule);
        arena.Map = map;
        arena.MapId = mapId;
        arena.Grid = grid;
        _map.SetAmbientLight(mapId, test.Light);

        var floor = new List<(Vector2i, Tile)>();
        var height = test.Layout.Count;
        for (var row = 0; row < height; row++)
        {
            for (var column = 0; column < test.Layout[row].Length; column++)
            {
                var mark = test.Layout[row][column];
                if (mark == ' ')
                    continue;

                var tile = new Vector2i(column, height - 1 - row);
                var definition = test.Tiles.TryGetValue(mark.ToString(), out var known) ? known : DefaultFloor;
                floor.Add((tile, new Tile(_tiles[definition.Id].TileId)));
                arena.Size = Vector2i.ComponentMax(arena.Size, tile + Vector2i.One);
                arena.Marks.GetOrNew(mark).Add(tile);
                if (test.Solid.Contains(mark))
                    arena.Solid.Add(tile);
            }
        }

        _map.SetTiles(grid, floor);
        foreach (var (mark, tiles) in arena.Marks)
        {
            if (!test.Entities.TryGetValue(mark.ToString(), out var prototype))
            {
                if (mark != Wall)
                    continue;

                prototype = WallId;
            }

            foreach (var tile in tiles)
            {
                SpawnAtPosition(prototype, arena.At(tile));
            }
        }

        arena.Camera = SpawnCamera(new EntityCoordinates(grid, (Vector2) arena.Size / 2), test.Zoom);
        _map.InitializeMap(mapId);
        return (rule, test, arena);
    }

    private EntityUid SpawnCamera(EntityCoordinates where, float zoom)
    {
        var camera = SpawnAttachedTo(CameraId, where);
        var view = EnsureComp<NanoPartyCameraComponent>(camera);
        view.Zoom = zoom;
        Dirty(camera, view);
        return camera;
    }

    private void UpdateCamera(float frameTime)
    {
        if (_arena is not { } arena || arena.Comp2.CameraX is not { } target || !Exists(arena.Comp2.Camera))
            return;

        var position = _transform.GetWorldPosition(arena.Comp2.Camera);
        var way = target - position.X;
        if (MathF.Abs(way) < 0.02f)
            return;

        position.X += way * Math.Min(1, frameTime * CameraSpeed);
        _transform.SetWorldPosition(arena.Comp2.Camera, position);
    }
}
