using System;
using System.Collections.Generic;

namespace Genesis
{
    [Serializable]
    public struct Cell : IEquatable<Cell>
    {
        public int x, z;
        public Cell(int x, int z)
        {
            this.x = x;
            this.z = z;
        }
        public bool Equals(Cell b) => x == b.x && z == b.z;
        public override bool Equals(object b) => b is Cell c && Equals(c);
        public override int GetHashCode() => unchecked(x * 73856093 ^ z * 19349663);
        public Cell Offset(int dx, int dz) => new Cell(x + dx, z + dz);
        public int Distance(Cell b) => Math.Abs(x - b.x) + Math.Abs(z - b.z);
        public override string ToString() => x + ", " + z;
    }

    public static class Dice
    {
        public static uint Hash(int seed, int x, int z)
        {
            unchecked
            {
                uint h = (uint)seed ^ ((uint)x * 0x9e3779b9u) ^ ((uint)z * 0x85ebca6bu);
                h = (h ^ (h >> 16)) * 0x7feb352du;
                h = (h ^ (h >> 15)) * 0x846ca68bu;
                return h ^ (h >> 16);
            }
        }
        public static int Below(ref uint state, int n)
        {
            state = unchecked(state * 1664525u + 1013904223u);
            return (int)(((ulong)state * (uint)n) >> 32);
        }
    }

    [Serializable]
    public class Lens
    {
        public double x, z;
        public float yaw = 28, pitch = 43, zoom = 46;
        public int follow;
    }

    [Serializable]
    public partial class World
    {
        public const int TicksPerDay = 1440;
        public int version = 1, seed, minute = 390, nextId = 1;
        public uint rng;
        public string name;
        public Lens camera = new Lens();
        public int Roll(int n) => Dice.Below(ref rng, n);
        public int Day => minute / TicksPerDay;
        public int Hour => minute / 60 % 24;
    }

    // One minute per step at every multiplier. Keep backlog when rendering is slow.
    public sealed class Clock
    {
        public double pending;
        public int Advance(double seconds, int speed, Action tick, int limit = 96)
        {
            if (speed <= 0)
                return 0;
            pending += seconds * speed * 8;
            int n = 0;
            while (pending >= 1 && n < limit)
            {
                pending--;
                tick();
                n++;
            }
            return n;
        }
    }

    public interface IWorldCommand
    {
        void Apply(World world);
    }
    public interface IRegionSimulation
    {
        void Tick();
    }
}
