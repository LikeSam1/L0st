using MekaSim.VoxelRendering;
using NUnit.Framework;
using UnityEngine;

namespace MekaSim.Tests
{
    public sealed class KeyboardLayoutSettingsTests
    {
        private KeyboardLayout _originalLayout;

        [SetUp]
        public void SetUp()
        {
            _originalLayout = KeyboardLayoutSettings.Current;
        }

        [TearDown]
        public void TearDown()
        {
            KeyboardLayoutSettings.SetLayout(_originalLayout);
        }

        [Test]
        public void QwertyAndAzertyChooseTheirExpectedMovementKeys()
        {
            KeyboardLayoutSettings.SetLayout(KeyboardLayout.Qwerty);
            KeyboardLayoutSettings.GetMovementKeys(out var qwertyLeft, out var qwertyRight, out var qwertyForward, out var qwertyBack);
            Assert.That(qwertyLeft, Is.EqualTo(KeyCode.A));
            Assert.That(qwertyRight, Is.EqualTo(KeyCode.D));
            Assert.That(qwertyForward, Is.EqualTo(KeyCode.W));
            Assert.That(qwertyBack, Is.EqualTo(KeyCode.S));

            KeyboardLayoutSettings.SetLayout(KeyboardLayout.Azerty);
            KeyboardLayoutSettings.GetMovementKeys(out var azertyLeft, out var azertyRight, out var azertyForward, out var azertyBack);
            Assert.That(azertyLeft, Is.EqualTo(KeyCode.Q));
            Assert.That(azertyRight, Is.EqualTo(KeyCode.D));
            Assert.That(azertyForward, Is.EqualTo(KeyCode.Z));
            Assert.That(azertyBack, Is.EqualTo(KeyCode.S));
        }

        [Test]
        public void SelectingLayoutPersistsItAndUpdatesTheVisibleLabel()
        {
            KeyboardLayoutSettings.SetLayout(KeyboardLayout.Azerty);

            Assert.That(KeyboardLayoutSettings.Current, Is.EqualTo(KeyboardLayout.Azerty));
            Assert.That(KeyboardLayoutSettings.CurrentMovementLabel, Is.EqualTo("AZERTY (ZQSD)"));
            Assert.That(PlayerPrefs.GetInt("MekaSim.KeyboardLayout", -1), Is.EqualTo((int)KeyboardLayout.Azerty));
        }
    }
}
