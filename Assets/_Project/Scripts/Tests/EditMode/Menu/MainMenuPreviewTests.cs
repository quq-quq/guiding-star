using System.Collections.Generic;
using NUnit.Framework;
using ShadowTan.UI;
using UnityEditor;
using UnityEngine.UIElements;

namespace ShadowTan.Tests
{
    public sealed class MainMenuPreviewTests
    {
        private const string Folder = "Assets/_Project/Data/UI/Menu/";

        [Test]
        public void ConfigHasAllVisualReferences()
        {
            var config = AssetDatabase.LoadAssetAtPath<UIConfig>(Folder + "UIConfig.asset");
            Assert.That(config, Is.Not.Null);
            Assert.That(config.logo, Is.Not.Null);
            Assert.That(config.bodyFont, Is.Not.Null);
            Assert.That(config.mainMenu, Is.Not.Null);
            Assert.That(config.activeTheme, Is.Not.Null);
            Assert.That(config.loadingCover, Is.Not.Null);
        }

        [Test]
        public void LocalizedKeysAreUniqueAndTranslated()
        {
            var config = AssetDatabase.LoadAssetAtPath<UIConfig>(Folder + "UIConfig.asset");
            var keys = new HashSet<string>();
            foreach (var entry in config.strings)
            {
                Assert.That(keys.Add(entry.key), Is.True, entry.key);
                Assert.That(entry.ru, Is.Not.Empty, entry.key);
                Assert.That(entry.en, Is.Not.Empty, entry.key);
            }
        }

        [Test]
        public void UxmlContainsAllMenuControls()
        {
            var config = AssetDatabase.LoadAssetAtPath<UIConfig>(Folder + "UIConfig.asset");
            var tree = config.mainMenu.CloneTree();
            foreach (string name in new[] { "ui.main.continue", "ui.main.new_game", "ui.main.settings", "ui.main.quit", "ui.common.back" })
                Assert.That(tree.Q<Button>(name), Is.Not.Null, name);
            Assert.That(tree.Q("logo"), Is.Not.Null);
        }

        [Test]
        public void LogoKeepsTransparencyAndOriginalAspectRatio()
        {
            var config = AssetDatabase.LoadAssetAtPath<UIConfig>(Folder + "UIConfig.asset");
            Assert.That(config.logo.width, Is.EqualTo(config.logo.height));
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(config.logo));
            Assert.That(importer.alphaIsTransparency, Is.True);
        }

        [Test]
        public void BackdropOrbitsStationWithSpaceProfiles()
        {
            var config = AssetDatabase.LoadAssetAtPath<MenuBackdropConfig>(Folder + "MenuBackdrop.asset");
            Assert.That(config.orbitSeconds, Is.Positive);
            Assert.That((config.cameraPosition - config.cameraTarget).magnitude, Is.GreaterThan(config.nearClip));
            Assert.That(config.farClip, Is.GreaterThan((config.cameraPosition - config.cameraTarget).magnitude));
            Assert.That(config.atmosphere, Is.Not.Null);
            Assert.That(config.skyLighting, Is.Not.Null);
        }
    }
}
