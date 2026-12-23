using System;
using System.Reflection;
using Content.Server.GameTicking;
using Content.Shared.CCVar;
using NUnit.Framework;
using Robust.Shared.Random;

namespace Content.IntegrationTests.Tests._Fish;

[TestFixture]
public sealed class FishStuckRandomRestartTest
{
    [Test]
    public async Task SetupSeed_AfterZeroedServerRandom_RestartRoundSucceeds()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Dirty = true,
            DummyTicker = false,
            Connected = false,
            Map = PoolManager.TestStation,
        });

        var server = pair.Server;
        await server.WaitPost(() =>
        {
            ZeroServerRandom(server.ResolveDependency<IRobustRandom>());
        });

        pair.SetupSeed();

        await server.WaitPost(() =>
        {
            server.CfgMan.SetCVar(CCVars.GameDummyTicker, false);
            server.System<GameTicker>().RestartRound();
        });
        await pair.RunTicksSync(5);

        await server.WaitAssertion(() =>
        {
            Assert.That(server.System<GameTicker>().RunLevel, Is.EqualTo(GameRunLevel.InRound));
        });

        await pair.CleanReturnAsync();
    }

    private static void ZeroServerRandom(IRobustRandom random)
    {
        var sys = random.GetRandom();
        var impl = sys.GetType().GetField("_impl", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(sys)!;
        var prng = impl.GetType().GetField("_prng", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(impl)!;
        var seed = (int[]) prng.GetType().GetField("_seedArray", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(prng)!;
        Array.Clear(seed);
        Assert.That(random.Next(), Is.Zero);
    }
}
