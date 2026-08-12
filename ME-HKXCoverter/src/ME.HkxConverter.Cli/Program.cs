namespace ME.HkxConverter.Cli;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (!CliArgumentParser.TryParse(args, out CliOptions? options, out string? error))
        {
            HelpPrinter.Print(error);
            return 1;
        }

        if (options!.ShowHelp)
        {
            HelpPrinter.Print();
            return 0;
        }

        try
        {
            HkxStructureReader parser = new HkxStructureReader();
            if (options.AnimationPath == null)
            {
                SkeletonStructure skeleton = parser.ReadSkeleton(options);
                ISkeletonSerializer skeletonSerializer = options.OutputFormat == OutputFormat.Json
                    ? new SkeletonJsonWriter()
                    : new SkeletonXmlWriter();
                skeletonSerializer.Write(skeleton, options.OutputPath!);
                Console.WriteLine($"{options.OutputFormat} written to: {options.OutputPath}");
                return 0;
            }

            AnimationStructure animation = parser.Read(options);
            IAnimationSerializer serializer = options.OutputFormat == OutputFormat.UnityAnim
                ? new UnityAnimationWriter(options.UnityRoot, options.UnityFrameSkip)
                : options.OutputFormat == OutputFormat.Json
                    ? new AnimationJsonWriter()
                    : new AnimationXmlWriter();
            serializer.Write(animation, options.OutputPath!);
            Console.WriteLine($"{options.OutputFormat} written to: {options.OutputPath}");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Error: {exception.Message}");
            return 2;
        }
    }
}
