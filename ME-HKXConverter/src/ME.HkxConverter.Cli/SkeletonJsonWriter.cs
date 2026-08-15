using System.Text.Json;

namespace ME.HkxConverter.Cli;

internal sealed class SkeletonJsonWriter : ISkeletonSerializer
{
    public void Write(SkeletonStructure skeleton, string outputPath)
    {
        string? directory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using FileStream stream = File.Create(outputPath);
        using Utf8JsonWriter writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
        writer.WriteStartObject();
        writer.WriteString("source", skeleton.SourcePath);
        writer.WriteString("reader", skeleton.Reader);
        if (skeleton.Variant != null)
        {
            writer.WriteString("variant", skeleton.Variant);
        }

        writer.WriteString("coordinateSpace", skeleton.CoordinateSpace);
        if (skeleton.Name != null)
        {
            writer.WriteString("name", skeleton.Name);
        }

        writer.WriteNumber("boneCount", skeleton.Bones.Count);
        writer.WriteStartArray("bones");
        foreach (BoneStructure bone in skeleton.Bones)
        {
            writer.WriteStartObject();
            writer.WriteNumber("index", bone.Index);
            writer.WriteNumber("parentIndex", bone.ParentIndex);
            writer.WriteString("name", bone.Name);
            WriteVector3(writer, "translation", bone.Translation.X, bone.Translation.Y, bone.Translation.Z);
            writer.WriteStartObject("rotation");
            writer.WriteNumber("x", bone.Rotation.X);
            writer.WriteNumber("y", bone.Rotation.Y);
            writer.WriteNumber("z", bone.Rotation.Z);
            writer.WriteNumber("w", bone.Rotation.W);
            writer.WriteEndObject();
            WriteVector3(writer, "scale", bone.Scale.X, bone.Scale.Y, bone.Scale.Z);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WriteStartArray("referenceFloats");
        foreach (float value in skeleton.ReferenceFloats)
        {
            writer.WriteNumberValue(value);
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static void WriteVector3(Utf8JsonWriter writer, string name, float x, float y, float z)
    {
        writer.WriteStartObject(name);
        writer.WriteNumber("x", x);
        writer.WriteNumber("y", y);
        writer.WriteNumber("z", z);
        writer.WriteEndObject();
    }
}
