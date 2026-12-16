using Content.Shared._DV.Clothing.Components;
using Content.Shared.Clothing.Components;
using Content.Shared.Verbs;

namespace Content.Shared.Clothing.EntitySystems;

public sealed partial class HideLayerClothingSystem
{
    private void InitializeToggle()
    {
        SubscribeLocalEvent<HideLayerClothingToggleComponent, GetVerbsEvent<AlternativeVerb>>(OnGetAlternativeVerb);
    }

    private void TrySetHideOverride(Entity<HideLayerClothingComponent, HideLayerClothingToggleComponent> ent, bool state)
    {
        ent.Comp2.Active = state;

        // try to get the wearer of the clothing
        if (TryComp(ent, out ClothingComponent? clothing)
            && clothing.InSlotFlag is { } slotFlag
            && clothing.Slots.HasFlag(slotFlag))
        {
            // update the layer state on the wearer
            var wearer = Transform(ent).ParentUid;
            SetLayerVisibility((ent, ent.Comp1, clothing), wearer, state);
        }

        Dirty(ent, ent.Comp2);
    }

    private void OnGetAlternativeVerb(Entity<HideLayerClothingToggleComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract)
            return;

        if (!TryComp<HideLayerClothingComponent>(ent, out var clothing))
            return;

        args.Verbs.Add(new AlternativeVerb
        {
            Text = ent.Comp.Active
                ? Loc.GetString("hidelayerclothing-component-toggle-on")
                : Loc.GetString("hidelayerclothing-component-toggle-off"),
            Act = () => TrySetHideOverride((ent.Owner, clothing, ent.Comp), !ent.Comp.Active),
            Priority = -1, // so that alt click works as before (mostly the justice helmet's power cell eject)
        });
    }

    private bool ShouldHideLayers(Entity<HideLayerClothingToggleComponent?> ent)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return true;

        return ent.Comp.Active;
    }
}
