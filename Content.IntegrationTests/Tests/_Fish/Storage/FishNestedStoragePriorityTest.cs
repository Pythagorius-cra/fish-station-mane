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
/// Приоритет предметов во вложенном хранилище: аптечка внутри рюкзака принадлежит владельцу рюкзака.
/// </summary>
[TestFixture]
public sealed class FishNestedStoragePriorityTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = false };

    [Test]
    public async Task NestedMedkit_PriorityItemDisplacesNormal()
    {
        var server = Pair.Server;
        var map = await Pair.CreateTestMap();

        EntityUid user = default;
        EntityUid backpack = default;
        EntityUid medkit = default;
        EntityUid incoming = default;
        var fillers = new List<EntityUid>();
        var equipped = false;
        var medkitInserted = false;
        var starred = false;
        var inserted = false;
        var ownerFound = false;
        EntityUid? owner = null;
        var incomingInside = false;
        var displacedCount = 0;
        var countAfter = 0;

        await server.WaitPost(() =>
        {
            var storage = server.EntMan.System<SharedStorageSystem>();
            var containers = server.EntMan.System<SharedContainerSystem>();
            var priority = server.EntMan.System<FishItemPrioritySystem>();

            user = server.EntMan.SpawnEntity("MobHuman", map.GridCoords);
            backpack = server.EntMan.SpawnEntity("ClothingBackpack", map.GridCoords);
            equipped = server.EntMan.System<InventorySystem>().TryEquip(user, backpack, "back", force: true);

            medkit = server.EntMan.SpawnEntity("Medkit", map.GridCoords);
            medkitInserted = storage.Insert(backpack, medkit, out _, user: user);

            // Заполняем аптечку обычными отвёртками, пока сетка не кончится.
            for (var i = 0; i < 32; i++)
            {
                var item = server.EntMan.SpawnEntity("Screwdriver", map.GridCoords);
                if (!storage.Insert(medkit, item, out _, user: user))
                {
                    server.EntMan.DeleteEntity(item);
                    break;
                }

                fillers.Add(item);
            }

            incoming = server.EntMan.SpawnEntity("Screwdriver", map.GridCoords);
            starred = priority.TryTogglePriority(user, incoming);
            inserted = storage.Insert(medkit, incoming, out _, user: user);

            ownerFound = priority.TryGetPriorityOwner(medkit, user, out owner);
            incomingInside = containers.TryGetContainingContainer(incoming, out var incomingContainer)
                && incomingContainer.Owner == medkit;
            countAfter = server.EntMan.GetComponent<StorageComponent>(medkit).Container.ContainedEntities.Count;

            foreach (var filler in fillers)
            {
                if (!containers.TryGetContainingContainer(filler, out var fillerContainer)
                    || fillerContainer.Owner != medkit)
                {
                    displacedCount++;
                    if (!server.EntMan.EntityExists(filler))
                        displacedCount = -1;
                }
            }
        });

        await server.WaitAssertion(() =>
        {
            Assert.That(equipped, Is.True);
            Assert.That(medkitInserted, Is.True);
            Assert.That(fillers, Is.Not.Empty);
            Assert.That(starred, Is.True);
            Assert.That(ownerFound, Is.True);
            Assert.That(owner, Is.EqualTo(user));
            Assert.That(inserted, Is.True);
            Assert.That(incomingInside, Is.True);
            Assert.That(displacedCount, Is.GreaterThan(0));
            Assert.That(countAfter, Is.EqualTo(fillers.Count));
            Assert.That(server.EntMan.System<FishItemPrioritySystem>().IsPriority(user, incoming), Is.True);
        });
    }

    [Test]
    public async Task NestedMedkit_NormalItemDoesNotDisplacePriority()
    {
        var server = Pair.Server;
        var map = await Pair.CreateTestMap();

        EntityUid user = default;
        EntityUid backpack = default;
        EntityUid medkit = default;
        EntityUid starred = default;
        EntityUid incoming = default;
        var equipped = false;
        var medkitInserted = false;
        var starredInserted = false;
        var toggled = false;
        var inserted = true;
        var starredInside = false;

        await server.WaitPost(() =>
        {
            var storage = server.EntMan.System<SharedStorageSystem>();
            var containers = server.EntMan.System<SharedContainerSystem>();
            var priority = server.EntMan.System<FishItemPrioritySystem>();

            user = server.EntMan.SpawnEntity("MobHuman", map.GridCoords);
            backpack = server.EntMan.SpawnEntity("ClothingBackpack", map.GridCoords);
            equipped = server.EntMan.System<InventorySystem>().TryEquip(user, backpack, "back", force: true);

            medkit = server.EntMan.SpawnEntity("Medkit", map.GridCoords);
            medkitInserted = storage.Insert(backpack, medkit, out _, user: user);

            starred = server.EntMan.SpawnEntity("Screwdriver", map.GridCoords);
            starredInserted = storage.Insert(medkit, starred, out _, user: user);
            toggled = priority.TryTogglePriority(user, starred);

            for (var i = 0; i < 32; i++)
            {
                var item = server.EntMan.SpawnEntity("Screwdriver", map.GridCoords);
                if (!storage.Insert(medkit, item, out _, user: user))
                {
                    server.EntMan.DeleteEntity(item);
                    break;
                }
            }

            incoming = server.EntMan.SpawnEntity("Screwdriver", map.GridCoords);
            inserted = storage.Insert(medkit, incoming, out _, user: user);
            starredInside = containers.TryGetContainingContainer(starred, out var container)
                && container.Owner == medkit;
        });

        await server.WaitAssertion(() =>
        {
            Assert.That(equipped, Is.True);
            Assert.That(medkitInserted, Is.True);
            Assert.That(starredInserted, Is.True);
            Assert.That(toggled, Is.True);
            Assert.That(inserted, Is.False);
            Assert.That(starredInside, Is.True);
            Assert.That(server.EntMan.EntityExists(incoming), Is.True);
        });
    }
}
