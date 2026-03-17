using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class PlayerController : MonoBehaviour
{
    private Rigidbody2D rb;
    public Transform target;
    private bool isCollision;
    [SerializeField] private Animator anim;
    [SerializeField] private float Speed = 0.1f;
    [SerializeField] private float FlyPow = 8f;
    [SerializeField] private float DivePow = -15f;
    [SerializeField] private float diveSeconds = 0.5f;
    [SerializeField] private float startThresholdX = -6f;

    private Coroutine diveCo;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        if (!UI_Fixer.isGameStarted) return;
        Go();
        Fly();
        Dive();
    }

    void OnDestroy()
    {
        if (diveCo != null)
        {
            StopCoroutine(diveCo);
            diveCo = null;
        }
    }

    private void OnCollisionEnter2D(Collision2D col)
    {
        isCollision = true;
    }

    private void OnCollisionExit2D(Collision2D col)
    {
        isCollision = false;
    }

    private void OnTriggerExit2D(Collider2D col) // 색깔벽에 붙어있다가 트리거 발생으로 넘어갈 시
    {
        isCollision = false;
    }

    private void Go()
    {
        if (isCollision) Speed = 0f;
        else Speed = 1f;

        if (target != null && target.position.x <= startThresholdX)
            rb.linearVelocity = new Vector2(Speed, rb.linearVelocity.y);
        else
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
    }

    private void Fly()
    {
        if (Keyboard.current.dKey.wasPressedThisFrame)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, FlyPow);
        }
    }

    private void Dive()
    {
        if (Keyboard.current.sKey.wasPressedThisFrame)
        {
            if (diveCo != null) StopCoroutine(diveCo);

            rb.linearVelocity = new Vector2(rb.linearVelocity.x, DivePow);

            if (anim != null) anim.SetBool("Dive", true);

            diveCo = StartCoroutine(DiveTimer());
        }
    }

    private IEnumerator DiveTimer()
    {
        yield return new WaitForSeconds(diveSeconds);
        if (anim != null) anim.SetBool("Dive", false);
        diveCo = null;
    }
}
