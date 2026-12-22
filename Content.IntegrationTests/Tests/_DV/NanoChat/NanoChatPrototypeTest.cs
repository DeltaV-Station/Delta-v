#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server._DV.CartridgeLoader.Cartridges;
using Content.Shared._DV.NanoChat;
using Content.Shared.CartridgeLoader;
using Content.Shared.PDA;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._DV.NanoChat;

/// <summary>
/// Makes sure every PDA that spawns with an ID card, and every borg and AI, comes with NanoChat and a numbered card.
/// </summary>
[TestFixture]
[TestOf(typeof(NanoChatCartridgeSystem))]
public sealed class NanoChatPrototypeTest : GameTest
{
    public override PoolSettings PoolSettings => PsDisconnected;

    [Test]
    public async Task AllDevicesHaveNanoChat()
    {
        var map = await Pair.CreateTestMap();
        var factory = SEntMan.ComponentFactory;
        var pdaName = factory.GetComponentName<PdaComponent>();
        var loaderName = factory.GetComponentName<CartridgeLoaderComponent>();
        var cardName = factory.GetComponentName<NanoChatCardComponent>();

        // PDAs and silicons that act as their own NanoChat card both need the program to use it
        var protos = SProtoMan.EnumeratePrototypes<EntityPrototype>()
            .Where(p => !p.Abstract
                && p.Components.ContainsKey(loaderName)
                && (p.Components.ContainsKey(pdaName) || p.Components.ContainsKey(cardName)))
            .Select(p => p.ID)
            .ToList();

        Assert.That(protos, Is.Not.Empty, "Found no PDAs to check");

        var spawned = new Dictionary<string, EntityUid>();
        await Server.WaitPost(() =>
        {
            foreach (var id in protos)
            {
                spawned[id] = SSpawnAtPosition(id, map.GridCoords);
            }
        });

        await Server.WaitRunTicks(5);

        await Server.WaitAssertion(() =>
        {
            var loadersWithNanoChat = new HashSet<EntityUid>();
            var programs = SEntMan.EntityQueryEnumerator<NanoChatCartridgeComponent, CartridgeComponent>();
            while (programs.MoveNext(out _, out _, out var cartridge))
            {
                if (cartridge.LoaderUid is { } loader)
                    loadersWithNanoChat.Add(loader);
            }

            Assert.Multiple(() =>
            {
                foreach (var (id, uid) in spawned)
                {
                    // Borgs and the AI are their own card
                    if (STryComp<NanoChatCardComponent>(uid, out var selfCard))
                    {
                        Assert.That(loadersWithNanoChat, Does.Contain(uid), $"{id} spawned without the NanoChat program");
                        Assert.That(selfCard.Number, Is.Not.Null, $"{id} never got a NanoChat number");
                        continue;
                    }

                    // NanoChat needs a card, so PDAs that spawn empty like the security borg's tool PDA can skip it
                    var pda = SComp<PdaComponent>(uid);
                    if (pda.IdCard == null)
                        continue;

                    Assert.That(loadersWithNanoChat, Does.Contain(uid), $"{id} spawned without the NanoChat program");
                    Assert.That(pda.ContainedId, Is.Not.Null, $"{id} spawned without its ID card {pda.IdCard}");
                    Assert.That(STryComp<NanoChatCardComponent>(pda.ContainedId, out var card),
                        $"{id} spawned with ID card {pda.IdCard}, which has no NanoChatCard");
                    Assert.That(card?.Number, Is.Not.Null, $"The ID card in {id} never got a NanoChat number");
                }
            });
        });
    }
}
