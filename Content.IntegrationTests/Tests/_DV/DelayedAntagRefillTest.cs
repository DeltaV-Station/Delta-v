#nullable enable
using System.Linq;
using Content.IntegrationTests.Tests.GameRules;
using Content.Server.Antag;
using Content.Server.Antag.Components;
using Content.Server.GameTicking;
using Content.Server.GameTicking.Events;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._DV;

/// <summary>
/// Makes sure a delayed roundstart antag rule still gets all of its antags when some of the players it
/// pre-selected drop out before it starts, like players who got no job and were sent back to the lobby.
/// </summary>
[TestFixture]
[TestOf(typeof(AntagSelectionSystem))]
public sealed class DelayedAntagRefillTest : AntagTest
{
    private const int Delay = 5;
    private const int AntagCount = 3;
    private const int PlayerCount = 6;
    private static readonly EntProtoId RuleId = "DelayedAntagRefillTestRule";

    // Uses the existing Traitor preference since the test only needs players to opt in
    [TestPrototypes]
    private const string Prototypes = @"
- type: antagSpecifier
  id: DelayedAntagRefillTestAntag
  prefRoles: [ Traitor ]

- type: entity
  parent: BaseGameRule
  id: DelayedAntagRefillTestRule
  categories: [ GameRules ]
  components:
  - type: GameRule
    minPlayers: 0
    delay:
      min: 5
      max: 5
  - type: AntagSelection
    selectionTime: PrePlayerSpawn
    antags:
    - !type:FixedAntagCount
      proto: DelayedAntagRefillTestAntag
      count: 3
";

    [Test]
    [TestCase(0, Description = "Nobody drops out, so nobody extra is picked.")]
    [TestCase(1, Description = "One pre-selected player drops out and gets replaced.")]
    [TestCase(AntagCount, Description = "Every pre-selected player drops out and all of them get replaced.")]
    public async Task DroppedAntagsAreReplaced(int dropped)
    {
        // The client plus dummies, everyone opted in
        var dummies = await Server.AddDummySessions(PlayerCount - 1);
        await Pair.RunTicksSync(5);

        await Pair.SetAntagPreference("Traitor", true);
        foreach (var dummy in dummies)
        {
            await Pair.SetAntagPreference("Traitor", true, dummy.UserId);
        }

        EntityUid rule = default;
        await Server.WaitPost(() =>
        {
            rule = STicker.AddGameRule(RuleId);
            STicker.ToggleReadyAll(true);
            STicker.StartRound();
        });
        await Pair.RunTicksSync(10);

        await Server.WaitAssertion(() =>
        {
            Assert.That(STicker.RunLevel, Is.EqualTo(GameRunLevel.InRound));
            Assert.That(STicker.IsGameRuleActive(rule), Is.False, "The rule should still be waiting for its delay");

            var selection = SComp<AntagSelectionComponent>(rule);
            var preSelected = selection.PreSelectedSessions.Values.SelectMany(x => x).ToList();
            Assert.That(preSelected, Has.Count.EqualTo(AntagCount), "The rule should have pre-selected its antags at roundstart");
            Assert.That(AntagSys.GetAntagMinds(rule).Count(), Is.Zero, "Nobody should be an antag before the rule starts");

            // Same event the game ticker raises for players it couldn't give a job to
            foreach (var session in preSelected.Take(dropped))
            {
                SEntMan.EventBus.RaiseEvent(EventSource.Local, new NoJobsAvailableSpawningEvent(session));
            }

            Assert.That(selection.PreSelectedSessions.Values.Sum(x => x.Count),
                Is.EqualTo(AntagCount - dropped),
                "Players who got no job should be removed from pre-selection");
        });

        await Pair.RunSeconds(Delay + 1);

        await Server.WaitAssertion(() =>
        {
            Assert.That(STicker.IsGameRuleActive(rule), "The rule should have started after its delay");
            Assert.That(AntagSys.GetAntagMinds(rule).Count(),
                Is.EqualTo(AntagCount),
                $"The rule should still have {AntagCount} antags after {dropped} pre-selected players dropped out");
        });
    }
}
