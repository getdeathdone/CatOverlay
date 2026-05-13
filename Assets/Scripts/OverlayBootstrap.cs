using UnityEngine;

public static class OverlayBootstrap
{
    private static OverlayRuntime runtime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BuildScene()
    {
        var sceneRuntime = Object.FindObjectOfType<OverlayRuntime>();
        if (sceneRuntime != null)
        {
            runtime = sceneRuntime;
            return;
        }

        if (runtime != null)
        {
            return;
        }

        var root = new GameObject("Overlay Runtime");
        runtime = root.AddComponent<OverlayRuntime>();
    }
}
