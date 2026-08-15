using System.Numerics;

namespace ME.HkxConverter.Cli;

internal sealed class AnimationStructure
{
    public string SourcePath { get; init; } = string.Empty;

    public string Reader { get; init; } = string.Empty;

    public string? Variant { get; init; }

    public string Compression { get; init; } = string.Empty;

    public string AnimationType { get; init; } = string.Empty;

    public string BlendHint { get; init; } = string.Empty;

    public float Duration { get; init; }

    public float FrameDuration { get; init; }

    public int FrameCount { get; init; }

    public int TransformTrackCount { get; init; }

    public int FloatTrackCount { get; init; }

    public string? OriginalSkeletonName { get; init; }

    public string? SkeletonSourcePath { get; init; }

    public string? SkeletonName { get; init; }

    public List<BoneStructure> Bones { get; } = new List<BoneStructure>();

    public List<float> SkeletonReferenceFloats { get; } = new List<float>();

    public List<TrackStructure> Tracks { get; } = new List<TrackStructure>();

    public List<int> FloatTrackToFloatSlotIndices { get; } = new List<int>();

    public List<int> PartitionIndices { get; } = new List<int>();

    public SplineStructure? Spline { get; init; }

    public RootMotionStructure? RootMotion { get; init; }
}

internal sealed class BoneStructure
{
    public int Index { get; init; }

    public int ParentIndex { get; init; }

    public string Name { get; init; } = string.Empty;

    public Vector3 Translation { get; init; }

    public Quaternion Rotation { get; init; }

    public Vector3 Scale { get; init; }
}

internal sealed class SkeletonStructure
{
    public string SourcePath { get; init; } = string.Empty;

    public string Reader { get; init; } = string.Empty;

    public string? Variant { get; init; }

    public string CoordinateSpace { get; init; } = "Havok";

    public string? Name { get; init; }

    public List<BoneStructure> Bones { get; } = new List<BoneStructure>();

    public List<float> ReferenceFloats { get; } = new List<float>();
}

internal sealed class TrackStructure
{
    public int Index { get; init; }

    public int BoneIndex { get; init; }

    public string? BoneName { get; init; }

    public List<KeyframeStructure> Keyframes { get; } = new List<KeyframeStructure>();
}

internal sealed class KeyframeStructure
{
    public int Frame { get; init; }

    public float Time { get; init; }

    public Vector3 Translation { get; init; }

    public Quaternion Rotation { get; init; }

    public Vector3 Scale { get; init; }
}

internal sealed class SplineStructure
{
    public int BlockCount { get; init; }

    public int FramesPerBlock { get; init; }

    public uint MaskAndQuantization { get; init; }

    public float BlockDuration { get; init; }

    public float InverseBlockDuration { get; init; }

    public int Endian { get; init; }

    public int DataSize { get; init; }
}

internal sealed class RootMotionStructure
{
    public float Duration { get; init; }

    public int SampleCount { get; init; }

    public Vector4 Up { get; init; }

    public Vector4 Forward { get; init; }

    public List<RootMotionSampleStructure> Samples { get; } = new List<RootMotionSampleStructure>();
}

internal sealed class RootMotionSampleStructure
{
    public int Index { get; init; }

    public float Time { get; init; }

    public Vector4 Value { get; init; }
}
