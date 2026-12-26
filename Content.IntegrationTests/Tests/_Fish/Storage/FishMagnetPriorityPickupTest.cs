using System.Collections.Generic;
using Content.IntegrationTests.Fixtures;
using Content.Shared._Fish.Storage;
using Content.Shared.Inventory;
using Content.Shared.Storage;
using Content.Shared.Storage.EntitySystems;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Fish.Storage;

/// <summary>
/// Магнит сумки для руды на заполненном контейнере подбирает только приоритетный предмет владельца.
/// </summary>
[TestFixture]
public sealed class FishMagnetPriorityPickupTest : GameTest
{
    private const string OreId = "FishMagnetPriorityTestOre";

    [TestPrototypes]
    private const string Prototypes = $@"
- type: entity
  parent: BaseItem
  id: {OreId}
  suffix: Fish
  components:
  - type: Tag
    tags:
    - Ore
";

    public override PoolSettings PoolSettings => new() { Connected = false };

    [Test]
    public async Task FullOreBag_MagnetPicksOnlyPriorityOre()
    {
        var server = Pair.Server;
        var map = await Pair.CreateTestMap();

        EntityUid user = default;
        EntityUid bag = default;
        EntityUid normalOre = default;
        EntityUid starredOre = default;
        var fillers = new List<EntityUid>();
        var equipped = false;
        var filled = false;
        var starred = false;
        var bagFullBeforeScan = false;

        await server.WaitPost(() =>
        {
            var storage = server.EntMan.System<SharedStorageSystem>();
            user = server.EntMan.SpawnEntity("MobHuman", map.GridCoords);
            bag = server.EntMan.SpawnEntity("OreBag", map.GridCoords);
            equipped = server.EntMan.System<InventorySystem>().TryEquip(user, bag, "belt", force: true);

            for (var i = 0; i < 64; i++)
            {
                var ore = server.EntMan.SpawnEntity(OreId, map.GridCoords);
                if (!storage.Insert(bag, ore, out _, user: user))
                {
                    server.EntMan.DeleteEntity(ore);
                    break;
                }

                fillers.Add(ore);
            }

            filled = fillers.Count > 0;
            bagFullBeforeScan = !storage.HasSpace(bag);

            normalOre = server.EntMan.SpawnEntity(OreId, map.GridCoords);
            starredOre = server.EntMan.SpawnEntity(OreId, map.GridCoords);
            starred = server.EntMan.System<FishItemPrioritySystem>().TryTogglePriority(user, starredOre);
        });

        // Сначала руда должна лечь на пол, затем магнит сканирует раз в секунду: 35 тиков при 30 Гц покрывают проход.
        await Pair.RunTicksSync(5);
        await Pair.RunTicksSync(35);

        await server.WaitAssertion(() =>
        {
            var containers = server.EntMan.System<SharedContainerSystem>();
            var storage = server.EntMan.System<SharedStorageSystem>();
            var normalInside = containers.TryGetContainingContainer(normalOre, out var normalContainer)
                && normalContainer.Owner == bag;
            var starredInside = containers.TryGetContainingContainer(starredOre, out var starredContainer)
                && starredContainer.Owner == bag;
            var displaced = 0;
            foreach (var filler in fillers)
            {
                if (!containers.TryGetContainingContainer(filler, out var fillerContainer)
                    || fillerContainer.Owner != bag)
                {
                    displaced++;
                    Assert.That(server.EntMan.EntityExists(filler), Is.True);
                }
            }

            Assert.That(equipped, Is.True);
            Assert.That(filled, Is.True);
            Assert.That(starred, Is.True);
            Assert.That(bagFullBeforeScan, Is.True);
            Assert.That(storage.HasSpace(bag), Is.False);
            Assert.That(normalInside, Is.False);
            Assert.That(starredInside, Is.True);
            Assert.That(displaced, Is.GreaterThan(0));
            Assert.That(server.EntMan.EntityExists(normalOre), Is.True);
            Assert.That(server.EntMan.GetComponent<StorageComponent>(bag).Container.ContainedEntities.Count,
                Is.EqualTo(fillers.Count));
        });
    }

    [Test]
    public async Task OreBag_WithSpace_MagnetPicksNormalOre()
    {
        var server = Pair.Server;
        var map = await Pair.CreateTestMap();

        EntityUid user = default;
        EntityUid bag = default;
        EntityUid ore = default;
        var equipped = false;

        await server.WaitPost(() =>
        {
            user = server.EntMan.SpawnEntity("MobHuman", map.GridCoords);
            bag = server.EntMan.SpawnEntity("OreBag", map.GridCoords);
            equipped = server.EntMan.System<InventorySystem>().TryEquip(user, bag, "belt", force: true);
            ore = server.EntMan.SpawnEntity(OreId, map.GridCoords);
        });

        await Pair.RunTicksSync(5);
        await Pair.RunTicksSync(35);

        await server.WaitAssertion(() =>
        {
            var containers = server.EntMan.System<SharedContainerSystem>();
            var inside = containers.TryGetContainingContainer(ore, out var container) && container.Owner == bag;

            Assert.That(equipped, Is.True);
            Assert.That(inside, Is.True);
        });
    }
}
