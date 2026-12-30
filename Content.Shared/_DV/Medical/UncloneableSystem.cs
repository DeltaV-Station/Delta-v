using Content.Shared._DV.Traits.Assorted;
using Content.Shared.Cloning.Events;
using JetBrains.Annotations;

namespace Content.Shared._DV.Medical;

public sealed partial class UncloneableSystem : EntitySystem
{
    [PublicAPI]
    public bool IsUncloneable(Entity<UncloneableComponent?> entity)
    {
        if (!Resolve(entity, ref entity.Comp, false))
            return false;

        return true;
    }

    [SubscribeLocalEvent]
    private void OnCloningAttempt(Entity<UncloneableComponent> ent, ref CloningAttemptEvent args)
    {
        args.Cancelled = true;
    }
}
