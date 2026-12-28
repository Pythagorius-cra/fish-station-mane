using System;
using System.Reflection;
using Content.Shared.DeviceNetwork;
using Content.Shared.DeviceNetwork.Components;
using Content.Tests;
using Moq;
using NUnit.Framework;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;
using Robust.Shared.Map;
using Robust.Shared.Random;

namespace Content.Tests._Fish.DeviceNetwork;

[TestFixture]
public sealed class FishDeviceNetAddressTest : ContentUnitTest
{
    protected override Type[] ExtraComponents => new[] { typeof(DeviceNetworkComponent) };

    [Test]
    public void GenerateValidAddress_StuckRandom_AssignsUniqueAddresses()
    {
        var random = new Mock<IRobustRandom>();
        random.Setup(r => r.Next()).Returns(0);

        var entMan = IoCManager.Resolve<IEntityManager>();
        var firstUid = entMan.SpawnEntity(null, MapCoordinates.Nullspace);
        var secondUid = entMan.SpawnEntity(null, MapCoordinates.Nullspace);
        var first = entMan.AddComponent<DeviceNetworkComponent>(firstUid);
        var second = entMan.AddComponent<DeviceNetworkComponent>(secondUid);

        // Access разрешает тесту только чтение Address, поэтому сбрасываем поле рефлексией.
        var addressField = typeof(DeviceNetworkComponent).GetField(nameof(DeviceNetworkComponent.Address))!;
        addressField.SetValue(first, string.Empty);
        addressField.SetValue(second, string.Empty);

        var net = new DeviceNet(0, random.Object);
        Assert.That(net.Add((firstUid, first)), Is.True);
        Assert.That(net.Add((secondUid, second)), Is.True);
        Assert.That(first.Address, Is.Not.Empty);
        Assert.That(second.Address, Is.Not.Empty);
        Assert.That(first.Address, Is.Not.EqualTo(second.Address));
    }
}
