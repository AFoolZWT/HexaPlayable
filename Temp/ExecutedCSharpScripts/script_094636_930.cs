
var hexagonPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/MainGame/Art/Prefab/Module/HexagonItem.prefab");
var mr = hexagonPrefab.GetComponentInChildren<MeshRenderer>();
if (mr != null)
{
    var bounds = mr.sharedMesh.bounds;
    UnityEngine.Debug.Log($"Hexagon mesh bounds: size=({bounds.size.x}, {bounds.size.y}, {bounds.size.z}) center=({bounds.center.x}, {bounds.center.y}, {bounds.center.z})");
    UnityEngine.Debug.Log($"Hexagon mesh local scale of RotateBase child: {mr.transform.localScale}");
    UnityEngine.Debug.Log($"Hexagon mesh path: {mr.transform.name}");
    UnityEngine.Debug.Log($"Hexagon mesh root: {mr.transform.root.name}");
    // Walk up to see all parent transforms
    var t = mr.transform;
    while (t != null)
    {
        UnityEngine.Debug.Log($"  [{t.name}] pos={t.localPosition} rot={t.localEulerAngles} scale={t.localScale}");
        t = t.parent;
    }
}
