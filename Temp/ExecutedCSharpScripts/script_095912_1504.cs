
var spawner = UnityEngine.GameObject.Find("Hexa_Spawner");
if (spawner == null)
{
    UnityEngine.Debug.LogError("Hexa_Spawner not found");
    return;
}
var comp = spawner.GetComponent<HexaSort.HexaSpawner>();
if (comp == null)
{
    UnityEngine.Debug.LogError("HexaSpawner component not found");
    return;
}

var blueMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/MainGame/Art/Material/Dynamic/GameAreaMaterial/Blue.mat");
var redMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/MainGame/Art/Material/Dynamic/GameAreaMaterial/Red.mat");
var whiteMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/MainGame/Art/Material/Dynamic/GameAreaMaterial/White.mat");

if (blueMat == null || redMat == null || whiteMat == null)
{
    UnityEngine.Debug.LogError($"Material load failed: blue={blueMat}, red={redMat}, white={whiteMat}");
    return;
}

var materialsField = typeof(HexaSort.HexaSpawner).GetField("hexaMaterials", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
materialsField.SetValue(comp, new UnityEngine.Material[] { blueMat, redMat, whiteMat });

UnityEditor.EditorUtility.SetDirty(spawner);
var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);

UnityEngine.Debug.Log("hexaMaterials assigned: Blue, Red, White");
