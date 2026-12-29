using Content.Shared.Armor;
using Content.Shared.Damage.Events;
using Content.Shared.Inventory;

namespace Content.Shared._DV.Damage;

public sealed partial class StaminaMeleeResistanceSystem : EntitySystem
{

    [SubscribeLocalEvent]
    private void OnGetMeleeResistance(Entity<ArmorComponent> ent, ref InventoryRelayedEvent<BeforeStaminaDamageEvent> args)
    {
        if (args.Args.FromMelee)
            args.Args.Value *= ent.Comp.StaminaMeleeDamageCoefficient;
    }
}
