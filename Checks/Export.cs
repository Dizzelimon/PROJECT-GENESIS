using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Genesis;
// Offline geometry inspection only. Uses exactly the meshes sent to Unity.
static class Export
{
    public static void Scene(Life sim, string path)
    {
        var w = sim.w;
        var c = w.center;
        var origin = Atlas.Chunk(c);
        var all = new List<Vertex>();
        void Add(Voxels vox, float x, float y, float z)
        {
            foreach (var pt in vox.points)
                all.Add(new Vertex(pt.x + x, pt.y + y, pt.z + z, pt.rgb));
        }
        for (int i = -2; i <= 2; i++)
            for (int j = -2; j <= 2; j++)
            {
                var id = origin.Offset(i, j);
                var mesh = new LandMesh(new Patch(sim.atlas, id, sim.edits), Math.Abs(i) + Math.Abs(j) > 3);
                Add(mesh.ground, id.x * Atlas.Size - c.x, 0, id.z * Atlas.Size - c.z);
                Add(mesh.water, id.x * Atlas.Size - c.x, 0, id.z * Atlas.Size - c.z);
            }
        float Y(Cell p) => sim.atlas.Read(p, sim.edits).y * Atlas.Rise;
        var village = new Voxels();
        foreach (var h in w.houses)
            Models.Building(village, h, h.at.x - c.x + .5f, Y(h.at), h.at.z - c.z + .5f);
        Add(village, 0, 0, 0);
        foreach (var p in w.people)
            if (!p.dead)
                Add(Models.Actor(p.look % 12, 1), p.at.x - c.x + .5f, Y(p.at), p.at.z - c.z + .5f);
        foreach (var a in w.animals)
            Add(Models.Actor(0, 0, a.species), a.at.x - c.x + .5f, Y(a.at), a.at.z - c.z + .5f);
        using var output = new BinaryWriter(File.Create(path));
        int n = all.Count;
        output.Write(Encoding.ASCII.GetBytes($"ply\nformat binary_little_endian 1.0\nelement vertex {n}\nproperty float x\nproperty float y\nproperty float z\nproperty uchar red\nproperty uchar green\nproperty uchar blue\nelement face {n / 4}\nproperty list uchar int vertex_indices\nend_header\n"));
        float baseY = Y(c);
        foreach (var p in all)
        {
            output.Write(p.x);
            output.Write(p.z);
            output.Write(p.y - baseY);
            output.Write((byte)(p.rgb >> 16));
            output.Write((byte)(p.rgb >> 8));
            output.Write((byte)p.rgb);
        }
        for (int i = 0; i < n; i += 4)
        {
            output.Write((byte)4);
            for (int j = 3; j >= 0; j--)
                output.Write(i + j);
        }
    }
}
