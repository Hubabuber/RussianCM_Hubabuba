using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Projectiles;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.CMU14.Weapons;

[TestFixture, NonParallelizable]
public sealed class CMUWallImpactTest : GameTest
{
    [Test]
    public async Task WallMaterialsResolveThroughInheritance()
    {
        await Server.WaitAssertion(() =>
        {
            void Check(string id, string expected)
            {
                var proto = SProtoMan.Index<EntityPrototype>(id);
                var material = (CMUWallImpactComponent) proto.Components["CMUWallImpact"].Component;
                Assert.That(material.Effect.Id, Is.EqualTo("CMUImpact" + expected), id);
                Assert.That(SProtoMan.HasIndex<EntityPrototype>(material.Effect.Id), Is.True, id);
            }

            Check("CMWallMetal", "Metal");
            Check("RCMWallShivaReinforcedFab", "Metal");
            Check("CMWallWood", "Wood");
            Check("AU14BuildWallWood", "Wood");
            Check("WoodenSupportWallBroken", "Wood");
            Check("RUMCReinforcedConcreteWall", "Stone");
            Check("RMCWallStrataRock", "Stone");
            Check("RMCWallStrataIceDirty", "Ice");
            Check("RMCTornadoWindow86", "Glass");
            Check("RUMCClayWallCoal", "Sand");
            Check("CMWallForest", "Leaves");
            Check("WallXenoResin", "Resin");
            Check("RMCWallPrefabOrange2", "Fabric");
        });
    }

    [Test]
    public async Task ClientPlaysWallAnimations()
    {
        await Client.WaitAssertion(() =>
        {
            var anchor = CSpawn(null);
            var position = CEntMan.GetNetCoordinates(new EntityCoordinates(anchor, Vector2.Zero));
            foreach (var material in new[] { "Metal", "Wood", "Stone", "Glass", "Ice", "Sand", "Leaves", "Fabric", "Resin" })
            {
                var id = "CMUImpact" + material;
                CEntMan.EventBus.RaiseEvent(EventSource.Local, new ImpactEffectEvent(id, position) { CMURotation = 64 });
                Assert.That(CEntMan.EntityQuery<MetaDataComponent>().Count(m => m.EntityPrototype?.ID == id),
                    Is.EqualTo(1), id);
            }
        });
    }
}
