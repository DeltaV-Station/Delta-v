#nullable enable
using System.Linq;
using Content.IntegrationTests.Tests.GameRules;
using Content.Server._DV.GameTicking.Rules;
using Content.Server._DV.GameTicking.Rules.Components;
using Content.Server.GameTicking;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._DV;

/// <summary>
/// Makes sure <see cref="DelayedRuleSystem"/> gives its delayed components to every antag of a game rule,
/// only once the delay is over, unless the rule allows a solo antag to skip it.
/// </summary>
[TestFixture]
[TestOf(typeof(DelayedRuleSystem))]
public sealed class DelayedRuleTest : AntagTest
{
    private const int Delay = 30;

    // Antags use the existing Traitor preference since the tests only need someone to opt in
    [TestPrototypes]
    private const string Prototypes = @"
- type: antagSpecifier
  id: DelayedRuleTestAntagA
  prefRoles: [ Traitor ]

- type: antagSpecifier
  id: DelayedRuleTestAntagB
  prefRoles: [ Traitor ]

- type: entity
  abstract: true
  parent: BaseGameRule
  id: DelayedRuleTestBase
  categories: [ GameRules ]
  components:
  - type: GameRule
    minPlayers: 0
  - type: DelayedRule
    delay: 30
    ignoreSolo: true
    delayedComponents:
    - type: DelayedRuleTestMarker
    endedPopup: zombie-bioterrorist-romerol-active

- type: entity
  parent: DelayedRuleTestBase
  id: DelayedRuleTestSolo
  components:
  - type: AntagSelection
    antags:
    - !type:FixedAntagCount
      proto: DelayedRuleTestAntagA

- type: entity
  parent: DelayedRuleTestBase
  id: DelayedRuleTestGroup
  components:
  - type: AntagSelection
    antags:
    - !type:FixedAntagCount
      proto: DelayedRuleTestAntagA
      count: 3

- type: entity
  parent: DelayedRuleTestBase
  id: DelayedRuleTestMultiSpecifier
  components:
  - type: AntagSelection
    antags:
    - !type:FixedAntagCount
      proto: DelayedRuleTestAntagA
      count: 2
    - !type:FixedAntagCount
      proto: DelayedRuleTestAntagB
      count: 2
";

    [Test]
    [TestCase("DelayedRuleTestSolo", 1, true, Description = "A solo antag skips the delay.")]
    [TestCase("DelayedRuleTestGroup", 3, false, Description = "Several antags of one specifier all wait for the delay, then all get the components.")]
    [TestCase("DelayedRuleTestMultiSpecifier", 4, false, Description = "Antags from different specifiers all get the components.")]
    public async Task DelayedComponentsGivenToAllAntags(string ruleId, int antagCount, bool skipsDelay)
    {
        // The client plus one dummy per antag, so we always have a spare player who stays crew
        var dummies = await Server.AddDummySessions(antagCount);
        await Pair.RunTicksSync(5);

        await Pair.SetAntagPreference("Traitor", true);
        foreach (var dummy in dummies)
        {
            await Pair.SetAntagPreference("Traitor", true, dummy.UserId);
        }

        EntityUid rule = default;
        await Server.WaitPost(() =>
        {
            rule = STicker.AddGameRule(ruleId);
            STicker.ToggleReadyAll(true);
            STicker.StartRound();
        });
        await Pair.RunTicksSync(10);

        await Server.WaitAssertion(() =>
        {
            Assert.That(STicker.RunLevel, Is.EqualTo(GameRunLevel.InRound));
            Assert.That(AntagSys.GetAntagMinds(rule).Count(),
                Is.EqualTo(antagCount),
                $"{ruleId} should have assigned {antagCount} antags");

            AssertMarkers(rule, skipsDelay, "right after the rule started");
        });

        await Pair.RunSeconds(Delay + 1);

        await Server.WaitAssertion(() =>
        {
            AssertMarkers(rule, true, "after the delay ended");
            Assert.That(SEntMan.HasComponent<DelayedRuleComponent>(rule),
                Is.False,
                $"{ruleId} should remove its {nameof(DelayedRuleComponent)} once the delay is over");
        });
    }

    /// <summary>
    /// Checks that every antag of the rule does, or does not yet, have the delayed marker component.
    /// </summary>
    private void AssertMarkers(EntityUid rule, bool expected, string when)
    {
        Assert.Multiple(() =>
        {
            foreach (var mind in AntagSys.GetAntagMinds(rule))
            {
                var mob = SEntMan.GetEntity(mind.Comp.OriginalOwnedEntity);
                Assert.That(SEntMan.EntityExists(mob), $"Antag mind {SEntMan.ToPrettyString(mind)} has no original entity");
                Assert.That(SEntMan.HasComponent<DelayedRuleTestMarkerComponent>(mob),
                    Is.EqualTo(expected),
                    $"{SEntMan.ToPrettyString(mob)} {(expected ? "should" : "should not")} have the delayed components {when}");
            }
        });
    }
}

/// <summary>
/// Marker added by the test rules' <see cref="DelayedRuleComponent"/>.
/// </summary>
[RegisterComponent]
public sealed partial class DelayedRuleTestMarkerComponent : Component;
