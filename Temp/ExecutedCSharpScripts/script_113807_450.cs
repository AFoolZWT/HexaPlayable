
var spawner = UnityEngine.GameObject.Find("Hexa_Spawner");
var comp = spawner.GetComponent<HexaSort.HexaSpawner>();
UnityEngine.Debug.Log($"targetRequiredCount = {comp.targetRequiredCount}");
UnityEditor.EditorUtility.SetDirty(spawner);
var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
