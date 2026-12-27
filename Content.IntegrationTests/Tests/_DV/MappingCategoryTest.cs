using Content.IntegrationTests.Fixtures;
using Content.Server._DV.Mapping;
using Robust.Shared.ContentPack;
using Robust.Shared.EntitySerialization;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Log;
using Robust.Shared.Serialization.Markdown.Mapping;
using Robust.Shared.Serialization.Markdown.Value;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._DV;

/// <summary>
/// Checks that every mapped entity with <see cref="MappingCategoriesComponent"/> is allowed to be mapped.
/// </summary>
public sealed class MappingCategoryTest : GameTest
{
    public override PoolSettings PoolSettings => PsDisconnected;

    [Test]
    public async Task NonGameMapsLoadableTest()
    {
        var resMan = Server.ResolveDependency<IResourceManager>();
        var mapLoader = SEntMan.System<MapLoaderSystem>();
        var catSys = SEntMan.System<MappingCategoriesSystem>();
        var mapSys = SEntMan.System<SharedMapSystem>();
        var sawmill = Server.ResolveDependency<ILogManager>().GetSawmill("mapping_categories");

        await Server.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                foreach (var map in resMan.ContentFindFiles(new ResPath("/Maps")))
                {
                    if (map.Extension != "yml" || map.Filename.StartsWith(".", StringComparison.Ordinal))
                        continue;

                    var path = map.ToRootedPath().ToString();
                    if (path.StartsWith("/Maps/Test/", StringComparison.Ordinal) ||
                        path.StartsWith("/Maps/Shuttles/AdminSpawn", StringComparison.Ordinal))
                        continue;

                    // don't parsse this twice and reuse the already parsed YAML for loading
                    if (!mapLoader.TryReadFile(map, out var data))
                    {
                        Assert.Fail($"Failed to read map file {path}");
                        continue;
                    }

                    var meta = data.Get<MappingDataNode>("meta");
                    if (!meta.TryGet<ValueDataNode>("category", out var node))
                    {
                        sawmill.Warning($"Map {map} is missing a category, skipping it.");
                        continue;
                    }

                    if (!Enum.TryParse<FileCategory>(node.Value, out var category))
                    {
                        Assert.Fail($"Category for {path} is invalid");
                        continue;
                    }

                    // only grids and other non-map files need a destination map
                    EntityUid? destination = null;
                    var opts = new MapLoadOptions();
                    if (category != FileCategory.Map)
                    {
                        destination = mapSys.CreateMap(out var mapId);
                        opts.MergeMap = mapId;
                    }

                    if (!mapLoader.TryLoadGeneric(data, path, out var result, opts))
                    {
                        SEntMan.DeleteEntity(destination);
                        Assert.Fail($"Failed to load map {path}");
                        continue;
                    }

                    var allowed = catSys.GetAllowedCategories(path);
                    var query = SEntMan.EntityQueryEnumerator<MappingCategoriesComponent>();
                    while (query.MoveNext(out var uid, out var comp))
                    {
                        if (!catSys.CanMap((uid, comp), allowed))
                            Assert.Fail($"Entity {SEntMan.ToPrettyString(uid)} cannot be mapped on {path}");
                    }

                    foreach (var uid in result.Maps)
                    {
                        SEntMan.DeleteEntity(uid);
                    }

                    SEntMan.DeleteEntity(destination);
                }
            });
        });

        await Server.WaitRunTicks(1);
    }
}
