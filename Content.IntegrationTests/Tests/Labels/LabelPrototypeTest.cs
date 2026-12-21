using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Utility;
using Content.Shared.Labels.Components;

namespace Content.IntegrationTests.Tests.Labels;

public sealed class LabelPrototypeTest : GameTest
{
    // Fish-edit - проверка прототипов не требует клиентской сессии
    public override PoolSettings PoolSettings => new() { Connected = false };

    [Test]
    [TestOf(typeof(LabelComponent))]
    [Description("Ensures entity prototypes do not set LabelComponent.CurrentLabel directly.")]
    public async Task CurrentLabelNotSetInPrototype()
    {
        var protoMan = Pair.Server.ProtoMan;

        // Fish-start - один проход по всем прототипам вместо отдельного кейса на каждую сущность
        using (Assert.EnterMultipleScope())
        {
            foreach (var protoKey in GameDataScrounger.EntitiesWithComponent("Label"))
            {
                var proto = protoMan.Index(protoKey);
                var comp = (LabelComponent)proto.Components["Label"].Component;

                Assert.That(comp.CurrentLabel, Is.Null.Or.Empty,
                    $"Prototype {proto.ID} sets LabelComponent.CurrentLabel directly. Use LabelComponent.LocalizedLabel instead.");
            }
        }
        // Fish-end
    }
}
