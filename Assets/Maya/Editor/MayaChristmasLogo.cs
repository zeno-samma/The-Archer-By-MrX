using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Only the loading screen is seasonal. All application branding remains unchanged.
internal sealed class MayaChristmasLogo : IDisposable
{
    const string ScenePath = "Assets/The Archer/Scenes/Loading Screen.unity";
    const string Original = "Assets/The Archer/Sprites/";
    const string Christmas = "Assets/Maya/Noel/";
    readonly Scene scene;
    readonly bool close;
    readonly Image background, title;
    readonly Sprite backdrop, wordmark;
    readonly Sprite originalBackdrop, originalTitle;
    readonly bool originallyActive, festive;
    bool changed;

    public MayaChristmasLogo(bool festive)
    {
        this.festive = festive;
        backdrop = Pair<Sprite>("UI/ArcBorn Loading Background", "Winter Loading", out var other);
        wordmark = Read<Sprite>(Christmas + "Logo Noel.png");
        scene = SceneManager.GetSceneByPath(ScenePath);
        close = !scene.isLoaded;
        if (close) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            if (scene.isDirty || !AssetDatabase.IsOpenForEdit(ScenePath))
                throw new InvalidOperationException("Hãy lưu các chỉnh sửa của Loading Screen trước khi đổi sự kiện.");
            var canvas = scene.GetRootGameObjects().Single(x => x.name == "Canvas");
            background = canvas.transform.Find("Loading/Background").GetComponent<Image>();
            title = background.transform.Find("ArcBorn Noel").GetComponent<Image>();
            originalBackdrop = background.sprite;
            originalTitle = title.sprite;
            originallyActive = title.gameObject.activeSelf;
            Check(originalBackdrop, backdrop, other);
            if (originallyActive != (originalTitle == wordmark))
                throw new InvalidOperationException("Giữ trạng thái hiển thị tùy chỉnh của logo trong Loading Screen.");
            if (title.sprite && title.sprite != wordmark) throw new InvalidOperationException("Giữ logo tùy chỉnh ở Loading Screen.");
        }
        catch { Dispose(); throw; }
    }

    static T Read<T>(string path) where T : UnityEngine.Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        return asset ? asset : throw new FileNotFoundException(path);
    }

    T Pair<T>(string normal, string noel, out T other) where T : UnityEngine.Object
    {
        var a = Read<T>(Original + normal + ".png");
        var b = Read<T>(Christmas + noel + ".png");
        other = festive ? a : b;
        return festive ? b : a;
    }

    static void Check(UnityEngine.Object current, UnityEngine.Object a, UnityEngine.Object b)
    {
        if (current != a && current != b)
            throw new InvalidOperationException("Giữ ảnh tùy chỉnh. Kiểm tra " + AssetDatabase.GetAssetPath(current));
    }

    public void Save()
    {
        var target = festive ? wordmark : null;
        bool updateScene = background.sprite != backdrop || title.sprite != target || title.gameObject.activeSelf != festive;
        if (!updateScene) return;
        changed = true;
        Write(backdrop, target, festive);
    }

    public void Restore()
    {
        if (!changed) return;
        Write(originalBackdrop, originalTitle, originallyActive);
        changed = false;
    }

    void Write(Sprite image, Sprite logo, bool show)
    {
        background.sprite = image;
        title.sprite = logo;
        title.gameObject.SetActive(show);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
    }

    public void Dispose()
    {
        if (close && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
    }
}
