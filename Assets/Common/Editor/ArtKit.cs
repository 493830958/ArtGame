using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ArtGame.EditorTools
{
    /// <summary>各关搭建场景时共用的工具：取素材、建材质、建素材库。</summary>
    public static class ArtKit
    {
        public const string Common = "Assets/Common";

        public static T Load<T>(string root, string name) where T : UnityEngine.Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(root + ArtImporter.Sub + name + ".png");
            if (!a) a = AssetDatabase.LoadAssetAtPath<T>(Common + ArtImporter.Sub + name + ".png");
            if (!a) throw new Exception("缺少素材 " + name);
            return a;
        }

        public static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int k = path.LastIndexOf('/'); Folder(path.Substring(0, k)); AssetDatabase.CreateFolder(path.Substring(0, k), path.Substring(k + 1));
        }

        public static Material Mat(string root, string name, string shader, Action<Material> f = null)
        {
            Folder(root + "/Data"); string p = root + "/Data/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, p); }
            f?.Invoke(m); EditorUtility.SetDirty(m); return m;
        }

        public static ClipLibrary Library(string root, string name)
        {
            Folder(root + "/Data"); string p = root + "/Data/" + name + ".asset"; var lib = AssetDatabase.LoadAssetAtPath<ClipLibrary>(p);
            if (!lib) { lib = ScriptableObject.CreateInstance<ClipLibrary>(); AssetDatabase.CreateAsset(lib, p); }
            var items = ArtImporter.Map(root).Values.Where(i => !i.data).ToArray(); Sprite S(string n) => Load<Sprite>(root, n);
            lib.clips = items.Where(i => !string.IsNullOrEmpty(i.clip)).GroupBy(i => i.clip).Select(g => new Clip { name = g.Key, frames = g.GroupBy(i => i.index).OrderBy(q => q.Key).Select(q => { var o = q.OrderBy(i => i.sub).ToArray(); return new Frame { sprite = S(o[0].name), subs = o.Select(i => S(i.name)).ToArray(), ticks = o[0].ticks, label = o[0].label }; }).ToArray() }).ToArray();
            lib.sprites = root == Common ? items.Where(i => string.IsNullOrEmpty(i.clip)).Select(i => S(i.name)).ToArray() : new Sprite[0];
            lib.painted = Mat(Common, "Painted", "ArtGame/Painted"); lib.actor = Mat(Common, "Actor", "ArtGame/Actor"); lib.glow = Mat(Common, "Glow", "ArtGame/Glow");
            EditorUtility.SetDirty(lib); return lib;
        }

        [MenuItem("ArtGame/重建公共素材库")] public static void RebuildCommon() { Library(Common, "CommonClips"); AssetDatabase.SaveAssets(); }
    }
}
