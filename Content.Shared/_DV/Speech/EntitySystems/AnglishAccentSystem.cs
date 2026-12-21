using Content.Shared._DV.Speech.Components;
using Content.Shared.Speech.EntitySystems;

namespace Content.Shared._DV.Speech.EntitySystems;

/// <summary>
/// System that replaces certain vocabulary to be similar to Anglish.
/// </summary>
public sealed partial class AnglishAccentSystem : RelayAccentSystem<AnglishAccentComponent>
{
    [Dependency] private ReplacementAccentSystem _replacement = default!;

    public override string Accentuate(string message, Entity<AnglishAccentComponent>? ent = null)
    {
        return _replacement
            .ApplyReplacements(message, "anglish", ent?.Owner)
            .Replace("th", "þ")
            .Replace("Th", "Þ")
            .Replace("TH", "Þ");
    }
}
