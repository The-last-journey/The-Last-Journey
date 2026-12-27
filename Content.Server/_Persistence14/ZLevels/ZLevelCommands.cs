
using System;
using System.Collections.Generic;
using Robust.Shared.Console;
using Robust.Shared.EntitySerialization;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Server.ZLevels;

public sealed class ZLevelCommands : IConsoleCommand
{
    private readonly List<MapId> _testMaps = new();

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
                    CleanupTest(shell, entityManager);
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
        if (_testMaps.Count > 0)
        {
            shell.WriteLine("Test ships already exist. Run 'zlevel test cleanup' first.");
            return;
        }

        var mapSystem = entityManager.System<SharedMapSystem>();
        var mapLoader = entityManager.System<MapLoaderSystem>();

        var dartPath = new ResPath("/Maps/Shuttles/dart.yml");

        try
        {
            EntityUid LoadDart()
            {
                mapSystem.CreateMap(out var mapId, runMapInit: false);
                _testMaps.Add(mapId);

                Entity<MapGridComponent>? grid = null;

                var options = new DeserializationOptions
                {
                    StoreYamlUids = true
                };

                if (!mapLoader.TryLoadGrid(mapId, dartPath, out grid, options))
                {
                    throw new InvalidOperationException(
                        $"Failed to load Dart from {dartPath}.");
                }

                if (grid == null)
                {
                    throw new InvalidOperationException(
                        "Dart loaded without returning a grid.");
                }

                return grid.Value.Owner;
            }

            var lower = LoadDart();
            var middle = LoadDart();
            var upper = LoadDart();

            if (!system.RegisterDeckGroup(lower, middle, upper))
            {
                throw new InvalidOperationException(
                    "Failed to register the three Dart ships.");
            }

            shell.WriteLine("Successfully loaded three Shuttle Darts!");
            shell.WriteLine($"Lower Dart: {lower}");
            shell.WriteLine($"Middle Dart: {middle}");
            shell.WriteLine($"Upper Dart: {upper}");
            shell.WriteLine("Z-level group registered successfully.");
            shell.WriteLine("Run 'zlevel test cleanup' to remove the test ships.");
        }
        catch (Exception e)
        {
            shell.WriteLine($"Z-level test failed: {e.Message}");

            foreach (var mapId in _testMaps)
                mapSystem.QueueDeleteMap(mapId);

            _testMaps.Clear();
        }
    }

    private void CleanupTest(
        IConsoleShell shell,
        IEntityManager entityManager)
    {
        if (_testMaps.Count == 0)
        {
            shell.WriteLine("No Z-level test ships are loaded.");
            return;
        }

        var mapSystem = entityManager.System<SharedMapSystem>();

        var count = _testMaps.Count;

        foreach (var mapId in _testMaps)
            mapSystem.QueueDeleteMap(mapId);

        _testMaps.Clear();

        shell.WriteLine(
            $"Queued cleanup of {count} Shuttle Dart test maps.");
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
