#nullable enable
using System.Collections.Generic;
using System.Reflection;
using Content.IntegrationTests.Fixtures;
using Content.Server._DV.Traits;
using Content.Shared._DV.Traits;
using Content.Shared._DV.Traits.Conditions;
using Content.Shared._DV.Traits.Effects;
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

/// <summary>
/// Comprehensive integration tests for the trait system.
/// Tests all conditions, effects, and validation logic.
/// </summary>
[TestFixture]
[TestOf(typeof(TraitSystem))]
public sealed partial class TraitSystemTest : GameTest
{
    public override PoolSettings PoolSettings => PsDisconnected;

    [TestPrototypes]
    private const string Prototypes = @"
# Test Trait Categories
- type: traitCategory
  id: TestCategoryUnlimited
  name: trait-dysgraphia-name
  maxTraits: null
  maxPoints: null

- type: traitCategory
  id: TestCategoryLimited
  name: trait-dysgraphia-name
  maxTraits: 2
  maxPoints: 10

# Test Traits - Conditions
- type: trait
  id: TestTraitHasComp
  name: trait-dysgraphia-name
  description: trait-dysgraphia-name
  category: TestCategoryUnlimited
  cost: 0
  conditions:
  - !type:HasCompCondition
    component: Hunger
  effects:
  - !type:AddCompsEffect
    components:
    - type: Test


# Test Traits - Effects
- type: trait
  id: TestTraitAddComps
  name: trait-dysgraphia-name
  description: trait-dysgraphia-name
  category: TestCategoryUnlimited
  cost: 0
  effects:
  - !type:AddCompsEffect
    components:
    - type: Test
    - type: Hunger

- type: trait
  id: TestTraitOverrideComps
  name: trait-dysgraphia-name
  description: trait-dysgraphia-name
  category: TestCategoryUnlimited
  cost: 0
  effects:
  - !type:OverrideCompsEffect
    components:
    - type: Hunger

- type: trait
  id: TestTraitRemComps
  name: trait-dysgraphia-name
  description: trait-dysgraphia-name
  category: TestCategoryUnlimited
  cost: 0
  effects:
  - !type:RemCompsEffect
    components:
    - Hunger
    - Thirst

- type: trait
  id: TestTraitSpawnItem
  name: trait-dysgraphia-name
  description: trait-dysgraphia-name
  category: TestCategoryUnlimited
  cost: 0
  effects:
  - !type:SpawnItemInHandEffect
    item: Pen

# Test Traits - Validation
- type: trait
  id: TestTraitConflictA
  name: trait-dysgraphia-name
  description: trait-dysgraphia-name
  category: TestCategoryUnlimited
  cost: 0
  conflicts:
  - TestTraitConflictB
  effects:
  - !type:AddCompsEffect
    components:
    - type: Test

- type: trait
  id: TestTraitConflictB
  name: trait-dysgraphia-name
  description: trait-dysgraphia-name
  category: TestCategoryUnlimited
  cost: 0
  effects:
  - !type:AddCompsEffect
    components:
    - type: Test

- type: trait
  id: TestTraitLimited1
  name: trait-dysgraphia-name
  description: trait-dysgraphia-name
  category: TestCategoryLimited
  cost: 5
  effects:
  - !type:AddCompsEffect
    components:
    - type: Test

- type: trait
  id: TestTraitLimited2
  name: trait-dysgraphia-name
  description: trait-dysgraphia-name
  category: TestCategoryLimited
  cost: 5
  effects:
  - !type:AddCompsEffect
    components:
    - type: Test

- type: trait
  id: TestTraitFree
  name: trait-dysgraphia-name
  description: trait-dysgraphia-name
  category: TestCategoryLimited
  cost: 0
  effects:
  - !type:AddCompsEffect
    components:
    - type: Test

- type: trait
  id: TestTraitExpensive
  name: trait-dysgraphia-name
  description: trait-dysgraphia-name
  category: TestCategoryLimited
  cost: 6
  effects:
  - !type:AddCompsEffect
    components:
    - type: Test
";

    #region Condition Tests

    [RegisterComponent]
    private sealed partial class TestComponent : Component;

    [Test]
    public async Task HasCompConditionChecksPresenceAndInversion()
    {
        await Server.WaitAssertion(() =>
        {
            var player = SEntMan.SpawnEntity(null, MapCoordinates.Nullspace);
            var ctx = CreateContext(player);
            var condition = new HasCompCondition { Component = "Hunger" };

            Assert.Multiple(() =>
            {
                Assert.That(condition.Evaluate(ctx), Is.False, "Missing component should not match");
                SEntMan.AddComponent<HungerComponent>(player);
                Assert.That(condition.Evaluate(ctx), Is.True, "Present component should match");
                condition.Invert = true;
                Assert.That(condition.Evaluate(ctx), Is.False, "Inverted condition should reject a present component");
            });

            SEntMan.DeleteEntity(player);
        });
    }

    [Test]
    public async Task JobAndDepartmentConditions()
    {
        await Server.WaitAssertion(() =>
        {
            var player = SEntMan.SpawnEntity(null, MapCoordinates.Nullspace);
            var doctor = CreateContext(player, jobId: "MedicalDoctor");
            var officer = CreateContext(player, jobId: "SecurityOfficer");
            var job = new HasJobCondition { Job = "MedicalDoctor" };
            var department = new InDepartmentCondition { Department = "Medical" };

            Assert.Multiple(() =>
            {
                Assert.That(job.Evaluate(doctor), Is.True, "MedicalDoctor should match the required job");
                Assert.That(job.Evaluate(officer), Is.False, "SecurityOfficer should not match the required job");
                Assert.That(department.Evaluate(doctor), Is.True, "MedicalDoctor should belong to Medical");
                Assert.That(department.Evaluate(officer), Is.False, "SecurityOfficer should not belong to Medical");
            });

            SEntMan.DeleteEntity(player);
        });
    }

    [Test]
    public async Task SpeciesCondition()
    {
        await Server.WaitAssertion(() =>
        {
            var player = SEntMan.SpawnEntity(null, MapCoordinates.Nullspace);
            var condition = new IsSpeciesCondition { Species = "Human" };

            Assert.Multiple(() =>
            {
                Assert.That(condition.Evaluate(CreateContext(player, speciesId: "Human")), Is.True, "Human should match");
                Assert.That(condition.Evaluate(CreateContext(player, speciesId: "Vox")), Is.False, "Vox should not match");
            });

            SEntMan.DeleteEntity(player);
        });
    }

    #endregion

    #region Effect Tests

    [Test]
    public async Task AddCompsEffect_AddsComponents()
    {
        await Server.WaitAssertion(() =>
        {
            var player = SEntMan.SpawnEntity(null, MapCoordinates.Nullspace);
            Assert.That(SEntMan.HasComponent<HungerComponent>(player),
                Is.False,
                "Player should not start with HungerComponent");

            var trait = SProtoMan.Index(new ProtoId<TraitPrototype>("TestTraitAddComps"));
            var ctx = CreateEffectContext(player);

            foreach (var effect in trait.Effects)
            {
                effect.Apply(ctx);
            }

            Assert.That(SEntMan.HasComponent<HungerComponent>(player),
                Is.True,
                "AddCompsEffect should add HungerComponent");

            SEntMan.DeleteEntity(player);
        });
    }

    [Test]
    public async Task AddCompsEffect_DoesNotOverwrite()
    {
        await Server.WaitAssertion(() =>
        {
            var player = SEntMan.SpawnEntity(null, MapCoordinates.Nullspace);
            var hungerBefore = SEntMan.AddComponent<HungerComponent>(player);

            var trait = SProtoMan.Index(new ProtoId<TraitPrototype>("TestTraitAddComps"));
            var ctx = CreateEffectContext(player);

            foreach (var effect in trait.Effects)
            {
                effect.Apply(ctx);
            }

            var hungerAfter = SEntMan.GetComponent<HungerComponent>(player);
            Assert.That(hungerAfter,
                Is.SameAs(hungerBefore),
                "AddCompsEffect should not replace existing component instance");

            SEntMan.DeleteEntity(player);
        });
    }

    [Test]
    public async Task OverrideCompsEffect_OverwritesComponent()
    {
        await Server.WaitAssertion(() =>
        {
            var player = SEntMan.SpawnEntity(null, MapCoordinates.Nullspace);
            var hungerBefore = SEntMan.AddComponent<HungerComponent>(player);

            var trait = SProtoMan.Index(new ProtoId<TraitPrototype>("TestTraitOverrideComps"));
            var ctx = CreateEffectContext(player);

            foreach (var effect in trait.Effects)
            {
                effect.Apply(ctx);
            }

            var hungerAfter = SEntMan.GetComponent<HungerComponent>(player);
            Assert.That(hungerAfter,
                Is.Not.SameAs(hungerBefore),
                "OverrideCompsEffect should replace existing component instance");

            SEntMan.DeleteEntity(player);
        });
    }

    [Test]
    public async Task RemCompsEffect_RemovesComponents()
    {
        await Server.WaitAssertion(() =>
        {
            var player = SEntMan.SpawnEntity(null, MapCoordinates.Nullspace);
            SEntMan.AddComponent<HungerComponent>(player);
            SEntMan.AddComponent<ThirstComponent>(player);

            Assert.That(SEntMan.HasComponent<HungerComponent>(player),
                Is.True,
                "Player should start with HungerComponent");
            Assert.That(SEntMan.HasComponent<ThirstComponent>(player),
                Is.True,
                "Player should start with ThirstComponent");

            var trait = SProtoMan.Index(new ProtoId<TraitPrototype>("TestTraitRemComps"));
            var ctx = CreateEffectContext(player);

            foreach (var effect in trait.Effects)
            {
                effect.Apply(ctx);
            }

            Assert.That(SEntMan.HasComponent<HungerComponent>(player),
                Is.False,
                "RemCompsEffect should remove HungerComponent");
            Assert.That(SEntMan.HasComponent<ThirstComponent>(player),
                Is.False,
                "RemCompsEffect should remove ThirstComponent");

            SEntMan.DeleteEntity(player);
        });
    }

    [Test]
    public async Task SpawnItemInHandEffect_SpawnsItem()
    {
        await Server.WaitAssertion(() =>
        {
            var player = SEntMan.SpawnEntity("MobHuman", MapCoordinates.Nullspace);
            var handsSys = SEntMan.System<SharedHandsSystem>();
            var hands = SEntMan.GetComponent<HandsComponent>(player);

            Assert.That(handsSys.GetActiveItem((player, hands)), Is.Null, "Player should start with empty hands");

            var traitSys = SEntMan.System<TraitSystem>();
            var trait = SProtoMan.Index(new ProtoId<TraitPrototype>("TestTraitSpawnItem"));

            // We need to use reflection to call the private ApplyTrait method
            var method = typeof(TraitSystem).GetMethod("ApplyTrait",
                BindingFlags.NonPublic | BindingFlags.Instance);
            method?.Invoke(traitSys, new object[] { player, trait });

            var item = handsSys.GetActiveItem((player, hands));
            Assert.That(item, Is.Not.Null, "SpawnItemInHandEffect should spawn item in hand");

            SEntMan.DeleteEntity(player);
        });
    }

    #endregion

    #region Validation Tests

    [Test]
    public async Task RespectsConflicts()
    {
        await Server.WaitAssertion(() =>
        {
            var player = SEntMan.SpawnEntity(null, MapCoordinates.Nullspace);

            var validTraits = ValidateTraits(player, ["TestTraitConflictA", "TestTraitConflictB"]);

            Assert.Multiple(() =>
            {
                Assert.That(validTraits.Count, Is.EqualTo(1), "Only one conflicting trait should be valid");
                Assert.That(validTraits.Contains("TestTraitConflictA"), Is.True, "First trait should be kept");
                Assert.That(validTraits.Contains("TestTraitConflictB"),
                    Is.False,
                    "Conflicting trait should be rejected");
            });

            SEntMan.DeleteEntity(player);
        });
    }

    [Test]
    public async Task RespectsCategoryLimits()
    {
        await Server.WaitAssertion(() =>
        {
            var player = SEntMan.SpawnEntity(null, MapCoordinates.Nullspace);
            // The free third trait exceeds only the count limit. The expensive second
            // trait exceeds only the point limit. Both checks use the same category.
            var byCount = ValidateTraits(player, ["TestTraitLimited1", "TestTraitLimited2", "TestTraitFree"]);
            var byPoints = ValidateTraits(player, ["TestTraitLimited1", "TestTraitExpensive"]);

            Assert.Multiple(() =>
            {
                Assert.That(byCount, Has.Count.EqualTo(2), "Category should allow two traits at exactly 10 points");
                Assert.That(byCount.Contains("TestTraitFree"), Is.False, "Category should reject a third trait even if free");
                Assert.That(byPoints, Has.Count.EqualTo(1), "Category should reject a second trait exceeding 10 points");
            });

            SEntMan.DeleteEntity(player);
        });
    }

    [Test]
    public async Task ChecksConditionsOnSpawn()
    {
        await Server.WaitAssertion(() =>
        {
            var player = SEntMan.SpawnEntity(null, MapCoordinates.Nullspace);
            var withoutHunger = ValidateTraits(player, ["TestTraitHasComp"]);
            SEntMan.AddComponent<HungerComponent>(player);
            var withHunger = ValidateTraits(player, ["TestTraitHasComp"]);

            Assert.Multiple(() =>
            {
                Assert.That(withoutHunger.Contains("TestTraitHasComp"), Is.False, "Trait with unmet condition should be rejected");
                Assert.That(withHunger.Contains("TestTraitHasComp"), Is.True, "Trait with met condition should be valid");
            });

            SEntMan.DeleteEntity(player);
        });
    }

    #endregion

    #region Helper Methods

    private static readonly MethodInfo ValidateTraitsMethod = typeof(TraitSystem)
        .GetMethod("ValidateTraits", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new MissingMethodException(nameof(TraitSystem), "ValidateTraits");

    private HashSet<ProtoId<TraitPrototype>> ValidateTraits(EntityUid player, HashSet<ProtoId<TraitPrototype>> selected)
    {
        var disabled = new Dictionary<ProtoId<TraitPrototype>, List<string>>();
        return (HashSet<ProtoId<TraitPrototype>>)ValidateTraitsMethod.Invoke(SEntMan.System<TraitSystem>(),
            [player, selected, null, null, null, null, disabled])!;
    }

    private TraitConditionContext CreateContext(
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

    private TraitEffectContext CreateEffectContext(EntityUid player)
    {
        return new TraitEffectContext
        {
            Player = player,
            EntMan = SEntMan,
            Proto = SProtoMan,
            CompFactory = SEntMan.ComponentFactory,
            LogMan = IoCManager.Resolve<ILogManager>(),
            Transform = SEntMan.GetComponent<TransformComponent>(player),
            StatusEffects = SEntMan.System<StatusEffectsSystem>(),
        };
    }

    #endregion
}
