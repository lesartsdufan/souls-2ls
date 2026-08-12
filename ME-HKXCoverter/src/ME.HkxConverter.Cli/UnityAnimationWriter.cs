using System.Globalization;
using System.Numerics;
using System.Text;

namespace ME.HkxConverter.Cli;

internal sealed class UnityAnimationWriter : IAnimationSerializer
{
    private static readonly float DefaultWeight = 0.33333334f;
    private readonly UnityRootMode rootMode;
    private readonly int frameSkip;

    public UnityAnimationWriter(UnityRootMode rootMode, int frameSkip)
    {
        this.rootMode = rootMode;
        this.frameSkip = frameSkip;
    }

    public void Write(AnimationStructure animation, string outputPath)
    {
        if (animation.Bones.Count == 0)
        {
            throw new InvalidOperationException("Unity animation output requires a skeleton HKX.");
        }

        Dictionary<int, BoneStructure> bones = animation.Bones.ToDictionary(bone => bone.Index);
        Dictionary<int, string> paths = BuildPaths(bones);
        List<UnityTrack> tracks = CreateTracks(animation, paths);
        string? directory = Path.GetDirectoryName(outputPath);

        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using StreamWriter writer = new StreamWriter(outputPath, false, new UTF8Encoding(false));
        WriteHeader(writer, Path.GetFileNameWithoutExtension(animation.SourcePath));
        WriteRotationCurves(writer, tracks);
        writer.WriteLine("  m_CompressedRotationCurves: []");
        writer.WriteLine("  m_EulerCurves: []");
        WritePositionCurves(writer, tracks);
        WriteScaleCurves(writer, tracks);
        writer.WriteLine("  m_FloatCurves: []");
        writer.WriteLine("  m_PPtrCurves: []");
        writer.WriteLine($"  m_SampleRate: {FormatSampleRate(animation.FrameDuration)}");
        writer.WriteLine("  m_WrapMode: 0");
        writer.WriteLine("  m_Bounds:");
        writer.WriteLine("    m_Center: {x: 0, y: 0, z: 0}");
        writer.WriteLine("    m_Extent: {x: 0, y: 0, z: 0}");
        writer.WriteLine("  m_ClipBindingConstant:");
        writer.WriteLine("    genericBindings: []");
        writer.WriteLine("    pptrCurveMapping: []");
        WriteClipSettings(writer, animation.Duration);
        writer.WriteLine("  m_EditorCurves: []");
        writer.WriteLine("  m_EulerEditorCurves: []");
        writer.WriteLine("  m_HasGenericRootTransform: 0");
        writer.WriteLine("  m_HasMotionFloatCurves: 0");
        writer.WriteLine("  m_Events: []");
    }

    private static void WriteHeader(StreamWriter writer, string name)
    {
        writer.WriteLine("%YAML 1.1");
        writer.WriteLine("%TAG !u! tag:unity3d.com,2011:");
        writer.WriteLine("--- !u!74 &7400000");
        writer.WriteLine("AnimationClip:");
        writer.WriteLine("  m_ObjectHideFlags: 0");
        writer.WriteLine("  m_CorrespondingSourceObject: {fileID: 0}");
        writer.WriteLine("  m_PrefabInstance: {fileID: 0}");
        writer.WriteLine("  m_PrefabAsset: {fileID: 0}");
        writer.WriteLine($"  m_Name: {FormatScalar(name)}");
        writer.WriteLine("  serializedVersion: 7");
        writer.WriteLine("  m_Legacy: 0");
        writer.WriteLine("  m_Compressed: 0");
        writer.WriteLine("  m_UseHighQualityCurve: 1");
    }

    private static void WriteRotationCurves(StreamWriter writer, List<UnityTrack> tracks)
    {
        writer.WriteLine("  m_RotationCurves:");
        foreach (UnityTrack track in tracks)
        {
            WriteQuaternionCurve(writer, track.Path, track.Keyframes);
        }
    }

    private static void WritePositionCurves(StreamWriter writer, List<UnityTrack> tracks)
    {
        writer.WriteLine("  m_PositionCurves:");
        foreach (UnityTrack track in tracks)
        {
            WriteVector3Curve(writer, track.Path, track.Keyframes, UnityCurveType.Position);
        }
    }

    private static void WriteScaleCurves(StreamWriter writer, List<UnityTrack> tracks)
    {
        writer.WriteLine("  m_ScaleCurves:");
        foreach (UnityTrack track in tracks)
        {
            WriteVector3Curve(writer, track.Path, track.Keyframes, UnityCurveType.Scale);
        }
    }

    private static void WriteQuaternionCurve(StreamWriter writer, string path, List<UnityKeyframe> keyframes)
    {
        writer.WriteLine("  - curve:");
        writer.WriteLine("      serializedVersion: 2");
        writer.WriteLine("      m_Curve:");

        for (int index = 0; index < keyframes.Count; index++)
        {
            UnityKeyframe keyframe = keyframes[index];
            Quaternion inSlope = GetQuaternionSlope(keyframes, index, false);
            Quaternion outSlope = GetQuaternionSlope(keyframes, index, true);
            writer.WriteLine("      - serializedVersion: 3");
            writer.WriteLine($"        time: {Format(keyframe.Time)}");
            writer.WriteLine($"        value: {FormatQuaternion(keyframe.Rotation)}");
            writer.WriteLine($"        inSlope: {FormatQuaternion(inSlope)}");
            writer.WriteLine($"        outSlope: {FormatQuaternion(outSlope)}");
            writer.WriteLine("        tangentMode: 0");
            writer.WriteLine("        weightedMode: 0");
            writer.WriteLine($"        inWeight: {FormatQuaternionWeight()}");
            writer.WriteLine($"        outWeight: {FormatQuaternionWeight()}");
        }

        WriteCurveFooter(writer, path);
    }

    private static void WriteVector3Curve(StreamWriter writer, string path, List<UnityKeyframe> keyframes, UnityCurveType type)
    {
        writer.WriteLine("  - curve:");
        writer.WriteLine("      serializedVersion: 2");
        writer.WriteLine("      m_Curve:");

        for (int index = 0; index < keyframes.Count; index++)
        {
            UnityKeyframe keyframe = keyframes[index];
            Vector3 value = type == UnityCurveType.Position ? keyframe.Position : keyframe.Scale;
            Vector3 inSlope = GetVector3Slope(keyframes, index, false, type);
            Vector3 outSlope = GetVector3Slope(keyframes, index, true, type);
            writer.WriteLine("      - serializedVersion: 3");
            writer.WriteLine($"        time: {Format(keyframe.Time)}");
            writer.WriteLine($"        value: {FormatVector3(value)}");
            writer.WriteLine($"        inSlope: {FormatVector3(inSlope)}");
            writer.WriteLine($"        outSlope: {FormatVector3(outSlope)}");
            writer.WriteLine("        tangentMode: 0");
            writer.WriteLine("        weightedMode: 0");
            writer.WriteLine($"        inWeight: {FormatVector3Weight()}");
            writer.WriteLine($"        outWeight: {FormatVector3Weight()}");
        }

        WriteCurveFooter(writer, path);
    }

    private static void WriteCurveFooter(StreamWriter writer, string path)
    {
        writer.WriteLine("      m_PreInfinity: 2");
        writer.WriteLine("      m_PostInfinity: 2");
        writer.WriteLine("      m_RotationOrder: 4");
        writer.WriteLine($"    path: {FormatScalar(path)}");
    }

    private static void WriteClipSettings(StreamWriter writer, float duration)
    {
        writer.WriteLine("  m_AnimationClipSettings:");
        writer.WriteLine("    serializedVersion: 2");
        writer.WriteLine("    m_AdditiveReferencePoseClip: {fileID: 0}");
        writer.WriteLine("    m_AdditiveReferencePoseTime: 0");
        writer.WriteLine("    m_StartTime: 0");
        writer.WriteLine($"    m_StopTime: {Format(duration)}");
        writer.WriteLine("    m_OrientationOffsetY: 0");
        writer.WriteLine("    m_Level: 0");
        writer.WriteLine("    m_CycleOffset: 0");
        writer.WriteLine("    m_HasAdditiveReferencePose: 0");
        writer.WriteLine("    m_LoopTime: 0");
        writer.WriteLine("    m_LoopBlend: 0");
        writer.WriteLine("    m_LoopBlendOrientation: 0");
        writer.WriteLine("    m_LoopBlendPositionY: 0");
        writer.WriteLine("    m_LoopBlendPositionXZ: 0");
        writer.WriteLine("    m_KeepOriginalOrientation: 0");
        writer.WriteLine("    m_KeepOriginalPositionY: 1");
        writer.WriteLine("    m_KeepOriginalPositionXZ: 0");
        writer.WriteLine("    m_HeightFromFeet: 0");
        writer.WriteLine("    m_Mirror: 0");
    }

    private Dictionary<int, string> BuildPaths(Dictionary<int, BoneStructure> bones)
    {
        Dictionary<int, string> result = new Dictionary<int, string>();
        foreach (BoneStructure bone in bones.Values)
        {
            result[bone.Index] = BuildPath(bone, bones, new HashSet<int>());
        }

        return result;
    }

    private string BuildPath(BoneStructure bone, Dictionary<int, BoneStructure> bones, HashSet<int> visited)
    {
        if (!visited.Add(bone.Index))
        {
            throw new InvalidDataException($"Skeleton cycle detected at bone index {bone.Index}.");
        }

        if (bone.ParentIndex < 0)
        {
            return rootMode == UnityRootMode.Empty ? string.Empty : bone.Name;
        }

        if (!bones.TryGetValue(bone.ParentIndex, out BoneStructure? parent))
        {
            throw new InvalidDataException($"Parent bone index {bone.ParentIndex} was not found.");
        }

        string parentPath = BuildPath(parent, bones, visited);
        return string.IsNullOrEmpty(parentPath) ? bone.Name : $"{parentPath}/{bone.Name}";
    }

    private List<UnityTrack> CreateTracks(AnimationStructure animation, Dictionary<int, string> paths)
    {
        List<UnityTrack> result = new List<UnityTrack>(animation.Tracks.Count);

        foreach (TrackStructure track in animation.Tracks)
        {
            if (!paths.TryGetValue(track.BoneIndex, out string? path))
            {
                throw new InvalidDataException($"Animation track {track.Index} references missing bone index {track.BoneIndex}.");
            }

            UnityTrack unityTrack = new UnityTrack { Path = path };
            Quaternion? previousRotation = null;

            int frameStep = frameSkip + 1;
            for (int frameIndex = 0; frameIndex < track.Keyframes.Count; frameIndex += frameStep)
            {
                KeyframeStructure keyframe = track.Keyframes[frameIndex];
                Quaternion rotation = new Quaternion(
                    -keyframe.Rotation.X,
                    keyframe.Rotation.Y,
                    -keyframe.Rotation.Z,
                    keyframe.Rotation.W);

                if (previousRotation.HasValue && Quaternion.Dot(previousRotation.Value, rotation) < 0)
                {
                    rotation = new Quaternion(-rotation.X, -rotation.Y, -rotation.Z, -rotation.W);
                }

                previousRotation = rotation;
                unityTrack.Keyframes.Add(new UnityKeyframe
                {
                    Time = keyframe.Time,
                    Position = new Vector3(-keyframe.Translation.X, keyframe.Translation.Y, -keyframe.Translation.Z),
                    Rotation = rotation,
                    Scale = keyframe.Scale
                });
            }

            result.Add(unityTrack);
        }

        return result;
    }

    private static Vector3 GetVector3Slope(List<UnityKeyframe> keyframes, int index, bool outgoing, UnityCurveType type)
    {
        if (keyframes.Count < 2)
        {
            return Vector3.Zero;
        }

        int firstIndex = outgoing ? index : index - 1;
        int secondIndex = outgoing ? index + 1 : index;

        if (firstIndex < 0)
        {
            firstIndex = 0;
            secondIndex = 1;
        }
        else if (secondIndex >= keyframes.Count)
        {
            firstIndex = keyframes.Count - 2;
            secondIndex = keyframes.Count - 1;
        }

        UnityKeyframe first = keyframes[firstIndex];
        UnityKeyframe second = keyframes[secondIndex];
        float deltaTime = second.Time - first.Time;
        if (deltaTime == 0)
        {
            return Vector3.Zero;
        }

        Vector3 firstValue = type == UnityCurveType.Position ? first.Position : first.Scale;
        Vector3 secondValue = type == UnityCurveType.Position ? second.Position : second.Scale;
        return (secondValue - firstValue) / deltaTime;
    }

    private static Quaternion GetQuaternionSlope(List<UnityKeyframe> keyframes, int index, bool outgoing)
    {
        if (keyframes.Count < 2)
        {
            return new Quaternion(0, 0, 0, 0);
        }

        int firstIndex = outgoing ? index : index - 1;
        int secondIndex = outgoing ? index + 1 : index;

        if (firstIndex < 0)
        {
            firstIndex = 0;
            secondIndex = 1;
        }
        else if (secondIndex >= keyframes.Count)
        {
            firstIndex = keyframes.Count - 2;
            secondIndex = keyframes.Count - 1;
        }

        UnityKeyframe first = keyframes[firstIndex];
        UnityKeyframe second = keyframes[secondIndex];
        float deltaTime = second.Time - first.Time;
        if (deltaTime == 0)
        {
            return new Quaternion(0, 0, 0, 0);
        }

        return new Quaternion(
            (second.Rotation.X - first.Rotation.X) / deltaTime,
            (second.Rotation.Y - first.Rotation.Y) / deltaTime,
            (second.Rotation.Z - first.Rotation.Z) / deltaTime,
            (second.Rotation.W - first.Rotation.W) / deltaTime);
    }

    private static string FormatVector3(Vector3 value)
    {
        return $"{{x: {Format(value.X)}, y: {Format(value.Y)}, z: {Format(value.Z)}}}";
    }

    private static string FormatQuaternion(Quaternion value)
    {
        return $"{{x: {Format(value.X)}, y: {Format(value.Y)}, z: {Format(value.Z)}, w: {Format(value.W)}}}";
    }

    private static string FormatVector3Weight()
    {
        return $"{{x: {Format(DefaultWeight)}, y: {Format(DefaultWeight)}, z: {Format(DefaultWeight)}}}";
    }

    private static string FormatQuaternionWeight()
    {
        return $"{{x: {Format(DefaultWeight)}, y: {Format(DefaultWeight)}, z: {Format(DefaultWeight)}, w: {Format(DefaultWeight)}}}";
    }

    private static string FormatSampleRate(float frameDuration)
    {
        if (frameDuration <= 0)
        {
            return "0";
        }

        float sampleRate = 1 / frameDuration;
        float rounded = MathF.Round(sampleRate);
        return MathF.Abs(sampleRate - rounded) < 0.001f ? Format(rounded) : Format(sampleRate);
    }

    private static string Format(float value)
    {
        if (value == 0)
        {
            return "0";
        }

        return value.ToString("R", CultureInfo.InvariantCulture);
    }

    private static string FormatScalar(string value)
    {
        if (value.Length == 0)
        {
            return "''";
        }

        bool requiresQuotes = value.Any(character => char.IsWhiteSpace(character) || character is ':' or '#' or '{' or '}' or '[' or ']' or ',' or '&' or '*' or '!' or '|' or '>' or '\'' or '"' or '%' or '@' or '`');
        return requiresQuotes ? $"'{value.Replace("'", "''")}'" : value;
    }

    private enum UnityCurveType
    {
        Position,
        Scale
    }

    private sealed class UnityTrack
    {
        public string Path { get; init; } = string.Empty;

        public List<UnityKeyframe> Keyframes { get; } = new List<UnityKeyframe>();
    }

    private sealed class UnityKeyframe
    {
        public float Time { get; init; }

        public Vector3 Position { get; init; }

        public Quaternion Rotation { get; init; }

        public Vector3 Scale { get; init; }
    }
}
