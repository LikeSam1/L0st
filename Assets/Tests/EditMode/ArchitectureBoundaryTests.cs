using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using MekaSim.Diagnostics;
using MekaSim.FactoryDemo;
using MekaSim.VoxelRendering;

namespace MekaSim.Tests
{
    public sealed class ArchitectureBoundaryTests
    {
        private static readonly string[] GameplayAssemblies =
        {
            "MekaSim.VoxelSystem",
            "MekaSim.FactorySystem",
            "MekaSim.MekaSystem"
        };

        [TestCase("MekaSim.VoxelSystem")]
        [TestCase("MekaSim.FactorySystem")]
        [TestCase("MekaSim.MekaSystem")]
        public void GameplayAssembliesDoNotReferenceEachOther(string assemblyName)
        {
            var assembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(candidate => candidate.GetName().Name == assemblyName)
                ?? AppDomain.CurrentDomain.Load(assemblyName);

            var references = assembly.GetReferencedAssemblies()
                .Select(reference => reference.Name)
                .ToArray();

            foreach (var otherAssembly in GameplayAssemblies.Where(name => name != assemblyName))
            {
                Assert.That(references, Does.Not.Contain(otherAssembly), assemblyName + " must not depend on " + otherAssembly);
            }
        }

        [Test]
        public void TechnicalSceneLoadsCameraAndDiagnosticsHud()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/TechnicalPreview.unity", OpenSceneMode.Single);
            var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();

            Assert.That(scene.IsValid(), Is.True);
            Assert.That(scene.path, Is.EqualTo("Assets/Scenes/TechnicalPreview.unity"));
            Assert.That(camera, Is.Not.Null);
            Assert.That(camera.GetComponent<RuntimeDiagnosticsOverlay>(), Is.Not.Null);
            Assert.That(camera.GetComponent<VoxelPlayerController>(), Is.Not.Null);
            Assert.That(camera.GetComponent<CharacterController>(), Is.Not.Null);
            Assert.That(camera.GetComponent<VoxelChunkInteractor>(), Is.Not.Null);
            Assert.That(camera.GetComponent<FactoryWorkshopDemo>(), Is.Not.Null);
            Assert.That(camera.GetComponent<KeyboardLayoutSettingsMenu>(), Is.Not.Null);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<VoxelChunkView>(), Is.Not.Null);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<VoxelWorldView>(), Is.Not.Null);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<Light>(), Is.Not.Null);
        }
    }
}
