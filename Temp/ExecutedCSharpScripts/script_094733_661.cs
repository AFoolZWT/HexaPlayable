
var hexagonPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/MainGame/Art/Prefab/Module/HexagonItem.prefab");
var mf = hexagonPrefab.GetComponentInChildren<MeshFilter>();
if (mf != null && mf.sharedMesh != null)
{
    var bounds = mf.sharedMesh.bounds;
    UnityEngine.Debug.Log($"Hexagon mesh bounds: size=({bounds.size.x}, {bounds.size.y}, {bounds.size.z}) center=({bounds.center.x}, {bounds.center.y}, {bounds.center.z})");
    var t = mf.transform;
    while (t != null)
    {
        UnityEngine.Debug.Log($"  [{t.name}] pos={t.localPosition} rot={t.localEulerAngles} scale={t.localScale}");
        t = t.parent;
    }
}
