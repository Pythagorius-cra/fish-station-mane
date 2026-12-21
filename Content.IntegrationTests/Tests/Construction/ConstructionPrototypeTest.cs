using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Utility;
using Content.Server.Construction.Components;
using Content.Shared.Construction.Prototypes;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Construction
{
    [TestFixture]
    public sealed class ConstructionPrototypeTest : GameTest
    {
        // discount linter for construction graphs
        // TODO: Create serialization validators for these?
        // Top test definitely can be but writing a serializer takes ages.

        // Fish-edit - графы конструкций проверяются одним проходом, клиентская сессия не нужна
        public override PoolSettings PoolSettings => new() { Connected = false };

        /// <summary>
        /// Checks every entity prototype with a construction component has a valid start node.
        /// </summary>
        [Test]
        [TestOf(typeof(ConstructionComponent))]
        [RunOnSide(Side.Server)]
        [Description("Tests that a given entity specifies a valid node for construction, and optionally a valid one for deconstruction.")]
        public async Task ConstructionComponentValid()
        {
            var constructablePrototypes = GameDataScrounger.EntitiesWithComponent("Construction");

            using (Assert.EnterMultipleScope())
            {
                foreach (var protoKey in constructablePrototypes)
                {
                    var proto = SProtoMan.Index(protoKey);
                    var construction = (ConstructionComponent)proto.Components["Construction"].Component;

                    var graph = SProtoMan.Index(construction.Graph);

                    Assert.That(graph.Nodes.ContainsKey(construction.Node),
                        $"Found no node \"{construction.Node}\" on graph \"{graph.ID}\" for entity \"{proto.ID}\"!");

                    if (construction.DeconstructionNode is not { } target)
                        continue;

                    Assert.That(graph.Nodes.ContainsKey(target),
                        $"Invalid deconstruction node \"{target}\" on graph \"{graph.ID}\" for construction entity \"{proto.ID}\"!");
                }
            }
        }

        [Test]
        [TestOf(typeof(ConstructionPrototype))]
        [Description("Tests that a given construction prototype has a valid starting and target node, and a valid path between them.")]
        public async Task ConstructionFormsValidGraph()
        {
            var pair = Pair;
            var server = pair.Server;

            var protoMan = server.ResolveDependency<IPrototypeManager>();
            var entMan = server.ResolveDependency<IEntityManager>();

            await server.WaitAssertion(() =>
            {
                // Fish-start - каждый граф по-прежнему проверяется, ошибки собираются по всем прототипам
                using (Assert.EnterMultipleScope())
                {
                    foreach (var protoKey in GameDataScrounger.PrototypesOfKind<ConstructionPrototype>())
                    {
                        var proto = protoMan.Index<ConstructionPrototype>(protoKey);
                        var start = proto.StartNode;
                        var target = proto.TargetNode;
                        var graph = protoMan.Index(proto.Graph);

                        Assert.That(graph.Nodes.ContainsKey(start),
                            $"Found no startNode \"{start}\" on graph \"{graph.ID}\" for {proto.ID}!");
                        Assert.That(graph.Nodes.ContainsKey(target),
                            $"Found no targetNode \"{target}\" on graph \"{graph.ID}\" for {proto.ID}!");

                        if (!graph.Nodes.ContainsKey(start) || !graph.Nodes.ContainsKey(target))
                            continue;

                        Assert.That(graph.TryPath(start, target, out var path),
                            $"Unable to find path from \"{start}\" to \"{target}\" on graph \"{graph.ID}\" for {proto.ID}");
                        if (path == null)
                            continue;

                        Assert.That(path, Has.Length.GreaterThanOrEqualTo(1),
                            $"Unable to find path from \"{start}\" to \"{target}\" on graph \"{graph.ID}\" for {proto.ID}.");
                        if (path.Length < 1)
                            continue;

                        var next = path[0];
                        var nextId = next.Entity.GetId(null, null, new(entMan));
                        Assert.That(nextId, Is.Not.Null,
                            $"The next node ({next.Name}) in the path from the start node ({start}) to the target node ({target}) must specify an entity! Graph: {graph.ID}");
                        Assert.That(protoMan.TryIndex(nextId, out EntityPrototype entity),
                            $"The next node ({next.Name}) in the path from the start node ({start}) to the target node ({target}) specified an invalid entity prototype ({nextId} [{next.Entity}])");
                        if (entity == null)
                            continue;

                        Assert.That(entity.Components.ContainsKey("Construction"),
                            $"The next node ({next.Name}) in the path from the start node ({start}) to the target node ({target}) specified an entity prototype ({next.Entity}) without a ConstructionComponent.");
                    }
                }
                // Fish-end
            });
        }
    }
}
