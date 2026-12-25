using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public class BallController : MonoBehaviour
{
    [SerializeField] private Rigidbody body;
    [SerializeField] private float flapVelocity = 6.9f;
    [SerializeField] private float gravityAcceleration = 18.5f;
    [SerializeField] private float ballRadius = 0.42f;

    private CeilingBallGameManager _manager;
    private bool _isActive;
    private float _pulseTimer;

    public float Radius => ballRadius;
    public float CenterY => transform.position.y;

    private void Awake()
    {
        if (body == null)
        {
            body = GetComponent<Rigidbody>();
        }

        ConfigureRigidbody();
    }

    private void ConfigureRigidbody()
    {
        body.useGravity = false;
        body.collisionDetectionMode = CollisionDetectionMode.Continuous;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.constraints = RigidbodyConstraints.FreezePositionX
                         | RigidbodyConstraints.FreezePositionZ
                         | RigidbodyConstraints.FreezeRotation;
    }

    public void BindManager(CeilingBallGameManager manager)
    {
        _manager = manager;
    }

    public void ResetBall(Vector3 spawnPosition)
    {
        ConfigureRigidbody();
        body.isKinematic = false;
        transform.position = spawnPosition;
        transform.localScale = Vector3.one * (ballRadius * 2f);
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        _pulseTimer = 0f;
        _isActive = true;
    }

    public void FreezeBall()
    {
        _isActive = false;
        if (!body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        body.isKinematic = true;
        transform.localScale = Vector3.one * (ballRadius * 2f);
    }

    public void Flap()
    {
        if (!_isActive || body.isKinematic)
        {
            return;
        }

        body.linearVelocity = new Vector3(0f, flapVelocity, 0f);
        _pulseTimer = 1f;
    }

    private void FixedUpdate()
    {
        if (!_isActive || body.isKinematic)
        {
            return;
        }

        body.AddForce(Vector3.down * gravityAcceleration, ForceMode.Acceleration);
    }

    private void Update()
    {
        if (_pulseTimer > 0f)
        {
            _pulseTimer = Mathf.Max(0f, _pulseTimer - Time.deltaTime * 6.5f);
            float stretch = 1f + 0.16f * Mathf.Sin(_pulseTimer * Mathf.PI);
            float squash = 1f / Mathf.Sqrt(stretch);
            float baseDiameter = ballRadius * 2f;
            transform.localScale = new Vector3(baseDiameter * squash, baseDiameter * stretch, baseDiameter * squash);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!_isActive || _manager == null)
        {
            return;
        }

        string hitName = collision.gameObject.name;
        if (hitName.Contains("Ceiling"))
        {
            _manager.NotifyHitCeiling();
        }
        else if (hitName.Contains("Floor"))
        {
            _manager.NotifyHitFloor();
        }
    }
}
