using TBR.Logic.Grid;
using UnityEngine;

namespace TBR.View.Grid
{
    /// <summary>
    /// BattleGrid를 읽어서 칸마다 TileView를 생성한다.
    /// 격자 중앙이 이 오브젝트의 위치에 오도록 배치하고, 바닥 윗면은 y = 0이다.
    /// </summary>
    public class GridView : MonoBehaviour
    {
        [SerializeField] private TileView tilePrefab;
        [SerializeField, Min(0.1f)] private float cellSize = 1f;
        [SerializeField, Range(0.5f, 1f)] private float tileFill = 0.95f;

        [Header("높이")]
        [SerializeField] private float floorThickness = 0.2f;
        [SerializeField] private float wallHeight = 1f;
        [SerializeField] private float chasmDepth = 0.6f;

        [Header("색상")]
        [SerializeField] private Color floorColor = new Color(0.55f, 0.6f, 0.55f);
        [SerializeField] private Color wallColor = new Color(0.35f, 0.33f, 0.4f);
        [SerializeField] private Color chasmColor = new Color(0.08f, 0.08f, 0.12f);

        private TileView[,] views;
        private Vector3 originOffset;

        public BattleGrid Model { get; private set; }
        public float CellSize => cellSize;

        public void Build(BattleGrid grid)
        {
            Clear();

            Model = grid;
            views = new TileView[grid.Width, grid.Height];
            originOffset = new Vector3((grid.Width - 1) * cellSize * 0.5f, 0f, (grid.Height - 1) * cellSize * 0.5f);

            foreach (Tile tile in grid.AllTiles())
            {
                TileView view = Instantiate(tilePrefab, transform);
                view.name = $"Tile {tile.Pos}";
                views[tile.Pos.X, tile.Pos.Y] = view;
                ApplyTileVisual(tile, view);
            }

            grid.TileChanged += OnTileChanged;
        }

        public void Clear()
        {
            if (Model != null)
                Model.TileChanged -= OnTileChanged;

            if (views != null)
            {
                foreach (TileView view in views)
                    if (view != null)
                        Destroy(view.gameObject);
            }

            views = null;
            Model = null;
        }

        private void OnDestroy()
        {
            if (Model != null)
                Model.TileChanged -= OnTileChanged;
        }

        public TileView GetView(GridPos pos)
        {
            return Model != null && Model.InBounds(pos) ? views[pos.X, pos.Y] : null;
        }

        /// <summary>칸 중앙의 바닥 윗면 월드 좌표.</summary>
        public Vector3 GridToWorld(GridPos pos)
        {
            return transform.TransformPoint(GridToLocal(pos));
        }

        public bool TryWorldToGrid(Vector3 worldPos, out GridPos pos)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos) + originOffset;
            pos = new GridPos(Mathf.RoundToInt(local.x / cellSize), Mathf.RoundToInt(local.z / cellSize));
            return Model != null && Model.InBounds(pos);
        }

        private Vector3 GridToLocal(GridPos pos)
        {
            return new Vector3(pos.X * cellSize, 0f, pos.Y * cellSize) - originOffset;
        }

        private void OnTileChanged(Tile tile)
        {
            TileView view = GetView(tile.Pos);
            if (view != null)
                ApplyTileVisual(tile, view);
        }

        private void ApplyTileVisual(Tile tile, TileView view)
        {
            float height;
            float topY;
            Color color;

            switch (tile.Type)
            {
                case TileType.Wall:
                    height = floorThickness + wallHeight;
                    topY = wallHeight;
                    color = wallColor;
                    break;
                case TileType.Chasm:
                    height = floorThickness;
                    topY = -chasmDepth;
                    color = chasmColor;
                    break;
                default:
                    height = floorThickness;
                    topY = 0f;
                    color = floorColor;
                    break;
            }

            Vector3 local = GridToLocal(tile.Pos);
            local.y = topY - height * 0.5f;

            Transform t = view.transform;
            t.localPosition = local;
            t.localRotation = Quaternion.identity;
            t.localScale = new Vector3(cellSize * tileFill, height, cellSize * tileFill);

            view.Setup(tile.Pos, color);
        }
    }
}
