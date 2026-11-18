using UnityEngine;

public class SpeedSimulation : MonoBehaviour
{
    [SerializeField, Min(1f)] private float speedMultiplier = 4f;

    private bool isSpeedIncreased;
    public bool speedOnStart;

    protected void Start()
    {
        if (speedOnStart)
        {
            isSpeedIncreased = true;
            SpeedAdjust();
        }
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.E))
        {
            return;
        }

        isSpeedIncreased = !isSpeedIncreased;

        SpeedAdjust();
    }

    protected void SpeedAdjust()
    {
        if (isSpeedIncreased)
        {
            Time.timeScale = Mathf.Max(1f, speedMultiplier);
        }
        else
        {
            Time.timeScale = 1f;
        }
        Debug.Log("CurrentSpeed: " + Time.timeScale);
    }

    private void OnDisable()
    {
        isSpeedIncreased = false;
        Time.timeScale = 1f;
    }
}
