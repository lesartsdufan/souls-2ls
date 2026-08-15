using System.Reflection;
using SoulsAssetPipeline.Animation;

namespace ME.HkxConverter.Cli;

internal static class HelpPrinter
{
    private static readonly string ResourceName = "ME.HkxConverter.Cli.Assets.Resources.help.txt";

    public static void Print(string? error = null)
    {
        if (!string.IsNullOrWhiteSpace(error))
        {
            Console.Error.WriteLine($"Error: {error}");
            Console.Error.WriteLine();
        }

        Assembly assembly = Assembly.GetExecutingAssembly();
        using Stream stream = assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded help resource not found: {ResourceName}");
        using StreamReader reader = new StreamReader(stream);
        string helpText = reader.ReadToEnd();
        string variants = string.Join(Environment.NewLine,
            Enum.GetValues<HKX.HKXVariation>()
                .Where(variant => variant != HKX.HKXVariation.Invalid)
                .Select(variant => $"  {variant}"));
        Console.Write(helpText.Replace("{{VALID_VARIANTS}}", variants, StringComparison.Ordinal));
    }
}
