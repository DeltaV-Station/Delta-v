using Content.Shared._ES.Physics.PreventCollide.Components;
using Robust.Shared.Physics.Events;

namespace Content.Shared._ES.Physics.PreventCollide;

public sealed partial class ESPreventCollideSystem : EntitySystem
{
    /// <inheritdoc/>
    public override void Initialize()
    {
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<ESPreventCollideComponent> ent, ref ComponentShutdown args)
    {
        foreach (var uid in ent.Comp.Entities)
        {
            if (!TryComp<ESPreventCollideMarkerComponent>(uid, out var comp))
                continue;
            comp.Entities.Remove(ent);

            if (comp.Entities.Count == 0)
            {
                RemComp(uid, comp);
            }
            else
            {
                Dirty(uid, comp);
            }
        }
    }

    [SubscribeLocalEvent]
    private void OnMarkerShutdown(Entity<ESPreventCollideMarkerComponent> ent, ref ComponentShutdown args)
    {
        foreach (var uid in ent.Comp.Entities)
        {
            if (!TryComp<ESPreventCollideComponent>(uid, out var comp))
                continue;
            comp.Entities.Remove(ent);

            if (comp.Entities.Count == 0)
            {
                RemComp(uid, comp);
            }
            else
            {
                Dirty(uid, comp);
            }
        }
    }

    [SubscribeLocalEvent]
    private void OnPreventCollide(Entity<ESPreventCollideComponent> ent, ref PreventCollideEvent args)
    {
        if (args.Cancelled)
            return;

        if (ent.Comp.Entities.Contains(args.OtherEntity))
            args.Cancelled = true;
    }

    /// <summary>
    /// Prevents two entities from colliding with each other
    /// </summary>
    /// <param name="primary"></param>
    /// <param name="collider"></param>
    public void PreventCollide(EntityUid primary, EntityUid? collider)
    {
        if (!collider.HasValue || TerminatingOrDeleted(collider) || EntityManager.IsQueuedForDeletion(collider.Value))
            return;

        var preventComp = EnsureComp<ESPreventCollideComponent>(collider.Value);
        preventComp.Entities.Add(primary);
        Dirty(collider.Value, preventComp);

        var markerComp = EnsureComp<ESPreventCollideMarkerComponent>(primary);
        markerComp.Entities.Add(collider.Value);
        Dirty(primary, markerComp);
    }
}
