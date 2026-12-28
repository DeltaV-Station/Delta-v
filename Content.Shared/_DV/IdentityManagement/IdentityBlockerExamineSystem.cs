using Content.Shared.Examine;
using Content.Shared.IdentityManagement.Components;

namespace Content.Shared._DV.IdentityManagement;

public sealed partial class IdentityBlockerExamineSystem : EntitySystem
{

    [SubscribeLocalEvent]
    private void OnExamine(Entity<IdentityBlockerComponent> ent, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("identity-blocker-examine", ("coverage", (int)ent.Comp.Coverage)));
    }
}
