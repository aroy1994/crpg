using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Crpg.Game.World
{
    /// <summary>
    /// EE-2: where a scene's ground cover stands, baked once in the editor (Crpg > World > Place Ground Cover) and read
    /// by the GroundCover component when the scene starts. A compact binary file (a scene holds tens of thousands of
    /// clumps): for each kind of clump ("gc_grass_tuft") its clumps' position, turn, size, a rank that decides which ones
    /// a lower Quality level leaves out (0 is drawn first).
    /// </summary>
    public sealed class GroundCoverBake
    {
        public const string Magic = "GCV1";

        public struct Clump
        {
            public float X, Y, Z;

            /// <summary>Turn about the vertical, in degrees.</summary>
            public float Yaw;

            public float Scale;

            /// <summary>0–255: a Quality level drawing a share s of the clumps draws those with rank below s × 256.</summary>
            public byte Rank;
        }

        public Dictionary<string, List<Clump>> Kinds { get; } = new Dictionary<string, List<Clump>>(StringComparer.Ordinal);

        public int Count
        {
            get
            {
                var total = 0;
                foreach (var list in Kinds.Values)
                {
                    total += list.Count;
                }

                return total;
            }
        }

        public void Add(string kind, Clump clump)
        {
            if (!Kinds.TryGetValue(kind, out var list))
            {
                list = new List<Clump>();
                Kinds[kind] = list;
            }

            list.Add(clump);
        }

        public byte[] Write()
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                writer.Write(Encoding.ASCII.GetBytes(Magic));
                var keys = new List<string>(Kinds.Keys);
                keys.Sort(StringComparer.Ordinal);
                writer.Write(keys.Count);
                foreach (var key in keys)
                {
                    var list = Kinds[key];
                    writer.Write(key);
                    writer.Write(list.Count);
                    foreach (var c in list)
                    {
                        writer.Write(c.X);
                        writer.Write(c.Y);
                        writer.Write(c.Z);
                        writer.Write((byte)Math.Round(((c.Yaw % 360f) + 360f) % 360f / 360f * 255f));
                        writer.Write((byte)Math.Round(Clamp((c.Scale - 0.4f) / 1.6f, 0f, 1f) * 255f));
                        writer.Write(c.Rank);
                    }
                }

                writer.Flush();
                return stream.ToArray();
            }
        }

        public static GroundCoverBake Read(byte[] bytes)
        {
            var bake = new GroundCoverBake();
            if (bytes == null || bytes.Length < 8)
            {
                return bake;
            }

            using (var reader = new BinaryReader(new MemoryStream(bytes), Encoding.UTF8))
            {
                var magic = Encoding.ASCII.GetString(reader.ReadBytes(4));
                if (magic != Magic)
                {
                    throw new InvalidDataException("Not a ground cover bake (" + magic + ").");
                }

                var kinds = reader.ReadInt32();
                for (var k = 0; k < kinds; k++)
                {
                    var key = reader.ReadString();
                    var count = reader.ReadInt32();
                    var list = new List<Clump>(count);
                    for (var i = 0; i < count; i++)
                    {
                        var x = reader.ReadSingle();
                        var y = reader.ReadSingle();
                        var z = reader.ReadSingle();
                        var yaw = reader.ReadByte() / 255f * 360f;
                        var scale = 0.4f + (reader.ReadByte() / 255f * 1.6f);
                        var rank = reader.ReadByte();
                        list.Add(new Clump { X = x, Y = y, Z = z, Yaw = yaw, Scale = scale, Rank = rank });
                    }

                    bake.Kinds[key] = list;
                }
            }

            return bake;
        }

        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
