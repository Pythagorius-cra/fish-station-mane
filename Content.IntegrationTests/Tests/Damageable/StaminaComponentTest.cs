using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Utility;
using Content.Shared.Damage.Components;
using Content.Shared.FixedPoint;

namespace Content.IntegrationTests.Tests.Damageable;

public sealed class StaminaComponentTest : GameTest
{
    // Fish-edit - проверка прототипов не требует клиентской сессии
    public override PoolSettings PoolSettings => new() { Connected = false };

    [Test]
    [TestOf(typeof(StaminaComponent))]
    [Description("Ensures every entity with Stamina has a valid stamina configuration.")]
    public async Task ValidateStamina()
    {
        var protoMan = Pair.Server.ProtoMan;

        // Fish-start - один проход сохраняет проверку каждой сущности со стаминой
        await Pair.Server.WaitAssertion(() =>
        {
            using (Assert.EnterMultipleScope())
            {
                foreach (var protoKey in GameDataScrounger.EntitiesWithComponent("Stamina"))
                {
                    var proto = protoMan.Index(protoKey);
                    var comp = (StaminaComponent)proto.Components["Stamina"].Component;

                    Assert.That(comp.AnimationThreshold,
                        Is.LessThan(comp.CritThreshold),
                        $"Animation threshold on {proto.ID} must be less than its crit threshold.");

                    Assert.That(comp.Decay, Is.Positive.Or.Zero, $"Negative decay on {proto.ID} results in nonsensical behavior.");
                    Assert.That(comp.Cooldown, Is.Positive.Or.Zero, $"Negative cooldown on {proto.ID} results in nonsensical behavior");
                    Assert.That(comp.BaseCritThreshold, Is.Positive, $"{proto.ID} base crit threshold must be positive.");
                    Assert.That(comp.CritThreshold, Is.Positive, $"{proto.ID} crit threshold must be positive.");
                    Assert.That(comp.AfterCritDecayMultiplier, Is.Positive, $"{proto.ID} after-crit decay multiplier must be positive.");
                    Assert.That(comp.ForceStandStamina, Is.Positive, $"{proto.ID} force stand stamina must be positive.");

#pragma warning disable NUnit2041
                    Assert.That(comp.StunModifierThresholds.Keys,
                        Has.All.GreaterThanOrEqualTo(FixedPoint2.Zero).And.LessThanOrEqualTo(FixedPoint2.New(1.0f)),
                        $"The stun thresholds on {proto.ID} are percentages and should be in the [0, 1.0] range.");
#pragma warning restore NUnit2041
                }
            }
        });
        // Fish-end
    }
}
