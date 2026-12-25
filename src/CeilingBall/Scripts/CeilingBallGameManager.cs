using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CeilingBallGameManager : MonoBehaviour
{
    public enum RunState
    {
        Playing,
        Ended
    }

    private const string BestTimePrefKey = "CeilingBall_BestTime";

    [Header("Gameplay References")]
    [SerializeField] private BallController ball;
    [SerializeField] private CeilingController ceiling;
    [SerializeField] private Vector3 ballSpawnPosition = new Vector3(0f, 0.4f, 0f);

    [Header("Minimal HUD (Time & Record Only)")]
    [SerializeField] private TextMeshProUGUI timeText;
    [SerializeField] private TextMeshProUGUI bestText;

    [Header("Minimal Restart UI")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Button restartButton;

    private float _elapsedTime;
    private float _bestTime;
    private float _endedCooldown;
    private int _runStartFrame = -1;

    public RunState State { get; private set; } = RunState.Playing;
    public float ElapsedTime => _elapsedTime;

    private void Awake()
    {
        _bestTime = PlayerPrefs.GetFloat(BestTimePrefKey, 0f);

        if (ball != null)
        {
            ball.BindManager(this);
        }

        if (restartButton != null)
        {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(StartNewRun);
        }
    }

    private void Start()
    {
        StartNewRun();
        _runStartFrame = -1;
    }

    public void StartNewRun()
    {
        State = RunState.Playing;
        _elapsedTime = 0f;
        _runStartFrame = Time.frameCount;

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        if (ceiling != null)
        {
            ceiling.ResetCeiling();
        }

        if (ball != null)
        {
            ball.ResetBall(ballSpawnPosition);
        }

        RefreshHud();
    }

    private void Update()
    {
        bool flapPressed = Time.frameCount > _runStartFrame && WasTapOrSpacePressed();

        if (State == RunState.Playing)
        {
            if (flapPressed && ball != null)
            {
                ball.Flap();
            }

            _elapsedTime += Time.deltaTime;

            if (ceiling != null)
            {
                ceiling.StepDescent(Time.deltaTime, _elapsedTime);
            }

            if (Time.frameCount > _runStartFrame + 1)
            {
                CheckBoundsCollision();
            }

            RefreshHud();
        }
        else if (State == RunState.Ended)
        {
            if (_endedCooldown > 0f)
            {
                _endedCooldown -= Time.unscaledDeltaTime;
            }
            else if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                StartNewRun();
            }
        }
    }

    private static bool WasTapOrSpacePressed()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            return true;
        }

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            return true;
        }

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            return true;
        }

        return false;
    }

    private void CheckBoundsCollision()
    {
        if (ball == null || ceiling == null || State != RunState.Playing)
        {
            return;
        }

        float topEdge = ball.CenterY + ball.Radius;
        float bottomEdge = ball.CenterY - ball.Radius;

        if (topEdge >= ceiling.BottomY || bottomEdge <= ceiling.FloorTopY)
        {
            EndRun();
        }
    }

    public void EndRun()
    {
        if (State == RunState.Ended)
        {
            return;
        }

        State = RunState.Ended;
        _endedCooldown = 0.25f;

        if (ball != null)
        {
            ball.FreezeBall();
        }

        if (_elapsedTime > _bestTime)
        {
            _bestTime = _elapsedTime;
            PlayerPrefs.SetFloat(BestTimePrefKey, _bestTime);
            PlayerPrefs.Save();
        }

        RefreshHud();

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
    }

    private void RefreshHud()
    {
        if (timeText != null)
        {
            timeText.text = $"Время: {_elapsedTime:F2} с";
        }

        if (bestText != null)
        {
            float displayBest = Mathf.Max(_bestTime, _elapsedTime);
            bestText.text = $"Рекорд: {displayBest:F2} с";
        }
    }
}
