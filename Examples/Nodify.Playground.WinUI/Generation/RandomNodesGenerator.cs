using System;
using System.Collections.Generic;

namespace Nodify.Playground
{
    public static class RandomNodesGenerator
    {
        private static readonly Random _rand = new Random();

        public static List<T> GenerateNodes<T>(NodesGeneratorSettings settings)
            where T : FlowNodeViewModel, new()
        {
            var random = settings.Random;
            var count = random.Next((int)settings.MinNodesCount, (int)settings.MaxNodesCount + 1);
            var nodes = new List<T>(count);

            for (uint i = 0; i < count; i++)
            {
                var node = new T
                {
                    Title = settings.NodeNameGenerator(settings, i),
                    Location = settings.NodeLocationGenerator(settings, i)
                };

                nodes.Add(node);
                node.Input.AddRange(GenerateConnectors(settings, random.Next((int)settings.MinInputCount, (int)settings.MaxInputCount + 1)));
                node.Output.AddRange(GenerateConnectors(settings, random.Next((int)settings.MinOutputCount, (int)settings.MaxOutputCount + 1)));
            }

            return nodes;
        }

        public static List<ConnectionViewModel> GenerateConnections(IList<NodeViewModel> nodes, Random? random = null)
        {
            random ??= _rand;
            List<ConnectionViewModel> connections = new List<ConnectionViewModel>(nodes.Count);

            for (uint i = 0; i < nodes.Count; i++)
            {
                var n1 = nodes[random.Next(0, nodes.Count)];
                var n2 = nodes[random.Next(0, nodes.Count)];

                if (n1 == n2)
                {
                    continue;
                }

                IList<ConnectorViewModel> input = n1 is FlowNodeViewModel flow ? flow.Input :
                    n1 is KnotNodeViewModel knot ? new[] { knot.Connector } : Array.Empty<ConnectorViewModel>();

                IList<ConnectorViewModel> output = n2 is FlowNodeViewModel flow2 ? flow2.Output :
                    n2 is KnotNodeViewModel knot2 ? new[] { knot2.Connector } : Array.Empty<ConnectorViewModel>();

                connections.AddRange(ConnectPins(input, output, random));
            }

            return connections;
        }

        public static List<ConnectionViewModel> ConnectPins(IList<ConnectorViewModel> source, IList<ConnectorViewModel> target, Random? random = null)
        {
            random ??= _rand;
            Dictionary<ConnectorViewModel, List<ConnectorViewModel>> connections = new Dictionary<ConnectorViewModel, List<ConnectorViewModel>>();
            List<ConnectionViewModel> result = new List<ConnectionViewModel>();

            for (int di = 0; di < target.Count; di++)
            {
                if (source.Count > 1 && target.Count > 1 && random.Next() % 2 == 0)
                {
                    continue;
                }

                var outP = target[di];

                if (!connections.TryGetValue(outP, out var outConns))
                {
                    var newList = new List<ConnectorViewModel>();
                    connections.Add(outP, newList);
                    outConns = newList;
                }

                var conNum = random.Next(0, source.Count + 1);
                for (uint ci = 0; ci < conNum; ci++)
                {
                    var inP = source[random.Next(0, conNum)];

                    if (!connections.TryGetValue(inP, out var inConns))
                    {
                        var newList = new List<ConnectorViewModel>();
                        connections.Add(inP, newList);
                        inConns = newList;
                    }

                    if (!connections[inP].Contains(outP) && !connections[outP].Contains(inP))
                    {
                        var isInput = inP.Flow == ConnectorFlow.Input;

                        var connection = new ConnectionViewModel
                        {
                            Input = isInput ? inP : outP,
                            Output = isInput ? outP : inP
                        };
                        result.Add(connection);

                        inConns.Add(outP);
                        outConns.Add(inP);
                    }
                }
            }

            return result;
        }

        public static List<ConnectorViewModel> GenerateConnectors(NodesGeneratorSettings settings, int count)
        {
            var list = new List<ConnectorViewModel>(count);

            for (uint i = 0; i < count; i++)
            {
                int shapeVal = settings.Random.Next() % 3;
                var connector = new ConnectorViewModel
                {
                    Title = settings.ConnectorNameGenerator(settings, i),
                    Shape = settings.UseCustomConnectors ? (ConnectorShape)shapeVal : ConnectorShape.Circle
                };

                list.Add(connector);
            }

            return list;
        }
    }
}
