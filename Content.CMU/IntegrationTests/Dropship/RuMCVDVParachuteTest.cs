using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.Server.Shuttles.Components;
using Content.Shared._RMC14.CrashLand;
using Content.Shared._RMC14.Dropship;
using Content.Shared._RMC14.Rules;
using Content.Shared.CMU14.ParaDrop;
using Content.Shared.Inventory;
using Content.Shared.ParaDrop;
using Content.Shared.Shuttles.Components;
using Content.Shared.Shuttles.Systems;
using Content.Shared.Storage;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.CMU14.Dropship;

[TestFixture, NonParallelizable]
public sealed class RuMCVDVParachuteTest : GameTest
{
    private const RuMCVDVParachuteUi Key = RuMCVDVParachuteUi.Key;

    private void Send(EntityUid pack, EntityUid actor, Vector2i target, bool jump) =>
        SEntMan.EventBus.RaiseLocalEvent(pack, new RuMCVDVParachuteMessage(target, jump) { Actor = actor, UiKey = Key });

    [TestCase(true)]
    [TestCase(false)]
    public async Task JumpWithoutFlare(bool exitThroughDoor)
    {
        var ship = await Pair.CreateTestMap();
        var ground = await Pair.CreateTestMap();
        var offset = new Vector2i(320, -175);
        var center = new Vector2i(38, 21);
        var target = center + offset;
        EntityUid user = default;
        await Server.WaitAssertion(() =>
        {
            var maps = Server.System<SharedMapSystem>();
            SEntMan.EnsureComponent<RMCPlanetComponent>(ground.MapUid).Offset = offset;
            var floor = new Tile(Server.ResolveDependency<ITileDefinitionManager>()["Plating"].TileId);
            // The centre is blocked. Only one of the two remaining tiles is within ten tiles.
            maps.SetTile(ground.Grid, center, floor);
            maps.SetTile(ground.Grid, center + new Vector2i(9, 0), floor);
            maps.SetTile(ground.Grid, center + new Vector2i(9, 9), floor);
            SSpawnAtPosition("CMWallMetal", maps.GridTileToLocal(ground.Grid, ground.Grid.Comp, center));
        });
        await Pair.RunTicksSync(3);
        await Server.WaitAssertion(() =>
        {
            var maps = Server.System<SharedMapSystem>();
            Assert.That(Server.System<RMCPlanetSystem>().TryPlanetToCoordinates(target, out var point), Is.True, "planet");
            Assert.That(point.Position, Is.EqualTo(new Vector2(38, 21)), "offset");
            var safe = point.Offset(new Vector2(9.5f, 0.5f));
            Assert.That(maps.TryFindGridAt(safe, out var grid, out var gridComp), Is.True, "landing grid");
            var tile = maps.GetTileRef(grid, gridComp!, safe);
            Assert.That(Server.System<SharedCrashLandSystem>().IsLandableTile((grid, gridComp!), tile), Is.True, "landing tile");
            user = SSpawnAtPosition("CMMobHuman", ship.GridCoords);
            var pack = SSpawnAtPosition("RuMCVDVParachute", ship.GridCoords);
            var inventory = Server.System<InventorySystem>();
            Assert.That(inventory.TryEquip(user, pack, "back", true, true), Is.True);
            var ui = Server.System<SharedUserInterfaceSystem>();
            Assert.That(ui.HasUi(pack, Key), Is.True);
            Assert.That(ui.HasUi(pack, StorageComponent.StorageUiKey.Key), Is.True);
            Assert.That(SEntMan.HasComponent<ParaDroppableComponent>(user), Is.True);
            var guidance = SComp<RuMCVDVParachuteComponent>(pack);
            Send(pack, user, target, false);
            Assert.That(guidance.Target, Is.EqualTo(target));
            Send(pack, user, new Vector2i(int.MaxValue, 0), false);
            Assert.That(guidance.Target, Is.EqualTo(target));
            SEntMan.EnsureComponent<DropshipComponent>(ship.Grid);
            SEntMan.RemoveComponent<ShuttleComponent>(ship.Grid);
            var ftl = SEntMan.EnsureComponent<FTLComponent>(ship.Grid);
            ftl.State = FTLState.Travelling;
            Send(pack, user, target, true);
            Assert.That(SEntMan.HasComponent<SkyFallingComponent>(user), Is.False);
            SEntMan.EnsureComponent<DropshipInFlyByComponent>(ship.Grid);
            ftl.State = FTLState.Starting;
            Send(pack, user, target, true);
            Assert.That(SEntMan.HasComponent<SkyFallingComponent>(user), Is.False);
            ftl.State = FTLState.Travelling;
            if (exitThroughDoor)
            {
                var exit = new AttemptCrashLandEvent(user);
                SEntMan.EventBus.RaiseLocalEvent(ship.Grid.Owner, ref exit);
                Assert.That(exit.Cancelled, Is.True);
            }
            else
                Send(pack, user, target, true);

            Assert.That(SEntMan.HasComponent<SkyFallingComponent>(user), Is.True, "jump started");
            var landing = SComp<SkyFallingComponent>(user).TargetCoordinates!.Value;
            Assert.That(Server.System<SharedTransformSystem>().ToMapCoordinates(landing), Is.EqualTo(safe));
            Send(pack, user, offset, true);
            Assert.That(SComp<SkyFallingComponent>(user).TargetCoordinates, Is.EqualTo(landing));
            SEntMan.RemoveComponent<FTLComponent>(ship.Grid);
        });
        await Pair.RunSeconds(6f);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SComp<TransformComponent>(user).MapID, Is.EqualTo(ground.MapId));
            Assert.That(SEntMan.HasComponent<ParaDroppingComponent>(user), Is.False);
        });
    }

    [Test]
    public async Task WornPackOpensAndReplicatesCoordinates()
    {
        var ship = await Pair.CreateTestMap();
        NetEntity netPack = default;
        var target = new Vector2i(-322, 267);
        await Server.WaitAssertion(() =>
        {
            var user = SSpawnAtPosition("CMMobHuman", ship.GridCoords);
            Server.PlayerMan.SetAttachedEntity(ServerSession!, user);
            var pack = SSpawnAtPosition("RuMCVDVParachute", ship.GridCoords);
            netPack = SEntMan.GetNetEntity(pack);
            Assert.That(Server.System<InventorySystem>().TryEquip(user, pack, "back", true, true), Is.True);
            Assert.That(Server.System<SharedUserInterfaceSystem>().TryOpenUi(pack, Key, user), Is.True);
            Send(pack, user, target, false);
        });
        await Pair.RunUntilSynced();
        await Client.WaitAssertion(() =>
        {
            var pack = CEntMan.GetEntity(netPack);
            Assert.That(CComp<RuMCVDVParachuteComponent>(pack).Target, Is.EqualTo(target));
            Assert.That(Client.System<SharedUserInterfaceSystem>().IsUiOpen(pack, Key), Is.True);
        });
    }

    [Test]
    public async Task RejectUnwornOrUnreachableDrop()
    {
        var ship = await Pair.CreateTestMap();
        var ground = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            SEntMan.EnsureComponent<RMCPlanetComponent>(ground.MapUid).Offset = Vector2i.Zero;
            var user = SSpawnAtPosition("CMMobHuman", ship.GridCoords);
            var other = SSpawnAtPosition("CMMobHuman", ship.GridCoords);
            var pack = SSpawnAtPosition("RuMCVDVParachute", ship.GridCoords);
            var guidance = SComp<RuMCVDVParachuteComponent>(pack);
            Send(pack, user, Vector2i.One, false);
            Assert.That(guidance.Target, Is.Null);
            Assert.That(Server.System<InventorySystem>().TryEquip(user, pack, "back", true, true), Is.True);
            Send(pack, other, Vector2i.One, false);
            Assert.That(guidance.Target, Is.Null);
            SEntMan.EnsureComponent<DropshipComponent>(ship.Grid);
            SEntMan.EnsureComponent<DropshipInFlyByComponent>(ship.Grid);
            SEntMan.EnsureComponent<FTLComponent>(ship.Grid).State = FTLState.Travelling;
            Send(pack, user, new Vector2i(9999, -9999), true);
            Assert.That(SEntMan.HasComponent<SkyFallingComponent>(user), Is.False);
            Assert.That(SComp<TransformComponent>(user).GridUid, Is.EqualTo(ship.Grid.Owner));
            SEntMan.RemoveComponent<FTLComponent>(ship.Grid);
        });
    }
}
