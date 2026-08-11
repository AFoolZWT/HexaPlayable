
var spawner = UnityEngine.GameObject.Find("Hexa_Spawner");
if (spawner != null)
{
    var comp = spawner.GetComponent<HexaSort.HexaSpawner>();
    if (comp != null)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var tcField = typeof(HexaSort.HexaSpawner).GetField("_targetTilesCollected", flags);
        var ccField = typeof(HexaSort.HexaSpawner).GetField("_targetCurrentCount", flags);
        UnityEngine.Debug.Log($"targetRequiredCount (serialized) = {comp.targetRequiredCount}");
        UnityEngine.Debug.Log($"_targetTilesCollected (runtime) = {tcField.GetValue(comp)}");
        UnityEngine.Debug.Log($"_targetCurrentCount (runtime) = {ccField.GetValue(comp)}");
        UnityEngine.Debug.Log($"_targetColorIndex = {typeof(HexaSort.HexaSpawner).GetField("_targetColorIndex", flags).GetValue(comp)}");
    }
}
