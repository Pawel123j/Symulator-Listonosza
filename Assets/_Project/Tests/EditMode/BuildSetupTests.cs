using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;

namespace Listonosz.Tests
{
    /// <summary>EditMode: the Android build starts in the game scene and uses the expected package id.</summary>
    public class BuildSetupTests
    {
        private const string GameScene = "Assets/_Project/Scenes/Playground.unity";

        [Test]
        public void FirstEnabledBuildScene_IsPlayground()
        {
            EditorBuildSettingsScene first = EditorBuildSettings.scenes.FirstOrDefault(s => s.enabled);
            Assert.IsNotNull(first, "no enabled scene in Build Settings");
            Assert.AreEqual(GameScene, first.path);
            Assert.IsTrue(File.Exists(GameScene), "scene file missing");
        }

        [Test]
        public void AndroidPackageId_IsStable()
        {
            Assert.AreEqual("com.listonosz.symulator",
                PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android));
        }
    }
}
