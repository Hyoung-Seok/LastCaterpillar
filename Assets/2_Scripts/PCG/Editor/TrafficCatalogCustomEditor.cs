using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TrafficCatalog))]
public class TrafficCatalogCustomEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        using (new EditorGUI.DisabledScope(true))
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("concepts"), true);
        }
        
        serializedObject.ApplyModifiedProperties();
    }
}
