using UnityEngine;

public class CeilingController : MonoBehaviour
{
    [SerializeField] private float startCenterY = 4.6f;
    [SerializeField] private float halfHeight = 0.55f;
    [SerializeField] private float baseDescendSpeed = 0.085f;
    [SerializeField] private float speedPerSecond = 0.0012f;
    [SerializeField] private float floorTopY = -3.4f;

    public float BottomY => transform.position.y - halfHeight;
    public float FloorTopY => floorTopY;
    public float CurrentGap => Mathf.Max(0f, BottomY - floorTopY);

    public void ResetCeiling()
    {
        Vector3 pos = transform.position;
        pos.y = startCenterY;
        transform.position = pos;
        Physics.SyncTransforms();
    }

    public void StepDescent(float deltaTime, float elapsedTime)
    {
        float speed = baseDescendSpeed + speedPerSecond * elapsedTime;
        Vector3 pos = transform.position;
        float minCenterY = floorTopY + halfHeight;
        pos.y = Mathf.Max(minCenterY, pos.y - speed * deltaTime);
        transform.position = pos;
    }
}
