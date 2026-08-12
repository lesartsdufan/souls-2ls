using System.Numerics;
using SoulsAssetPipeline.Animation;

namespace ME.HkxConverter.Cli;

internal sealed class HkxStructureReader
{
    public SkeletonStructure ReadSkeleton(CliOptions options)
    {
        byte[]? compendium = options.CompendiumPath == null
            ? null
            : File.ReadAllBytes(options.CompendiumPath);
        HKX skeletonHkx = ReadHkx(options.SkeletonPath!, options, compendium);
        HKX.HKASkeleton skeleton = FindObject<HKX.HKASkeleton>(skeletonHkx)
            ?? throw new InvalidDataException("The skeleton HKX does not contain an hkaSkeleton object.");
        SkeletonStructure result = new SkeletonStructure
        {
            SourcePath = options.SkeletonPath!,
            Reader = options.IsTagfile ? "Tagfile" : "Packfile",
            Variant = options.Variant?.ToString(),
            Name = skeleton.Name.GetString()
        };

        for (int index = 0; index < skeleton.Bones.Size; index++)
        {
            HKX.Transform transform = skeleton.Transforms[index];
            result.Bones.Add(new BoneStructure
            {
                Index = index,
                ParentIndex = skeleton.ParentIndices[index].data,
                Name = skeleton.Bones[index].Name.GetString(),
                Translation = new Vector3(transform.Position.Vector.X, transform.Position.Vector.Y, transform.Position.Vector.Z),
                Rotation = new Quaternion(transform.Rotation.Vector.X, transform.Rotation.Vector.Y, transform.Rotation.Vector.Z, transform.Rotation.Vector.W),
                Scale = new Vector3(transform.Scale.Vector.X, transform.Scale.Vector.Y, transform.Scale.Vector.Z)
            });
        }

        for (int index = 0; index < skeleton.ReferenceFloats.Size; index++)
        {
            result.ReferenceFloats.Add(skeleton.ReferenceFloats[index].data);
        }

        return result;
    }

    public AnimationStructure Read(CliOptions options)
    {
        byte[]? compendium = options.CompendiumPath == null
            ? null
            : File.ReadAllBytes(options.CompendiumPath);

        HKX animationHkx = ReadHkx(options.AnimationPath!, options, compendium);
        HKX.HKASkeleton? skeleton = null;

        if (options.SkeletonPath != null)
        {
            HKX skeletonHkx = ReadHkx(options.SkeletonPath, options, compendium);
            skeleton = FindObject<HKX.HKASkeleton>(skeletonHkx)
                ?? throw new InvalidDataException("The skeleton HKX does not contain an hkaSkeleton object.");
        }

        HKX.HKAAnimationBinding? binding = FindObject<HKX.HKAAnimationBinding>(animationHkx);
        HKX.HKADefaultAnimatedReferenceFrame? referenceFrame = FindObject<HKX.HKADefaultAnimatedReferenceFrame>(animationHkx);
        HKX.HKASplineCompressedAnimation? spline = FindObject<HKX.HKASplineCompressedAnimation>(animationHkx);
        HKX.HKAInterleavedUncompressedAnimation? interleaved = FindObject<HKX.HKAInterleavedUncompressedAnimation>(animationHkx);

        if (spline == null && interleaved == null)
        {
            throw new InvalidDataException("The animation HKX does not contain a supported animation object.");
        }

        int trackCount = spline?.TransformTrackCount ?? interleaved!.TransformTrackCount;
        int frameCount = spline?.FrameCount ?? GetInterleavedFrameCount(interleaved!);
        float duration = spline?.Duration ?? interleaved!.Duration;
        float frameDuration = spline?.FrameDuration ?? GetInterleavedFrameDuration(interleaved!, frameCount);
        HavokAnimationData animationData = CreateAnimationData(spline, interleaved, skeleton, binding);

        AnimationStructure result = new AnimationStructure
        {
            SourcePath = options.AnimationPath!,
            Reader = options.IsTagfile ? "Tagfile" : "Packfile",
            Variant = options.Variant?.ToString(),
            Compression = spline != null ? "SplineCompressed" : "InterleavedUncompressed",
            AnimationType = (spline?.AnimationType ?? interleaved!.AnimationType).ToString(),
            BlendHint = binding?.BlendHint.ToString() ?? "Unknown",
            Duration = duration,
            FrameDuration = frameDuration,
            FrameCount = frameCount,
            TransformTrackCount = trackCount,
            FloatTrackCount = spline?.FloatTrackCount ?? interleaved!.FloatTrackCount,
            OriginalSkeletonName = binding?.OriginalSkeletonName,
            SkeletonSourcePath = options.SkeletonPath,
            SkeletonName = skeleton?.Name.GetString(),
            Spline = CreateSplineStructure(spline),
            RootMotion = CreateRootMotion(referenceFrame)
        };

        AddBones(result, skeleton);
        AddBinding(result, binding);
        AddTracks(result, binding, skeleton, animationData, trackCount, frameCount, frameDuration);
        return result;
    }

    private static HKX ReadHkx(string path, CliOptions options, byte[]? compendium)
    {
        byte[] data = File.ReadAllBytes(path);

        if (options.IsTagfile)
        {
            return HKX.GenFakeFromTagFile(data, compendium);
        }

        return HKX.Read(data, options.Variant!.Value, options.UseHotfix);
    }

    private static T? FindObject<T>(HKX hkx) where T : HKX.HKXObject
    {
        return hkx.DataSection?.Objects?.OfType<T>().FirstOrDefault();
    }

    private static int GetInterleavedFrameCount(HKX.HKAInterleavedUncompressedAnimation animation)
    {
        if (animation.TransformTrackCount <= 0)
        {
            return 0;
        }

        return checked((int)(animation.Transforms.Size / animation.TransformTrackCount));
    }

    private static float GetInterleavedFrameDuration(HKX.HKAInterleavedUncompressedAnimation animation, int frameCount)
    {
        return frameCount > 1 ? animation.Duration / (frameCount - 1) : 0;
    }

    private static RootMotionStructure? CreateRootMotion(HKX.HKADefaultAnimatedReferenceFrame? referenceFrame)
    {
        if (referenceFrame == null)
        {
            return null;
        }

        RootMotionStructure result = new RootMotionStructure
        {
            Duration = referenceFrame.Duration,
            SampleCount = checked((int)(referenceFrame.ReferenceFrameSamples?.Size ?? 0)),
            Up = referenceFrame.Up,
            Forward = referenceFrame.Forward
        };

        if (referenceFrame.ReferenceFrameSamples != null)
        {
            float sampleDuration = result.SampleCount > 1 ? result.Duration / (result.SampleCount - 1) : 0;
            for (int index = 0; index < result.SampleCount; index++)
            {
                result.Samples.Add(new RootMotionSampleStructure
                {
                    Index = index,
                    Time = index * sampleDuration,
                    Value = referenceFrame.ReferenceFrameSamples[index].Vector
                });
            }
        }

        return result;
    }

    private static void AddBones(AnimationStructure result, HKX.HKASkeleton? skeleton)
    {
        if (skeleton == null)
        {
            return;
        }

        for (int index = 0; index < skeleton.Bones.Size; index++)
        {
            HKX.Transform transform = skeleton.Transforms[index];
            result.Bones.Add(new BoneStructure
            {
                Index = index,
                ParentIndex = skeleton.ParentIndices[index].data,
                Name = skeleton.Bones[index].Name.GetString(),
                Translation = new Vector3(transform.Position.Vector.X, transform.Position.Vector.Y, transform.Position.Vector.Z),
                Rotation = new Quaternion(transform.Rotation.Vector.X, transform.Rotation.Vector.Y, transform.Rotation.Vector.Z, transform.Rotation.Vector.W),
                Scale = new Vector3(transform.Scale.Vector.X, transform.Scale.Vector.Y, transform.Scale.Vector.Z)
            });
        }

        for (int index = 0; index < skeleton.ReferenceFloats.Size; index++)
        {
            result.SkeletonReferenceFloats.Add(skeleton.ReferenceFloats[index].data);
        }
    }

    private static void AddBinding(AnimationStructure result, HKX.HKAAnimationBinding? binding)
    {
        if (binding == null)
        {
            return;
        }

        if (binding.FloatTrackToFloatSlotIndices != null)
        {
            for (int index = 0; index < binding.FloatTrackToFloatSlotIndices.Size; index++)
            {
                result.FloatTrackToFloatSlotIndices.Add(binding.FloatTrackToFloatSlotIndices[index].data);
            }
        }

        if (binding.PartitionIndices != null)
        {
            for (int index = 0; index < binding.PartitionIndices.Size; index++)
            {
                result.PartitionIndices.Add(binding.PartitionIndices[index].data);
            }
        }
    }

    private static void AddTracks(
        AnimationStructure result,
        HKX.HKAAnimationBinding? binding,
        HKX.HKASkeleton? skeleton,
        HavokAnimationData animationData,
        int trackCount,
        int frameCount,
        float frameDuration)
    {
        for (int trackIndex = 0; trackIndex < trackCount; trackIndex++)
        {
            int boneIndex = binding != null && trackIndex < binding.TransformTrackToBoneIndices.Size
                ? binding.TransformTrackToBoneIndices[trackIndex].data
                : trackIndex;
            string? boneName = skeleton != null && boneIndex >= 0 && boneIndex < skeleton.Bones.Size
                ? skeleton.Bones[boneIndex].Name.GetString()
                : null;

            TrackStructure track = new TrackStructure
            {
                Index = trackIndex,
                BoneIndex = boneIndex,
                BoneName = boneName
            };

            for (int frame = 0; frame < frameCount; frame++)
            {
                NewBlendableTransform transform = animationData.GetTransformOnFrame(trackIndex, frame, false);
                track.Keyframes.Add(new KeyframeStructure
                {
                    Frame = frame,
                    Time = frame * frameDuration,
                    Translation = transform.Translation,
                    Rotation = transform.Rotation,
                    Scale = transform.Scale
                });
            }

            result.Tracks.Add(track);
        }
    }

    private static HavokAnimationData CreateAnimationData(
        HKX.HKASplineCompressedAnimation? spline,
        HKX.HKAInterleavedUncompressedAnimation? interleaved,
        HKX.HKASkeleton? skeleton,
        HKX.HKAAnimationBinding? binding)
    {
        if (spline != null)
        {
            return skeleton != null && binding != null
                ? new HavokAnimationData_SplineCompressed(0, string.Empty, skeleton, null, binding, spline)
                : new HavokAnimationData_SplineCompressed(0, string.Empty, spline);
        }

        return skeleton != null && binding != null
            ? new HavokAnimationData_InterleavedUncompressed(0, string.Empty, skeleton, null, binding, interleaved!)
            : new HavokAnimationData_InterleavedUncompressed(0, string.Empty, interleaved!);
    }

    private static SplineStructure? CreateSplineStructure(HKX.HKASplineCompressedAnimation? spline)
    {
        if (spline == null)
        {
            return null;
        }

        return new SplineStructure
        {
            BlockCount = spline.BlockCount,
            FramesPerBlock = spline.FramesPerBlock,
            MaskAndQuantization = spline.MaskAndQuantization,
            BlockDuration = spline.BlockDuration,
            InverseBlockDuration = spline.InverseBlockDuration,
            Endian = spline.Endian,
            DataSize = checked((int)spline.Data.Size)
        };
    }
}
