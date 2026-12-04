using System.ComponentModel;
using System.Linq;
using Content.Client.Construction;
using Content.Client.UserInterface.Controls;
using Content.Shared._DEN.QuickConstruction.Components;
using Content.Shared._DEN.QuickConstruction.Prototypes;
using Content.Shared.Construction.Prototypes;
using Content.Shared.Whitelist;
using JetBrains.Annotations;
using Robust.Client.Placement;
using Robust.Client.UserInterface;
using Robust.Shared.Collections;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;
using Robust.Shared.Toolshed.TypeParsers;

namespace Content.Client._DEN.QuickConstruction.UI;

[UsedImplicitly]
public sealed partial class QuickConstructionBoundUserInterface : BoundUserInterface
{
    [Dependency] private readonly IPrototypeManager _prototypeManager = default!; // Delta V - Readonly due to older engine version
    [Dependency] private readonly IPlacementManager _placementMan = default!; // Delta V - Readonly due to older engine version

    private readonly ConstructionSystem _constructionSystem; // Delta V - Inject construction system
    private readonly EntityWhitelistSystem _whitelistSystem;

    private SimpleRadialMenu? _menu;

    public QuickConstructionBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
        IoCManager.InjectDependencies(this);
        _constructionSystem = EntMan.System<ConstructionSystem>(); // Delta V - Inject construction system
        _whitelistSystem = EntMan.System<EntityWhitelistSystem>();
    }

    protected override void Open()
    {
        base.Open();

        if (!EntMan.TryGetComponent<QuickConstructableComponent>(Owner, out var quickConstructable)
            || !_prototypeManager.TryIndex(quickConstructable.Category, out var prototype))
        {
            Close(); // Delta V - close before return
            return;
        }
        // Delta V - Function changed from ConvertToButtons to CreateMenuButtons, and args from categoryEntries + constructionEntries to quickConstructable.Category
        var models = CreateCategoryButtons(quickConstructable.Category);
        // End Delta v

        if (!models.Any())
        {
            Close(); // Delta V - close before return
            return;
        }

        _menu = this.CreateWindow<SimpleRadialMenu>();
        _menu.Track(Owner);
        _menu.SetButtons(models);
        _menu.OpenOverMouseScreenPosition();
    }

    // Delta V - Separate ConvertToButtons into two functions: CreateMenuButtons and CreateConstructionButtons
    // Recursive behaviour was removed in favour of the two-pass approach
    private IEnumerable<RadialMenuOptionBase> CreateCategoryButtons(
        ProtoId<QuickConstructionCategoryPrototype> topCategory)
    {
        // we go in two passes: first pass we go forward, iterating out the categories breadth first and flattening them into a list of categories by depth
        // second pass, we go in reverse, converting the categories into their menu options and rebuilding the tree as a radial menu
        // the reason we need these two passes is that nested layers don't support adding new buttons after instantiation
        // so we can't create category buttons before iterating out their sub-options

        // our flat list of categories, starting with our top-level category
        var categoryEntries = new List<ProtoId<QuickConstructionCategoryPrototype>> { topCategory };

        // map our completed menu options to their prototype ID
        var categoryMapping = new Dictionary<ProtoId<QuickConstructionCategoryPrototype>, List<RadialMenuOptionBase>>();

        // first pass
        var categoryIndex = 0;
        while (categoryIndex < categoryEntries.Count)
        {
            if (categoryMapping.ContainsKey(categoryEntries[categoryIndex])
                || !_prototypeManager.TryIndex(categoryEntries[categoryIndex], out var categoryProto))
                continue;
            
            // add category to dictionary so we can check if it exists. we only want one of each category in the whole tree
            categoryMapping[categoryEntries[categoryIndex]] = new();

            foreach (var subcategory in categoryProto.CategoryEntries)
            {
                categoryEntries.Add(subcategory);
            }
            categoryIndex++;
        }

        // second pass
        foreach (var categoryId in categoryEntries.AsEnumerable().Reverse())
        {
            if (!_prototypeManager.TryIndex(categoryId, out var categoryProto))
                continue;

            categoryMapping[categoryId] = CreateConstructionButtons(categoryProto.ConstructionEntries);

            foreach (var subcategory in categoryProto.CategoryEntries)
            {
                if (!_prototypeManager.TryIndex(subcategory, out var subcategoryProto)
                    || !categoryMapping.TryGetValue(subcategory, out var subcategoryButtons))
                    continue;

                categoryMapping[categoryId].Add(new RadialMenuNestedLayerOption(subcategoryButtons)
                {
                    IconSpecifier = RadialMenuIconSpecifier.With(subcategoryProto.Icon),
                    ToolTip = subcategoryProto.Name == null ? subcategoryProto.Name : Loc.GetString(subcategoryProto.Name) // tooltip can be null for e.g. top level category
                });
            }
        }

        return categoryMapping[topCategory];
    }

    List<RadialMenuOptionBase> CreateConstructionButtons(List<ProtoId<ConstructionPrototype>> constructionEntries)
    {
        var constructionButtons = new List<RadialMenuOptionBase>();
        foreach (var constructionEntry in constructionEntries)
        {
            if (!_prototypeManager.TryIndex(constructionEntry, out var prototype)
                || !_constructionSystem.TryGetRecipePrototype(constructionEntry, out var recipePrototypeId) // Delta V - Inject construction system
                || !_prototypeManager.TryIndex(recipePrototypeId, out var recipePrototype))
                continue;

            // check for entity whitelist
            if (PlayerManager.LocalSession == null
                    || PlayerManager.LocalEntity == null
                    || _whitelistSystem.IsWhitelistFail(prototype.EntityWhitelist, PlayerManager.LocalEntity.Value))
            {
                continue;
            }

            var topLevelActionOption = new RadialMenuActionOption<ConstructionPrototype>(HandlePlacement, prototype)
            {
                IconSpecifier = RadialMenuIconSpecifier.With(recipePrototype),
                ToolTip = prototype.Name
            };
            constructionButtons.Add(topLevelActionOption);
        }
        return constructionButtons;
    }
    // End Delta V

    private void HandlePlacement(ConstructionPrototype proto)
    {
        if (proto.Type == ConstructionType.Item)
        {
            _constructionSystem.TryStartItemConstruction(proto.ID);  // Delta V - Inject construction system
            return;
        }

        _placementMan.BeginPlacing(new PlacementInformation
        {
            IsTile = false,
            PlacementOption = proto.PlacementMode,
        },
        new ConstructionPlacementHijack(_constructionSystem, proto)); // Delta v - Remove '_constructionSystem' arg once upstream commit ad45661 is merged

        _menu?.Close();
    }
}
