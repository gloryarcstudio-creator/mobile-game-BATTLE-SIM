using System.IO;
using System.Linq;
using NUnit.Framework;

namespace BattleSim.Tests
{
    /// <summary>The folder is a whole Unity project, which a build machine opens without a person: what its files say of one another has to hold.</summary>
    public class ProjectTests
    {
        static string Guid(string path) => File.ReadAllLines(TestFiles.PathOf(path + ".meta")).First(l => l.StartsWith("guid: ")).Substring(6).Trim();

        [Test]
        public void TheSceneHoldsTheGameAndIsTheOneThatIsBuilt()
        {
            string scene = File.ReadAllText(TestFiles.PathOf("Scenes/DemoBattle.unity")); Assert.That(scene, Does.Contain("guid: " + Guid("Runtime/BattleView.cs") + ", type: 3"), "the scene does not know the game's script");
            string list = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(TestFiles.PathOf("Scenes/DemoBattle.unity"))), "..", "..", "..", "ProjectSettings", "EditorBuildSettings.asset"); if (!File.Exists(list)) Assert.Ignore("the game was copied into another project");
            string text = File.ReadAllText(list); if (!text.Contains("DemoBattle")) Assert.Ignore("another project's scenes"); Assert.That(text, Does.Contain("guid: " + Guid("Scenes/DemoBattle.unity"))); Assert.That(text, Does.Contain("path: Assets/BattleSim/Scenes/DemoBattle.unity"));
        }

        [Test]
        public void TheIconSuitsBothShops()
        {
            foreach (var (name, size, kind) in new[] { ("Icon", 1024, 2), ("IconBack", 512, 2), ("IconFront", 512, 6) }) // 2: no see-through, which the App Store asks for; 6: with it
            {
                var b = File.ReadAllBytes(TestFiles.PathOf("Editor/Icon/" + name + ".png")); int At(int i) => b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3];
                Assert.That(At(16), Is.EqualTo(size), name); Assert.That(At(20), Is.EqualTo(size), name); Assert.That((int)b[25], Is.EqualTo(kind), name);
                Assert.That(File.ReadAllText(TestFiles.PathOf("Editor/Icon/" + name + ".png.meta")), Does.Contain("TextureImporter"), name);
            }
        }
    }
}
