using System.IO;
using UnityEditor;
using UnityEngine;

public static class ModelToSprite
{
    [MenuItem("Tools/Create UI Sprite From Selected Model")]
    public static void CaptureSelectedModel()
    {
        GameObject selected = Selection.activeGameObject;
        if (selected == null)
        {
            EditorUtility.DisplayDialog("No Model Selected", "Select your Catnip or Fish prefab in Assets/Prefabs first.", "OK");
            return;
        }

        int size = 256;
        Vector3 stagePos = new Vector3(10000f, 10000f, 10000f);

        GameObject instance = Object.Instantiate(selected, stagePos, Quaternion.identity);
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            Object.DestroyImmediate(instance);
            EditorUtility.DisplayDialog("No Mesh Found", "The selected prefab has no MeshRenderer.", "OK");
            return;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        // Temporarily dim existing scene lights so the icon isn't overexposed
        Light[] sceneLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        bool[] prevStates = new bool[sceneLights.Length];
        for (int i = 0; i < sceneLights.Length; i++)
        {
            prevStates[i] = sceneLights[i].enabled;
            sceneLights[i].enabled = false;
        }

        GameObject lightObj = new GameObject("TempIconLight");
        Light iconLight = lightObj.AddComponent<Light>();
        iconLight.type = LightType.Directional;
        iconLight.intensity = 1.1f;
        lightObj.transform.rotation = Quaternion.Euler(25f, -20f, 0f);

        GameObject camObj = new GameObject("TempIconCam");
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.orthographic = true;
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 100f;

        camObj.transform.rotation = Quaternion.Euler(10f, -15f, 0f);
        float maxExtent = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z);
        cam.orthographicSize = maxExtent * 1.15f;
        camObj.transform.position = bounds.center - camObj.transform.forward * 10f;

        RenderTexture rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        tex.Apply();

        // Clean up and restore scene lights
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(camObj);
        Object.DestroyImmediate(lightObj);
        Object.DestroyImmediate(instance);

        for (int i = 0; i < sceneLights.Length; i++)
            sceneLights[i].enabled = prevStates[i];

        if (!Directory.Exists("Assets/Sprites"))
            Directory.CreateDirectory("Assets/Sprites");

        string assetPath = $"Assets/Sprites/{selected.name}_Icon.png";
        File.WriteAllBytes(assetPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        Selection.activeObject = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        Debug.Log($"Saved colored UI sprite to {assetPath}");
    }
}