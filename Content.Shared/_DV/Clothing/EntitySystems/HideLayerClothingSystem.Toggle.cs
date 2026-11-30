using Content.Shared._DV.Clothing.Components;
using Content.Shared.Clothing.Components;
using Content.Shared.Verbs;
using JetBrains.Annotations;

namespace Content.Shared.Clothing.EntitySystems;

public sealed partial class HideLayerClothingSystem
{
    private void InitializeToggle()
    {
        SubscribeLocalEvent<HideLayerClothingComponent, GetVerbsEvent<AlternativeVerb>>(OnGetAlternativeVerb);
    }

    [PublicAPI]
    public void SetHideOverride(Entity<HideLayerClothingComponent> ent, bool state)
    {
        if (!TryComp<HideLayerClothingToggleComponent>(ent, out var toggle))
            return;

        toggle.Active = state;

        // try to get the wearer of the clothing
        if (TryComp(ent, out ClothingComponent? clothing)
            && clothing.InSlotFlag is { } slotFlag
            && clothing.Slots.HasFlag(slotFlag))
        {
            // update the layer state on the wearer
            var wearer = Transform(ent).ParentUid;
            SetLayerVisibility((ent, ent.Comp, clothing), wearer, state);
        }

        Dirty(ent, toggle);
    }

    private void OnGetAlternativeVerb(Entity<HideLayerClothingComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract)
            return;

        // don't add the verb if we can't override
        if (!TryComp<HideLayerClothingToggleComponent>(ent, out var toggle))
            return;

        args.Verbs.Add(new AlternativeVerb
        {
            Text = toggle.Active
                ? Loc.GetString("hidelayerclothing-component-toggle-on")
                : Loc.GetString("hidelayerclothing-component-toggle-off"),
            Act = () => SetHideOverride(ent, !toggle.Active),
            Priority = -1, // so that alt click works as before (mostly the justice helmet's power cell eject)
        });
    }

    private bool ShouldHideLayers(EntityUid uid)
    {
        if (!TryComp<HideLayerClothingToggleComponent>(uid, out var toggle))
            return true;

        return toggle.Active;
    }
}
