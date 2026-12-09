using UnityEngine;
using UnityEngine.Profiling;

namespace MekaSim.Diagnostics
{
    public sealed class RuntimeDiagnosticsOverlay : MonoBehaviour
    {
        private void OnGUI()
        {
            var deltaTime = Time.unscaledDeltaTime;
            var framesPerSecond = deltaTime > 0f ? 1f / deltaTime : 0f;
            var frameTimeMilliseconds = deltaTime * 1000f;
            var allocatedMemoryMegabytes = Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);

            GUILayout.BeginArea(new Rect(16f, 16f, 280f, 76f), GUI.skin.box);
            GUILayout.Label($"FPS: {framesPerSecond:F1}");
            GUILayout.Label($"Frame: {frameTimeMilliseconds:F2} ms");
            GUILayout.Label($"Memoire allouee: {allocatedMemoryMegabytes:F1} MiB");
            GUILayout.EndArea();
        }
    }
}
