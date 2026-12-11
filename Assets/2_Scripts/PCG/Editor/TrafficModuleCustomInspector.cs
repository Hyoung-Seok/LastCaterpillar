using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

[CustomEditor(typeof(TrafficModule))]
public class TrafficModuleCustomInspector : Editor
{
    [SerializeField] private VisualTreeAsset uxml;
    
    private List<Button> _subCellBtnList;
    private SerializedProperty _blockedSubCellsProp;
    
    public override VisualElement CreateInspectorGUI()
    {
        var root = uxml.CloneTree();
        
        GetSerializedProperties(root);
        
        var subCellBtnRoot = root.Q<VisualElement>("SubCellGroup");
        _subCellBtnList = subCellBtnRoot.Query<Button>().ToList();

        RegisterCellBlockBtnEvents(); 
        SyncSubCellState();

        return root;
    }

    private void GetSerializedProperties(TemplateContainer r)
    {
        _blockedSubCellsProp = serializedObject.FindProperty("blockedSubCells");
        
        r.TrackPropertyValue(_blockedSubCellsProp, _ => SyncSubCellState());
    }

    private void RegisterCellBlockBtnEvents()
    {
        for (var i = 0; i < _subCellBtnList.Count; i++)
        {
            var index = i;
            _subCellBtnList[i].clicked += () => OnSubCellBtnClick(index);
        }
    }

    private void SyncSubCellState()
    {
        serializedObject.Update();
        
        for (var i = 0; i < _blockedSubCellsProp.arraySize; i++)
        {
            SyncSubCellState(i);
        }
    }

    private void SyncSubCellState(int index)
    {
        var button = _subCellBtnList[index];
        var isBlocked = _blockedSubCellsProp.GetArrayElementAtIndex(index).boolValue;

        button.style.backgroundColor = isBlocked ? Color.red : Color.green;
        button.text = isBlocked ? "Blocked" : "Passable";
    }

    private void OnSubCellBtnClick(int index)
    {
        // SerializedObject - 실제 컴포넌트(여기선 TrafficModule)의 복사본
        // 복사본을 실제 값으로 업데이트
        serializedObject.Update();
        
        var elements = _blockedSubCellsProp.GetArrayElementAtIndex(index);
        elements.boolValue = !elements.boolValue;
        
        // 복사본을 실제 컴포넌트에 반영
        serializedObject.ApplyModifiedProperties();
        
        SyncSubCellState(index);
    }
}
