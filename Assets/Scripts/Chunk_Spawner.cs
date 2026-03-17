using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class ChunkSpawner : MonoBehaviour
{
    [Header("Grid / Camera")]
    public Grid grid;
    public Camera cam;

    [Header("Tiles")]
    public TileBase wallTile;
    public TileBase ColorwallTile;

    [Header("Items (sprite prefabs)")]
    public GameObject cherryPrefab;
    public GameObject gemPrefab;

    [Header("Chunk Prefab (base Tilemap)")]
    public Tilemap chunkPrefab;

    [Header("Chunk Size (cells)")]
    public int chunkWidth = 27;
    public int chunkHeight = 10;

    [Header("Scroll")]
    public float scrollSpeed;
    public float chunkYOffset = 0f;
    public float baseInterval = 4f;



    [Header("Speed Ramp")]
    public float startScrollSpeed = 4f;
    public float maxScrollSpeed = 7f;
    public float timeToMaxSpeed = 600f;   // �� �ʿ� max���� ����
    public AnimationCurve speedCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    float elapsed;
    [SerializeField] private float minChunkGapWorld = 5f;

    [Header("Spawn")]
    public float spawnBufferWorld = 2f;
    [Tooltip("���� ���� �� ûũ�� �ٷ� ������ �ʰ�, �ʱ� ���� X�� +�������� �о���(���� ����).")]
    public float initialSpawnOffsetWorld = 15f;

    [Header("WFC Wall Rule")]
    [Tooltip("��/�� �� x��ǥ �� �ּ� �Ÿ�")]
    public int minWallXDistance = 6;
    [Tooltip("��ĭ(���) ũ�� ����")]
    public int gapSize = 4;

    [Header("Color Wall Rule")]
    [Tooltip("������ �׳ɺ�(2��)�� �ٸ� X �� 1���� ����")]
    public bool spawnColorWall = true;

    [Tooltip("�� ûũ�� ������ �ִ� ����")]
    public int itemsPerChunk = 6;
    [Tooltip("������ ���� �� ������ y(�� ��ǥ)��. �⺻: -5, 5")]
    public int[] forbiddenItemYs = new[] { -5, 5 };

    // 살아있는 청크들
    readonly List<Tilemap> alive = new();

    // ColorFilter 캐시 (FindObjectOfType 반복 호출 방지)
    ColorFilter colorFilterCache;

    float ChunkWorldWidth => chunkWidth * (grid ? grid.cellSize.x : 1f);

    // SOLID: å�� �и�(����/����Ʈ/������)
    IWallPatternGenerator wallGen;
    IColorWallSpawner colorWallSpawner;
    IItemSpawner itemSpawner;

    void Awake()
    {
        if (!cam) cam = Camera.main;
        if (!grid) grid = GetComponent<Grid>();
        colorFilterCache = FindObjectOfType<ColorFilter>();
        wallGen = new WfcWallPatternGenerator();
        colorWallSpawner = new SimpleColorWallSpawner();
        itemSpawner = new FixedCountItemSpawner();
    }

    void Start()
    {
        Time.timeScale = 0f;
        if (!chunkPrefab || !cam) return;

        elapsed = 0f;
        scrollSpeed = startScrollSpeed;
    }
    void OnEnable()
    {
        // Ȱ��ȭ�� �� �ʱ� ûũ ����
        if (!chunkPrefab || !cam) return;

        float left = CamLeftX() - spawnBufferWorld;
        float x = left + initialSpawnOffsetWorld;

        while (x < CamRightX() + spawnBufferWorld)
        {
            alive.Add(CreateChunkAt(x));
            x += ChunkWorldWidth;
        }
    }
    void FixedUpdate()
    {
        if (!chunkPrefab || !cam) return;

        elapsed += Time.fixedDeltaTime;
        float t = (timeToMaxSpeed <= 0f) ? 1f : Mathf.Clamp01(elapsed / timeToMaxSpeed);
        float k = speedCurve.Evaluate(t);
        scrollSpeed = Mathf.Lerp(startScrollSpeed, maxScrollSpeed, k);
        float dx = scrollSpeed * Time.fixedDeltaTime;

        // �̵�
        for (int i = 0; i < alive.Count; i++)
        {
            var tm = alive[i];
            if (!tm) continue;
            tm.transform.position += Vector3.left * dx;
        }

        // ����
        float leftBound = CamLeftX() - spawnBufferWorld;
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            var tm = alive[i];
            if (!tm) { alive.RemoveAt(i); continue; }
            float rightEdge = tm.transform.position.x + ChunkWorldWidth;
            if (rightEdge < leftBound)
            {
                Destroy(tm.gameObject);
                alive.RemoveAt(i);
            }
        }

        // ���� (���� ���ݸ� ���)
        float needRight = CamRightX() + spawnBufferWorld;
        while (RightmostEdgeX() + minChunkGapWorld < needRight)
        {
            float spawnX = (alive.Count == 0)
                ? (CamLeftX() - spawnBufferWorld + initialSpawnOffsetWorld)
                : RightmostEdgeX() + minChunkGapWorld;
            alive.Add(CreateChunkAt(spawnX));
        }
    }

    Tilemap CreateChunkAt(float worldX)
    {
        var baseTm = Instantiate(chunkPrefab, transform);
        baseTm.name = $"Chunk_{Time.frameCount}";
        baseTm.transform.position = new Vector3(worldX, chunkYOffset, 0f);
        baseTm.transform.rotation = Quaternion.identity;
        baseTm.transform.localScale = Vector3.one;

        //  WFC ��� "�׳ɺ�" 2�� ����
        var ctx = new ChunkContext(chunkWidth, chunkHeight, minWallXDistance, gapSize, forbiddenItemYs);
        var wallPattern = wallGen.Generate(ctx);

        // base tilemap�� �׳ɺ��� �׸���
        PaintWallColumns(baseTm, wallPattern.wallXs, wallPattern.gapCells, wallTile, ctx);

        // ����(���� ���̾�) ����: �׳ɺ� 2�� ������ X �� 1��
        var colorLayer = (spawnColorWall)
            ? colorWallSpawner.TrySpawnColorWallLayer(baseTm, wallPattern.wallXs, ColorwallTile, ctx, colorFilterCache)
            : null;

        //  ������: (�׳ɺ�/���� �� �׸� ��) y=5, y=-5 ���� + �� ûũ 6�� ����
        itemSpawner.Spawn(baseTm, colorLayer, cherryPrefab, gemPrefab, itemsPerChunk, ctx);

        return baseTm;
    }

    // --------------------
    // Tile Painting helpers
    // --------------------

    static void PaintWallColumns(Tilemap baseTm, int[] wallXs, HashSet<Vector3Int> gapCells, TileBase wall, ChunkContext ctx)
    {
        baseTm.ClearAllTiles();

        for (int i = 0; i < wallXs.Length; i++)
        {
            int x = wallXs[i];
            for (int y = ctx.yMin; y <= ctx.yMax; y++)
            {
                var cell = new Vector3Int(x, y, 0);
                if (gapCells.Contains(cell)) continue;
                baseTm.SetTile(cell, wall);
            }
        }
    }

    float RightmostEdgeX()
    {
        float max = float.NegativeInfinity;
        for (int i = 0; i < alive.Count; i++)
        {
            var tm = alive[i];
            if (!tm) continue;

            float edge = tm.transform.position.x + ChunkWorldWidth;
            if (edge > max) max = edge;
        }
        return (max == float.NegativeInfinity) ? (CamLeftX() - spawnBufferWorld + initialSpawnOffsetWorld) : max;
    }

    float CamLeftX()
    {
        float halfW = cam.orthographicSize * cam.aspect;
        return cam.transform.position.x - halfW;
    }

    float CamRightX()
    {
        float halfW = cam.orthographicSize * cam.aspect;
        return cam.transform.position.x + halfW;
    }

    // =========================
    // SOLID: small components
    // =========================

    // ���ؽ�Ʈ(��Ģ/��ǥ��)
    sealed class ChunkContext
    {
        public readonly int width, height;
        public readonly int minXDist;
        public readonly int gapSize;
        public readonly HashSet<int> forbiddenItemY;

        // height=10�̸� yMin=-5, yMax=4
        public readonly int yMin;
        public readonly int yMax;

        public int Half => width / 2;

        public ChunkContext(int w, int h, int minDist, int gapSize, int[] forbiddenYs)
        {
            width = w;
            height = h;
            minXDist = minDist;
            this.gapSize = gapSize;

            yMin = -(h / 2);
            yMax = yMin + h - 1;

            forbiddenItemY = new HashSet<int>();
            if (forbiddenYs != null)
            {
                for (int i = 0; i < forbiddenYs.Length; i++)
                    forbiddenItemY.Add(forbiddenYs[i]);
            }
        }

        public bool IsWithinY(int y) => y >= yMin && y <= yMax;
    }

    // �� ���� ���
    readonly struct WallPattern
    {
        public readonly int[] wallXs;                 // 2��
        public readonly HashSet<Vector3Int> gapCells; // ���(���� ����)

        public WallPattern(int[] wallXs, HashSet<Vector3Int> gapCells)
        {
            this.wallXs = wallXs;
            this.gapCells = gapCells;
        }
    }

    interface IWallPatternGenerator
    {
        WallPattern Generate(ChunkContext ctx);
    }

    // - ûũ�� ������ ����
    // - ù ���� ���� ���ݿ��� ���� ����
    // - �� ��° ���� �ݴ� ���ݿ��� �����ϵ�, ù ���� �ּ� 6 �̻� ������ ��(��õ�)
    sealed class WfcWallPatternGenerator : IWallPatternGenerator
    {
        public WallPattern Generate(ChunkContext ctx)
        {
            // 1) �� X 2�� �̱�
            int firstHalf = UnityEngine.Random.value < 0.5f ? 0 : 1;

            int x1 = PickXInHalf(ctx, firstHalf);
            int x2 = PickXInOtherHalfWithMinDist(ctx, 1 - firstHalf, x1);

            // 2) gap(���� 3ĭ) y �����
            int seedY1 = UnityEngine.Random.Range(ctx.yMin+2, ctx.yMax + 1);
            int seedY2 = UnityEngine.Random.Range(ctx.yMin+2, ctx.yMax + 1);

            var optA = new int[] { seedY1, seedY1 - 1, seedY1 - 2};
            var optB = new int[] { seedY2, seedY2 - 1, seedY2 - 2};

            var gapCells = new HashSet<Vector3Int>();
            for (int i = 0; i < 3; i++)
            {
                gapCells.Add(new Vector3Int(x1, optA[i], 0));
                gapCells.Add(new Vector3Int(x2, optB[i], 0));
            }

            return new WallPattern(new[] { x1, x2 }, gapCells);
        }

        static int PickXInHalf(ChunkContext ctx, int halfIndex)
        {
            int start = (halfIndex == 0) ? 0 : ctx.Half;
            int endExclusive = (halfIndex == 0) ? ctx.Half : ctx.width; // [start, endExclusive)
            return UnityEngine.Random.Range(start, endExclusive);
        }

        static int PickXInOtherHalfWithMinDist(ChunkContext ctx, int otherHalf, int x1)
        {
            int start = (otherHalf == 0) ? 0 : ctx.Half;
            int endExclusive = (otherHalf == 0) ? ctx.Half : ctx.width;

            // ��õ�
            const int maxTry = 50;
            for (int t = 0; t < maxTry; t++)
            {
                int x2 = UnityEngine.Random.Range(start, endExclusive);
                if (Mathf.Abs(x2 - x1) >= ctx.minXDist) return x2;
            }

            // �־�: ������ �����ϴ� �ĺ��� �� ����
            List<int> candidates = new List<int>();
            for (int x = start; x < endExclusive; x++)
                if (Mathf.Abs(x - x1) >= ctx.minXDist) candidates.Add(x);

            if (candidates.Count > 0)
                return candidates[UnityEngine.Random.Range(0, candidates.Count)];

            // ��¥ �Ұ����ϸ� �׳� �ƹ��ų�
            return UnityEngine.Random.Range(start, endExclusive);
        }

        static bool IsAllWithin(ChunkContext ctx, int[] ys)
        {
            for (int i = 0; i < ys.Length; i++)
                if (!ctx.IsWithinY(ys[i])) return false;
            return true;
        }
    }

    //  3) ���� ���̾� ����(���� Tilemap)
    interface IColorWallSpawner
    {
        Tilemap TrySpawnColorWallLayer(Tilemap baseTm, int[] excludedWallXs, TileBase tile, ChunkContext ctx, ColorFilter filter);
    }

    sealed class SimpleColorWallSpawner : IColorWallSpawner
    {
        public Tilemap TrySpawnColorWallLayer(Tilemap baseTm, int[] excludedWallXs, TileBase tile, ChunkContext ctx, ColorFilter filter)
        {
            // �ĺ� X: �߾�-1, �߾�, �߾�+1 �� �ϳ�
            int center = ctx.width / 2; // 27�̸� 13
            List<int> xs = new List<int>(3) { center - 1, center, center + 1 };

            // �׳ɺ��� �߾� 3ĭ �� �ϳ��� �����ϸ� ����(�ִ� 1���� �ɸ��ٴ� ����)
            xs.Remove(excludedWallXs[0]);
            xs.Remove(excludedWallXs[1]);

            if (xs.Count == 0) return null;
            int pickX = xs[UnityEngine.Random.Range(0, xs.Count)];

            // �� �� ����(4��): Red, Green, Blue, White
            FilterMode wallMode = PickWallMode();
            Color wallColor = ModeToColor(wallMode);

            // ���� Ÿ�ϸ� ���̾� ���� (baseTm �Ʒ� �ڽ�����)
            GameObject go = new GameObject("ColorWall_" + wallMode);
            go.transform.SetParent(baseTm.transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var layer = go.AddComponent<Tilemap>();
            var rend = go.AddComponent<TilemapRenderer>();
            rend.sortingOrder = 1;

            AddTilemapColliders(go, useComposite: true);

            // Ÿ�ϸ� �� ����
            layer.color = wallColor;

            // x�ʺ� 1, y�ʺ� height ���� ä��
            for (int y = ctx.yMin; y <= ctx.yMax; y++)
                layer.SetTile(new Vector3Int(pickX, y, 0), tile);

            // �� �� ���� + �ʱ� Ʈ���� ���� ����
            var state = go.AddComponent<ColorWallState>();
            state.Init(wallMode);

            // 캐시된 ColorFilter로 초기 Refresh (FindObjectOfType 호출 없음)
            if (filter != null)
                state.Refresh(filter.CurrentMode);

            return layer;
        }

        static void AddTilemapColliders(GameObject go, bool useComposite)
        {
            var rb = go.GetComponent<Rigidbody2D>();
            if (!rb) rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            rb.simulated = true;

            var tmCol = go.GetComponent<TilemapCollider2D>();
            if (!tmCol) tmCol = go.AddComponent<TilemapCollider2D>();
            tmCol.isTrigger = false;

            if (useComposite)
            {
                var comp = go.GetComponent<CompositeCollider2D>();
                if (!comp) comp = go.AddComponent<CompositeCollider2D>();
                tmCol.usedByComposite = true; //�߿� 
                comp.isTrigger = false; // �߰�: �ʱⰪ
            }
        }

        static FilterMode PickWallMode()
        {
            int r = UnityEngine.Random.Range(0, 4);
            if (r == 0) return FilterMode.Red;
            if (r == 1) return FilterMode.Green;
            if (r == 2) return FilterMode.Blue;
            return FilterMode.White;
        }

        static Color ModeToColor(FilterMode mode)
        {
            switch (mode)
            {
                case FilterMode.Red: return new Color(1f, 0f, 0f, 1f);
                case FilterMode.Green: return new Color(0f, 1f, 0f, 1f);
                case FilterMode.Blue: return new Color(0f, 0f, 1f, 1f);
                case FilterMode.White: return new Color(1f, 1f, 1f, 1f);
                default: return new Color(1f, 1f, 1f, 1f);
            }
        }
    }


    //  4) ������ ����(�� ûũ 6�� ���� + y=��5 ���� + �� �� ����)
    interface IItemSpawner
    {
        void Spawn(Tilemap baseTm, Tilemap colorLayer, GameObject cherry, GameObject gem, int count, ChunkContext ctx);
    }

    sealed class FixedCountItemSpawner : IItemSpawner
    {
        public void Spawn(Tilemap baseTm, Tilemap colorLayer, GameObject cherry, GameObject gem, int count, ChunkContext ctx)
        {
            if (!cherry && !gem) return;
            if (count <= 0) return;

            UnityEngine.Random.InitState(System.DateTime.Now.Millisecond + baseTm.GetInstanceID());

            var used = new HashSet<Vector3Int>();
            // ���� ĭ�� �������� count�� �̱� (�浹/���� ��Ģ)
            int placed = 0;
            int tries = 0;
            int maxTries = 500;

            while (placed < count && tries++ < maxTries)
            {
                int x = UnityEngine.Random.Range(0, ctx.width);
                int y = UnityEngine.Random.Range(ctx.yMin, ctx.yMax + 1);

                // y=5, y=-5 �� ����
                if (ctx.forbiddenItemY.Contains(y)) continue;

                var cell = new Vector3Int(x, y, 0);
                //�̹��Ѱ� ����
                if (used.Contains(cell)) continue;
                // ��(�׳ɺ�) �� ����
                if (baseTm.HasTile(cell)) continue;

                // ���� ���� ����
                if (colorLayer && colorLayer.HasTile(cell)) continue;

                // ������ ����
                GameObject prefab = (UnityEngine.Random.value < 0.5f) ? cherry : gem;
                if (!prefab) prefab = cherry ? cherry : gem;
                if (!prefab) continue;

                Vector3 world = baseTm.CellToWorld(cell) + baseTm.cellSize * 0.5f;
                UnityEngine.Object.Instantiate(prefab, world, Quaternion.identity, baseTm.transform);

                placed++;
            }
        }
    }
}
