
var hexagonPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/MainGame/Art/Prefab/Module/HexagonItem.prefab");
var go = UnityEngine.Object.Instantiate(hexagonPrefab);
go.transform.localRotation = UnityEngine.Quaternion.Euler(90, 0, 0);
go.transform.localScale = UnityEngine.Vector3.one;

var mr = go.GetComponentInChildren<MeshRenderer>();
if (mr != null)
{
    UnityEngine.Debug.Log($"Hexagon world rotation: {mr.transform.rotation.eulerAngles}");
    UnityEngine.Debug.Log($"Hexagon local rotation: {mr.transform.localRotation.eulerAngles}");
    UnityEngine.Debug.Log($"Hexagon local position: {mr.transform.localPosition}");
    var t = mr.transform;
    while (t != null)
    {
        UnityEngine.Debug.Log($"  [{t.name}] localRot={t.localRotation.eulerAngles} localPos={t.localPosition}");
        t = t.parent;
    }
}
UnityEngine.Object.DestroyImmediate(go);
