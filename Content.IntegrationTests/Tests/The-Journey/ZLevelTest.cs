
using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.Server.ZLevels;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests.Persistence14;

[TestFixture]
public sealed class ZLevelTest : GameTest
{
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

    [Test]
    public async Task LoadThreeDecksOnSeparateMaps()
    {
        var server = Pair.Server;
        await server.WaitIdleAsync();

        var entMan = server.ResolveDependency<IEntityManager>();
        var mapSys = entMan.System<SharedMapSystem>();
        var mapLoader = entMan.System<MapLoaderSystem>();
        var zSys = entMan.System<ZLevelSystem>();

        var dartPath = new ResPath("/Maps/Shuttles/dart.yml");

        EntityUid lower = default;
        EntityUid middle = default;
        EntityUid upper = default;
        EntityUid entity = default;

        await server.WaitPost(() =>
        {
            EntityUid LoadDeck()
            {
                mapSys.CreateMap(out var mapId);
                Assert.That(mapLoader.TryLoadGrid(mapId, dartPath, out var grid), Is.True);
                Assert.That(grid, Is.Not.Null);
                return grid!.Value.Owner;
            }

            lower = LoadDeck();
            middle = LoadDeck();
            upper = LoadDeck();

            Assert.That(zSys.RegisterDeckGroup(lower, middle, upper), Is.True);

            entity = entMan.SpawnEntity(null, new EntityCoordinates(middle, Vector2.Zero));
            Assert.That(zSys.MoveEntityUp(entity), Is.True);
            Assert.That(zSys.TryGetCurrentDeck(entity, out var upGrid, out var upDeck), Is.True);
            Assert.That(upGrid, Is.EqualTo(upper));
            Assert.That(upDeck.ZLevel, Is.EqualTo(1));

            Assert.That(zSys.MoveEntityToLevel(entity, -1), Is.True);
            Assert.That(zSys.TryGetCurrentDeck(entity, out var downGrid, out var downDeck), Is.True);
            Assert.That(downGrid, Is.EqualTo(lower));
            Assert.That(downDeck.ZLevel, Is.EqualTo(-1));
        });
    }

    [Test]
    public async Task FollowerDecksFollowMasterGridMovement()
    {
        var server = Pair.Server;
        await server.WaitIdleAsync();

        var entMan = server.ResolveDependency<IEntityManager>();
        var mapSys = entMan.System<SharedMapSystem>();
        var mapLoader = entMan.System<MapLoaderSystem>();
        var xformSys = entMan.System<SharedTransformSystem>();
        var physicsSys = entMan.System<Robust.Shared.Physics.Systems.SharedPhysicsSystem>();
        var zSys = entMan.System<ZLevelSystem>();

        var dartPath = new ResPath("/Maps/Shuttles/dart.yml");

        EntityUid lower = default;
        EntityUid middle = default;
        EntityUid upper = default;

        await server.WaitPost(() =>
        {
            EntityUid LoadDeck()
            {
                mapSys.CreateMap(out var mapId);
                Assert.That(mapLoader.TryLoadGrid(mapId, dartPath, out var grid), Is.True);
                Assert.That(grid, Is.Not.Null);
                return grid!.Value.Owner;
            }

            lower = LoadDeck();
            middle = LoadDeck();
            upper = LoadDeck();

            var initialPos = new Vector2(200f, 200f);
            var initialRot = Angle.FromDegrees(30);
            xformSys.SetWorldPositionRotation(middle, initialPos, initialRot);

            Assert.That(zSys.RegisterDeckGroup(lower, middle, upper), Is.True);

            var (lowerPos, lowerRot) = xformSys.GetWorldPositionRotation(lower);
            var (upperPos, upperRot) = xformSys.GetWorldPositionRotation(upper);
            Assert.That(lowerPos, Is.EqualTo(initialPos));
            Assert.That(lowerRot, Is.EqualTo(initialRot));
            Assert.That(upperPos, Is.EqualTo(initialPos));
            Assert.That(upperRot, Is.EqualTo(initialRot));

            var movedPos = new Vector2(350f, -125f);
            var movedRot = Angle.FromDegrees(135);
            xformSys.SetWorldPositionRotation(middle, movedPos, movedRot);

            (lowerPos, lowerRot) = xformSys.GetWorldPositionRotation(lower);
            (upperPos, upperRot) = xformSys.GetWorldPositionRotation(upper);
            Assert.That(lowerPos, Is.EqualTo(movedPos));
            Assert.That(lowerRot, Is.EqualTo(movedRot));
            Assert.That(upperPos, Is.EqualTo(movedPos));
            Assert.That(upperRot, Is.EqualTo(movedRot));

            var targetVel = new Vector2(10f, -5f);
            var targetAngVel = 0.75f;
            physicsSys.SetLinearVelocity(middle, targetVel);
            physicsSys.SetAngularVelocity(middle, targetAngVel);
        });

        await server.WaitRunTicks(2);

        await server.WaitPost(() =>
        {
            var lowerPhys = entMan.GetComponent<Robust.Shared.Physics.Components.PhysicsComponent>(lower);
            var upperPhys = entMan.GetComponent<Robust.Shared.Physics.Components.PhysicsComponent>(upper);

            Assert.That(lowerPhys.LinearVelocity, Is.EqualTo(new Vector2(10f, -5f)));
            Assert.That(lowerPhys.AngularVelocity, Is.EqualTo(0.75f));
            Assert.That(upperPhys.LinearVelocity, Is.EqualTo(new Vector2(10f, -5f)));
            Assert.That(upperPhys.AngularVelocity, Is.EqualTo(0.75f));
        });
    }

    [Test]
    public async Task LaddersRespectAllowedDirections()
    {
        var server = Pair.Server;
        await server.WaitIdleAsync();

        var entMan = server.ResolveDependency<IEntityManager>();
        var mapSys = entMan.System<SharedMapSystem>();
        var mapLoader = entMan.System<MapLoaderSystem>();
        var zSys = entMan.System<ZLevelSystem>();
        var ladderSys = entMan.System<ZLevelLadderSystem>();

        var dartPath = new ResPath("/Maps/Shuttles/dart.yml");

        await server.WaitPost(() =>
        {
            EntityUid LoadDeck()
            {
                mapSys.CreateMap(out var mapId);
                Assert.That(mapLoader.TryLoadGrid(mapId, dartPath, out var grid), Is.True);
                return grid!.Value.Owner;
            }

            var lower = LoadDeck();
            var middle = LoadDeck();
            var upper = LoadDeck();

            Assert.That(zSys.RegisterDeckGroup(lower, middle, upper), Is.True);

            var user = entMan.SpawnEntity(null, new EntityCoordinates(middle, Vector2.Zero));
            var ladderUp = entMan.SpawnEntity("ZLevelLadderUp", new EntityCoordinates(middle, Vector2.Zero));
            var ladderDown = entMan.SpawnEntity("ZLevelLadderDown", new EntityCoordinates(upper, Vector2.Zero));
            var ladderBoth = entMan.SpawnEntity("ZLevelLadderBoth", new EntityCoordinates(middle, Vector2.Zero));

            // Up-only ladder: cannot go down, can go up to upper deck.
            Assert.That(ladderSys.TryClimb(ladderUp, user, -1), Is.False);
            Assert.That(ladderSys.TryClimb(ladderUp, user, 1), Is.True);
            Assert.That(zSys.TryGetCurrentDeck(user, out var curGrid, out _), Is.True);
            Assert.That(curGrid, Is.EqualTo(upper));

            // Down-only ladder: cannot go up, can go down to middle deck.
            Assert.That(ladderSys.TryClimb(ladderDown, user, 1), Is.False);
            Assert.That(ladderSys.TryClimb(ladderDown, user, -1), Is.True);
            Assert.That(zSys.TryGetCurrentDeck(user, out curGrid, out _), Is.True);
            Assert.That(curGrid, Is.EqualTo(middle));

            // Both-ways ladder: can go down to lower and back up to middle.
            Assert.That(ladderSys.TryClimb(ladderBoth, user, -1), Is.True);
            Assert.That(zSys.TryGetCurrentDeck(user, out curGrid, out _), Is.True);
            Assert.That(curGrid, Is.EqualTo(lower));

            Assert.That(ladderSys.TryClimb(ladderBoth, user, 1), Is.True);
            Assert.That(zSys.TryGetCurrentDeck(user, out curGrid, out _), Is.True);
            Assert.That(curGrid, Is.EqualTo(middle));
        });
    }

    [Test]
    public async Task LaddersUpRequireMatchingLadderOrOpenFloor()
    {
        var server = Pair.Server;
        await server.WaitIdleAsync();

        var entMan = server.ResolveDependency<IEntityManager>();
        var mapSys = entMan.System<SharedMapSystem>();
        var zSys = entMan.System<ZLevelSystem>();
        var ladderSys = entMan.System<ZLevelLadderSystem>();

        EntityUid lower = default;
        EntityUid middle = default;
        EntityUid upper = default;

        await server.WaitPost(() =>
        {
            mapSys.CreateMap(out var mapId);
            lower = mapSys.CreateGridEntity(mapId);
            middle = mapSys.CreateGridEntity(mapId);
            upper = mapSys.CreateGridEntity(mapId);

            // Set solid floor tiles on middle and upper at (0, 0), leaving (1, 0) empty (open floor).
            mapSys.SetTile(middle, new Vector2i(0, 0), new Tile(1));
            mapSys.SetTile(upper, new Vector2i(0, 0), new Tile(1));

            Assert.That(zSys.RegisterDeckGroup(lower, middle, upper), Is.True);

            var user = entMan.SpawnEntity(null, new EntityCoordinates(middle, new Vector2(0.5f, 0.5f)));
            var blockedLadderUp = entMan.SpawnEntity("ZLevelLadderUp", new EntityCoordinates(middle, new Vector2(0.5f, 0.5f)));

            // Solid floor above with no matching ladder: blocked.
            Assert.That(ladderSys.TryClimb(blockedLadderUp, user, 1), Is.False);

            // Non-matching ladder above (up-only cannot be climbed down into from below): still blocked.
            var nonMatchingUpper = entMan.SpawnEntity("ZLevelLadderUp", new EntityCoordinates(upper, new Vector2(0.5f, 0.5f)));
            Assert.That(ladderSys.TryClimb(blockedLadderUp, user, 1), Is.False);
            entMan.DeleteEntity(nonMatchingUpper);

            // Matching ladder above (down): allowed.
            entMan.SpawnEntity("ZLevelLadderDown", new EntityCoordinates(upper, new Vector2(0.5f, 0.5f)));
            Assert.That(ladderSys.TryClimb(blockedLadderUp, user, 1), Is.True);
            Assert.That(zSys.TryGetCurrentDeck(user, out var curGrid, out _), Is.True);
            Assert.That(curGrid, Is.EqualTo(upper));

            // Open floor above at (1, 0) with no ladder on upper: allowed.
            var openFloorLadderUp = entMan.SpawnEntity("ZLevelLadderUp", new EntityCoordinates(middle, new Vector2(1.5f, 0.5f)));
            entMan.System<SharedTransformSystem>().SetCoordinates(user, new EntityCoordinates(middle, new Vector2(1.5f, 0.5f)));
            Assert.That(ladderSys.TryClimb(openFloorLadderUp, user, 1), Is.True);
            Assert.That(zSys.TryGetCurrentDeck(user, out curGrid, out _), Is.True);
            Assert.That(curGrid, Is.EqualTo(upper));
        });
    }

    [Test]
    public async Task CrossFloorAtmosphereFlowsThroughLaddersAndMissingTiles()
    {
        var server = Pair.Server;
        await server.WaitIdleAsync();

        var entMan = server.ResolveDependency<IEntityManager>();
        var mapSys = entMan.System<SharedMapSystem>();
        var atmosSys = entMan.System<Content.Server.Atmos.EntitySystems.AtmosphereSystem>();
        var zSys = entMan.System<ZLevelSystem>();
        var zAtmosSys = entMan.System<ZLevelAtmosphereSystem>();

        EntityUid lower = default;
        EntityUid middle = default;
        EntityUid upper = default;

        await server.WaitPost(() =>
        {
            mapSys.CreateMap(out var mapId);
            lower = mapSys.CreateGridEntity(mapId);
            middle = mapSys.CreateGridEntity(mapId);
            upper = mapSys.CreateGridEntity(mapId);

            entMan.EnsureComponent<Content.Shared.Atmos.Components.GridAtmosphereComponent>(middle);
            entMan.EnsureComponent<Content.Shared.Atmos.Components.GridAtmosphereComponent>(upper);

            // Solid floors on middle at (0,0), (1,0), (2,0).
            // On upper: solid floor at (0,0) and (2,0), missing tile at (1,0).
            mapSys.SetTile(middle, new Vector2i(0, 0), new Tile(1));
            mapSys.SetTile(middle, new Vector2i(1, 0), new Tile(1));
            mapSys.SetTile(middle, new Vector2i(2, 0), new Tile(1));
            mapSys.SetTile(upper, new Vector2i(0, 0), new Tile(1));
            mapSys.SetTile(upper, new Vector2i(2, 0), new Tile(1));

            Assert.That(zSys.RegisterDeckGroup(lower, middle, upper), Is.True);

            // Connect (0,0) with a ladder on upper.
            entMan.SpawnEntity("ZLevelLadderDown", new EntityCoordinates(upper, new Vector2(0.5f, 0.5f)));

            // Add oxygen to middle at (0,0), (1,0), and (2,0).
            var middleLadderMix = atmosSys.GetTileMixture(middle, null, new Vector2i(0, 0), excite: true);
            var middleOpenMix = atmosSys.GetTileMixture(middle, null, new Vector2i(1, 0), excite: true);
            var middleSealedMix = atmosSys.GetTileMixture(middle, null, new Vector2i(2, 0), excite: true);
            var upperLadderMix = atmosSys.GetTileMixture(upper, null, new Vector2i(0, 0), excite: true);
            var upperSealedMix = atmosSys.GetTileMixture(upper, null, new Vector2i(2, 0), excite: true);

            Assert.That(middleLadderMix, Is.Not.Null);
            Assert.That(middleOpenMix, Is.Not.Null);
            Assert.That(middleSealedMix, Is.Not.Null);
            Assert.That(upperLadderMix, Is.Not.Null);
            Assert.That(upperSealedMix, Is.Not.Null);

            middleLadderMix!.AdjustMoles(Content.Shared.Atmos.Gas.Oxygen, 40f);
            middleOpenMix!.AdjustMoles(Content.Shared.Atmos.Gas.Oxygen, 40f);
            middleSealedMix!.AdjustMoles(Content.Shared.Atmos.Gas.Oxygen, 40f);

            zAtmosSys.ProcessVerticalFlow();

            // 1. Ladder tile (0,0) transfers gas from middle to upper.
            Assert.That(upperLadderMix!.GetMoles(Content.Shared.Atmos.Gas.Oxygen), Is.GreaterThan(0f));
            Assert.That(middleLadderMix.GetMoles(Content.Shared.Atmos.Gas.Oxygen), Is.LessThan(40f));

            // 2. Missing tile (1,0) on upper mixes with middle's floor instead of venting to space.
            var upperOpenMix = atmosSys.GetTileMixture(upper, null, new Vector2i(1, 0), excite: false);
            Assert.That(upperOpenMix, Is.Not.Null);
            Assert.That(upperOpenMix!.Immutable, Is.False);
            Assert.That(upperOpenMix.GetMoles(Content.Shared.Atmos.Gas.Oxygen), Is.GreaterThan(0f));
            Assert.That(middleOpenMix.GetMoles(Content.Shared.Atmos.Gas.Oxygen), Is.LessThan(40f));

            // 3. Solid floor without ladder or missing tile (2,0) does not exchange gas.
            Assert.That(upperSealedMix!.GetMoles(Content.Shared.Atmos.Gas.Oxygen), Is.EqualTo(0f));
            Assert.That(middleSealedMix.GetMoles(Content.Shared.Atmos.Gas.Oxygen), Is.EqualTo(40f));

            // 4. Removing a floor tile on middle (when upper and lower have floors) mixes middle with lower instead of venting to space.
            var lowerAtmos = entMan.EnsureComponent<Content.Shared.Atmos.Components.GridAtmosphereComponent>(lower);
            mapSys.SetTile(lower, new Vector2i(2, 0), new Tile(1));
            mapSys.SetTile(middle, new Vector2i(2, 0), Tile.Empty);
        });

        await server.WaitRunTicks(10);

        await server.WaitPost(() =>
        {
            var middleMix = atmosSys.GetTileMixture(middle, null, new Vector2i(2, 0), excite: false);
            var lowerMix = atmosSys.GetTileMixture(lower, null, new Vector2i(2, 0), excite: false);

            Assert.That(middleMix, Is.Not.Null);
            Assert.That(middleMix!.Immutable, Is.False);
            Assert.That(lowerMix, Is.Not.Null);

            zAtmosSys.ProcessVerticalFlow();

            Assert.That(lowerMix!.GetMoles(Content.Shared.Atmos.Gas.Oxygen), Is.GreaterThan(0f));
            Assert.That(middleMix.GetMoles(Content.Shared.Atmos.Gas.Oxygen) + lowerMix.GetMoles(Content.Shared.Atmos.Gas.Oxygen),
                Is.EqualTo(40f).Within(0.01f));
        });
    }

    [Test]
    public async Task PlayerFallsThroughMissingTileAndTakesDamage()
    {
        var server = Pair.Server;
        await server.WaitIdleAsync();

        var entMan = server.ResolveDependency<IEntityManager>();
        var mapSys = entMan.System<SharedMapSystem>();
        var xformSys = entMan.System<SharedTransformSystem>();
        var zSys = entMan.System<ZLevelSystem>();

        EntityUid lower = default;
        EntityUid middle = default;
        EntityUid upper = default;

        await server.WaitPost(() =>
        {
            mapSys.CreateMap(out var mapId);
            lower = mapSys.CreateGridEntity(mapId);
            middle = mapSys.CreateGridEntity(mapId);
            upper = mapSys.CreateGridEntity(mapId);

            // Solid floor at (0,0) on upper and middle; missing tile at (1,0) on upper, solid floor at (1,0) on middle.
            mapSys.SetTile(upper, new Vector2i(0, 0), new Tile(1));
            mapSys.SetTile(middle, new Vector2i(0, 0), new Tile(1));
            mapSys.SetTile(middle, new Vector2i(1, 0), new Tile(1));

            Assert.That(zSys.RegisterDeckGroup(lower, middle, upper), Is.True);

            var damageSys = entMan.System<Content.Shared.Damage.Systems.DamageableSystem>();
            var player = entMan.SpawnEntity("MobHuman", new EntityCoordinates(upper, new Vector2(0.5f, 0.5f)));
            Assert.That(damageSys.GetTotalDamage(player).Float(), Is.EqualTo(0f));

            // Move player onto the missing floor tile at (1,0) on upper.
            xformSys.SetCoordinates(player, new EntityCoordinates(upper, new Vector2(1.5f, 0.5f)));

            Assert.That(zSys.TryGetCurrentDeck(player, out var currentGrid, out var currentDeck), Is.True);
            Assert.That(currentGrid, Is.EqualTo(middle));
            Assert.That(currentDeck.ZLevel, Is.EqualTo(0));
            Assert.That(damageSys.GetTotalDamage(player).Float(), Is.EqualTo(20f));
        });
    }
}
