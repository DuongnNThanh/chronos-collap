#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Dùng cho các tool dựng scene (BuildMan1914...): giữ lại MỌI chỉnh tay của ND khi dựng lại.
///  - Backup(): chép file scene hiện tại vào &lt;project&gt;/SceneBackups/&lt;tên scene&gt;/ trước khi dựng (giữ 20 bản mới nhất).
///  - Capture(): chụp vị trí / góc xoay / tỉ lệ của mọi đối tượng (cả RectTransform: neo, kích thước) dưới các gốc đã cho,
///    và các giá trị số / chữ / màu / âm thanh trên mọi script dưới các gốc đó (trừ mảng và trạng thái chạy).
///  - Apply(): sau khi dựng xong, trả lại các giá trị đã chụp cho đối tượng cùng đường dẫn (cùng tên, cùng cha).
/// </summary>
public static class SceneLayoutKeeper
{
    public const int MaxBackups = 20;

    internal class TfState
    {
        public bool rect;
        public Vector3 pos; public Quaternion rot; public Vector3 scale;
        public Vector2 anchorMin, anchorMax, pivot, sizeDelta;
    }

    internal class PropState { public SerializedPropertyType type; public object value; }

    public class Snapshot
    {
        internal readonly Dictionary<string, TfState> transforms = new Dictionary<string, TfState>();
        internal readonly Dictionary<string, Dictionary<string, PropState>> props = new Dictionary<string, Dictionary<string, PropState>>();
        public int Count { get { return transforms.Count; } }
    }

    // ------------------------------------------------------------------ SAO LƯU
    /// <summary>Lưu scene đang mở (nếu có thay đổi chưa lưu) rồi chép file scene vào SceneBackups. Trả về đường dẫn bản sao (hoặc null).</summary>
    public static string Backup(string scenePath, string reason)
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path == scenePath && scene.isDirty) EditorSceneManager.SaveScene(scene);
        if (!File.Exists(scenePath)) return null;
        string name = Path.GetFileNameWithoutExtension(scenePath);
        string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "SceneBackups", name);
        Directory.CreateDirectory(dir);
        string dst = Path.Combine(dir, name + "_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + reason + ".unity");
        File.Copy(scenePath, dst, true);
        foreach (var old in new DirectoryInfo(dir).GetFiles("*.unity").OrderByDescending(f => f.LastWriteTimeUtc).Skip(MaxBackups))
            old.Delete();
        Debug.Log("[SceneLayoutKeeper] Đã sao lưu " + scenePath + " -> " + dst);
        return dst;
    }

    // ------------------------------------------------------------------ CHỤP / TRẢ LẠI
    public static Snapshot Capture(IEnumerable<GameObject> roots)
    {
        var snap = new Snapshot();
        foreach (var root in roots)
        {
            if (root == null) continue;
            Walk(root.transform, root.name, (t, path) =>
            {
                var s = new TfState { pos = t.localPosition, rot = t.localRotation, scale = t.localScale };
                var rt = t as RectTransform;
                if (rt != null)
                {
                    s.rect = true; s.pos = rt.anchoredPosition3D;
                    s.anchorMin = rt.anchorMin; s.anchorMax = rt.anchorMax; s.pivot = rt.pivot; s.sizeDelta = rt.sizeDelta;
                }
                snap.transforms[path] = s;
                foreach (var kv in Components(t, path))
                {
                    var so = new SerializedObject(kv.Value);
                    var dict = new Dictionary<string, PropState>();
                    var it = so.GetIterator();
                    bool enter = true;
                    while (it.Next(enter))
                    {
                        enter = it.propertyType == SerializedPropertyType.Generic && !it.isArray;
                        if (!Keepable(it)) continue;
                        object v = Read(it);
                        if (v != null || it.propertyType == SerializedPropertyType.ObjectReference) dict[it.propertyPath] = new PropState { type = it.propertyType, value = v };
                    }
                    snap.props[kv.Key] = dict;
                }
            });
        }
        return snap;
    }

    public static int Apply(Snapshot snap, IEnumerable<GameObject> roots)
    {
        if (snap == null) return 0;
        int n = 0;
        foreach (var root in roots)
        {
            if (root == null) continue;
            Walk(root.transform, root.name, (t, path) =>
            {
                TfState s;
                if (snap.transforms.TryGetValue(path, out s))
                {
                    var rt = t as RectTransform;
                    if (rt != null && s.rect)
                    {
                        rt.anchorMin = s.anchorMin; rt.anchorMax = s.anchorMax; rt.pivot = s.pivot; rt.sizeDelta = s.sizeDelta;
                        rt.anchoredPosition3D = s.pos;
                    }
                    else t.localPosition = s.pos;
                    t.localRotation = s.rot;
                    t.localScale = s.scale;
                    n++;
                }
                foreach (var kv in Components(t, path))
                {
                    Dictionary<string, PropState> dict;
                    if (!snap.props.TryGetValue(kv.Key, out dict)) continue;
                    var so = new SerializedObject(kv.Value);
                    foreach (var p in dict)
                    {
                        var prop = so.FindProperty(p.Key);
                        if (prop == null || prop.propertyType != p.Value.type) continue;
                        if (p.Value.type == SerializedPropertyType.ObjectReference && p.Value.value == null) continue;   // không xóa tham chiếu tool vừa gán
                        Write(prop, p.Value.value);
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            });
        }
        return n;
    }

    // ------------------------------------------------------------------ TIỆN ÍCH
    private static void Walk(Transform t, string path, System.Action<Transform, string> visit)
    {
        visit(t, path);
        var seen = new Dictionary<string, int>();
        for (int i = 0; i < t.childCount; i++)
        {
            Transform c = t.GetChild(i);
            if (c.name.EndsWith("_Glow")) continue;                                   // lớp sáng ItemHoverGlow tạo lúc chạy
            int k; seen.TryGetValue(c.name, out k); seen[c.name] = k + 1;
            Walk(c, path + "/" + c.name + (k > 0 ? "#" + k : ""), visit);
        }
    }

    private static IEnumerable<KeyValuePair<string, MonoBehaviour>> Components(Transform t, string path)
    {
        var count = new Dictionary<System.Type, int>();
        foreach (var mb in t.GetComponents<MonoBehaviour>())
        {
            if (mb == null) continue;
            System.Type ty = mb.GetType();
            if (ty.Namespace != null && ty.Namespace.StartsWith("UnityEngine")) continue;   // Image, Button, TMP...: do tool dựng quyết định
            if (ty.Namespace != null && ty.Namespace.StartsWith("TMPro")) continue;
            int k; count.TryGetValue(ty, out k); count[ty] = k + 1;
            yield return new KeyValuePair<string, MonoBehaviour>(path + "|" + ty.Name + "#" + k, mb);
        }
    }

    private static readonly HashSet<string> SkipFields = new HashSet<string> { "stage", "occupant" };   // trạng thái chạy / thứ tự xuất phát của câu đố

    private static bool Keepable(SerializedProperty p)
    {
        if (p.propertyPath.StartsWith("m_") || p.propertyPath.Contains(".Array.") || p.isArray && p.propertyType != SerializedPropertyType.String) return false;
        string root = p.propertyPath.Split('.')[0];
        if (SkipFields.Contains(root)) return false;
        switch (p.propertyType)
        {
            case SerializedPropertyType.Float:
            case SerializedPropertyType.Integer:
            case SerializedPropertyType.Boolean:
            case SerializedPropertyType.String:
            case SerializedPropertyType.Color:
            case SerializedPropertyType.Vector2:
            case SerializedPropertyType.Vector3:
            case SerializedPropertyType.Enum:
                return true;
            case SerializedPropertyType.ObjectReference:
                return p.objectReferenceValue is AudioClip || (p.objectReferenceValue == null && p.type.Contains("AudioClip"));   // âm thanh ND tự kéo vào
        }
        return false;
    }

    private static object Read(SerializedProperty p)
    {
        switch (p.propertyType)
        {
            case SerializedPropertyType.Float: return p.floatValue;
            case SerializedPropertyType.Integer: return p.intValue;
            case SerializedPropertyType.Boolean: return p.boolValue;
            case SerializedPropertyType.String: return p.stringValue;
            case SerializedPropertyType.Color: return p.colorValue;
            case SerializedPropertyType.Vector2: return p.vector2Value;
            case SerializedPropertyType.Vector3: return p.vector3Value;
            case SerializedPropertyType.Enum: return p.enumValueIndex;
            case SerializedPropertyType.ObjectReference: return p.objectReferenceValue;
        }
        return null;
    }

    private static void Write(SerializedProperty p, object v)
    {
        switch (p.propertyType)
        {
            case SerializedPropertyType.Float: p.floatValue = (float)v; break;
            case SerializedPropertyType.Integer: p.intValue = (int)v; break;
            case SerializedPropertyType.Boolean: p.boolValue = (bool)v; break;
            case SerializedPropertyType.String: p.stringValue = (string)v; break;
            case SerializedPropertyType.Color: p.colorValue = (Color)v; break;
            case SerializedPropertyType.Vector2: p.vector2Value = (Vector2)v; break;
            case SerializedPropertyType.Vector3: p.vector3Value = (Vector3)v; break;
            case SerializedPropertyType.Enum: p.enumValueIndex = (int)v; break;
            case SerializedPropertyType.ObjectReference: p.objectReferenceValue = (Object)v; break;
        }
    }
}
#endif
