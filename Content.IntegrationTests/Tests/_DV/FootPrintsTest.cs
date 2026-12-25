using Content.IntegrationTests.Fixtures;
using Content.Server._DV.Footprints.Components;

namespace Content.IntegrationTests.Tests._DV;

public sealed class FootPrintsTest : GameTest
{
    public override PoolSettings PoolSettings => PsDisconnected;

    [Test]
    public async Task ValidatePrototypes()
    {
        var protos = Pair.GetPrototypesWithComponent<FootPrintsComponent>();
        await Server.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                foreach (var (proto, comp) in protos)
                {
                    Assert.That(comp.StepSize, Is.Positive, $"{proto.ID} holds invalid value for FootPrints stepSize.");
                    Assert.That(comp.DragSize, Is.Positive, $"{proto.ID} holds invalid value for FootPrints dragSize.");
                }
            });
        });
    }
}
