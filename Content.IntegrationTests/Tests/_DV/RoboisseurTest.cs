using Content.Server.Roboisseur.Roboisseur;
using Content.Shared.Item;
using Robust.Shared.Prototypes;
using System.Collections.Generic;
using Content.IntegrationTests.Fixtures;

namespace Content.IntegrationTests.Tests._DV;

[TestFixture]
[TestOf(typeof(RoboisseurSystem))]
public sealed class RoboisseurTest : GameTest
{
    public override PoolSettings PoolSettings => PsDisconnected;

    [Test]
    public async Task AllRoboisseurRewardsAreItems()
    {
        // TODO: spawn the actual prototype and get the component from it
        var comp = new RoboisseurComponent();

        await Server.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                Check(comp.Tier2Protos);
                Check(comp.Tier3Protos);
                Check(comp.RobossuierRewards);
            });
        });
    }

    private void Check(List<EntProtoId> protos)
    {
        foreach (var id in protos)
        {
            var proto = SProtoMan.Index(id);
            var isItem = proto.TryGetComponent<ItemComponent>(out _, SEntMan.ComponentFactory);
            Assert.That(isItem, $"Roboisseur can request non-item {id}");
        }
    }
}
