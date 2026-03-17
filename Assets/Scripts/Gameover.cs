using UnityEngine.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Gameover : MonoBehaviour
{
    public Transform target;
    public static bool gameover;

    public Button RestartButton;

    [SerializeField] private float viewportMargin = 0.1f;

    Camera cam;

    void Start()
    {
        gameover = false;
        if (RestartButton != null)
            RestartButton.onClick.AddListener(RestartButtonClick);
        cam = Camera.main;
    }

    void Update()
    {
        if (gameover) return; // 이미 게임오버면 재검사 불필요
        if (!target || !cam) return;

        Vector3 vp = cam.WorldToViewportPoint(target.position);

        if (vp.x < -viewportMargin || vp.x > 1f + viewportMargin ||
            vp.y < -viewportMargin || vp.y > 1f + viewportMargin)
        {
            gameover = true;
            Time.timeScale = 0f;
        }
    }

    void RestartButtonClick()
    {
        SceneManager.LoadScene("main");
    }
}
