using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

public class ColorFilter : MonoBehaviour
{
    [Header("색상 필터 대상 (SpriteRenderer / Tilemap 둘 다 가능)")]
    [SerializeField] private GameObject[] targetObjects;

    private SpriteRenderer[] spriteRenderers;
    private Tilemap[] tilemaps;

    private Color[] originalSpriteColors;
    private Color[] originalTilemapColors;

    [SerializeField] private FilterMode currentMode = FilterMode.White;
    public FilterMode CurrentMode => currentMode;

    // ColorWallState 캐시 - 씬 로드 시 한 번만 수집
    private ColorWallState[] cachedWalls;

    private void Awake()
    {
        spriteRenderers = new SpriteRenderer[targetObjects.Length];
        tilemaps = new Tilemap[targetObjects.Length];

        originalSpriteColors = new Color[targetObjects.Length];
        originalTilemapColors = new Color[targetObjects.Length];

        for (int i = 0; i < targetObjects.Length; i++)
        {
            if (!targetObjects[i]) continue;

            spriteRenderers[i] = targetObjects[i].GetComponent<SpriteRenderer>();
            if (spriteRenderers[i] != null)
                originalSpriteColors[i] = spriteRenderers[i].color;

            tilemaps[i] = targetObjects[i].GetComponent<Tilemap>();
            if (tilemaps[i] != null)
                originalTilemapColors[i] = tilemaps[i].color;
        }
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.aKey.wasPressedThisFrame)
            CycleFilter();
    }

    private void CycleFilter()
    {
        currentMode = (FilterMode)(((int)currentMode + 1) % 4);
        ApplyCurrentFilter();
        RefreshColorWalls();
    }

    private void ApplyCurrentFilter()
    {
        for (int i = 0; i < targetObjects.Length; i++)
        {
            if (spriteRenderers[i] != null)
                spriteRenderers[i].color = Filtered(originalSpriteColors[i]);

            if (tilemaps[i] != null)
                tilemaps[i].color = Filtered(originalTilemapColors[i]);
        }
    }

    private void RefreshColorWalls()
    {
        // 캐시 무효화 후 재수집 (청크가 동적으로 생성/삭제되므로 필터 변경 시마다 재수집)
        cachedWalls = FindObjectsOfType<ColorWallState>();
        for (int i = 0; i < cachedWalls.Length; i++)
            cachedWalls[i].Refresh(currentMode);
    }

    // 새로 스폰된 ColorWallState가 현재 필터 상태를 즉시 반영할 수 있도록 제공
    public void RefreshSingleWall(ColorWallState wall)
    {
        if (wall != null)
            wall.Refresh(currentMode);
    }

    private Color Filtered(Color original)
    {
        switch (currentMode)
        {
            case FilterMode.White: return original;
            case FilterMode.Red:   return new Color(original.r, 0f, 0f, original.a);
            case FilterMode.Blue:  return new Color(0f, 0f, original.b, original.a);
            case FilterMode.Green: return new Color(0f, original.g, 0f, original.a);
            default:               return original;
        }
    }
}
