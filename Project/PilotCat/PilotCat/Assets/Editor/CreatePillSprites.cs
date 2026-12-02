using System.IO;
using UnityEditor;
using UnityEngine;

public class CreatePillSprites
{
    [MenuItem("Tools/Generate PilotCat Button Sprites")]
    public static void Generate()
    {
        Directory.CreateDirectory("Assets/Sprites");
        CreatePill("Assets/Sprites/PillButton.png");
        CreatePaw("Assets/Sprites/PawIcon.png");
        AssetDatabase.Refresh();
        Debug.Log("Generated PillButton.png and PawIcon.png in Assets/Sprites!");
    }

    static void CreatePill(string path)
    {
        int w = 512, h = 176;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color cream = new Color32(248, 242, 230, 255);   // Top face
        Color lip = new Color32(218, 206, 186, 255);     // 3D bottom edge

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dShadow = CapsuleSDF(x, y, 256f, 72f, 244f, 64f);
                float dLip = CapsuleSDF(x, y, 256f, 82f, 244f, 64f);
                float dTop = CapsuleSDF(x, y, 256f, 96f, 244f, 64f);

                Color col = new Color(0, 0, 0, 0);
                float shadowA = Mathf.SmoothStep(14f, -2f, dShadow) * 0.16f;
                if (shadowA > 0f) col = new Color(0.22f, 0.16f, 0.12f, shadowA);

                float lipA = Mathf.Clamp01(0.5f - dLip);
                if (lipA > 0f) col = Color.Lerp(col, new Color(lip.r, lip.g, lip.b, 1f), lipA);

                float topA = Mathf.Clamp01(0.5f - dTop);
                if (topA > 0f) col = Color.Lerp(col, new Color(cream.r, cream.g, cream.b, 1f), topA);

                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
    }

    static void CreatePaw(string path)
    {
        int s = 128;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        Color pawCol = new Color32(200, 184, 165, 255); // Warm taupe paw

        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float d = EllipseSDF(x, y, 64f, 46f, 24f, 18f, 0f);
                d = Mathf.Min(d, EllipseSDF(x, y, 32f, 70f, 10f, 13f, 25f));
                d = Mathf.Min(d, EllipseSDF(x, y, 52f, 86f, 10f, 14f, 8f));
                d = Mathf.Min(d, EllipseSDF(x, y, 76f, 86f, 10f, 14f, -8f));
                d = Mathf.Min(d, EllipseSDF(x, y, 96f, 70f, 10f, 13f, -25f));

                float a = Mathf.Clamp01(0.5f - d);
                tex.SetPixel(x, y, new Color(pawCol.r, pawCol.g, pawCol.b, a));
            }
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
    }

    static float CapsuleSDF(float px, float py, float cx, float cy, float halfW, float r)
    {
        float dx = Mathf.Max(Mathf.Abs(px - cx) - (halfW - r), 0f);
        float dy = py - cy;
        return Mathf.Sqrt(dx * dx + dy * dy) - r;
    }

    static float EllipseSDF(float px, float py, float cx, float cy, float rx, float ry, float deg)
    {
        float rad = deg * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
        float dx = px - cx, dy = py - cy;
        float u = (dx * cos - dy * sin) / rx;
        float v = (dx * sin + dy * cos) / ry;
        return (Mathf.Sqrt(u * u + v * v) - 1f) * Mathf.Min(rx, ry);
    }
}