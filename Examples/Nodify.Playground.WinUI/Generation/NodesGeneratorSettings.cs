using System;

namespace Nodify.Playground
{
    public struct NodesGeneratorSettings
    {
        private static readonly Random DefaultRandom = new Random();

        public NodesGeneratorSettings(uint count) : this(count, DefaultRandom)
        {
        }

        public NodesGeneratorSettings(uint count, Random random)
        {
            Random = random;
            GridSnap = 15;
            MinNodesCount = MaxNodesCount = count;
            MinInputCount = MinOutputCount = 0;
            MaxInputCount = MaxOutputCount = 7;
            UseCustomConnectors = true;

            ConnectorNameGenerator = (s, i) => $"{new string('C', (int)i % 5)} {i}";
            NodeNameGenerator = (s, i) => $"Node {i}";
            NodeLocationGenerator = (s, i) =>
            {
                var xDistance = s.Random.Next(150, 350);
                var yDistance = s.Random.Next(200, 350);
                var xSign = s.Random.Next(0, 100) > 50 ? 1 : -1;
                var ySign = s.Random.Next(0, 100) > 50 ? 1 : -1;
                var x = i * xDistance * Math.Sin(xDistance * xSign / (i + 1));
                var y = i * yDistance * Math.Sin(yDistance * ySign / (i + 1));
                var fraction = (double)i / count;
                var ease = 1 - 0.01 * fraction * (fraction - 2);
                return new Point(s.Snap((int)(x * ease)), s.Snap((int)(y * ease)));
            };
        }

        public Random Random { get; }
        public bool UseCustomConnectors;
        public uint GridSnap;
        public uint MinNodesCount;
        public uint MaxNodesCount;
        public uint MinInputCount;
        public uint MaxInputCount;
        public uint MinOutputCount;
        public uint MaxOutputCount;

        public Func<NodesGeneratorSettings, uint, string?> ConnectorNameGenerator;
        public Func<NodesGeneratorSettings, uint, string?> NodeNameGenerator;
        public Func<NodesGeneratorSettings, uint, Point> NodeLocationGenerator;

        public int Snap(int x) => x / (int)GridSnap * (int)GridSnap;
    }
}
