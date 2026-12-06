using System.IO;
using UnityEditor;

public static class ReSekaiPcvrBuild
{
    [MenuItem("SekaiMV/Build/Windows PCVR")]
    public static void Run()
    {
        const BuildTarget target = BuildTarget.StandaloneWindows64;
        var destination = Path.GetFullPath(ReSekaiBuild.Arg("-out") ?? "Build/PCVR-OpenGL/SekaiMV.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        var previousApis = PlayerSettings.GetGraphicsAPIs(target);
        bool oldFrameTimingStats = PlayerSettings.enableFrameTimingStats;
        bool automatic = PlayerSettings.GetUseDefaultGraphicsAPIs(target);
        try
        {
            PlayerSettings.enableFrameTimingStats = true;
            ReSekaiWindowsBuild.Configure();
            ReSekaiBuild.Build(destination, target);
        }
        finally
        {
            PlayerSettings.enableFrameTimingStats = oldFrameTimingStats;
            PlayerSettings.SetGraphicsAPIs(target, previousApis);
            PlayerSettings.SetUseDefaultGraphicsAPIs(target, automatic);
        }
    }
}
