using UnityEngine;

// Build a render-only copy. The traffic agent owns all physics and colliders.
public static class TrafficCarVisual
{
    static TrafficCarCatalog catalog;
    static Material body, lit;
    static bool warned;
    static readonly System.Collections.Generic.HashSet<int> warnedChildEntries =
        new System.Collections.Generic.HashSet<int>();

    static bool Prepare()
    {
        if (!catalog) catalog = Resources.Load<TrafficCarCatalog>("TrafficCarCatalog");
        if (!catalog || catalog.models == null || catalog.models.Length == 0 || !catalog.atlas)
        {
            if (!warned) Debug.LogError("Traffic car catalog or atlas is missing. Imported traffic cannot be spawned.");
            warned = true;
            return false;
        }
        if (body && lit) return true;
        var template = Resources.Load<Material>("BuiltinShaders/Standard");
        if (!template) return false;
        body = new Material(template) { name = "Traffic car atlas", enableInstancing = true };
        body.SetTexture("_MainTex", catalog.atlas);
        body.SetColor("_Color", Color.white);
        body.SetFloat("_Metallic", 0.15f);
        body.SetFloat("_Glossiness", 0.4f);
        lit = new Material(body) { name = "Traffic car lights", enableInstancing = true };
        lit.SetTexture("_EmissionMap", catalog.atlas);
        lit.SetColor("_EmissionColor", Color.white * 0.7f);
        lit.EnableKeyword("_EMISSION");
        return true;
    }

    public static bool TryBuild(Transform parent, int index)
    {
        if (!Prepare()) return false;
        // Skip any missing or invalid entries and try the next model.
        for (int n = 0; n < catalog.models.Length; n++)
        {
            int modelIndex = (index + n) % catalog.models.Length;
            var source = catalog.models[modelIndex];
            if (!source) continue;
            // Catalog entries must point to the prefab root. A child reference can
            // otherwise spawn just one tire as an entire moving traffic vehicle.
            if (source.transform.parent)
            {
                if (warnedChildEntries.Add(modelIndex))
                    Debug.LogWarning("Traffic catalog entry " + modelIndex + " points to a prefab child. Assign the car prefab root.");
                continue;
            }
            var filters = source.GetComponentsInChildren<MeshFilter>(false);
            Bounds bounds = new Bounds();
            bool found = false;
            foreach (var filter in filters)
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (!filter.sharedMesh || !renderer || !renderer.enabled) continue;
                Matrix4x4 matrix = source.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                Bounds meshBounds = filter.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 offset = Vector3.Scale(meshBounds.extents, new Vector3(
                        (corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                    Vector3 point = matrix.MultiplyPoint3x4(meshBounds.center + offset);
                    if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; }
                    else bounds.Encapsulate(point);
                }
            }
            if (!found || bounds.size.x < 0.01f || bounds.size.y < 0.01f || bounds.size.z < 0.01f) continue;

            var model = new GameObject("Imported traffic car").transform;
            model.SetParent(parent, false);
            float scale = Mathf.Min(1.7f / bounds.size.x, 1.45f / bounds.size.y, 4.2f / bounds.size.z);
            model.localScale = Vector3.one * scale;
            model.localPosition = new Vector3(-bounds.center.x * scale, -0.2f - bounds.min.y * scale, -bounds.center.z * scale);
            CopyNode(source.transform, model, true);
            return true;
        }
        return false;
    }

    static void CopyNode(Transform source, Transform parent, bool root)
    {
        var node = new GameObject(source.name).transform;
        node.SetParent(parent, false);
        if (!root)
        {
            node.localPosition = source.localPosition;
            node.localRotation = source.localRotation;
            node.localScale = source.localScale;
        }
        var filter = source.GetComponent<MeshFilter>();
        var renderer = source.GetComponent<MeshRenderer>();
        if (filter && filter.sharedMesh && renderer && renderer.enabled)
        {
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            var copy = node.gameObject.AddComponent<MeshRenderer>();
            var originals = renderer.sharedMaterials;
            var materials = new Material[originals.Length];
            for (int i = 0; i < originals.Length; i++)
                materials[i] = originals[i] && originals[i].name.IndexOf("Bloom", System.StringComparison.OrdinalIgnoreCase) >= 0 ? lit : body;
            copy.sharedMaterials = materials;
        }
        foreach (Transform child in source)
            if (child.gameObject.activeSelf) CopyNode(child, node, false);
    }
}
