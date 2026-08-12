using SoulsAssetPipeline.Animation;

namespace ME.HkxConverter.Cli;

internal static class CliArgumentParser
{
    private static readonly HashSet<string> ValueOptions = new HashSet<string>(StringComparer.Ordinal)
    {
        "--animation",
        "--skeleton",
        "--output",
        "--compendium",
        "--variant",
        "--output-format",
        "--unity-root",
        "--unity-frame-skip"
    };

    public static bool TryParse(string[] args, out CliOptions? options, out string? error)
    {
        options = new CliOptions();
        error = null;

        if (args.Length == 0)
        {
            error = "No arguments were provided.";
            return false;
        }

        for (int index = 0; index < args.Length; index++)
        {
            string argument = args[index];

            if (argument is "--help" or "-h")
            {
                options.ShowHelp = true;
                return true;
            }

            if (argument == "--tagfile")
            {
                options.IsTagfile = true;
                continue;
            }

            if (argument == "--hotfix")
            {
                options.UseHotfix = true;
                continue;
            }

            if (!ValueOptions.Contains(argument))
            {
                error = $"Unknown argument: {argument}";
                return false;
            }

            if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
            {
                error = $"A value is required for {argument}.";
                return false;
            }

            string value = args[++index];

            switch (argument)
            {
                case "--animation":
                    options.AnimationPath = value;
                    break;
                case "--skeleton":
                    options.SkeletonPath = value;
                    break;
                case "--output":
                    options.OutputPath = value;
                    break;
                case "--compendium":
                    options.CompendiumPath = value;
                    break;
                case "--variant":
                    if (!Enum.TryParse(value, false, out HKX.HKXVariation variant) || variant == HKX.HKXVariation.Invalid)
                    {
                        error = $"Invalid variant: {value}";
                        return false;
                    }

                    options.Variant = variant;
                    break;
                case "--output-format":
                    if (!TryParseOutputFormat(value, out OutputFormat outputFormat))
                    {
                        error = $"Invalid output format: {value}";
                        return false;
                    }

                    options.OutputFormat = outputFormat;
                    break;
                case "--unity-root":
                    if (!TryParseUnityRoot(value, out UnityRootMode unityRoot))
                    {
                        error = $"Invalid Unity root mode: {value}";
                        return false;
                    }

                    options.UnityRoot = unityRoot;
                    break;
                case "--unity-frame-skip":
                    if (!int.TryParse(value, out int unityFrameSkip) || unityFrameSkip < 0)
                    {
                        error = $"Invalid Unity frame skip: {value}. A non-negative integer is required.";
                        return false;
                    }

                    options.UnityFrameSkip = unityFrameSkip;
                    break;
            }
        }

        if (string.IsNullOrWhiteSpace(options.AnimationPath) && string.IsNullOrWhiteSpace(options.SkeletonPath))
        {
            error = "Either --animation or --skeleton is required.";
            return false;
        }

        if (options.AnimationPath != null)
        {
            options.AnimationPath = Path.GetFullPath(options.AnimationPath);

            if (!File.Exists(options.AnimationPath))
            {
                error = $"Animation file not found: {options.AnimationPath}";
                return false;
            }

            if (string.IsNullOrWhiteSpace(options.SkeletonPath))
            {
                string? animationDirectory = Path.GetDirectoryName(options.AnimationPath);
                if (animationDirectory != null)
                {
                    string automaticSkeletonPath = Path.Combine(animationDirectory, "Skeleton.hkx");
                    if (File.Exists(automaticSkeletonPath))
                    {
                        options.SkeletonPath = automaticSkeletonPath;
                    }
                }
            }
        }

        if (!ValidateOptionalFile(options.SkeletonPath, "Skeleton", out error) ||
            !ValidateOptionalFile(options.CompendiumPath, "Compendium", out error))
        {
            return false;
        }

        if (options.SkeletonPath != null)
        {
            options.SkeletonPath = Path.GetFullPath(options.SkeletonPath);
        }

        if (options.CompendiumPath != null)
        {
            options.CompendiumPath = Path.GetFullPath(options.CompendiumPath);
        }

        if (!options.IsTagfile && options.Variant == null)
        {
            error = "The --variant parameter is required when --tagfile is not present.";
            return false;
        }

        bool skeletonOnly = options.AnimationPath == null;
        if (skeletonOnly && options.OutputFormat == OutputFormat.UnityAnim)
        {
            error = "The unityanim output format requires --animation.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(options.OutputPath))
        {
            if (skeletonOnly)
            {
                options.OutputPath = options.SkeletonPath + (options.OutputFormat == OutputFormat.Json ? ".json" : ".xml");
            }
            else
            {
                options.OutputPath = Path.ChangeExtension(options.AnimationPath, options.OutputFormat == OutputFormat.Xml ? ".xml" : options.OutputFormat == OutputFormat.Json ? ".json" : ".anim");
            }
        }
        else
        {
            options.OutputPath = Path.GetFullPath(options.OutputPath);
        }

        return true;
    }

    private static bool TryParseOutputFormat(string value, out OutputFormat outputFormat)
    {
        if (string.Equals(value, "xml", StringComparison.OrdinalIgnoreCase))
        {
            outputFormat = OutputFormat.Xml;
            return true;
        }

        if (string.Equals(value, "unityanim", StringComparison.OrdinalIgnoreCase))
        {
            outputFormat = OutputFormat.UnityAnim;
            return true;
        }

        if (string.Equals(value, "json", StringComparison.OrdinalIgnoreCase))
        {
            outputFormat = OutputFormat.Json;
            return true;
        }

        outputFormat = default;
        return false;
    }

    private static bool TryParseUnityRoot(string value, out UnityRootMode unityRoot)
    {
        if (string.Equals(value, "master", StringComparison.OrdinalIgnoreCase))
        {
            unityRoot = UnityRootMode.Master;
            return true;
        }

        if (string.Equals(value, "empty", StringComparison.OrdinalIgnoreCase))
        {
            unityRoot = UnityRootMode.Empty;
            return true;
        }

        unityRoot = default;
        return false;
    }

    private static bool ValidateOptionalFile(string? path, string label, out string? error)
    {
        error = null;

        if (path == null)
        {
            return true;
        }

        string fullPath = Path.GetFullPath(path);
        if (File.Exists(fullPath))
        {
            return true;
        }

        error = $"{label} file not found: {fullPath}";
        return false;
    }
}
