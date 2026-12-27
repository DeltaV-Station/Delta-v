#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Utility;
using Content.Server._DV.Planet;
using Content.Server._DV.Station.Components;
using Content.Server._DV.Station.Systems;
using Content.Server.Station.Systems;
using Content.Shared._DV.CCVars;
using Content.Shared._DV.Planet;
using Content.Shared.Atmos.Components;
using Content.Shared.Maps;
using Content.Shared.Parallax.Biomes;
using Content.Shared.Station;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._DV;

/// <summary>
/// Covers planet maps (<see cref="PlanetSystem"/>) and the station planets that load them (<see cref="StationPlanetSpawnerSystem"/>)
/// Every other test runs with <see cref="DCCVars.StationPlanetsEnabled"/> off, so this is the only place they get loaded
/// </summary>
[TestOf(typeof(PlanetSystem)), TestOf(typeof(StationPlanetSpawnerSystem))]
public sealed class PlanetTest : GameTest
{
    public override PoolSettings PoolSettings => new();

    private const string TestMapId = "PlanetTestMap";

    [TestPrototypes]
    private const string Prototypes = $@"
- type: gameMap
  id: {TestMapId}
  minPlayers: 0
  mapName: {TestMapId}
  mapPath: /Maps/Test/empty.yml
  stations:
    Station:
      stationProto: TestStation
      components:
      - type: StationPlanetSpawner
        planet: Lavaland
        gridPath: /Maps/_DV/Nonstations/lavaland_mining_base.yml
";

    private static readonly string[] Planets = GameDataScrounger.PrototypesOfKind<PlanetPrototype>();

    [SidedDependency(Side.Server)] private IMapManager _mapMan = default!;
    [SidedDependency(Side.Server)] private PlanetSystem _planet = default!;
    [SidedDependency(Side.Server)] private SharedMapSystem _map = default!;
    [SidedDependency(Side.Server)] private StationSystem _station = default!;

    [Test]
    [TestCaseSource(nameof(Planets))]
    [Description("Ensures every planet prototype spawns an initialized map with its biome, atmosphere, name and added components.")]
    [RunOnSide(Side.Server)]
    public void SpawnPlanetTest(string id)
    {
        var proto = SProtoMan.Index<PlanetPrototype>(id);
        var map = _planet.SpawnPlanet(id);

        Assert.Multiple(() =>
        {
            Assert.That(_map.IsInitialized(map), Is.True);
            Assert.That(SEntMan.HasComponent<BiomeComponent>(map), Is.True, "Planet has no biome.");
            Assert.That(SEntMan.HasComponent<MapAtmosphereComponent>(map), Is.True, "Planet has no atmosphere.");
            Assert.That(SEntMan.GetComponent<MetaDataComponent>(map).EntityName, Is.EqualTo(Loc.GetString(proto.MapName)));

            foreach (var name in proto.AddedComponents?.Keys ?? Enumerable.Empty<string>())
            {
                var type = SEntMan.ComponentFactory.GetRegistration(name).Type;
                Assert.That(SEntMan.HasComponent(map, type), Is.True, $"Planet is missing added component {name}.");
            }
        });

        SEntMan.DeleteEntity(map);
    }

    [Test]
    [Description("Ensures every station planet a game map can spawn loads its planet with its grid on it.")]
    [RunOnSide(Side.Server)]
    public void StationPlanetsLoadTest()
    {
        // Every game map's station planet, deduplicated: most maps share the same one.
        var spawners = new Dictionary<(ProtoId<PlanetPrototype>, ResPath), List<string>>();
        foreach (var gameMap in SProtoMan.EnumeratePrototypes<GameMapPrototype>())
        {
            foreach (var config in gameMap.Stations.Values)
            {
                if (GetSpawner(config) is not { GridPath: { } path } spawner)
                    continue;

                var key = (spawner.Planet, path);
                if (!spawners.TryGetValue(key, out var maps))
                    spawners[key] = maps = new List<string>();

                maps.Add(gameMap.ID);
            }
        }

        Assert.That(spawners, Is.Not.Empty, "No game map has a station planet.");

        Assert.Multiple(() =>
        {
            foreach (var ((planet, path), maps) in spawners)
            {
                var usedBy = $"{planet} with {path}, used by {string.Join(", ", maps)}";
                var loaded = _planet.LoadPlanet(planet, path);
                Assert.That(loaded, Is.Not.Null, $"Failed to load {usedBy}.");
                if (loaded is not { } map)
                    continue;

                Assert.That(_map.IsInitialized(map), Is.True, $"Planet map is not initialized: {usedBy}.");

                var mapId = SEntMan.GetComponent<MapComponent>(map).MapId;
                // The planet map is a grid itself, so we leave it out
                var grids = _mapMan.GetAllGrids(mapId).Where(grid => grid.Owner != map).ToList();
                Assert.That(grids, Has.Count.EqualTo(1), $"Expected exactly one grid on {usedBy}.");
                Assert.That(grids.All(grid => SEntMan.GetComponent<TransformComponent>(grid).ChildCount > 0),
                    Is.True,
                    $"Grid on {usedBy} has no entities.");

                SEntMan.DeleteEntity(map);
            }
        });
    }

    [Test]
    [EnsureCVar(Side.Server, typeof(DCCVars), nameof(DCCVars.StationPlanetsEnabled), true)]
    [Description("Ensures a station loads its planet on mapinit and deletes it again when the station goes away.")]
    public async Task StationPlanetLifecycleTest()
    {
        EntityUid station;
        EntityUid planet = default;

        await Server.WaitAssertion(() =>
        {
            station = _station.InitializeNewStation(GetTestConfig(), null, TestMapId);

            var spawner = SEntMan.GetComponent<StationPlanetSpawnerComponent>(station);
            Assert.That(spawner.Map, Is.Not.Null, "Station did not load its planet.");
            planet = spawner.Map!.Value;

            Assert.That(SEntMan.EntityExists(planet), Is.True);
            Assert.That(_map.IsInitialized(planet), Is.True);
            Assert.That(SEntMan.HasComponent<BiomeComponent>(planet), Is.True);

            SEntMan.DeleteEntity(station);
        });

        // The planet is queued for deletion, so it goes away at the end of the tick
        await Server.WaitRunTicks(1);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.Deleted(planet), Is.True, "Planet was not deleted along with its station.");
        });
    }

    [Test]
    [EnsureCVar(Side.Server, typeof(DCCVars), nameof(DCCVars.StationPlanetsEnabled), false)]
    [Description("Ensures stations skip loading their planet while station planets are disabled.")]
    [RunOnSide(Side.Server)]
    public void StationPlanetDisabledTest()
    {
        var station = _station.InitializeNewStation(GetTestConfig(), null, TestMapId);

        Assert.That(SEntMan.GetComponent<StationPlanetSpawnerComponent>(station).Map, Is.Null);

        SEntMan.DeleteEntity(station);
    }

    private StationConfig GetTestConfig()
    {
        return SProtoMan.Index<GameMapPrototype>(TestMapId).Stations["Station"];
    }

    /// <summary>
    /// Gets the station planet a station config spawns: the config's own override if it has one, else the station prototype's
    /// </summary>
    private StationPlanetSpawnerComponent? GetSpawner(StationConfig config)
    {
        var factory = SEntMan.ComponentFactory;
        var name = factory.GetComponentName<StationPlanetSpawnerComponent>();
        if (config.StationComponentOverrides.TryGetValue(name, out var entry))
            return (StationPlanetSpawnerComponent) entry.Component;

        return SProtoMan.Index(config.StationPrototype).TryGetComponent<StationPlanetSpawnerComponent>(out var comp, factory)
            ? comp
            : null;
    }
}
