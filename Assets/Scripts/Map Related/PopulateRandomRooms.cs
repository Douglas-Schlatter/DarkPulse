using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class PopulateRandomRooms : MonoBehaviour
{
    [Header("Preencha com suas salas originais")]
    public List<GameObject> rooms;

    [Header("Caminho para salvar os prefabs (ex: Assets/RoomsPlusPrefabs/)")]
    public string savePath = "Assets/RoomsPlusPrefabs/";

    [HideInInspector]
    public List<GameObject> roomsPlus = new();

#if UNITY_EDITOR
    [ContextMenu("Gerar RoomsPlus e Salvar Prefabs")]
    public void GenerateRoomsPlusAndSavePrefabs()
    {
        roomsPlus.Clear();

        foreach (var room in rooms)
        {
            // Rotaciona em 0°, 90°, 180°, 270°
            for (int i = 0; i < 4; i++)
            {
                Quaternion rotation = Quaternion.Euler(0, 0,90 * i);

                // Original
                GameObject rotated = Instantiate(room);
                rotated.transform.rotation = rotation;
                rotated.name = $"{room.name}_rot{90 * i}";
                roomsPlus.Add(rotated);

                SaveAsPrefab(rotated);
                /*
                // Espelhado (inverte escala X)
                GameObject mirrored = Instantiate(room);
                mirrored.transform.rotation = rotation;
                Vector3 scale = mirrored.transform.localScale;
                scale.x *= -1;
                mirrored.transform.localScale = scale;
                mirrored.name = $"{room.name}_rot{90 * i}_mirror";
                roomsPlus.Add(mirrored);

                SaveAsPrefab(mirrored);
                */
                // Destroi instâncias temporárias na cena
                DestroyImmediate(rotated);
                //DestroyImmediate(mirrored);
            }
        }

        Debug.Log($"RoomsPlus gerada e {roomsPlus.Count} prefabs salvos em {savePath}");
    }

    private void SaveAsPrefab(GameObject obj)
    {
        // Garante que o diretório existe
        if (!AssetDatabase.IsValidFolder(savePath.TrimEnd('/')))
        {
            System.IO.Directory.CreateDirectory(savePath);
            AssetDatabase.Refresh();
        }

        string prefabPath = $"{savePath}{obj.name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(obj, prefabPath);
    }
#endif
}