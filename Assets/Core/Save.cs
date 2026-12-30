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
        static readonly XmlSerializer codec = new XmlSerializer(typeof(World));
        public static byte[] Encode(World w)
        {
            using (var buffer = new MemoryStream())
            {
                using (var stream = new GZipStream(buffer, CompressionLevel.Fastest, true))
                    codec.Serialize(stream, w);
                return buffer.ToArray();
            }
        }
        public static World Decode(byte[] bytes)
        {
            using (var stream = new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress))
            using (var reader = XmlReader.Create(stream, new XmlReaderSettings { MaxCharactersInDocument = 32000000, DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
            {
                var w = (World)codec.Deserialize(reader);
                if (w.version != 1 || w.people.Count < 1 || w.Find(Structure.Well) == null || w.Find(Structure.Depot) == null ||
                    w.Find(Structure.Hearth) == null || w.camera == null)
                    throw new InvalidDataException();
                var used = new HashSet<int>();
                foreach (var p in w.people)
                    if (!used.Add(p.id) || w.HouseById(p.home) == null)
                        throw new InvalidDataException();
                return w;
            }
        }
        public static void Write(string file, World w)
        {
            byte[] data = Encode(w);
            string staging = file + ".new";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
            using (var f = new FileStream(staging, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                f.Write(data, 0, data.Length);
                f.Flush(true);
            }
            if (File.Exists(file))
                File.Replace(staging, file, file + ".bak");
            else
                File.Move(staging, file);
        }
        public static World Load(string file)
        {
            try
            {
                return Decode(File.ReadAllBytes(file));
            }
            catch (Exception) when (File.Exists(file + ".bak")) { return Decode(File.ReadAllBytes(file + ".bak")); }
        }
    }
}
