using System.Globalization;
using System.Numerics;
using System.Xml;
using System.Xml.Linq;

namespace ME.HkxConverter.Cli;

internal sealed class AnimationXmlWriter : IAnimationSerializer
{
    public void Write(AnimationStructure animation, string outputPath)
    {
        XElement root = new XElement("animation",
            new XAttribute("source", animation.SourcePath),
            new XAttribute("reader", animation.Reader),
            CreateOptionalAttribute("variant", animation.Variant),
            new XAttribute("compression", animation.Compression),
            new XAttribute("animationType", animation.AnimationType),
            new XAttribute("blendHint", animation.BlendHint),
            new XAttribute("duration", Format(animation.Duration)),
            new XAttribute("frameDuration", Format(animation.FrameDuration)),
            new XAttribute("frameCount", animation.FrameCount),
            new XAttribute("transformTrackCount", animation.TransformTrackCount),
            new XAttribute("floatTrackCount", animation.FloatTrackCount),
            CreateOptionalAttribute("originalSkeleton", animation.OriginalSkeletonName));

        if (animation.Spline != null)
        {
            root.Add(CreateSpline(animation.Spline));
        }

        root.Add(CreateBinding(animation));
        root.Add(CreateTracks(animation));

        if (animation.RootMotion != null)
        {
            root.Add(CreateRootMotion(animation.RootMotion));
        }

        string? directory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        XDocument document = new XDocument(new XDeclaration("1.0", "utf-8", null), root);
        XmlWriterSettings settings = new XmlWriterSettings
        {
            Indent = true,
            IndentChars = "  ",
            NewLineChars = Environment.NewLine,
            NewLineHandling = NewLineHandling.Replace
        };

        using XmlWriter writer = XmlWriter.Create(outputPath, settings);
        document.Save(writer);
    }

    private static XElement CreateSkeleton(AnimationStructure animation)
    {
        XElement skeleton = new XElement("skeleton",
            CreateOptionalAttribute("source", animation.SkeletonSourcePath),
            CreateOptionalAttribute("name", animation.SkeletonName),
            new XAttribute("boneCount", animation.Bones.Count));

        foreach (BoneStructure bone in animation.Bones)
        {
            skeleton.Add(new XElement("bone",
                new XAttribute("index", bone.Index),
                new XAttribute("parentIndex", bone.ParentIndex),
                new XAttribute("name", bone.Name),
                CreateVector3("translation", bone.Translation),
                CreateQuaternion("rotation", bone.Rotation),
                CreateVector3("scale", bone.Scale)));
        }

        if (animation.SkeletonReferenceFloats.Count > 0)
        {
            XElement referenceFloats = new XElement("referenceFloats", new XAttribute("count", animation.SkeletonReferenceFloats.Count));
            for (int index = 0; index < animation.SkeletonReferenceFloats.Count; index++)
            {
                referenceFloats.Add(new XElement("float",
                    new XAttribute("index", index),
                    new XAttribute("value", Format(animation.SkeletonReferenceFloats[index]))));
            }

            skeleton.Add(referenceFloats);
        }

        return skeleton;
    }

    private static XElement CreateBinding(AnimationStructure animation)
    {
        XElement binding = new XElement("binding",
            new XAttribute("blendHint", animation.BlendHint),
            CreateOptionalAttribute("originalSkeleton", animation.OriginalSkeletonName));

        XElement floatSlots = new XElement("floatTrackToFloatSlotIndices", new XAttribute("count", animation.FloatTrackToFloatSlotIndices.Count));
        for (int index = 0; index < animation.FloatTrackToFloatSlotIndices.Count; index++)
        {
            floatSlots.Add(new XElement("mapping",
                new XAttribute("trackIndex", index),
                new XAttribute("floatSlotIndex", animation.FloatTrackToFloatSlotIndices[index])));
        }

        XElement partitions = new XElement("partitionIndices", new XAttribute("count", animation.PartitionIndices.Count));
        for (int index = 0; index < animation.PartitionIndices.Count; index++)
        {
            partitions.Add(new XElement("partition",
                new XAttribute("index", index),
                new XAttribute("value", animation.PartitionIndices[index])));
        }

        binding.Add(floatSlots);
        binding.Add(partitions);
        return binding;
    }

    private static XElement CreateTracks(AnimationStructure animation)
    {
        XElement tracks = new XElement("tracks", new XAttribute("count", animation.Tracks.Count));

        foreach (TrackStructure track in animation.Tracks)
        {
            XElement trackElement = new XElement("track",
                new XAttribute("index", track.Index),
                new XAttribute("boneIndex", track.BoneIndex),
                CreateOptionalAttribute("boneName", track.BoneName),
                new XAttribute("keyframeCount", track.Keyframes.Count));

            foreach (KeyframeStructure keyframe in track.Keyframes)
            {
                trackElement.Add(new XElement("keyframe",
                    new XAttribute("frame", keyframe.Frame),
                    new XAttribute("time", Format(keyframe.Time)),
                    CreateVector3("translation", keyframe.Translation),
                    CreateQuaternion("rotation", keyframe.Rotation),
                    CreateVector3("scale", keyframe.Scale)));
            }

            tracks.Add(trackElement);
        }

        return tracks;
    }

    private static XElement CreateRootMotion(RootMotionStructure rootMotion)
    {
        XElement element = new XElement("rootMotion",
            new XAttribute("duration", Format(rootMotion.Duration)),
            new XAttribute("sampleCount", rootMotion.SampleCount),
            CreateVector4("up", rootMotion.Up),
            CreateVector4("forward", rootMotion.Forward));

        XElement samples = new XElement("samples", new XAttribute("count", rootMotion.Samples.Count));
        foreach (RootMotionSampleStructure sample in rootMotion.Samples)
        {
            samples.Add(new XElement("sample",
                new XAttribute("index", sample.Index),
                new XAttribute("time", Format(sample.Time)),
                new XAttribute("x", Format(sample.Value.X)),
                new XAttribute("y", Format(sample.Value.Y)),
                new XAttribute("z", Format(sample.Value.Z)),
                new XAttribute("w", Format(sample.Value.W))));
        }

        element.Add(samples);
        return element;
    }

    private static XElement CreateSpline(SplineStructure spline)
    {
        return new XElement("spline",
            new XAttribute("blockCount", spline.BlockCount),
            new XAttribute("framesPerBlock", spline.FramesPerBlock),
            new XAttribute("maskAndQuantization", spline.MaskAndQuantization),
            new XAttribute("blockDuration", Format(spline.BlockDuration)),
            new XAttribute("inverseBlockDuration", Format(spline.InverseBlockDuration)),
            new XAttribute("endian", spline.Endian),
            new XAttribute("dataSize", spline.DataSize));
    }

    private static XElement CreateVector3(string name, Vector3 value)
    {
        return new XElement(name,
            new XAttribute("x", Format(value.X)),
            new XAttribute("y", Format(value.Y)),
            new XAttribute("z", Format(value.Z)));
    }

    private static XElement CreateVector4(string name, Vector4 value)
    {
        return new XElement(name,
            new XAttribute("x", Format(value.X)),
            new XAttribute("y", Format(value.Y)),
            new XAttribute("z", Format(value.Z)),
            new XAttribute("w", Format(value.W)));
    }

    private static XElement CreateQuaternion(string name, Quaternion value)
    {
        return new XElement(name,
            new XAttribute("x", Format(value.X)),
            new XAttribute("y", Format(value.Y)),
            new XAttribute("z", Format(value.Z)),
            new XAttribute("w", Format(value.W)));
    }

    private static XAttribute? CreateOptionalAttribute(string name, string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : new XAttribute(name, value);
    }

    private static string Format(float value)
    {
        return value.ToString("R", CultureInfo.InvariantCulture);
    }
}
