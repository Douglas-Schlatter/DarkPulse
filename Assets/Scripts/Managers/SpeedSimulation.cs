using UnityEngine;

public class SpeedSimulation : MonoBehaviour
{
    [SerializeField, Min(1f)] private float speedMultiplier = 4f;

    private bool isSpeedIncreased;

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.E))
        {
            return;
        }

        isSpeedIncreased = !isSpeedIncreased;

        if (isSpeedIncreased)
        {
            Time.timeScale = Mathf.Max(1f, speedMultiplier);
        }
        else
        {
            Time.timeScale = 1f;
        }
    }

    private void OnDisable()
    {
        isSpeedIncreased = false;
        Time.timeScale = 1f;
    }
}
