
// Check camera setup
var cam = UnityEngine.Camera.main;
if (cam != null)
{
    UnityEngine.Debug.Log($"Main Camera: pos={cam.transform.position}, rot={cam.transform.rotation.eulerAngles}, ortho={cam.orthographic}, fov={cam.fieldOfView}, near={cam.nearClipPlane}, far={cam.farClipPlane}");
    UnityEngine.Debug.Log($"Camera worldToCameraMatrix:\n{cam.worldToCameraMatrix}");
}

// Check ProgressCanvas
var canvas = UnityEngine.GameObject.Find("ProgressCanvas");
if (canvas != null)
{
    var c = canvas.GetComponent<UnityEngine.Canvas>();
    UnityEngine.Debug.Log($"Canvas: renderMode={c.renderMode}, worldCamera={c.worldCamera}, sortingOrder={c.sortingOrder}");
    var rt = canvas.GetComponent<UnityEngine.RectTransform>();
    UnityEngine.Debug.Log($"Canvas RT: pos={rt.position}, size={rt.sizeDelta}, scale={rt.localScale}");

    // Check text child
    var texts = canvas.GetComponentsInChildren<UnityEngine.UI.Text>();
    foreach (var t in texts)
    {
        UnityEngine.Debug.Log($"Text: text='{t.text}', fontSize={t.fontSize}, color={t.color}, enabled={t.enabled}, gameObject active={t.gameObject.activeSelf}");
        var tr = t.GetComponent<UnityEngine.RectTransform>();
        UnityEngine.Debug.Log($"Text RT: pos={tr.position}, localPos={tr.localPosition}, size={tr.sizeDelta}, scale={tr.localScale}");
    }
}
else
{
    UnityEngine.Debug.Log("ProgressCanvas NOT FOUND");
}
