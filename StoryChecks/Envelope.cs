using Genesis;
using System;
using System.IO;
using System.IO.Compression;
using System.Xml.Linq;
using System.Xml;

static partial class Program
{
    static void Envelope()
    {
        var world = Fixture();
        var secret = new Secret03();
        secret.know.Add(new Belief03 { who = "p/4", version = "loss" });
        world.story03.secrets.Add(secret);
        using var gzip = new GZipStream(new MemoryStream(Save.Encode(world)), CompressionMode.Decompress);
        var doc = XDocument.Load(gzip);
        byte[] Pack()
        {
            using var buffer = new MemoryStream();
            using (var stream = new GZipStream(buffer, CompressionMode.Compress)) doc.Save(stream);
            return buffer.ToArray();
        }
        void Invalid()
        {
            try { Save.Decode(Pack()); }
            catch (Exception e) when (e is InvalidDataException || e is XmlException) { return; }
            throw new Exception("accepted invalid envelope");
        }
        var root = doc.Root;
        var block = root.Element("story03");
        block.Remove();
        root.Add(block);
        Check(Save.Decode(Pack()).story03.secrets[0].know[0].version == "loss", "late testimony");
        block.Remove();
        root.AddFirst(block);
        Check(Save.Decode(Pack()).story03.secrets[0].know[0].version == "loss", "early testimony");
        root.Element("version").Remove();
        Invalid();
        root.Add(new XElement("version",2), new XElement("version",2));
        Invalid();
        root.Element("version").Remove();
        root.Name = "Alien";
        Invalid();
        root.Name = "World";
        doc.AddFirst(new XDocumentType("World", null, null, null));
        Invalid();
        doc.DocumentType.Remove();
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            string path = Path.Combine(dir.FullName, "slot");
            Save.Write(path, world);
            Save.Write(path, world);
            File.WriteAllBytes(path,new byte[]{1,2,3});
            Check(Save.Load(path).story03.secrets.Count == 1, "backup");
            root.Element("version").Value = "99";
            File.WriteAllBytes(path, Pack());
            try { Save.Load(path); throw new Exception("future load"); } catch (NotSupportedException) {}
            try { Save.Write(path, world); throw new Exception("future overwrite"); } catch (NotSupportedException) {}
        }
        finally { dir.Delete(true); }
        Console.WriteLine("PASS World envelope, testimony order, duplicate, DTD, backup and future slot");
    }
}
