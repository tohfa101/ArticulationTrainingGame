using System.Collections.Generic;
using UnityEngine;

/// <summary>Simple shapes and sounds used until real art and audio are dropped in.</summary>
public static class Placeholder
{
    static readonly Dictionary<Color, Material> Materials = new Dictionary<Color, Material>();

    public static GameObject Shape(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Color color,
                                   bool keepCollider = false)
    {
        var go = GameObject.CreatePrimitive(type);
        if (!keepCollider) Kill(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = Mat(color, r.sharedMaterial);
        return go;
    }

    /// <summary>Destroy that also works outside Play mode (used by editor tools).</summary>
    public static void Kill(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Object.Destroy(o);
        else Object.DestroyImmediate(o);
    }

    static Material Mat(Color c, Material template)
    {
        if (!Materials.TryGetValue(c, out var m) || m == null)
        {
            // Use the material in Resources so its shader is included in builds.
            var baseMat = Resources.Load<Material>("PlaceholderMaterial");
            m = new Material(baseMat != null ? baseMat : template) { color = c };
            Materials[c] = m;
        }
        return m;
    }

    public static GameObject Player(Transform parent)
    {
        var root = new GameObject("PlaceholderPlayer").transform;
        root.SetParent(parent, false);
        Shape(PrimitiveType.Capsule, root, new Vector3(0, 1f, 0), new Vector3(0.8f, 1f, 0.8f), new Color(0.2f, 0.45f, 0.95f));
        Shape(PrimitiveType.Sphere, root, new Vector3(0, 1.75f, 0.35f), Vector3.one * 0.25f, Color.white);
        return root.gameObject;
    }

    public static GameObject Animal(Transform parent, Color color, float height)
    {
        var root = new GameObject("PlaceholderAnimal").transform;
        root.SetParent(parent, false);
        float h = height;
        Shape(PrimitiveType.Cube, root, new Vector3(0, h * 0.55f, 0), new Vector3(h * 0.7f, h * 0.6f, h * 1.2f), color);
        Shape(PrimitiveType.Sphere, root, new Vector3(0, h * 0.85f, -h * 0.65f), Vector3.one * h * 0.45f, color);
        // eyes face the player (who comes from -Z)
        Shape(PrimitiveType.Sphere, root, new Vector3(-h * 0.1f, h * 0.95f, -h * 0.85f), Vector3.one * h * 0.08f, Color.black);
        Shape(PrimitiveType.Sphere, root, new Vector3(h * 0.1f, h * 0.95f, -h * 0.85f), Vector3.one * h * 0.08f, Color.black);
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0 ? -1 : 1) * h * 0.25f, z = (i < 2 ? -1 : 1) * h * 0.4f;
            Shape(PrimitiveType.Cube, root, new Vector3(x, h * 0.15f, z), new Vector3(h * 0.15f, h * 0.3f, h * 0.15f), color * 0.7f);
        }
        return root.gameObject;
    }

    public static GameObject Chaser(Transform parent)
    {
        var root = new GameObject("PlaceholderShadow").transform;
        root.SetParent(parent, false);
        var dark = new Color(0.08f, 0.03f, 0.12f);
        for (int i = 0; i < 9; i++)
        {
            var p = new Vector3(Random.Range(-3f, 3f), Random.Range(0.5f, 3.5f), Random.Range(-1.5f, 0.5f));
            Shape(PrimitiveType.Sphere, root, p, Vector3.one * Random.Range(1.8f, 3f), dark);
        }
        Shape(PrimitiveType.Sphere, root, new Vector3(-0.7f, 2.6f, 1.2f), Vector3.one * 0.35f, new Color(1f, 0.85f, 0.1f));
        Shape(PrimitiveType.Sphere, root, new Vector3(0.7f, 2.6f, 1.2f), Vector3.one * 0.35f, new Color(1f, 0.85f, 0.1f));
        return root.gameObject;
    }

    // ---- sounds ----

    public static AudioClip Chime()
    {
        return Tones("point", new[] { 880f, 1318.5f }, 0.12f, 0.35f, 7f);
    }

    public static AudioClip Thud()
    {
        return Tones("death", new[] { 140f, 90f }, 0.25f, 0.6f, 6f);
    }

    // A short, harsh "nope" buzz: two low, slightly clashing square-ish tones.
    public static AudioClip Buzz()
    {
        const int rate = 44100;
        int n = (int)(rate * 0.32f);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            float env = Mathf.Min(1f, t * 60f) * Mathf.Clamp01((0.32f - t) * 12f);
            float a = Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 110f * t));
            float b = Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 116.5f * t));
            data[i] = (a + b) * 0.12f * env;
        }
        var clip = AudioClip.Create("wrong", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip Tones(string name, float[] freqs, float noteLength, float volume, float decay)
    {
        const int rate = 44100;
        int perNote = (int)(rate * noteLength);
        var data = new float[perNote * freqs.Length + rate / 5];
        for (int n = 0; n < freqs.Length; n++)
        {
            for (int i = 0; i < perNote + rate / 5 && n * perNote + i < data.Length; i++)
            {
                float t = i / (float)rate;
                data[n * perNote + i] += Mathf.Sin(2 * Mathf.PI * freqs[n] * t) * Mathf.Exp(-t * decay) * volume;
            }
        }
        var clip = AudioClip.Create(name, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
