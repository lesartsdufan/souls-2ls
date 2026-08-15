namespace ME.HkxConverter.Cli;

internal interface IAnimationSerializer
{
    public void Write(AnimationStructure animation, string outputPath);
}
