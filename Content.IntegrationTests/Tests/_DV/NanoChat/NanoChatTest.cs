#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server._DV.CartridgeLoader.Cartridges;
using Content.Server.CartridgeLoader.Cartridges;
using Content.Server.Radio.EntitySystems;
using Content.Shared._DV.CartridgeLoader.Cartridges;
using Content.Shared._DV.NanoChat;
using Content.Shared.Access.Systems;
using Content.Shared.CartridgeLoader;
using Content.Shared.CCVar;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.PDA;
using Content.Shared.Power.EntitySystems;
using Content.Shared.Silicons.StationAi;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._DV.NanoChat;

/// <summary>
/// Drives NanoChat through the same PDA UI messages the client sends, to make sure messages, contacts,
/// notifications and the systems that read NanoChat cards are working.
/// </summary>
[TestFixture]
[TestOf(typeof(NanoChatCartridgeSystem))]
[TestOf(typeof(SharedNanoChatSystem))]
public sealed class NanoChatTest : GameTest
{
    public override PoolSettings PoolSettings => PsDisconnected;

    private const string MobProto = "InteractionTestMob";
    private const string PdaProto = "PassengerPDA";
    private const string ProbePda = "DetectivePDA";
    private const string IdCard = "PassengerIDCard";
    private const string AgentIdCard = "AgentIDCard";
    private const string TelecomServer = "TelecomServerFilledCommon";
    private const string Channel = "Common";

    [SidedDependency(Side.Server)] private readonly IConfigurationManager _cfg = null!;
    [SidedDependency(Side.Server)] private readonly SharedNanoChatSystem _nanoChat = null!;
    [SidedDependency(Side.Server)] private readonly SharedUserInterfaceSystem _ui = null!;
    [SidedDependency(Side.Server)] private readonly SharedHandsSystem _hands = null!;
    [SidedDependency(Side.Server)] private readonly SharedIdCardSystem _idCard = null!;
    [SidedDependency(Side.Server)] private readonly ItemSlotsSystem _itemSlots = null!;
    [SidedDependency(Side.Server)] private readonly SharedPowerReceiverSystem _power = null!;
    [SidedDependency(Side.Server)] private readonly SharedInteractionSystem _interaction = null!;
    [SidedDependency(Side.Server)] private readonly RadioSystem _radio = null!;

    /// <summary>
    /// Someone holding a PDA with its UI open.
    /// </summary>
    private sealed record User(EntityUid Mob, EntityUid Pda, EntityUid Card, EntityUid Program);

    [Test]
    public async Task CardsGetUniqueNumbers()
    {
        var map = await Pair.CreateTestMap();

        await Server.WaitAssertion(() =>
        {
            var numbers = new List<uint?>();
            for (var i = 0; i < 50; i++)
            {
                numbers.Add(SComp<NanoChatCardComponent>(SSpawnAtPosition(IdCard, map.GridCoords)).Number);
            }

            Assert.Multiple(() =>
            {
                Assert.That(numbers, Has.None.Null, "An ID card spawned without a NanoChat number");
                Assert.That(numbers, Is.Unique, "Two ID cards got the same NanoChat number");
                Assert.That(numbers.OfType<uint>(), Has.All.InRange(0u, 9999u), "A NanoChat number doesn't fit in four digits");
            });
        });
    }

    [Test]
    public async Task ProgramFollowsTheInsertedCard()
    {
        var map = await Pair.CreateTestMap();
        User alice = default!;
        await Server.WaitPost(() => alice = SpawnUser(map.GridCoords, "Alice", "Chef"));
        await Server.WaitRunTicks(2);

        EntityUid newCard = default;
        await Server.WaitAssertion(() =>
        {
            Assert.That(SComp<NanoChatCardComponent>(alice.Card).PdaUid, Is.EqualTo(alice.Pda));
            Assert.That(SComp<NanoChatCartridgeComponent>(alice.Program).Card, Is.EqualTo(alice.Card));

            Assert.That(_itemSlots.TryEject(alice.Pda, PdaComponent.PdaIdSlotId, null, out _));
            Assert.That(SComp<NanoChatCardComponent>(alice.Card).PdaUid, Is.Null, "Ejected card still points to the PDA");
        });
        await Server.WaitRunTicks(2);

        await Server.WaitAssertion(() =>
        {
            Assert.That(SComp<NanoChatCartridgeComponent>(alice.Program).Card, Is.Null, "Program kept the ejected card");

            newCard = SSpawnAtPosition(IdCard, map.GridCoords);
            Assert.That(_itemSlots.TryInsert(alice.Pda, PdaComponent.PdaIdSlotId, newCard, null));
        });
        await Server.WaitRunTicks(2);

        await Server.WaitAssertion(() =>
        {
            Assert.That(SComp<NanoChatCartridgeComponent>(alice.Program).Card, Is.EqualTo(newCard));
            Assert.That(SComp<NanoChatCardComponent>(newCard).PdaUid, Is.EqualTo(alice.Pda));
        });
    }

    [Test]
    public async Task MessagesGetDelivered()
    {
        var (alice, bob) = await SpawnTwoUsers();

        await Server.WaitAssertion(() =>
        {
            var aliceNumber = Number(alice);
            var bobNumber = Number(bob);

            // No NewChat first, sending has to add the contact by itself
            Send(alice, NanoChatUiMessageType.SendMessage, bobNumber, "  hello bob  ");

            var aliceCard = SComp<NanoChatCardComponent>(alice.Card);
            var bobCard = SComp<NanoChatCardComponent>(bob.Card);
            Assert.Multiple(() =>
            {
                Assert.That(aliceCard.Recipients, Does.ContainKey(bobNumber));
                Assert.That(aliceCard.Recipients[bobNumber].Name, Is.EqualTo("Bob"));
                Assert.That(aliceCard.Recipients[bobNumber].JobTitle, Is.EqualTo("Botanist"));
                Assert.That(aliceCard.Messages[bobNumber], Has.Count.EqualTo(1));
                Assert.That(aliceCard.Messages[bobNumber][0].Content, Is.EqualTo("hello bob"));
                Assert.That(aliceCard.Messages[bobNumber][0].SenderId, Is.EqualTo(aliceNumber));
                Assert.That(aliceCard.Messages[bobNumber][0].DeliveryFailed, Is.False);

                Assert.That(bobCard.Recipients, Does.ContainKey(aliceNumber), "Recipient didn't get the sender as a contact");
                Assert.That(bobCard.Recipients[aliceNumber].Name, Is.EqualTo("Alice"));
                Assert.That(bobCard.Recipients[aliceNumber].JobTitle, Is.EqualTo("Chef"));
                Assert.That(bobCard.Recipients[aliceNumber].HasUnread, Is.True);
                Assert.That(bobCard.Messages[aliceNumber], Has.Count.EqualTo(1));
                Assert.That(bobCard.Messages[aliceNumber][0].Content, Is.EqualTo("hello bob"));
                Assert.That(bobCard.Messages[aliceNumber][0].DeliveryFailed, Is.False);

                Assert.That(Notifications(alice), Is.Empty, "Sender got notified of their own message");
                Assert.That(Notifications(bob), Has.Count.EqualTo(1));
                Assert.That(Notifications(bob)[0].Header, Does.Contain("Alice"));
                Assert.That(Notifications(bob)[0].Message, Does.Contain("hello bob"));

                Assert.That(_ui.TryGetUiState<NanoChatUiState>(bob.Pda, PdaUiKey.Key, out var state),
                    "Recipient's PDA didn't get a NanoChat UI update");
                Assert.That(state?.OwnNumber, Is.EqualTo(bobNumber));
                Assert.That(state?.Messages, Does.ContainKey(aliceNumber));
            });
        });
    }

    [Test]
    public async Task LongMessagesGetTruncated()
    {
        var (alice, bob) = await SpawnTwoUsers();

        await Server.WaitAssertion(() =>
        {
            Send(alice, NanoChatUiMessageType.SendMessage, Number(bob), new string('a', NanoChatMessage.MaxContentLength + 50));

            var received = SComp<NanoChatCardComponent>(bob.Card).Messages[Number(alice)].Single();
            Assert.That(received.Content, Has.Length.EqualTo(NanoChatMessage.MaxContentLength));
        });
    }

    [Test]
    public async Task DeliveryFailsWithoutTelecomms()
    {
        var (alice, bob) = await SpawnTwoUsers(withServer: false);

        await Server.WaitAssertion(() =>
        {
            Send(alice, NanoChatUiMessageType.SendMessage, Number(bob), "anyone there?");

            Assert.Multiple(() =>
            {
                var sent = SComp<NanoChatCardComponent>(alice.Card).Messages[Number(bob)].Single();
                Assert.That(sent.DeliveryFailed, Is.True);
                Assert.That(SComp<NanoChatCardComponent>(bob.Card).Messages, Is.Empty, "Message arrived without telecomms");
                Assert.That(Notifications(bob), Is.Empty);

                Assert.That(_ui.TryGetUiState<NanoChatUiState>(alice.Pda, PdaUiKey.Key, out var state));
                Assert.That(state?.Contacts, Is.Null, "Contact lookup works without telecomms");
            });
        });
    }

    [Test]
    public async Task DeliveryFailsAcrossMaps()
    {
        var map = await Pair.CreateTestMap();
        var otherMap = await Pair.CreateTestMap();
        User alice = default!;
        User bob = default!;
        await Server.WaitPost(() =>
        {
            alice = SpawnUser(map.GridCoords, "Alice", "Chef");
            bob = SpawnUser(otherMap.GridCoords, "Bob", "Botanist");
            SpawnServer(map.GridCoords);
            SpawnServer(otherMap.GridCoords);
        });
        await Server.WaitRunTicks(5);

        await Server.WaitAssertion(() =>
        {
            Assert.That(_radio.HasActiveServer(map.MapId, Channel) && _radio.HasActiveServer(otherMap.MapId, Channel),
                "Test telecomms servers aren't working");

            Send(alice, NanoChatUiMessageType.SendMessage, Number(bob), "hello from another map");

            var sent = SComp<NanoChatCardComponent>(alice.Card).Messages[Number(bob)].Single();
            Assert.That(sent.DeliveryFailed, Is.True, "Common reached another map");
            Assert.That(SComp<NanoChatCardComponent>(bob.Card).Messages, Is.Empty);

            SEntMan.DeleteEntity(map.MapUid);
        });
    }

    [Test]
    public async Task UnknownNumbers()
    {
        var (alice, _) = await SpawnTwoUsers();

        await Server.WaitAssertion(() =>
        {
            var unused = UnusedNumbers().Take(2).ToArray();

            // Sending to a number nobody has, without a chat for it, does nothing
            Send(alice, NanoChatUiMessageType.SendMessage, unused[0], "hello?");
            var card = SComp<NanoChatCardComponent>(alice.Card);
            Assert.That(card.Recipients, Does.Not.ContainKey(unused[0]));
            Assert.That(card.Messages, Does.Not.ContainKey(unused[0]));

            // With a chat it stores the message as failed
            Send(alice, NanoChatUiMessageType.NewChat, unused[1], "Ghost");
            Send(alice, NanoChatUiMessageType.SendMessage, unused[1], "boo");
            Assert.That(card.Messages[unused[1]].Single().DeliveryFailed, Is.True);
        });
    }

    [Test]
    public async Task NewAndEditedChats()
    {
        var (alice, bob) = await SpawnTwoUsers();

        await Server.WaitAssertion(() =>
        {
            var maxName = _cfg.GetCVar(CCVars.MaxNameLength);
            var maxJob = _cfg.GetCVar(CCVars.MaxIdJobLength);
            var card = SComp<NanoChatCardComponent>(alice.Card);
            var bobNumber = Number(bob);

            Send(alice, NanoChatUiMessageType.NewChat, Number(alice), "Me");
            Assert.That(card.Recipients, Does.Not.ContainKey(Number(alice)), "Created a chat with your own number");

            Send(alice, NanoChatUiMessageType.NewChat, bobNumber);
            Assert.That(card.Recipients, Does.Not.ContainKey(bobNumber), "Created a chat without a name");

            Send(alice, NanoChatUiMessageType.NewChat, bobNumber, "  " + new string('b', maxName + 10) + "  ", new string('j', maxJob + 10));
            Assert.Multiple(() =>
            {
                Assert.That(card.Recipients[bobNumber].Name, Is.EqualTo(new string('b', maxName)));
                Assert.That(card.Recipients[bobNumber].JobTitle, Is.EqualTo(new string('j', maxJob)));
            });

            Send(alice, NanoChatUiMessageType.EditChat, bobNumber, " Bobby ", "Gardener");
            Assert.Multiple(() =>
            {
                Assert.That(card.Recipients[bobNumber].Name, Is.EqualTo("Bobby"));
                Assert.That(card.Recipients[bobNumber].JobTitle, Is.EqualTo("Gardener"));
            });

            var unused = UnusedNumbers().First();
            Send(alice, NanoChatUiMessageType.EditChat, unused, "Nobody");
            Assert.That(card.Recipients, Does.Not.ContainKey(unused), "Editing a missing chat created it");
        });
    }

    [Test]
    public async Task SelectedChatsAreRead()
    {
        var (alice, bob) = await SpawnTwoUsers();

        await Server.WaitAssertion(() =>
        {
            var aliceNumber = Number(alice);
            var bobCard = SComp<NanoChatCardComponent>(bob.Card);

            Send(alice, NanoChatUiMessageType.SendMessage, Number(bob), "one");
            Assert.That(bobCard.Recipients[aliceNumber].HasUnread, Is.True);

            Send(bob, NanoChatUiMessageType.SelectChat, aliceNumber);
            Assert.Multiple(() =>
            {
                Assert.That(bobCard.CurrentChat, Is.EqualTo(aliceNumber));
                Assert.That(bobCard.Recipients[aliceNumber].HasUnread, Is.False, "Selecting a chat didn't mark it read");
            });

            // Bob is looking right at the chat, so no unread mark or notification
            Send(alice, NanoChatUiMessageType.SendMessage, Number(bob), "two");
            Assert.Multiple(() =>
            {
                Assert.That(bobCard.Recipients[aliceNumber].HasUnread, Is.False);
                Assert.That(Notifications(bob), Has.Count.EqualTo(1), "Got notified about the chat being read");
            });

            Send(bob, NanoChatUiMessageType.CloseChat);
            Assert.That(bobCard.CurrentChat, Is.Null);

            Send(alice, NanoChatUiMessageType.SendMessage, Number(bob), "three");
            Assert.Multiple(() =>
            {
                Assert.That(bobCard.Recipients[aliceNumber].HasUnread, Is.True);
                Assert.That(Notifications(bob), Has.Count.EqualTo(2));
                Assert.That(bobCard.Messages[aliceNumber], Has.Count.EqualTo(3));
            });
        });
    }

    [Test]
    public async Task ClosedPdasStillGetNotified()
    {
        var (alice, bob) = await SpawnTwoUsers();

        await Server.WaitAssertion(() =>
        {
            var bobCard = SComp<NanoChatCardComponent>(bob.Card);
            Assert.That(bobCard.IsClosed, Is.False, "NanoChat counts as closed while it's open");

            Send(bob, NanoChatUiMessageType.SelectChat, Number(alice));
            _ui.CloseUi(bob.Pda, PdaUiKey.Key, bob.Mob);
            Assert.That(bobCard.IsClosed, Is.True, "Closing the PDA didn't close NanoChat");

            Send(alice, NanoChatUiMessageType.SendMessage, Number(bob), "you there?");
            Assert.That(Notifications(bob), Has.Count.EqualTo(1), "Closed PDA didn't get a notification");

            _ui.OpenUi(bob.Pda, PdaUiKey.Key, bob.Mob);
            Assert.That(bobCard.IsClosed, Is.False, "Reopening the PDA on NanoChat didn't reopen it");

            // Switching to another program closes NanoChat too
            SendLoader(bob, Program<NotekeeperCartridgeComponent>(bob.Pda), CartridgeUiMessageAction.Activate);
            Assert.That(bobCard.IsClosed, Is.True, "Switching programs didn't close NanoChat");

            SendLoader(bob, bob.Program, CartridgeUiMessageAction.Activate);
            Assert.That(bobCard.IsClosed, Is.False);
        });
    }

    [Test]
    public async Task MutedChatsDontNotify()
    {
        var (alice, bob) = await SpawnTwoUsers();

        await Server.WaitAssertion(() =>
        {
            var aliceNumber = Number(alice);
            var bobCard = SComp<NanoChatCardComponent>(bob.Card);

            Send(bob, NanoChatUiMessageType.ToggleMute);
            Assert.That(bobCard.NotificationsMuted, Is.True);
            Send(alice, NanoChatUiMessageType.SendMessage, Number(bob), "muted");
            Assert.Multiple(() =>
            {
                Assert.That(Notifications(bob), Is.Empty, "Muted NanoChat sent a notification");
                Assert.That(bobCard.Recipients[aliceNumber].HasUnread, Is.True, "Muting stopped the unread mark");
            });

            Send(bob, NanoChatUiMessageType.ToggleMute);
            Send(bob, NanoChatUiMessageType.ToggleMuteChat, aliceNumber);
            Assert.That(bobCard.MutedChats, Does.Contain(aliceNumber));
            Send(alice, NanoChatUiMessageType.SendMessage, Number(bob), "muted chat");
            Assert.That(Notifications(bob), Is.Empty, "Muted chat sent a notification");

            Send(bob, NanoChatUiMessageType.ToggleMuteChat, aliceNumber);
            Assert.That(bobCard.MutedChats, Does.Not.Contain(aliceNumber));
            Send(alice, NanoChatUiMessageType.SendMessage, Number(bob), "unmuted");
            Assert.That(Notifications(bob), Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task DeletedChatsKeepTheirMessages()
    {
        var (alice, bob) = await SpawnTwoUsers();

        await Server.WaitAssertion(() =>
        {
            var aliceNumber = Number(alice);
            var bobCard = SComp<NanoChatCardComponent>(bob.Card);

            Send(alice, NanoChatUiMessageType.SendMessage, Number(bob), "first");
            Send(bob, NanoChatUiMessageType.SelectChat, aliceNumber);
            Send(bob, NanoChatUiMessageType.DeleteChat, aliceNumber);
            Assert.Multiple(() =>
            {
                Assert.That(bobCard.Recipients, Does.Not.ContainKey(aliceNumber));
                Assert.That(bobCard.Messages[aliceNumber], Has.Count.EqualTo(1), "Deleting a chat lost its messages");
                Assert.That(bobCard.CurrentChat, Is.Null, "Deleted chat stayed selected");
            });

            // A new message brings the chat back with the old history
            Send(alice, NanoChatUiMessageType.SendMessage, Number(bob), "second");
            Assert.Multiple(() =>
            {
                Assert.That(bobCard.Recipients, Does.ContainKey(aliceNumber));
                Assert.That(bobCard.Messages[aliceNumber].Select(m => m.Content), Is.EqualTo(new[] { "first", "second" }));
            });
        });
    }

    [Test]
    public async Task UnlistedNumbersAreHidden()
    {
        var map = await Pair.CreateTestMap();
        User alice = default!;
        User bob = default!;
        User carol = default!;
        await Server.WaitPost(() =>
        {
            alice = SpawnUser(map.GridCoords, "Alice", "Chef");
            bob = SpawnUser(map.GridCoords, "Bob", "Botanist");
            carol = SpawnUser(map.GridCoords, "Carol", "Clown");
            SpawnServer(map.GridCoords);
        });
        await Server.WaitRunTicks(5);

        await Server.WaitAssertion(() =>
        {
            Send(carol, NanoChatUiMessageType.ToggleListNumber);
            Assert.That(SComp<NanoChatCardComponent>(carol.Card).ListNumber, Is.False);

            // Toggling refreshes every NanoChat, so Alice's lookup should already be up to date
            Assert.That(_ui.TryGetUiState<NanoChatUiState>(alice.Pda, PdaUiKey.Key, out var state));
            var contacts = state!.Contacts;
            Assert.That(contacts, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(contacts!.Select(c => c.Number), Does.Contain(Number(bob)));
                Assert.That(contacts!.First(c => c.Number == Number(bob)).Name, Is.EqualTo("Bob"));
                Assert.That(contacts!.Select(c => c.Number), Does.Not.Contain(Number(carol)), "Unlisted number shows up in the lookup");
                Assert.That(contacts!.Select(c => c.Name), Is.Ordered.Using<string>(StringComparer.Ordinal));
            });
        });
    }

    [Test]
    [TestCase("BorgChassisGeneric", null)]
    [TestCase("StationAiBrain", "PlayerStationAiEmpty")] // The AI only counts as one once its brain is in a core
    public async Task SiliconsAreTheirOwnCard(string silicon, string? core)
    {
        var map = await Pair.CreateTestMap();
        User alice = default!;
        EntityUid robot = default;
        await Server.WaitPost(() =>
        {
            alice = SpawnUser(map.GridCoords, "Alice", "Chef");
            robot = core == null
                ? SSpawnAtPosition(silicon, map.GridCoords)
                : SEntMan.SpawnInContainerOrDrop(silicon, SSpawnAtPosition(core, map.GridCoords), StationAiCoreComponent.Container);
            SEntMan.EnsureComponent<NanoChatTestNotificationsComponent>(robot);
            SpawnServer(map.GridCoords);
        });
        await Server.WaitRunTicks(5);

        await Server.WaitAssertion(() =>
        {
            var robotNumber = SComp<NanoChatCardComponent>(robot).Number!.Value;
            var robotName = SEntMan.GetComponent<MetaDataComponent>(robot).EntityName;

            // Alice's lookup was built before the server existed, reopening the program refreshes it
            SendLoader(alice, alice.Program, CartridgeUiMessageAction.UIReady);
            Assert.That(_ui.TryGetUiState<NanoChatUiState>(alice.Pda, PdaUiKey.Key, out var state));
            Assert.That(state!.Contacts?.Select(c => c.Number), Does.Contain(robotNumber), $"{silicon} isn't in the lookup");

            Send(alice, NanoChatUiMessageType.SendMessage, robotNumber, "beep?");

            var robotCard = SComp<NanoChatCardComponent>(robot);
            Assert.Multiple(() =>
            {
                Assert.That(SComp<NanoChatCardComponent>(alice.Card).Recipients[robotNumber].Name, Is.EqualTo(robotName));
                Assert.That(SComp<NanoChatCardComponent>(alice.Card).Messages[robotNumber].Single().DeliveryFailed, Is.False);
                Assert.That(robotCard.Messages[Number(alice)].Single().Content, Is.EqualTo("beep?"));
                Assert.That(SEntMan.System<NanoChatTestNotificationsSystem>().GetReceived(robot), Has.Count.EqualTo(1));
            });
        });
    }

    [Test]
    public async Task LogProbeReadsCards()
    {
        var map = await Pair.CreateTestMap();
        User alice = default!;
        User bob = default!;
        User carol = default!;
        User detective = default!;
        await Server.WaitPost(() =>
        {
            alice = SpawnUser(map.GridCoords, "Alice", "Chef");
            bob = SpawnUser(map.GridCoords, "Bob", "Botanist");
            carol = SpawnUser(map.GridCoords, "Carol", "Clown");
            detective = SpawnUser(map.GridCoords, "Dee", "Detective", ProbePda);
            SpawnServer(map.GridCoords);
        });
        await Server.WaitRunTicks(5);

        EntityUid probe = default;
        await Server.WaitAssertion(() =>
        {
            Send(alice, NanoChatUiMessageType.SendMessage, Number(bob), "secret");

            probe = Program<LogProbeCartridgeComponent>(detective.Pda);
            SendLoader(detective, probe, CartridgeUiMessageAction.Activate);

            // Cards can only be scanned on their own
            Assert.That(_itemSlots.TryEject(bob.Pda, PdaComponent.PdaIdSlotId, null, out _));
            _interaction.UserInteraction(detective.Mob, SEntMan.GetComponent<TransformComponent>(bob.Card).Coordinates, bob.Card);

            var data = SComp<LogProbeCartridgeComponent>(probe).ScannedNanoChatData;
            Assert.That(data, Is.Not.Null, "Log probe didn't scan the card");
            Assert.Multiple(() =>
            {
                Assert.That(data!.Value.CardNumber, Is.EqualTo(Number(bob)));
                Assert.That(data.Value.Recipients, Does.ContainKey(Number(alice)));
                Assert.That(data.Value.Messages[Number(alice)].Single().Content, Is.EqualTo("secret"));
            });

            Assert.That(_itemSlots.TryInsert(bob.Pda, PdaComponent.PdaIdSlotId, bob.Card, null));
        });
        await Server.WaitRunTicks(2);

        await Server.WaitAssertion(() =>
        {
            // The probe keeps following the scanned card
            Send(carol, NanoChatUiMessageType.SendMessage, Number(bob), "also secret");

            var data = SComp<LogProbeCartridgeComponent>(probe).ScannedNanoChatData;
            Assert.That(data!.Value.Messages, Does.ContainKey(Number(carol)), "Log probe didn't pick up a new message");
        });
    }

    [Test]
    public async Task AgentIdCopiesNanoChat()
    {
        var (alice, bob) = await SpawnTwoUsers();

        await Server.WaitAssertion(() =>
        {
            Send(alice, NanoChatUiMessageType.SendMessage, Number(bob), "hi");
            Assert.That(_itemSlots.TryEject(bob.Pda, PdaComponent.PdaIdSlotId, null, out _));

            var coords = SEntMan.GetComponent<TransformComponent>(bob.Card).Coordinates;
            var spy = SSpawnAtPosition(MobProto, coords);
            var agentId = SSpawnAtPosition(AgentIdCard, coords);
            Assert.That(_hands.TryPickupAnyHand(spy, agentId, checkActionBlocker: false));

            _interaction.UserInteraction(spy, coords, bob.Card);

            var agentCard = SComp<NanoChatCardComponent>(agentId);
            var bobCard = SComp<NanoChatCardComponent>(bob.Card);
            Assert.Multiple(() =>
            {
                Assert.That(agentCard.Number, Is.EqualTo(bobCard.Number));
                Assert.That(agentCard.Recipients.Keys, Is.EquivalentTo(bobCard.Recipients.Keys));
                Assert.That(agentCard.Messages[Number(alice)].Single().Content, Is.EqualTo("hi"));
                Assert.That(agentCard.ListNumber, Is.False, "Agent ID got listed in the lookup by copying a card");
            });
        });
    }

    #region Helpers

    private async Task<(User Alice, User Bob)> SpawnTwoUsers(bool withServer = true)
    {
        var map = await Pair.CreateTestMap();
        User alice = default!;
        User bob = default!;
        await Server.WaitPost(() =>
        {
            alice = SpawnUser(map.GridCoords, "Alice", "Chef");
            bob = SpawnUser(map.GridCoords, "Bob", "Botanist");
            if (withServer)
                SpawnServer(map.GridCoords);
        });

        // The program only picks up its card in the update loop, and the server needs a tick to get powered
        await Server.WaitRunTicks(5);

        await Server.WaitAssertion(() =>
        {
            Assert.That(_radio.HasActiveServer(map.MapId, Channel), Is.EqualTo(withServer), "Test telecomms server isn't working");
        });

        return (alice, bob);
    }

    /// <summary>
    /// Spawns a mob holding a PDA, with the PDA open on NanoChat.
    /// </summary>
    private User SpawnUser(EntityCoordinates coords, string name, string job, string pdaProto = PdaProto)
    {
        var mob = SSpawnAtPosition(MobProto, coords);
        var pda = SSpawnAtPosition(pdaProto, coords);
        Assert.That(_hands.TryPickupAnyHand(mob, pda, checkActionBlocker: false), $"{name} couldn't pick up their PDA");

        var card = SComp<PdaComponent>(pda).ContainedId;
        Assert.That(card, Is.Not.Null, $"{pdaProto} spawned without an ID card");
        _idCard.TryChangeFullName(card!.Value, name);
        _idCard.TryChangeJobTitle(card.Value, job);

        SEntMan.EnsureComponent<NanoChatTestNotificationsComponent>(pda);

        var user = new User(mob, pda, card.Value, Program<NanoChatCartridgeComponent>(pda));
        _ui.OpenUi(pda, PdaUiKey.Key, mob);
        SendLoader(user, user.Program, CartridgeUiMessageAction.Activate);
        return user;
    }

    private void SpawnServer(EntityCoordinates coords)
    {
        var server = SSpawnAtPosition(TelecomServer, coords);
        _power.SetNeedsPower(server, false);
    }

    private EntityUid Program<T>(EntityUid loader) where T : IComponent
    {
        var query = SEntMan.EntityQueryEnumerator<T, CartridgeComponent>();
        while (query.MoveNext(out var uid, out _, out var cartridge))
        {
            if (cartridge.LoaderUid == loader)
                return uid;
        }

        Assert.Fail($"{SToPrettyString(loader)} has no {typeof(T).Name} program");
        return default;
    }

    private void Send(User user, NanoChatUiMessageType type, uint? number = null, string? content = null, string? job = null)
    {
        var message = new CartridgeUiMessage(new NanoChatUiMessageEvent(type, number, content, job)) { Actor = user.Mob };
        _ui.RaiseUiMessage(user.Pda, PdaUiKey.Key, message);
    }

    private void SendLoader(User user, EntityUid program, CartridgeUiMessageAction action)
    {
        var message = new CartridgeLoaderUiMessage(SEntMan.GetNetEntity(program), action) { Actor = user.Mob };
        _ui.RaiseUiMessage(user.Pda, PdaUiKey.Key, message);
    }

    private uint Number(User user)
    {
        return _nanoChat.GetNumber(user.Card) ?? throw new InvalidOperationException($"{SToPrettyString(user.Card)} has no NanoChat number");
    }

    private List<(string Header, string Message)> Notifications(User user)
    {
        return SEntMan.System<NanoChatTestNotificationsSystem>().GetReceived(user.Pda);
    }

    private IEnumerable<uint> UnusedNumbers()
    {
        var used = new HashSet<uint>();
        var query = SEntMan.EntityQueryEnumerator<NanoChatCardComponent>();
        while (query.MoveNext(out var card))
        {
            if (card.Number is { } number)
                used.Add(number);
        }

        for (uint i = 1; i <= 9999; i++)
        {
            if (!used.Contains(i))
                yield return i;
        }
    }

    #endregion
}

/// <summary>
/// Marks a cartridge loader whose notifications <see cref="NanoChatTestNotificationsSystem"/> records.
/// </summary>
[RegisterComponent]
public sealed partial class NanoChatTestNotificationsComponent : Component;

/// <summary>
/// Records the notifications marked cartridge loaders send, so tests can check them.
/// </summary>
public sealed partial class NanoChatTestNotificationsSystem : EntitySystem
{
    private readonly Dictionary<EntityUid, List<(string Header, string Message)>> _received = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<NanoChatTestNotificationsComponent, CartridgeLoaderNotificationSentEvent>(OnNotification);
        SubscribeLocalEvent<NanoChatTestNotificationsComponent, ComponentShutdown>(OnShutdown);
    }

    public List<(string Header, string Message)> GetReceived(EntityUid uid)
    {
        return _received.GetValueOrDefault(uid) ?? [];
    }

    private void OnNotification(Entity<NanoChatTestNotificationsComponent> ent, ref CartridgeLoaderNotificationSentEvent args)
    {
        if (!_received.TryGetValue(ent, out var list))
            _received[ent] = list = [];

        list.Add((args.Header, args.Message));
    }

    private void OnShutdown(Entity<NanoChatTestNotificationsComponent> ent, ref ComponentShutdown args)
    {
        _received.Remove(ent);
    }
}
