using Content.IntegrationTests.Fixtures;
using Content.Server.Cargo.Systems;
using Content.Server._DV.Shipyard;
using Content.Server.Shuttles.Components;
using Content.Shared._DV.Shipyard.Prototypes;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._DV;

[TestFixture]
[TestOf(typeof(ShipyardSystem))]
public sealed class ShipyardTest : GameTest
{
    public override PoolSettings PoolSettings => PsDisconnected;

    [Test]
    public async Task AllShuttlesValid()
    {
        var shipyard = SEntMan.System<ShipyardSystem>();
        var pricing = SEntMan.System<PricingSystem>();

        await Server.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                foreach (var vessel in SProtoMan.EnumeratePrototypes<VesselPrototype>())
                {
                    if (!shipyard.TryCreateShuttle(vessel.Path, out var shuttle))
                    {
                        Assert.Fail($"Failed to spawn shuttle {vessel.ID}!");
                        continue;
                    }

                    var grid = shuttle.Value.Owner;
                    // TryCreateShuttle creates a dedicated map for each one
                    var map = SEntMan.GetComponent<TransformComponent>(grid).MapUid;
                    try
                    {
                        Assert.That(HasChild<ShuttleConsoleComponent>(grid), Is.True, $"Shuttle {vessel.ID} had no shuttle console!");
                        Assert.That(HasChild<DockingComponent>(grid), Is.True, $"Shuttle {vessel.ID} had no shuttle dock!");

                        if (vessel.Price != 0)
                        {
                            var value = pricing.AppraiseGrid(grid);
                            Assert.That(value, Is.AtMost(vessel.Price), $"Found arbitrage on shuttle {vessel.ID}! Price is {vessel.Price} but value is {value}!");
                        }
                    }
                    finally
                    {
                        SEntMan.DeleteEntity(map);
                    }
                }
            });
        });
    }

    private bool HasChild<T>(EntityUid shuttle) where T : Component
    {
        var query = SEntMan.EntityQueryEnumerator<T, TransformComponent>();
        while (query.MoveNext(out _, out var xform))
        {
            if (xform.ParentUid == shuttle)
                return true;
        }

        return false;
    }
}
