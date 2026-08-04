using System.Collections.Generic;
using NavMeshPlus.Extensions;
using UnityEngine;

public class RandomRoom : MonoBehaviour
{
    [Header("Preencha com os prefabs das salas originais")]
    public List<GameObject> rooms;

    public List<GameObject> roomsPlus = new List<GameObject>();

    void Awake()
    {
        // Gera todas as variações (rotações e espelhamentos)
        foreach (var room in rooms)
        {
            roomsPlus.Add(room);
            // Rotaciona 0, 90, 180, 270 graus
            for (int i = 0; i < 2; i++)
            {
                Quaternion rotation = Quaternion.Euler(0, 0,90 * i);

                // Original
                //CreateAndAddRoomVariant(room, rotation, false));

                // Espelhado (inverte escala em X)
                //CreateAndAddRoomVariant(room, rotation, false); // isso ta dando problema com as colisoes
            }
        }

        // Sorteia uma sala da lista roomsPlus
        int index = Random.Range(0, roomsPlus.Count);
        GameObject chosenRoom = roomsPlus[index];

        // Instancia no centro do objeto que contém este script
        Instantiate(chosenRoom, transform.position, chosenRoom.transform.rotation,this.transform);
    }

    // Cria uma variante da sala com rotação e espelhamento
    private void CreateAndAddRoomVariant(GameObject original, Quaternion rotation, bool mirror)
    {
        // Cria um objeto temporário para aplicar rotação e espelhamento
        GameObject temp = Instantiate(original);
        temp.transform.rotation = rotation;
        if (mirror)
        {
            Vector3 scale = temp.transform.localScale;
            scale.x *= -1;
            temp.transform.localScale = scale;
        }

        roomsPlus.Add(temp);
       

        // Cria um prefab temporário na memória
        //GameObject variant = Instantiate(temp);
        //temp.transform.position = new Vector3(100000, 100000, 1000);
        //temp.SetActive(false);
        /*
                 

        // Cria um prefab temporário na memória
        GameObject variant = Instantiate(temp);
        

        return variant;
         */
        // Desativa para não aparecer na cena

    }
}