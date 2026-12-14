// Invoked by the installed Unity CLI via `script run`; no runtime code is emitted.
public static class Day1Commands
{
    public static System.Threading.Tasks.Task Generate() => BlackoutProtocol.Editor.Day1Builder.Generate();
    public static void Validate() => BlackoutProtocol.Editor.Day1Builder.Validate();
    public static void Build() => BlackoutProtocol.Editor.Day1Builder.BuildWindows();
}
