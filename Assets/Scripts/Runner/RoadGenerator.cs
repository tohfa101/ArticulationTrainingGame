using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a straight, endless forest road in front of the player and removes it behind.
/// Drop your own ground, road and props into the slots. Placeholders are used when they're empty.
/// </summary>
public class RoadGenerator : MonoBehaviour
{
    [System.Serializable]
    public class PropLayer
    {
        [Tooltip("Just a label for you, e.g. Trees, Rocks, Flowers.")]
        public string name = "Props";
        [Tooltip("Picked at random for each spot.")]
        public List<GameObject> prefabs = new List<GameObject>();
        [Tooltip("How many of these on each side of the road, per road piece (20 m).")]
        public float perSidePerSegment = 4;
        [Tooltip("Closest they can be to the edge of the road, in metres. Keep big trees further away so they don't hang over the road.")]
        public float minDistanceFromRoad = 1f;
        [Tooltip("Furthest they can be from the edge of the road, in metres.")]
        public float maxDistanceFromRoad = 25f;
        [Tooltip("Random size range.")]
        public Vector2 scale = new Vector2(0.8f, 1.2f);
    }

    [Header("Road")]
    [Tooltip("Optional. A whole road piece (ground included), pivot in its centre, segmentLength long along +Z. " +
             "If set, Road Material and Ground Material are ignored.")]
    public GameObject roadSegmentPrefab;
    [Tooltip("Optional. Material for the road surface (e.g. a dirt path).")]
    public Material roadMaterial;
    [Tooltip("Optional. Material for the ground either side of the road (e.g. grass).")]
    public Material groundMaterial;
    [Tooltip("How many metres one repeat of the road/ground texture covers.")]
    public float textureTileSize = 5f;
    public float segmentLength = 20f;
    public float roadWidth = 6f;
    [Tooltip("How far the ground stretches out on each side.")]
    public float groundWidth = 70f;
    public int segmentsAhead = 9;
    public int segmentsBehind = 2;

    [Header("Forest props")]
    [Tooltip("Groups of props, each with its own amount and distance from the road.")]
    public List<PropLayer> propLayers = new List<PropLayer>();

    [Header("Simple props (older single list, still works)")]
    [Tooltip("Optional. Trees, rocks, mushrooms... picked at random for both sides of the road.")]
    public List<GameObject> decorationPrefabs = new List<GameObject>();
    public int propsPerSidePerSegment = 7;
    [Tooltip("How far from the road edge props can be placed.")]
    public float forestDepth = 28f;
    public Vector2 propScale = new Vector2(0.8f, 1.4f);

    readonly Queue<GameObject> _segments = new Queue<GameObject>();
    MaterialPropertyBlock _block;
    float _nextZ;

    public void ResetRoad()
    {
        while (_segments.Count > 0) Placeholder.Kill(_segments.Dequeue());
        _nextZ = -segmentLength * segmentsBehind;
    }

    public void UpdateRoad(float playerZ)
    {
        while (_nextZ < playerZ + segmentLength * segmentsAhead) SpawnSegment();
        while (_segments.Count > 0 &&
               _segments.Peek().transform.position.z + segmentLength < playerZ - segmentLength * segmentsBehind)
            Placeholder.Kill(_segments.Dequeue());
    }

    void SpawnSegment()
    {
        var seg = new GameObject("RoadSegment").transform;
        seg.SetParent(transform, false);
        seg.position = new Vector3(0, 0, _nextZ);
        var centre = new Vector3(0, 0, segmentLength / 2f);

        if (roadSegmentPrefab != null)
        {
            Instantiate(roadSegmentPrefab, seg.position + centre, Quaternion.identity, seg);
        }
        else
        {
            var road = Placeholder.Shape(PrimitiveType.Cube, seg, centre + Vector3.down * 0.05f,
                new Vector3(roadWidth, 0.1f, segmentLength), new Color(0.45f, 0.33f, 0.2f));
            Surface(road, roadMaterial, roadWidth);
            foreach (var side in new[] { -1f, 1f })
            {
                var ground = Placeholder.Shape(PrimitiveType.Cube, seg,
                    centre + new Vector3(side * (roadWidth / 2 + groundWidth / 2), -0.08f, 0),
                    new Vector3(groundWidth, 0.1f, segmentLength), new Color(0.16f, 0.36f, 0.18f));
                Surface(ground, groundMaterial, groundWidth);
            }
        }

        bool anyLayer = false;
        foreach (var layer in propLayers)
        {
            if (layer == null || layer.prefabs.Count == 0) continue;
            anyLayer = true;
            foreach (var side in new[] { -1f, 1f })
            {
                // Allow fractional amounts, e.g. 0.5 = one every other road piece.
                int count = Mathf.FloorToInt(layer.perSidePerSegment);
                if (Random.value < layer.perSidePerSegment - count) count++;
                for (int i = 0; i < count; i++)
                {
                    float d = Random.Range(layer.minDistanceFromRoad, layer.maxDistanceFromRoad);
                    var pos = new Vector3(side * (roadWidth / 2 + d), 0, Random.Range(0f, segmentLength));
                    SpawnPrefab(seg, layer.prefabs[Random.Range(0, layer.prefabs.Count)], pos,
                                Random.Range(layer.scale.x, layer.scale.y));
                }
            }
        }

        if (!anyLayer)
            foreach (var side in new[] { -1f, 1f })
                for (int i = 0; i < propsPerSidePerSegment; i++)
                {
                    var pos = new Vector3(side * (roadWidth / 2 + 1.5f + Random.Range(0f, forestDepth)), 0,
                                          Random.Range(0f, segmentLength));
                    float s = Random.Range(propScale.x, propScale.y);
                    if (decorationPrefabs.Count > 0)
                        SpawnPrefab(seg, decorationPrefabs[Random.Range(0, decorationPrefabs.Count)], pos, s);
                    else
                        PlaceholderProp(seg, pos, s);
                }

        _segments.Enqueue(seg.gameObject);
        _nextZ += segmentLength;
    }

    // Put a material on a ground/road block and tile its texture so it isn't stretched.
    void Surface(GameObject block, Material mat, float width)
    {
        if (mat == null) return;
        var r = block.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        _block ??= new MaterialPropertyBlock();
        var tiling = new Vector4(width / textureTileSize, segmentLength / textureTileSize, 0, 0);
        _block.SetVector("_MainTex_ST", tiling);
        _block.SetVector("_BaseMap_ST", tiling); // URP-style materials
        r.SetPropertyBlock(_block);
    }

    void SpawnPrefab(Transform seg, GameObject prefab, Vector3 localPos, float scale)
    {
        if (prefab == null) return;
        var go = Instantiate(prefab, seg);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        go.transform.localScale *= scale;
        // The runner doesn't use physics, so colliders on scenery only cost time.
        foreach (var c in go.GetComponentsInChildren<Collider>()) Placeholder.Kill(c);
    }

    // Placeholder fantasy forest: tall trees with a few glowing-coloured mushrooms.
    void PlaceholderProp(Transform seg, Vector3 localPos, float s)
    {
        var prop = new GameObject("Prop").transform;
        prop.SetParent(seg, false);
        prop.localPosition = localPos;
        prop.localScale = Vector3.one * s;
        if (Random.value < 0.8f)
        {
            float h = Random.Range(3f, 6f);
            Placeholder.Shape(PrimitiveType.Cylinder, prop, new Vector3(0, h / 2, 0), new Vector3(0.4f, h / 2, 0.4f),
                new Color(0.3f, 0.2f, 0.12f));
            var leaf = Color.Lerp(new Color(0.1f, 0.45f, 0.25f), new Color(0.25f, 0.6f, 0.45f), Random.value);
            Placeholder.Shape(PrimitiveType.Sphere, prop, new Vector3(0, h + 0.8f, 0), Vector3.one * Random.Range(2.2f, 3.4f), leaf);
        }
        else
        {
            var cap = Random.value < 0.5f ? new Color(0.85f, 0.2f, 0.6f) : new Color(0.3f, 0.75f, 0.95f);
            Placeholder.Shape(PrimitiveType.Cylinder, prop, new Vector3(0, 0.35f, 0), new Vector3(0.18f, 0.35f, 0.18f),
                new Color(0.95f, 0.92f, 0.8f));
            Placeholder.Shape(PrimitiveType.Sphere, prop, new Vector3(0, 0.75f, 0), new Vector3(0.9f, 0.45f, 0.9f), cap);
        }
    }
}
