
var hexagonPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/MainGame/Art/Prefab/Module/HexagonItem.prefab");
var go = UnityEngine.Object.Instantiate(hexagonPrefab);
go.transform.localRotation = UnityEngine.Quaternion.Euler(90, 0, 0);
go.transform.localScale = UnityEngine.Vector3.one;
var mr = go.GetComponentInChildren<MeshRenderer>();
if (mr != null)
{
    var b = mr.bounds;
    UnityEngine.Debug.Log($"World bounds after X=90 rotation: size=({b.size.x}, {b.size.y}, {b.size.z}) center=({b.center.x}, {b.center.y}, {b.center.z})");
}
UnityEngine.Object.DestroyImmediate(go);
