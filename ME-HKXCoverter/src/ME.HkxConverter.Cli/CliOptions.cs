using SoulsAssetPipeline.Animation;

namespace ME.HkxConverter.Cli;

internal sealed class CliOptions
{
    public string? AnimationPath { get; set; }

    public string? SkeletonPath { get; set; }

    public string? OutputPath { get; set; }

    public string? CompendiumPath { get; set; }

    public HKX.HKXVariation? Variant { get; set; }

    public bool IsTagfile { get; set; }

    public bool UseHotfix { get; set; }

    public bool ShowHelp { get; set; }

    public OutputFormat OutputFormat { get; set; } = OutputFormat.Xml;

    public UnityRootMode UnityRoot { get; set; } = UnityRootMode.Master;

    public int UnityFrameSkip { get; set; }
}

internal enum OutputFormat
{
    Xml,
    Json,
    UnityAnim
}

internal enum UnityRootMode
{
    Master,
    Empty
}
