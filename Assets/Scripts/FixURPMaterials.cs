#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public class FixURPMaterials : EditorWindow
{
    [MenuItem("Tools/Fix YFGM to URP")]
    static void FixAll()
    {
        string matFolder = "Assets/YughuesFreeGroundMaterials/Materials";
        string texFolder = "Assets/YughuesFreeGroundMaterials/Textures";
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");

        string[] guids = AssetDatabase.FindAssets("t:Material", new[] { matFolder });
        int count = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) continue;

            mat.shader = urpLit;

            string baseName = mat.name.Replace("M_YFGM", "T_YFGM");

            AssignTexture(mat, baseName + "_d", "_BaseMap", texFolder);
            AssignTexture(mat, baseName + "_n", "_BumpMap", texFolder);
            AssignTexture(mat, baseName + "_s", "_SpecGlossMap", texFolder);
            AssignTexture(mat, baseName + "_e", "_EmissionMap", texFolder);

            EditorUtility.SetDirty(mat);
            count++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Materiales convertidos: " + count);
    }

    static void AssignTexture(Material mat, string search, string slot, string folder)
    {
        string[] found = AssetDatabase.FindAssets(search, new[] { folder });
        if (found.Length > 0)
        {
            string p = AssetDatabase.GUIDToAssetPath(found[0]);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            if (tex != null) mat.SetTexture(slot, tex);
        }
    }
}
#endif