namespace ME.HkxConverter.Cli;

internal interface ISkeletonSerializer
{
    public void Write(SkeletonStructure skeleton, string outputPath);
}
