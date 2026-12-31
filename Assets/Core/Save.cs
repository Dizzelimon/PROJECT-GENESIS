using System;
using System.IO;
using System.Xml;
using System.Xml.Serialization;
using System.IO.Compression;
using System.Collections.Generic;

namespace Genesis
{
    public static class Save
    {
        public const int Current = 2;
        static readonly XmlSerializer codec = new XmlSerializer(typeof(World));
        static XmlReader Reader(byte[] bytes) => XmlReader.Create(
            new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress),
            new XmlReaderSettings
            {
                CloseInput = true,
                MaxCharactersInDocument = 192000000,
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null
            });

        // Read the envelope before any enum parsing, including in files from later games.
        static int Version(byte[] bytes)
        {
            using (var reader = Reader(bytes))
            {
                if (reader.MoveToContent() != XmlNodeType.Element || !reader.IsStartElement("World", ""))
                    throw new InvalidDataException("Expected World");
                int? found = null;
                reader.Read();
                while (!reader.EOF)
                {
                    if (reader.Depth == 1 && reader.NodeType == XmlNodeType.Element)
                    {
                        if (!reader.IsStartElement("version", "")) { reader.Skip(); continue; }
                        if (found.HasValue) throw new InvalidDataException("Duplicate version");
                        found = reader.ReadElementContentAsInt();
                        if (found != 1 && found != Current) throw new NotSupportedException("Genesis v" + found);
                        continue;
                    }
                    reader.Read();
                }
                int v = found ?? throw new InvalidDataException("Missing version");
                return v;
            }
        }
        public static byte[] Encode(World w)
        {
            if (w.version != Current)
                throw new NotSupportedException("Genesis v" + w.version);
            using (var buffer = new MemoryStream())
            {
                using (var stream = new GZipStream(buffer, CompressionLevel.Fastest, true))
                using (var xml = XmlWriter.Create(stream, new XmlWriterSettings { Indent = false, NewLineHandling = NewLineHandling.Entitize }))
                    codec.Serialize(xml, w);
                return buffer.ToArray();
            }
        }
        public static World Decode(byte[] bytes)
        {
            int version = Version(bytes);
            using (var reader = Reader(bytes))
            {
                var w = (World)codec.Deserialize(reader);
                if (w.version != version || w.people.Count < 1 || w.Find(Structure.Well) == null ||
                    w.Find(Structure.Depot) == null || w.Find(Structure.Hearth) == null || w.camera == null)
                    throw new InvalidDataException();
                if (version == 1)
                {
                    w.daysPerYear = 360;
                    foreach (var p in w.people)
                    {
                        p.yearLength = 360;
                        p.formerHousehold = p.family;
                        p.family = new List<int>();
                        if (p.dead)
                        {
                            p.home = 0;
                            p.deathDay = w.Day;
                        }
                    }
                    w.version = Current;
                }
                if (w.daysPerYear != 12 && w.daysPerYear != 360)
                    throw new InvalidDataException();
                var used = new HashSet<int>();
                void Id(int id)
                {
                    if (id < 1 || id >= w.nextId || !used.Add(id))
                        throw new InvalidDataException("Duplicate or invalid id");
                }
                foreach (var h in w.houses)
                    Id(h.id);
                foreach (var a in w.animals)
                    Id(a.id);
                foreach (var p in w.people)
                {
                    Id(p.id);
                    if (p.yearLength != w.daysPerYear || (!p.dead && w.HouseById(p.home) == null))
                        throw new InvalidDataException();
                }
                foreach (var p in w.people)
                {
                    foreach (int id in new[] { p.motherId, p.fatherId })
                    {
                        if (id == 0)
                            continue;
                        var parent = w.Citizen(id);
                        if (parent == null || parent.birth >= p.birth || !parent.childIds.Contains(p.id))
                            throw new InvalidDataException("Invalid genealogy");
                    }
                    if (p.partnerId != 0 && (w.Citizen(p.partnerId)?.partnerId != p.id || p.partnerId == p.id))
                        throw new InvalidDataException("Invalid partner");
                }
                if (w.ledger.ready && !w.ledger.Balanced(w))
                    throw new InvalidDataException("Inventory mismatch");
                return w;
            }
        }
        static bool Corrupt(Exception ex) => ex is InvalidDataException || ex is XmlException ||
            ex is InvalidOperationException || ex is EndOfStreamException || ex is FileNotFoundException;

        public static void Write(string file, World w)
        {
            byte[] data = Encode(w);
            string staging = file + ".new";
            string backup = file + ".bak";
            if (File.Exists(file))
            {
                try
                {
                    var previous = File.ReadAllBytes(file);
                    int version = Version(previous);
                    Decode(previous);
                    if (version == 1 && !File.Exists(file + ".v1"))
                        File.Copy(file, file + ".v1");
                }
                catch (Exception e) when (Corrupt(e))
                {
                    // Preserve the last known good backup on the first write after recovery.
                    backup = file + ".damaged";
                }
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
            using (var f = new FileStream(staging, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                f.Write(data, 0, data.Length);
                f.Flush(true);
            }
            if (File.Exists(file))
                File.Replace(staging, file, backup);
            else
                File.Move(staging, file);
        }
        public static World Load(string file)
        {
            try
            {
                return Decode(File.ReadAllBytes(file));
            }
            catch (Exception e) when (Corrupt(e) && File.Exists(file + ".bak"))
            {
                return Decode(File.ReadAllBytes(file + ".bak"));
            }
        }
    }
}
