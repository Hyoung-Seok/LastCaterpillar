using System;
using System.Collections.Generic;
using UnityEditor;
using System.IO;
using UnityEngine;

public class TrafficAssetLoader
{
    private const string RootPath = "Assets/Resources/TrafficArea";
    private const string TrafficCatalogPath = "Assets/6_Data/City/TrafficCatalog.asset";
    
    private const string NonPassableFolderName = "NP";
    private const string PassableFolderName = "P";
    private const string FillFolderName = "Fill";
    private const string ConceptConfigSoName = "ConceptConfig.asset";

    private enum TrafficAssetType
    {        
        NonPassable,
        Passable,
        Fill,
        None
    }
    
    public void Bake()
    {
        // 카탈로그 SO 찾기
        var catalog = AssetDatabase.LoadAssetAtPath<TrafficCatalog>(TrafficCatalogPath);

        if (catalog == null)
        {
            // 없으면 지정 폴더에 생성
            catalog = ScriptableObject.CreateInstance<TrafficCatalog>();
            AssetDatabase.CreateAsset(catalog, TrafficCatalogPath);
        }

        var conceptsList = new List<TrafficConcept>();
        
        var conceptFolders = AssetDatabase.GetSubFolders(RootPath);
        Array.Sort(conceptFolders, StringComparer.Ordinal);

        foreach (var conceptFolder in conceptFolders)
        {
            var conceptName = Path.GetFileName(conceptFolder);
            var conceptConfig = AssetDatabase.LoadAssetAtPath<ConceptConfig>($"{conceptFolder}/{ConceptConfigSoName}");
            
            // 컨벤션 폴더 제외
            if(conceptName.StartsWith('_'))
                continue;
            
            var concept = BuildConcept(conceptFolder, conceptName, conceptConfig);
            
            if(IsUsable(concept))
                conceptsList.Add(concept);
        }
        
        catalog.SetConcepts(conceptsList);
        
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssetIfDirty(catalog);
    }

    private TrafficConcept BuildConcept(string conceptFolder, string conceptName, ConceptConfig config)
    {
        var nonPassable = new List<TrafficModule>();
        var passable = new List<TrafficModule>();
        var fill = new List<TrafficModule>();
        
        var typeFolders = AssetDatabase.GetSubFolders(conceptFolder);
        Array.Sort(typeFolders, StringComparer.Ordinal);

        foreach (var typeFolder in typeFolders)
        {
            var type = ParseType(Path.GetFileName(typeFolder), typeFolder);

            if (type == TrafficAssetType.None)
                continue;
            
            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { typeFolder });
            Array.Sort(guids, StringComparer.Ordinal);

            var target = type switch
            {
                TrafficAssetType.NonPassable => nonPassable,
                TrafficAssetType.Passable => passable,
                TrafficAssetType.Fill => fill,
                _ => throw new ArgumentOutOfRangeException(nameof(type))
            };

            foreach (var guid in guids)
            {
                var assetPath = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);

                if (prefab == null)
                {
                    Debug.LogWarning($"[TrafficAssetLoader] Failed to load prefab at '{assetPath}'.");
                    continue;
                }

                if (!prefab.TryGetComponent<TrafficModule>(out var module))
                {
                    Debug.LogWarning(
                        $"[TrafficAssetLoader] Prefab '{assetPath}' is missing the required TrafficModule component.",
                        prefab);
                    continue;
                }

                WarnIfMaskMismatch(type, module, assetPath);
                target.Add(module);
            }
        }

        return new TrafficConcept(conceptName, passable: passable, nonPassable: nonPassable, fill: fill,
            config: config);
    }

    private void WarnIfMaskMismatch(TrafficAssetType type, TrafficModule module, string path)
    {
        if (type == TrafficAssetType.Fill)
            return;

        var expected = type == TrafficAssetType.Passable;

        if (module.HasPassableColumn() != expected)
        {
            var msg = expected
                ? $"[TrafficAssetLoader] {path} 가 P 폴더로 분류되었지만, 관통 열이 없음."
                : $"[TrafficAssetLoader] {path} 가 NP 폴더로 분류되었지만, 관통 열이 있음.";
            
            Debug.LogWarning(msg, module);
        }
    }

    private bool IsUsable(TrafficConcept concept)
    {
        if (concept.NonPassable.Count == 0)
        {
            Debug.LogWarning($"[TrafficAssetLoader] {concept.Name}의 NonPassable 리스트가 비어 있습니다. 캡을 만들 수 없습니다.");
            return false;
        }

        if (concept.Passable.Count == 0)
        {
            Debug.LogWarning($"[TrafficAssetLoader] {concept.Name}의 Passable 리스트가 비어 있습니다. Passable 구역에 쓸 수 없습니다.");
            return false;
        }

        if (concept.Config == null)
        {
            Debug.LogWarning($"[TrafficAssetLoader] {concept.Name}의 config가 비어 있습니다.");
            return false; 
        }

        return true;
    }

    private TrafficAssetType ParseType(string folderName, string folderPath)
    {
        switch (folderName)
        {
            case NonPassableFolderName:
                return TrafficAssetType.NonPassable;
            
            case  PassableFolderName:
                return TrafficAssetType.Passable;
            
            case FillFolderName:
                return TrafficAssetType.Fill;
            
            default:
                Debug.LogWarning(
                    $"[TrafficAssetLoader] Folder '{folderPath}' does not follow the required naming convention. " +
                    $"Expected one of: '{NonPassableFolderName}', '{PassableFolderName}', '{FillFolderName}'.");
                
                return TrafficAssetType.None;
        }
    }
}
