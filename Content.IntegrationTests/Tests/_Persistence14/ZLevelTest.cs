
using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.Server.ZLevels;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests.Persistence14;

[TestFixture]
public sealed class ZLevelTest : GameTest
{
    [Test]

    public bool RegisterDeckGroup(
    EntityUid lower,
    EntityUid middle,
    EntityUid upper)
    {
        if (lower == middle ||
            middle == upper ||
            lower == upper)
            return false;

        // Validate all three grids exist and are actual map grids.
        if (!Exists(lower) ||
            !Exists(middle) ||
            !Exists(upper))
            return false;

        if (!HasComp<MapGridComponent>(lower) ||
            !HasComp<MapGridComponent>(middle) ||
            !HasComp<MapGridComponent>(upper))
            return false;

        // Validate existing registrations.
        if (TryComp<ZLevelComponent>(middle, out var existingMiddle) &&
            existingMiddle.MasterMap != null &&
            (existingMiddle.MasterMap != middle ||
             existingMiddle.ZLevel != 0))
            return false;

        if (TryComp<ZLevelComponent>(lower, out var existingLower) &&
            existingLower.MasterMap != null &&
            (existingLower.MasterMap != middle ||
             existingLower.ZLevel != -1))
            return false;

        if (TryComp<ZLevelComponent>(upper, out var existingUpper) &&
            existingUpper.MasterMap != null &&
            (existingUpper.MasterMap != middle ||
             existingUpper.ZLevel != 1))
            return false;

        // Ensure the requested levels aren't occupied by other grids.
        var occupiedLower = FindDeck(middle, -1);
        var occupiedMiddle = FindDeck(middle, 0);
        var occupiedUpper = FindDeck(middle, 1);

        if ((occupiedLower != null && occupiedLower != lower) ||
            (occupiedMiddle != null && occupiedMiddle != middle) ||
            (occupiedUpper != null && occupiedUpper != upper))
            return false;

        // All validation succeeded. Register the group.
        var middleComponent = EnsureComp<ZLevelComponent>(middle);
        middleComponent.ZLevel = 0;
        middleComponent.MasterMap = middle;
        middleComponent.Active = true;

        var lowerComponent = EnsureComp<ZLevelComponent>(lower);
        lowerComponent.ZLevel = -1;
        lowerComponent.MasterMap = middle;
        lowerComponent.Active = true;

        var upperComponent = EnsureComp<ZLevelComponent>(upper);
        upperComponent.ZLevel = 1;
        upperComponent.MasterMap = middle;
        upperComponent.Active = true;

        return true;
    }


    [Test]
    public async Task MoveEntityBetweenDecks()
    {
        var server = Pair.Server;
        await server.WaitIdleAsync();

        var entMan = server.ResolveDependency<IEntityManager>();
        var mapSys = entMan.System<SharedMapSystem>();
        var zSys = entMan.System<ZLevelSystem>();

        EntityUid lower = default;
        EntityUid middle = default;
        EntityUid upper = default;
        EntityUid entity = default;
        MapId mapId = default;

        await server.WaitPost(() =>
        {
            mapSys.CreateMap(out mapId);

            lower = mapSys.CreateGridEntity(mapId);
            middle = mapSys.CreateGridEntity(mapId);
            upper = mapSys.CreateGridEntity(mapId);

            Assert.That(
                zSys.RegisterDeckGroup(lower, middle, upper),
                Is.True);

            entity = entMan.SpawnEntity(
                null,
                new EntityCoordinates(middle, new Vector2(5f, 5f)));

            Assert.That(
                zSys.TryGetCurrentDeck(
                    entity,
                    out var currentGrid,
                    out var currentDeck),
                Is.True);

            Assert.That(currentGrid, Is.EqualTo(middle));
            Assert.That(currentDeck.ZLevel, Is.EqualTo(0));

            Assert.That(zSys.MoveEntityUp(entity), Is.True);

            Assert.That(
                zSys.TryGetCurrentDeck(
                    entity,
                    out currentGrid,
                    out currentDeck),
                Is.True);

            Assert.That(currentGrid, Is.EqualTo(upper));
            Assert.That(currentDeck.ZLevel, Is.EqualTo(1));

            Assert.That(zSys.MoveEntityDown(entity), Is.True);

            Assert.That(
                zSys.TryGetCurrentDeck(
                    entity,
                    out currentGrid,
                    out currentDeck),
                Is.True);

            Assert.That(currentGrid, Is.EqualTo(middle));
            Assert.That(currentDeck.ZLevel, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task CannotMoveBeyondRegisteredDecks()
    {
        var server = Pair.Server;
        await server.WaitIdleAsync();

        var entMan = server.ResolveDependency<IEntityManager>();
        var mapSys = entMan.System<SharedMapSystem>();
        var zSys = entMan.System<ZLevelSystem>();

        EntityUid lower = default;
        EntityUid middle = default;
        EntityUid upper = default;
        EntityUid entity = default;
        MapId mapId = default;

        await server.WaitPost(() =>
        {
            mapSys.CreateMap(out mapId);

            lower = mapSys.CreateGridEntity(mapId);
            middle = mapSys.CreateGridEntity(mapId);
            upper = mapSys.CreateGridEntity(mapId);

            Assert.That(
                zSys.RegisterDeckGroup(lower, middle, upper),
                Is.True);

            entity = entMan.SpawnEntity(
                null,
                new EntityCoordinates(upper, Vector2.Zero));

            Assert.That(zSys.MoveEntityUp(entity), Is.False);

            Assert.That(
                zSys.TryGetCurrentDeck(entity, out var grid, out var deck),
                Is.True);

            Assert.That(grid, Is.EqualTo(upper));
            Assert.That(deck.ZLevel, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task EntityMovementCanBeDisabled()
    {
        var server = Pair.Server;
        await server.WaitIdleAsync();

        var entMan = server.ResolveDependency<IEntityManager>();
        var mapSys = entMan.System<SharedMapSystem>();
        var zSys = entMan.System<ZLevelSystem>();

        EntityUid lower = default;
        EntityUid middle = default;
        EntityUid upper = default;
        EntityUid entity = default;
        MapId mapId = default;

        await server.WaitPost(() =>
        {
            mapSys.CreateMap(out mapId);

            lower = mapSys.CreateGridEntity(mapId);
            middle = mapSys.CreateGridEntity(mapId);
            upper = mapSys.CreateGridEntity(mapId);

            Assert.That(
                zSys.RegisterDeckGroup(lower, middle, upper),
                Is.True);

            entity = entMan.SpawnEntity(
                null,
                new EntityCoordinates(middle, Vector2.Zero));

            var component =
                entMan.AddComponent<ZLevelEntityComponent>(entity);

            component.CanMoveBetweenZLevels = false;

            Assert.That(zSys.MoveEntityUp(entity), Is.False);

            Assert.That(
                zSys.TryGetCurrentDeck(entity, out var grid, out _),
                Is.True);

            Assert.That(grid, Is.EqualTo(middle));
        });
    }

    [Test]
    public async Task UnregisterDeckGroup()
    {
        var server = Pair.Server;
        await server.WaitIdleAsync();

        var entMan = server.ResolveDependency<IEntityManager>();
        var mapSys = entMan.System<SharedMapSystem>();
        var zSys = entMan.System<ZLevelSystem>();

        EntityUid lower = default;
        EntityUid middle = default;
        EntityUid upper = default;
        MapId mapId = default;

        await server.WaitPost(() =>
        {
            mapSys.CreateMap(out mapId);

            lower = mapSys.CreateGridEntity(mapId);
            middle = mapSys.CreateGridEntity(mapId);
            upper = mapSys.CreateGridEntity(mapId);

            Assert.That(
                zSys.RegisterDeckGroup(lower, middle, upper),
                Is.True);

            var removed = zSys.UnregisterDeckGroup(middle);

            Assert.That(removed, Is.EqualTo(3));

            Assert.That(zSys.FindDeck(middle, -1), Is.Null);
            Assert.That(zSys.FindDeck(middle, 0), Is.Null);
            Assert.That(zSys.FindDeck(middle, 1), Is.Null);
        });
    }
}
