using Content.Shared.UserInterface;
using Content.Shared.Whitelist;
using Content.Shared._DEN.QuickConstruction.Components;
using Content.Shared._DEN.QuickConstruction.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Shared._DEN.QuickConstruction;

public sealed partial class QuickConstructionUserInterfaceSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _prototypeManager = default!;
    [Dependency] private EntityWhitelistSystem _whitelistSystem = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<QuickConstructableComponent, ActivatableUIOpenAttemptEvent>(OnUIOpenAttempt);
    }

    // Check if menu will actually show. If not, see if we can do any other actions.
    private void OnUIOpenAttempt(Entity<QuickConstructableComponent> ent, ref ActivatableUIOpenAttemptEvent args)
    {
        // Delta V - Simplify and improve readability of this function
        var visited = new HashSet<ProtoId<QuickConstructionCategoryPrototype>>();
        var pending = new Queue<ProtoId<QuickConstructionCategoryPrototype>>();
        pending.Enqueue(ent.Comp.Category);
        // try and find an entry that indicates the menu will show
        while (pending.TryDequeue(out var categoryId))
        {
            if (!visited.Add(categoryId) || !_prototypeManager.TryIndex(categoryId, out var category))
                continue;

            foreach (var entry in category.ConstructionEntries)
            {
                // we can build something that the menu will show, so all good
                if (_prototypeManager.TryIndex(entry, out var construction)
                    && _whitelistSystem.IsWhitelistPassOrNull(construction.EntityWhitelist, args.User))
                    return;
            }

            foreach (var sub in category.CategoryEntries)
            {
                pending.Enqueue(sub);
            }
        }
        // End Delta V

        // you can't build anything. so sad ;-;
        args.Cancel();
    }
}
