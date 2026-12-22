using Content.Shared.Interaction;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Utility;

namespace Content.Shared._DV.Pager;

public abstract partial class SharedPagerButtonSystem : EntitySystem
{
    [Dependency] private PageSenderSystem _pageSender = default!;
    [Dependency] private SharedAudioSystem _audio = default!;

    protected virtual string Location(Entity<PagerButtonComponent> ent)
    {
        return string.Empty;
    }

    protected virtual void AfterActivated(Entity<PagerButtonComponent> ent)
    {
    }

    [SubscribeLocalEvent]
    private void OnActivated(Entity<PagerButtonComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex)
            return;

        _audio.PlayPredicted(ent.Comp.PressSound, ent, args.User);
        _pageSender.Notify(ent.Owner, Loc.GetString(ent.Comp.PageMessage, ("location", FormattedMessage.RemoveMarkupPermissive(Location(ent)))));
        args.Handled = true;

        AfterActivated(ent);
    }
}
