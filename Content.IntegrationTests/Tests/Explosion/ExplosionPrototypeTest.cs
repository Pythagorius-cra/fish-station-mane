using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Utility;
using Content.Shared.Explosion;

namespace Content.IntegrationTests.Tests.Explosion;

public sealed class ExplosionPrototypeTest : GameTest
{
    // Fish-edit - проверка прототипов взрыва не требует клиентской сессии
    public override PoolSettings PoolSettings => new() { Connected = false };

    [Test]
    [TestOf(typeof(ExplosionPrototype))]
    [Description("Ensures various properties of ExplosionPrototype are correctly configured.")]
    public async Task Validate()
    {
        var protoMan = Pair.Server.ProtoMan;

        // Fish-start - каждый прототип взрыва проверяется в одном проходе
        using (Assert.EnterMultipleScope())
        {
            foreach (var protoKey in GameDataScrounger.PrototypesOfKind<ExplosionPrototype>())
            {
                var proto = protoMan.Index<ExplosionPrototype>(protoKey);

                Assert.That(proto._tileBreakChance, Is.Not.Empty, $"{proto.ID}: tile break chances cannot be empty.");
#pragma warning disable NUnit2041
                Assert.That(proto._tileBreakChance,
                    Has.All.GreaterThanOrEqualTo(0.0f).And.LessThanOrEqualTo(1.0f),
                    $"{proto.ID}: tile break chances are probabilities and must be in the range [0, 1]");
#pragma warning restore NUnit2041
                Assert.That(proto._tileBreakChance,
                    Has.Length.EqualTo(proto._tileBreakIntensity.Length),
                    $"{proto.ID}: tile break chances don't match the tile break intensities.");

                Assert.That(proto.FireStacks, Is.Null.Or.Positive, $"{proto.ID}: FireStacks");
                Assert.That(proto.Temperature, Is.Null.Or.Positive, $"{proto.ID}: Temperature");
                Assert.That(proto.TileBreakRerollReduction, Is.Positive.Or.Zero, $"{proto.ID}: TileBreakRerollReduction");
                Assert.That(proto.SmallSoundIterationThreshold, Is.Positive.Or.Zero, $"{proto.ID}: SmallSoundIterationThreshold");
                Assert.That(proto.MaxCombineDistance, Is.Positive.Or.Zero, $"{proto.ID}: MaxCombineDistance");
                Assert.That(proto.IntensityPerState, Is.Positive, $"{proto.ID}: IntensityPerState");
                Assert.That(proto.FireStates, Is.Positive, $"{proto.ID}: FireStates");
            }
        }
        // Fish-end
    }
}
