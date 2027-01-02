using System.IO;

namespace BattleSim.Tests
{
    /// <summary>Finds the data files from the Unity project folder (Unity's test runner) or from the repo (dotnet test).</summary>
    static class TestFiles
    {
        const string Root = "Assets/BattleSim";

        public static string Read(string pathInBattleSim)
        {
            var p = PathOf(pathInBattleSim);
            return File.Exists(p) ? File.ReadAllText(p) : throw new FileNotFoundException(pathInBattleSim);
        }

        /// <summary>Where the file is (its bare name if it is nowhere).</summary>
        public static string PathOf(string pathInBattleSim)
        {
            for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir != null; dir = dir.Parent)
            {
                foreach (var prefix in new[] { "", "unity/" })
                {
                    var p = Path.Combine(dir.FullName, prefix + Root, pathInBattleSim);
                    if (File.Exists(p)) return p;
                }
            }
            return pathInBattleSim;
        }
    }
}
