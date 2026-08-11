
// Find a HexTile in the scene to understand its actual world rotation
var tiles = UnityEngine.Object.FindObjectsOfType<HexaSort.HexTile>();
foreach (var t in tiles)
{
    UnityEngine.Debug.Log($"HexTile: {t.name}, pos={t.transform.position}, rot={t.transform.rotation.eulerAngles}");
    // Get the first hexagon child's MeshRenderer
    var mr = t.GetComponentInChildren<MeshRenderer>();
    if (mr != null)
        UnityEngine.Debug.Log($"  Hexagon mesh world rot: {mr.transform.rotation.eulerAngles}, pos: {mr.transform.position}");
}
