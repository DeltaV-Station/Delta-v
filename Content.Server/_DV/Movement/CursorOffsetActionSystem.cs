using Content.Shared._DV.Movement;
using Content.Shared.Camera;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;

namespace Content.Server._DV.Movement;

public sealed partial class CursorOffsetActionSystem : SharedCursorOffsetActionSystem
{
    [Dependency] private SharedContentEyeSystem _eye = default!;

    protected override void OnAction(Entity<CursorOffsetActionComponent> ent, ref CursorOffsetActionEvent args)
    {
        base.OnAction(ent, ref args);

        _eye.UpdatePvsScale(args.Performer);
    }

    [SubscribeLocalEvent]
    private void OnGetEyePvsScale(Entity<CursorOffsetActionComponent> entity,
        ref GetEyePvsScaleEvent args)
    {
        if (!TryComp(entity, out EyeCursorOffsetComponent? eyeCursorOffset) || !entity.Comp.Active)
            return;

        args.Scale += eyeCursorOffset.PvsIncrease;
    }
}
