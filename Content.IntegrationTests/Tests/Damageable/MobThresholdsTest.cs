using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Utility;
using Content.Shared.Alert;
using Content.Shared.Mobs.Components;

namespace Content.IntegrationTests.Tests.Damageable;

public sealed class MobThresholdsTest : GameTest
{
    // Fish-edit - проверка прототипов не требует клиентской сессии
    public override PoolSettings PoolSettings => new() { Connected = false };

    [Test]
    [TestOf(typeof(MobThresholdsComponent))]
    [Description("Ensures every entity with mob thresholds has valid mob state configuration corresponding to some AlertPrototype.")]
    public async Task ValidateMobThresholds()
    {
        var protoMan = Pair.Server.ProtoMan;

        // Fish-start - один проход сохраняет проверку каждой сущности и собирает все ошибки сразу
        Assert.Multiple(() =>
        {
            foreach (var protoKey in GameDataScrounger.EntitiesWithComponent("MobThresholds"))
            {
                var proto = protoMan.Index(protoKey);
                var comp = (MobThresholdsComponent)proto.Components["MobThresholds"].Component;

                var alertStates = comp.StateAlertDict.Keys;
                foreach (var (_, state) in comp.Thresholds)
                {
                    Assert.That(alertStates, Does.Contain(state), $"{proto.ID} does not have an alert state for mob state {state}");
                }
            }
        });
        // Fish-end
    }
}
