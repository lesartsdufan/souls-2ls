using System.Numerics;
using System.Text.Json;

namespace ME.HkxConverter.Cli;

internal sealed class AnimationJsonWriter : IAnimationSerializer
{
    public void Write(AnimationStructure animation, string outputPath)
    {
        string? directory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using FileStream stream = File.Create(outputPath);
        using Utf8JsonWriter writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
        writer.WriteStartObject();
        writer.WriteString("source", animation.SourcePath);
        writer.WriteString("reader", animation.Reader);
        WriteOptionalString(writer, "variant", animation.Variant);
        writer.WriteString("compression", animation.Compression);
        writer.WriteString("animationType", animation.AnimationType);
        writer.WriteString("blendHint", animation.BlendHint);
        writer.WriteNumber("duration", animation.Duration);
        writer.WriteNumber("frameDuration", animation.FrameDuration);
        writer.WriteNumber("frameCount", animation.FrameCount);
        writer.WriteNumber("transformTrackCount", animation.TransformTrackCount);
        writer.WriteNumber("floatTrackCount", animation.FloatTrackCount);
        WriteOptionalString(writer, "originalSkeleton", animation.OriginalSkeletonName);

        if (animation.Spline != null)
        {
            writer.WriteStartObject("spline");
            writer.WriteNumber("blockCount", animation.Spline.BlockCount);
            writer.WriteNumber("framesPerBlock", animation.Spline.FramesPerBlock);
            writer.WriteNumber("maskAndQuantization", animation.Spline.MaskAndQuantization);
            writer.WriteNumber("blockDuration", animation.Spline.BlockDuration);
            writer.WriteNumber("inverseBlockDuration", animation.Spline.InverseBlockDuration);
            writer.WriteNumber("endian", animation.Spline.Endian);
            writer.WriteNumber("dataSize", animation.Spline.DataSize);
            writer.WriteEndObject();
        }

        WriteBinding(writer, animation);
        WriteTracks(writer, animation);

        if (animation.RootMotion != null)
        {
            WriteRootMotion(writer, animation.RootMotion);
        }

        writer.WriteEndObject();
    }

    private static void WriteBinding(Utf8JsonWriter writer, AnimationStructure animation)
    {
        writer.WriteStartObject("binding");
        writer.WriteString("blendHint", animation.BlendHint);
        WriteOptionalString(writer, "originalSkeleton", animation.OriginalSkeletonName);
        writer.WriteNumber("floatTrackToFloatSlotIndicesCount", animation.FloatTrackToFloatSlotIndices.Count);
        writer.WriteStartArray("floatTrackToFloatSlotIndices");
        for (int index = 0; index < animation.FloatTrackToFloatSlotIndices.Count; index++)
        {
            writer.WriteStartObject();
            writer.WriteNumber("trackIndex", index);
            writer.WriteNumber("floatSlotIndex", animation.FloatTrackToFloatSlotIndices[index]);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WriteNumber("partitionIndicesCount", animation.PartitionIndices.Count);
        writer.WriteStartArray("partitionIndices");
        for (int index = 0; index < animation.PartitionIndices.Count; index++)
        {
            writer.WriteStartObject();
            writer.WriteNumber("index", index);
            writer.WriteNumber("value", animation.PartitionIndices[index]);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static void WriteTracks(Utf8JsonWriter writer, AnimationStructure animation)
    {
        writer.WriteNumber("trackCount", animation.Tracks.Count);
        writer.WriteStartArray("tracks");
        foreach (TrackStructure track in animation.Tracks)
        {
            writer.WriteStartObject();
            writer.WriteNumber("index", track.Index);
            writer.WriteNumber("boneIndex", track.BoneIndex);
            WriteOptionalString(writer, "boneName", track.BoneName);
            writer.WriteNumber("keyframeCount", track.Keyframes.Count);
            writer.WriteStartArray("keyframes");
            foreach (KeyframeStructure keyframe in track.Keyframes)
            {
                writer.WriteStartObject();
                writer.WriteNumber("frame", keyframe.Frame);
                writer.WriteNumber("time", keyframe.Time);
                WriteVector3(writer, "translation", keyframe.Translation);
                WriteQuaternion(writer, "rotation", keyframe.Rotation);
                WriteVector3(writer, "scale", keyframe.Scale);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static void WriteRootMotion(Utf8JsonWriter writer, RootMotionStructure rootMotion)
    {
        writer.WriteStartObject("rootMotion");
        writer.WriteNumber("duration", rootMotion.Duration);
        writer.WriteNumber("sampleCount", rootMotion.SampleCount);
        WriteVector4(writer, "up", rootMotion.Up);
        WriteVector4(writer, "forward", rootMotion.Forward);
        writer.WriteNumber("samplesCount", rootMotion.Samples.Count);
        writer.WriteStartArray("samples");
        foreach (RootMotionSampleStructure sample in rootMotion.Samples)
        {
            writer.WriteStartObject();
            writer.WriteNumber("index", sample.Index);
            writer.WriteNumber("time", sample.Time);
            WriteVector4(writer, "value", sample.Value);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static void WriteOptionalString(Utf8JsonWriter writer, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            writer.WriteString(name, value);
        }
    }

    private static void WriteVector3(Utf8JsonWriter writer, string name, Vector3 value)
    {
        writer.WriteStartObject(name);
        writer.WriteNumber("x", value.X);
        writer.WriteNumber("y", value.Y);
        writer.WriteNumber("z", value.Z);
        writer.WriteEndObject();
    }

    private static void WriteQuaternion(Utf8JsonWriter writer, string name, Quaternion value)
    {
        writer.WriteStartObject(name);
        writer.WriteNumber("x", value.X);
        writer.WriteNumber("y", value.Y);
        writer.WriteNumber("z", value.Z);
        writer.WriteNumber("w", value.W);
        writer.WriteEndObject();
    }

    private static void WriteVector4(Utf8JsonWriter writer, string name, Vector4 value)
    {
        writer.WriteStartObject(name);
        writer.WriteNumber("x", value.X);
        writer.WriteNumber("y", value.Y);
        writer.WriteNumber("z", value.Z);
        writer.WriteNumber("w", value.W);
        writer.WriteEndObject();
    }
}
