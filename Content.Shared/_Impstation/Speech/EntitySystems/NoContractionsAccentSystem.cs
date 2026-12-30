using Content.Shared._Impstation.Speech.Components;
using Content.Shared.Speech.EntitySystems;

namespace Content.Shared._Impstation.Speech.EntitySystems;

// TODO: this accent was never implemented upstream (Impstation), so it currently leaves messages unchanged.
public sealed class NoContractionsAccentSystem : RelayAccentSystem<NoContractionsAccentComponent>;
