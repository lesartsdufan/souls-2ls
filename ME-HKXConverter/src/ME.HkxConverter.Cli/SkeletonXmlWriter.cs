using System.Globalization;
using System.Numerics;
using System.Xml;
using System.Xml.Linq;

namespace ME.HkxConverter.Cli;

internal sealed class SkeletonXmlWriter : ISkeletonSerializer
{
    public void Write(SkeletonStructure skeleton, string outputPath)
    {
        XElement root = new XElement("skeleton",
            new XAttribute("source", skeleton.SourcePath),
            new XAttribute("reader", skeleton.Reader),
            CreateOptionalAttribute("variant", skeleton.Variant),
            new XAttribute("coordinateSpace", skeleton.CoordinateSpace),
            CreateOptionalAttribute("name", skeleton.Name),
            new XAttribute("boneCount", skeleton.Bones.Count));

        XElement bones = new XElement("bones");
        foreach (BoneStructure bone in skeleton.Bones)
        {
            bones.Add(new XElement("bone",
                new XAttribute("index", bone.Index),
                new XAttribute("parentIndex", bone.ParentIndex),
                new XAttribute("name", bone.Name),
                CreateVector3("translation", bone.Translation),
                CreateQuaternion("rotation", bone.Rotation),
                CreateVector3("scale", bone.Scale)));
        }

        root.Add(bones);
        XElement referenceFloats = new XElement("referenceFloats", new XAttribute("count", skeleton.ReferenceFloats.Count));
        for (int index = 0; index < skeleton.ReferenceFloats.Count; index++)
        {
            referenceFloats.Add(new XElement("float",
                new XAttribute("index", index),
                new XAttribute("value", Format(skeleton.ReferenceFloats[index]))));
        }

        root.Add(referenceFloats);
        string? directory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        XmlWriterSettings settings = new XmlWriterSettings { Indent = true, IndentChars = "  " };
        using XmlWriter writer = XmlWriter.Create(outputPath, settings);
        new XDocument(new XDeclaration("1.0", "utf-8", null), root).Save(writer);
    }

    private static XAttribute? CreateOptionalAttribute(string name, string? value)
    {
        return value == null ? null : new XAttribute(name, value);
    }

    private static XElement CreateVector3(string name, Vector3 value)
    {
        return new XElement(name,
            new XAttribute("x", Format(value.X)),
            new XAttribute("y", Format(value.Y)),
            new XAttribute("z", Format(value.Z)));
    }

    private static XElement CreateQuaternion(string name, Quaternion value)
    {
        return new XElement(name,
            new XAttribute("x", Format(value.X)),
            new XAttribute("y", Format(value.Y)),
            new XAttribute("z", Format(value.Z)),
            new XAttribute("w", Format(value.W)));
    }

    private static string Format(float value)
    {
        return value.ToString("R", CultureInfo.InvariantCulture);
    }
}
