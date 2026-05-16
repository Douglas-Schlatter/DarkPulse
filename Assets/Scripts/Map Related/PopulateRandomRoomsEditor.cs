#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PopulateRandomRooms))]
public class PopulateRandomRoomsEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        PopulateRandomRooms script = (PopulateRandomRooms)target;
        GUILayout.Space(10);

        if (GUILayout.Button("Gerar RoomsPlus e Salvar Prefabs"))
        {
            script.GenerateRoomsPlusAndSavePrefabs();
        }
    }
}
#endif