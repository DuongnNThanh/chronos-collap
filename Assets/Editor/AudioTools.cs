#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 1. Tự chỉnh cách nhập file âm thanh khi thả vào Assets/Audio/Resources:
///    - Music/: phát kiểu stream (không tốn RAM), nén Vorbis.
///    - SFX/  : giải nén sẵn khi tải (phát ngay không trễ), chuyển mono.
/// 2. Menu Chronos > Am thanh > Kiem tra file am thanh: liệt kê file đã có / còn thiếu.
/// </summary>
public class AudioImportRules : AssetPostprocessor
{
    private void OnPreprocessAudio()
    {
        string p = assetPath.Replace('\\', '/');
        var ai = (AudioImporter)assetImporter;
        if (p.Contains("/Audio/Resources/Music/"))
        {
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            ai.defaultSampleSettings = s;
            ai.loadInBackground = true;
        }
        else if (p.Contains("/Audio/Resources/SFX/"))
        {
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.8f;
            ai.defaultSampleSettings = s;
            ai.forceToMono = true;
        }
    }
}

public static class AudioTools
{
    public const string Root = "Assets/Audio/Resources/";
    private static readonly string[] Exts = { ".wav", ".ogg", ".mp3", ".aif", ".aiff" };

    [MenuItem("Chronos/Am thanh/Kiem tra file am thanh")]
    public static void Check()
    {
        Directory.CreateDirectory(Root + "SFX");
        Directory.CreateDirectory(Root + "Music");
        AssetDatabase.Refresh();

        var have = new List<string>(); var miss = new List<string>();
        foreach (string n in AudioManager.AllSfxNames()) (Exists("SFX", n) ? have : miss).Add(n);

        var music = new SortedSet<string>(AudioManager.MusicTable.Values.Concat(AudioManager.AmbienceTable.Values));
        var mHave = music.Where(n => Exists("Music", n)).ToList();
        var mMiss = music.Where(n => !Exists("Music", n)).ToList();

        // file thừa (tên không có trong bảng nào) -> có thể đặt sai tên
        var known = new HashSet<string>(AudioManager.AllSfxNames().Concat(music));
        var extra = new List<string>();
        foreach (string sub in new[] { "SFX", "Music" })
            foreach (string f in Directory.GetFiles(Root + sub))
                if (Exts.Contains(Path.GetExtension(f).ToLowerInvariant()) && !known.Contains(Path.GetFileNameWithoutExtension(f)))
                    extra.Add(sub + "/" + Path.GetFileName(f));

        var sb = new StringBuilder();
        sb.AppendLine("[AudioTools] NHẠC NỀN: có " + mHave.Count + "/" + music.Count + (mMiss.Count > 0 ? "  - THIẾU: " + string.Join(", ", mMiss) : ""));
        sb.AppendLine("[AudioTools] HIỆU ỨNG: có " + have.Count + "/" + (have.Count + miss.Count));
        if (miss.Count > 0) sb.AppendLine("  THIẾU (" + Root + "SFX/): " + string.Join(", ", miss));
        if (extra.Count > 0) sb.AppendLine("  FILE KHÔNG DÙNG (sai tên?): " + string.Join(", ", extra));
        sb.AppendLine("  Tên ghép 'a|b' trong bảng: thiếu a thì dùng b, nên không cần đủ hết vẫn có tiếng. Danh sách: docs/AmThanh_DanhSach.md");
        Debug.Log(sb.ToString());
        EditorUtility.DisplayDialog("Kiểm tra âm thanh",
            "Nhạc nền: " + mHave.Count + "/" + music.Count + "\nHiệu ứng: " + have.Count + "/" + (have.Count + miss.Count) +
            (extra.Count > 0 ? "\nFile sai tên / không dùng: " + extra.Count : "") + "\n\nChi tiết ở cửa sổ Console.", "OK");
    }

    [MenuItem("Chronos/Am thanh/Mo thu muc am thanh")]
    public static void OpenFolder()
    {
        Directory.CreateDirectory(Root + "SFX");
        Directory.CreateDirectory(Root + "Music");
        AssetDatabase.Refresh();
        EditorUtility.RevealInFinder(Root + "SFX");
    }

    private static bool Exists(string sub, string name)
    {
        return Exts.Any(e => File.Exists(Root + sub + "/" + name + e));
    }
}
#endif
