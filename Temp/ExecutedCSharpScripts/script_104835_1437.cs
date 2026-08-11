
// Check editor state
var state = UnityEditor.EditorApplication.isPlaying;
UnityEngine.Debug.Log($"IsPlaying: {state}");
var spawner = UnityEngine.GameObject.Find("Hexa_Spawner");
if (spawner != null)
{
    var comp = spawner.GetComponent<HexaSort.HexaSpawner>();
    UnityEngine.Debug.Log($"Spawner found, _introFrozen likely via reflection");
    var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    var introFrozen = typeof(HexaSort.HexaSpawner).GetField("_introFrozen", flags).GetValue(comp);
    var isTransferring = typeof(HexaSort.HexaSpawner).GetField("_isTransferring", flags).GetValue(comp);
    var continuousSpawning = typeof(HexaSort.HexaSpawner).GetField("_continuousSpawning", flags).GetValue(comp);
    UnityEngine.Debug.Log($"introFrozen={introFrozen}, isTransferring={isTransferring}, continuousSpawning={continuousSpawning}");
    
    // Check active tiles
    var activeTiles = typeof(HexaSort.HexaSpawner).GetField("_activeTiles", flags).GetValue(comp) as System.Collections.IList;
    UnityEngine.Debug.Log($"Active tiles count: {activeTiles.Count}");
    foreach (var tile in activeTiles)
    {
        var go = tile as UnityEngine.GameObject;
        if (go != null)
            UnityEngine.Debug.Log($"  Tile: {go.name}, pos={go.transform.position}, rot={go.transform.rotation.eulerAngles}");
    }
}
else
{
    UnityEngine.Debug.Log("Hexa_Spawner not found");
}
