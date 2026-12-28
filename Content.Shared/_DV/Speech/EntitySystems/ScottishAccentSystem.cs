using Content.Shared._DV.Speech.Components;
using Content.Shared.Speech.EntitySystems;

namespace Content.Shared._DV.Speech.EntitySystems;

public sealed partial class ScottishAccentSystem : RelayAccentSystem<ScottishAccentComponent>
{
    [Dependency] private ReplacementAccentSystem _replacement = default!;

    // converts left word when typed into the right word.
    public override string Accentuate(string message, Entity<ScottishAccentComponent>? ent = null)
    {
        return _replacement.ApplyReplacements(message, "scottish", ent?.Owner);
    }
}
