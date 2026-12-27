
using System;
using System.Collections.Generic;
using System.Numerics;
using Content.Server.GameTicking;
using Robust.Shared.Console;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Utility;

namespace Content.Server.ZLevels;

public sealed class ZLevelCommands : IConsoleCommand
{
    private readonly List<MapId> _testMaps = new();
    private EntityUid? _testMiddleGrid;

    public string Command => "zlevel";
    public string Description => "Commands for managing Z-levels";
    public string Help =>
        "Usage: zlevel <link|unlink|list|move|test> [args]";

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length < 1)
        {
            shell.WriteLine(Help);
            return;
        }

        var system = IoCManager.Resolve<IEntitySystemManager>()
            .GetEntitySystem<ZLevelSystem>();

        var entityManager = IoCManager.Resolve<IEntityManager>();

        switch (args[0].ToLowerInvariant())
        {
            case "test":
                if (args.Length > 1 &&
                    args[1].Equals("cleanup", StringComparison.OrdinalIgnoreCase))
                {
                    CleanupTest(shell, entityManager, system);
                }
                else
                {
                    RunTest(shell, entityManager, system);
                }
                break;

            case "link":
                LinkZLevels(shell, system, entityManager, args);
                break;

            case "unlink":
                UnlinkZLevels(shell, system, args);
                break;

            case "list":
                ListZLevels(shell, entityManager);
                break;

            case "move":
                MoveEntityToZLevel(shell, system, entityManager, args);
                break;

            default:
                shell.WriteLine(Help);
                break;
        }
    }

    private void RunTest(
        IConsoleShell shell,
        IEntityManager entityManager,
        ZLevelSystem system)
    {
        if (_testMaps.Count > 0 || _testMiddleGrid != null)
        {
            shell.WriteLine("Test ships already exist. Run 'zlevel test cleanup' first.");
            return;
        }

        var mapSystem = entityManager.System<SharedMapSystem>();
        var mapLoader = entityManager.System<MapLoaderSystem>();
        var gameTicker = entityManager.System<GameTicker>();

        var dartPath = new ResPath("/Maps/Shuttles/dart.yml");

        try
        {
            (EntityUid Grid, MapId MapId) LoadDartOnNewMap()
            {
                mapSystem.CreateMap(out var mapId);
                _testMaps.Add(mapId);

                if (!mapLoader.TryLoadGrid(mapId, dartPath, out var grid) || grid == null)
                {
                    throw new InvalidOperationException(
                        $"Failed to load Dart from {dartPath}.");
                }

                return (grid.Value.Owner, mapId);
            }

            (EntityUid Grid, MapId MapId) LoadMiddleDart()
            {
                if (mapSystem.MapExists(gameTicker.DefaultMap))
                {
                    var roundMap = gameTicker.DefaultMap;
                    if (!mapLoader.TryLoadGrid(roundMap, dartPath, out var grid, offset: new Vector2(2000f, 2000f)) ||
                        grid == null)
                    {
                        throw new InvalidOperationException(
                            $"Failed to load Middle Dart onto round map {roundMap}.");
                    }

                    _testMiddleGrid = grid.Value.Owner;
                    return (grid.Value.Owner, roundMap);
                }

                return LoadDartOnNewMap();
            }

            var (lower, lowerMap) = LoadDartOnNewMap();
            var (middle, middleMap) = LoadMiddleDart();
            var (upper, upperMap) = LoadDartOnNewMap();

            if (!system.RegisterDeckGroup(lower, middle, upper))
            {
                throw new InvalidOperationException(
                    "Failed to register the three Dart ships.");
            }

            shell.WriteLine("Successfully loaded three Shuttle Darts!");
            shell.WriteLine($"Z -1 Lower : Grid {lower} (Map {lowerMap})");
            shell.WriteLine($"Z  0 Middle: Grid {middle} (Map {middleMap}, Master)");
            shell.WriteLine($"Z +1 Upper : Grid {upper} (Map {upperMap})");
            shell.WriteLine("Run 'zlevel test cleanup' to remove the test ships.");
        }
        catch (Exception e)
        {
            shell.WriteLine($"Z-level test failed: {e.Message}");
            CleanupTestInternal(entityManager, system);
        }
    }

    private void CleanupTest(
        IConsoleShell shell,
        IEntityManager entityManager,
        ZLevelSystem system)
    {
        if (_testMaps.Count == 0 && _testMiddleGrid == null)
        {
            shell.WriteLine("No Z-level test ships are loaded.");
            return;
        }

        var (mapsRemoved, deletedMiddle) = CleanupTestInternal(entityManager, system);

        shell.WriteLine(
            $"Queued cleanup of {mapsRemoved} test map(s)" +
            (deletedMiddle ? " and the round-map middle grid." : "."));
    }

    private (int MapsRemoved, bool DeletedMiddle) CleanupTestInternal(
        IEntityManager entityManager,
        ZLevelSystem system)
    {
        var mapSystem = entityManager.System<SharedMapSystem>();
        var deletedMiddle = false;

        if (_testMiddleGrid != null)
        {
            system.UnregisterDeckGroup(_testMiddleGrid.Value);
            if (entityManager.EntityExists(_testMiddleGrid.Value))
            {
                entityManager.QueueDeleteEntity(_testMiddleGrid.Value);
                deletedMiddle = true;
            }

            _testMiddleGrid = null;
        }

        var count = 0;
        foreach (var mapId in _testMaps)
        {
            if (mapSystem.MapExists(mapId))
            {
                mapSystem.QueueDeleteMap(mapId);
                count++;
            }
        }

        _testMaps.Clear();
        return (count, deletedMiddle);
    }

    private void LinkZLevels(
        IConsoleShell shell,
        ZLevelSystem system,
        IEntityManager entityManager,
        string[] args)
    {
        if (args.Length < 4 ||
            !TryParseUid(args[1], out var lower) ||
            !TryParseUid(args[2], out var middle) ||
            !TryParseUid(args[3], out var upper))
        {
            shell.WriteLine(
                "Usage: zlevel link <lowerGridUid> <middleGridUid> <upperGridUid>");
            return;
        }

        if (!IsValidGrid(entityManager, lower) ||
            !IsValidGrid(entityManager, middle) ||
            !IsValidGrid(entityManager, upper))
        {
            shell.WriteLine("One or more UIDs do not reference valid map grids.");
            return;
        }

        if (!system.RegisterDeckGroup(lower, middle, upper))
        {
            shell.WriteLine("Failed to register Z-level group.");
            return;
        }

        shell.WriteLine("Z-level group registered successfully.");
    }

    private void UnlinkZLevels(
        IConsoleShell shell,
        ZLevelSystem system,
        string[] args)
    {
        if (args.Length < 2 ||
            !TryParseUid(args[1], out var master))
        {
            shell.WriteLine("Usage: zlevel unlink <middleGridUid>");
            return;
        }

        var removed = system.UnregisterDeckGroup(master);

        shell.WriteLine($"Unregistered {removed} deck(s).");
    }

    private void ListZLevels(
        IConsoleShell shell,
        IEntityManager entityManager)
    {
        var query = entityManager.EntityQueryEnumerator<ZLevelComponent>();

        while (query.MoveNext(out var uid, out var component))
        {
            shell.WriteLine(
                $"Grid {uid}: Level={component.ZLevel}, " +
                $"Master={component.MasterMap}, " +
                $"Active={component.Active}, " +
                $"Movable={component.Movable}");
        }
    }

    private void MoveEntityToZLevel(
        IConsoleShell shell,
        ZLevelSystem system,
        IEntityManager entityManager,
        string[] args)
    {
        if (args.Length < 3 ||
            !TryParseUid(args[1], out var uid) ||
            !int.TryParse(args[2], out var level))
        {
            shell.WriteLine("Usage: zlevel move <entityUid> <level>");
            return;
        }

        if (!entityManager.EntityExists(uid))
        {
            shell.WriteLine("Entity does not exist.");
            return;
        }

        shell.WriteLine(
            system.MoveEntityToLevel(uid, level)
                ? "Entity moved successfully."
                : "Failed to move entity.");
    }

    private static bool IsValidGrid(
        IEntityManager entityManager,
        EntityUid uid)
    {
        return entityManager.EntityExists(uid) &&
               entityManager.HasComponent<MapGridComponent>(uid);
    }

    private static bool TryParseUid(string value, out EntityUid uid)
    {
        if (int.TryParse(value, out var parsed))
        {
            uid = new EntityUid(parsed);
            return true;
        }

        uid = EntityUid.Invalid;
        return false;
    }
}
