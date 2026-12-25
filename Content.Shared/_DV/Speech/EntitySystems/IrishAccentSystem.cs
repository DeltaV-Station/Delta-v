using Content.Shared._DV.Speech.Components;
using Content.Shared.Speech.EntitySystems;

namespace Content.Shared._DV.Speech.EntitySystems;

public sealed partial class IrishAccentSystem : RelayAccentSystem<IrishAccentComponent>
{
    [Dependency] private ReplacementAccentSystem _replacement = default!;

    // converts left word when typed into the right word.
    public override string Accentuate(string message, Entity<IrishAccentComponent>? ent = null)
    {
        return _replacement.ApplyReplacements(message, "irish", ent?.Owner);
    }
}
