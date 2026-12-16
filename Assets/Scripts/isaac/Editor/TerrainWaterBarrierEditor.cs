using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TerrainWaterBarrier))]
public class TerrainWaterBarrierEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        TerrainWaterBarrier barrier = (TerrainWaterBarrier)target;
        MeshCollider mc = barrier.GetComponent<MeshCollider>();

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Barrier Mesh Tools", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            $"Effective Water Threshold Y: {barrier.EffectiveThresholdY:F3}\n" +
            (mc != null && mc.sharedMesh != null
                ? $"Current Mesh: {mc.sharedMesh.name} ({mc.sharedMesh.vertexCount} verts, {mc.sharedMesh.triangles.Length / 3} tris)"
                : "No barrier mesh generated yet."),
            MessageType.Info);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Rebuild Barrier Mesh", GUILayout.Height(28)))
        {
            Undo.RecordObject(mc, "Rebuild Water Barrier Mesh");
            Mesh generated = barrier.RebuildBarrierMesh();
            if (generated != null)
            {
                EditorUtility.SetDirty(barrier);
                EditorUtility.SetDirty(mc);
                SceneView.RepaintAll();
            }
        }

        if (GUILayout.Button("Clear", GUILayout.Width(70), GUILayout.Height(28)))
        {
            Undo.RecordObject(mc, "Clear Water Barrier Mesh");
            barrier.ClearBarrierMesh();
            EditorUtility.SetDirty(barrier);
            EditorUtility.SetDirty(mc);
            SceneView.RepaintAll();
        }
        EditorGUILayout.EndHorizontal();

        if (mc != null && mc.sharedMesh != null)
        {
            if (GUILayout.Button("Save Mesh as Asset..."))
            {
                string path = EditorUtility.SaveFilePanelInProject(
                    "Save Water Barrier Mesh",
                    $"{barrier.gameObject.name}_WaterBarrier",
                    "asset",
                    "Choose where to save the baked barrier mesh asset.");

                if (!string.IsNullOrEmpty(path))
                {
                    Mesh assetCopy = Object.Instantiate(mc.sharedMesh);
                    assetCopy.name = System.IO.Path.GetFileNameWithoutExtension(path);
                    AssetDatabase.CreateAsset(assetCopy, path);
                    AssetDatabase.SaveAssets();

                    Undo.RecordObject(mc, "Assign Saved Water Barrier Mesh");
                    barrier.AssignSavedMesh(assetCopy);
                    EditorUtility.SetDirty(barrier);
                    EditorUtility.SetDirty(mc);
                }
            }
        }
    }
}
