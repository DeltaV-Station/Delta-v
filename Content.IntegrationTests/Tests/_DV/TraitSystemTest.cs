#nullable enable
using System.Collections.Generic;
using System.Reflection;
using Content.IntegrationTests.Fixtures;
using Content.Server._DV.Traits;
using Content.Shared._DV.Traits;
using Content.Shared._DV.Traits.Conditions;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Nutrition.Components;
using Content.Shared.StatusEffectNew;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;
using Robust.Shared.Log;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._DV;

[TestFixture]
[TestOf(typeof(TraitSystem))]
public sealed partial class TraitSystemTest : GameTest
{
    public override PoolSettings PoolSettings => PsDisconnected;

    // These prototypes share existing localization keys because the tests only use their IDs
    [TestPrototypes]
    private const string Prototypes = @"
# Categories
- type: traitCategory
  id: TestTraitCategoryUnrestricted
  name: trait-dysgraphia-name
  maxTraits: null
  maxPoints: null

- type: traitCategory
  id: TestTraitCategoryTwoTraitsTenPoints
  name: trait-dysgraphia-name
  maxTraits: 2
  maxPoints: 10

# Required component
- type: trait
  id: TestTraitRequiresHunger
  name: trait-dysgraphia-name
  description: trait-dysgraphia-desc
  category: TestTraitCategoryUnrestricted
  conditions:
  - !type:HasCompCondition
    component: Hunger

# Component and item effects
- type: trait
  id: TestTraitAddsHungerAndThirst
  name: trait-dysgraphia-name
  description: trait-dysgraphia-desc
  category: TestTraitCategoryUnrestricted
  effects:
  - !type:AddCompsEffect
    components:
    - type: Hunger
    - type: Thirst

- type: trait
  id: TestTraitReplacesHunger
  name: trait-dysgraphia-name
  description: trait-dysgraphia-desc
  category: TestTraitCategoryUnrestricted
  effects:
  - !type:OverrideCompsEffect
    components:
    - type: Hunger

- type: trait
  id: TestTraitRemovesHungerAndThirst
  name: trait-dysgraphia-name
  description: trait-dysgraphia-desc
  category: TestTraitCategoryUnrestricted
  effects:
  - !type:RemCompsEffect
    components:
    - Hunger
    - Thirst

- type: trait
  id: TestTraitGivesPen
  name: trait-dysgraphia-name
  description: trait-dysgraphia-desc
  category: TestTraitCategoryUnrestricted
  effects:
  - !type:SpawnItemInHandEffect
    item: Pen

# Only the first trait declares the conflict.
- type: trait
  id: TestTraitDeclaresConflict
  name: trait-dysgraphia-name
  description: trait-dysgraphia-desc
  category: TestTraitCategoryUnrestricted
  conflicts:
  - TestTraitConflictTarget

- type: trait
  id: TestTraitConflictTarget
  name: trait-dysgraphia-name
  description: trait-dysgraphia-desc
  category: TestTraitCategoryUnrestricted

# The category allows two traits costing at most ten points in total
- type: trait
  id: TestTraitFivePointsA
  name: trait-dysgraphia-name
  description: trait-dysgraphia-desc
  category: TestTraitCategoryTwoTraitsTenPoints
  cost: 5

- type: trait
  id: TestTraitFivePointsB
  name: trait-dysgraphia-name
  description: trait-dysgraphia-desc
  category: TestTraitCategoryTwoTraitsTenPoints
  cost: 5

- type: trait
  id: TestTraitFree
  name: trait-dysgraphia-name
  description: trait-dysgraphia-desc
  category: TestTraitCategoryTwoTraitsTenPoints
  cost: 0

- type: trait
  id: TestTraitSixPoints
  name: trait-dysgraphia-name
  description: trait-dysgraphia-desc
  category: TestTraitCategoryTwoTraitsTenPoints
  cost: 6
";

    #region Conditions

    [Test]
    public Task HasCompConditionMatchesPresenceUnlessInverted()
    {
        return WithPlayer(player =>
        {
            var context = CreateConditionContext(player);
            var requiresHunger = new HasCompCondition { Component = "Hunger" };
            var excludesHunger = new HasCompCondition { Component = "Hunger", Invert = true };

            Assert.Multiple(() =>
            {
                Assert.That(requiresHunger.Evaluate(context), Is.False, "Missing Hunger must fail the requirement.");
                Assert.That(excludesHunger.Evaluate(context), Is.True, "Missing Hunger must satisfy the inverted condition.");

                SEntMan.AddComponent<HungerComponent>(player);
                Assert.That(requiresHunger.Evaluate(context), Is.True, "Hunger must satisfy the requirement.");
                Assert.That(excludesHunger.Evaluate(context), Is.False, "Hunger must fail the inverted condition.");
            });
        });
    }

    [Test]
    public Task DepartmentMembershipDoesNotRequireAnExactJobMatch()
    {
        return WithPlayer(player =>
        {
            var doctor = CreateConditionContext(player, jobId: "MedicalDoctor");
            var chemist = CreateConditionContext(player, jobId: "Chemist");
            var officer = CreateConditionContext(player, jobId: "SecurityOfficer");
            var requiresDoctor = new HasJobCondition { Job = "MedicalDoctor" };
            var requiresMedical = new InDepartmentCondition { Department = "Medical" };

            Assert.Multiple(() =>
            {
                Assert.That(requiresDoctor.Evaluate(doctor), Is.True, "MedicalDoctor matches the required job.");
                Assert.That(requiresDoctor.Evaluate(chemist), Is.False, "Another medical job must fail the exact job check.");
                Assert.That(requiresDoctor.Evaluate(officer), Is.False, "SecurityOfficer must fail the exact job check.");
                Assert.That(requiresMedical.Evaluate(doctor), Is.True, "MedicalDoctor belongs to Medical.");
                Assert.That(requiresMedical.Evaluate(chemist), Is.True, "Chemist also belongs to Medical.");
                Assert.That(requiresMedical.Evaluate(officer), Is.False, "SecurityOfficer is outside Medical.");
            });
        });
    }

    [Test]
    public Task IsSpeciesConditionMatchesOnlyTheRequiredSpecies()
    {
        return WithPlayer(player =>
        {
            var requiresHuman = new IsSpeciesCondition { Species = "Human" };
            var human = CreateConditionContext(player, speciesId: "Human");
            var vox = CreateConditionContext(player, speciesId: "Vox");

            Assert.Multiple(() =>
            {
                Assert.That(requiresHuman.Evaluate(human), Is.True, "Human matches the required species.");
                Assert.That(requiresHuman.Evaluate(vox), Is.False, "Vox must fail the Human requirement.");
            });
        });
    }

    #endregion

    #region Effects

    [Test]
    public Task AddCompsEffectAddsAllMissingComponents()
    {
        return WithPlayer(player =>
        {
            ApplyTrait(player, "TestTraitAddsHungerAndThirst");

            Assert.Multiple(() =>
            {
                Assert.That(SEntMan.HasComponent<HungerComponent>(player), Is.True, "Hunger was not added.");
                Assert.That(SEntMan.HasComponent<ThirstComponent>(player), Is.True, "Thirst was not added.");
            });
        });
    }

    [Test]
    public Task AddCompsEffectPreservesExistingComponents()
    {
        return WithPlayer(player =>
        {
            var originalHunger = SEntMan.AddComponent<HungerComponent>(player);

            ApplyTrait(player, "TestTraitAddsHungerAndThirst");

            Assert.Multiple(() =>
            {
                Assert.That(SEntMan.GetComponent<HungerComponent>(player), Is.SameAs(originalHunger));
                Assert.That(SEntMan.HasComponent<ThirstComponent>(player), Is.True, "Existing Hunger must not prevent adding Thirst.");
            });
        });
    }

    [Test]
    public Task OverrideCompsEffectReplacesTheExistingComponentInstance()
    {
        return WithPlayer(player =>
        {
            var originalHunger = SEntMan.AddComponent<HungerComponent>(player);

            ApplyTrait(player, "TestTraitReplacesHunger");

            Assert.That(SEntMan.GetComponent<HungerComponent>(player), Is.Not.SameAs(originalHunger));
        });
    }

    [Test]
    public Task RemCompsEffectRemovesAllListedComponents()
    {
        return WithPlayer(player =>
        {
            SEntMan.AddComponent<HungerComponent>(player);
            SEntMan.AddComponent<ThirstComponent>(player);

            ApplyTrait(player, "TestTraitRemovesHungerAndThirst");

            Assert.Multiple(() =>
            {
                Assert.That(SEntMan.HasComponent<HungerComponent>(player), Is.False, "Hunger was not removed.");
                Assert.That(SEntMan.HasComponent<ThirstComponent>(player), Is.False, "Thirst was not removed.");
            });
        });
    }

    [Test]
    public Task SpawnItemInHandEffectGivesTheConfiguredItem()
    {
        return WithPlayer(player =>
        {
            var handsSystem = SEntMan.System<SharedHandsSystem>();
            var hands = SEntMan.GetComponent<HandsComponent>(player);
            Assert.That(handsSystem.GetActiveItem((player, hands)), Is.Null, "The active hand must start empty.");

            ApplyTrait(player, "TestTraitGivesPen");

            var heldItem = handsSystem.GetActiveItem((player, hands));
            Assert.That(heldItem, Is.Not.Null, "The active hand is still empty.");
            Assert.That(SEntMan.GetComponent<MetaDataComponent>(heldItem!.Value).EntityPrototype?.ID, Is.EqualTo("Pen"));
        },
            prototype: "MobHuman");
    }

    #endregion

    #region Validation

    [Test]
    public Task ValidationKeepsTheFirstConflictingTraitInEitherOrder()
    {
        return WithPlayer(player =>
        {
            ProtoId<TraitPrototype> source = "TestTraitDeclaresConflict";
            ProtoId<TraitPrototype> target = "TestTraitConflictTarget";

            Assert.Multiple(() =>
            {
                Assert.That(ValidateTraits(player, [source, target]),
                    Is.EquivalentTo(new[] { source }),
                    "The first trait excludes the second.");
                Assert.That(ValidateTraits(player, [target, source]),
                    Is.EquivalentTo(new[] { target }),
                    "The second trait conflicts with the first.");
            });
        });
    }

    [Test]
    public Task ValidationEnforcesCategoryCountAndPointLimitsIndependently()
    {
        return WithPlayer(player =>
        {
            ProtoId<TraitPrototype> first = "TestTraitFivePointsA";
            ProtoId<TraitPrototype> second = "TestTraitFivePointsB";

            var overCount = ValidateTraits(player, [first, second, "TestTraitFree"]);
            var overPoints = ValidateTraits(player, [first, "TestTraitSixPoints"]);

            Assert.Multiple(() =>
            {
                Assert.That(overCount,
                    Is.EquivalentTo(new[] { first, second }),
                    "Two traits costing ten points fit exactly. A free third trait exceeds the count limit.");
                Assert.That(overPoints,
                    Is.EquivalentTo(new[] { first }),
                    "The second trait would raise the total to eleven points.");
            });
        });
    }

    [Test]
    public Task ValidationRequiresTheSpecifiedComponent()
    {
        return WithPlayer(player =>
        {
            ProtoId<TraitPrototype> requiresHunger = "TestTraitRequiresHunger";
            var withoutHunger = ValidateTraits(player, [requiresHunger]);
            SEntMan.AddComponent<HungerComponent>(player);
            var withHunger = ValidateTraits(player, [requiresHunger]);

            Assert.Multiple(() =>
            {
                Assert.That(withoutHunger, Is.Empty, "The trait requires Hunger.");
                Assert.That(withHunger, Is.EquivalentTo(new[] { requiresHunger }), "Adding Hunger satisfies the condition.");
            });
        });
    }

    #endregion

    private Task WithPlayer(Action<EntityUid> test, string? prototype = null)
    {
        return Server.WaitAssertion(() =>
        {
            var player = SEntMan.SpawnEntity(prototype, MapCoordinates.Nullspace);
            try
            {
                test(player);
            }
            finally
            {
                SEntMan.DeleteEntity(player);
            }
        });
    }

    private static readonly MethodInfo ApplyTraitMethod = typeof(TraitSystem)
        .GetMethod("ApplyTrait", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new MissingMethodException(nameof(TraitSystem), "ApplyTrait");

    private void ApplyTrait(EntityUid player, ProtoId<TraitPrototype> trait)
    {
        ApplyTraitMethod.Invoke(SEntMan.System<TraitSystem>(), [player, SProtoMan.Index(trait)]);
    }

    private static readonly MethodInfo ValidateTraitsMethod = typeof(TraitSystem)
        .GetMethod("ValidateTraits", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new MissingMethodException(nameof(TraitSystem), "ValidateTraits");

    private HashSet<ProtoId<TraitPrototype>> ValidateTraits(EntityUid player, HashSet<ProtoId<TraitPrototype>> selected)
    {
        var disabled = new Dictionary<ProtoId<TraitPrototype>, List<string>>();
        return (HashSet<ProtoId<TraitPrototype>>)ValidateTraitsMethod.Invoke(SEntMan.System<TraitSystem>(),
            [player, selected, null, null, null, null, disabled])!;
    }

    private TraitConditionContext CreateConditionContext(
        EntityUid player,
        string? jobId = null,
        string? speciesId = null)
    {
        return new TraitConditionContext
        {
            Player = player,
            Session = null,
            EntMan = SEntMan,
            Proto = SProtoMan,
            CompFactory = SEntMan.ComponentFactory,
            LogMan = IoCManager.Resolve<ILogManager>(),
            JobId = jobId,
            SpeciesId = speciesId,
            StatusEffects = SEntMan.System<StatusEffectsSystem>(),
        };
    }
}
