using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MechStorm.Presentation.Board
{
    /// <summary>绘制棋盘上的单格标记和连续区域轮廓，不依赖战斗规则。</summary>
    public sealed class GridOverlayRenderer : IDisposable
    {
        /// <summary>每个四分之一圆弧的分段数。</summary>
        private const int ArcSteps = 5;
        
        /// <summary>控制覆盖层位置、缩放及显隐的节点。</summary>
        private readonly GameObject _root;
        
        /// <summary>覆盖层持有并复用的动态网格。</summary>
        private readonly Mesh _mesh;
        
        /// <summary>按象限排列的圆角采样方向。</summary>
        private static readonly Vector2[] CellArc = CreateCellArc();
        
        /// <summary>当前批次的</summary>
        private readonly List<Vector3> _vertices = new();
        
        /// <summary>与顶点一一对应的颜色。</summary>
        private readonly List<Color32> _colors = new();
        
        /// <summary>当前批次的三角形顶点索引。</summary>
        private readonly List<int> _indices = new();
        
        /// <summary>绘制资源是否已释放。</summary>
        private bool _disposed;

        /// <summary>为指定棋盘创建覆盖层，可将预览与正式场景隔离。</summary>
        public GridOverlayRenderer(string name, Vector3 origin, float cellSize, Material material, UnityEngine.SceneManagement.Scene scene = default)
        {
            _root = new GameObject(name) { layer = Physics.IgnoreRaycastLayer };
            // Inspector 预览使用独立场景，避免高亮节点留在当前编辑场景。
            if (scene.IsValid()) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(_root, scene);
            _root.transform.position = origin;
            // 顶点使用格宽单位；由根节点统一换算到世界尺寸。
            _root.transform.localScale = Vector3.one * cellSize;
            _mesh = new Mesh { name = name + "Mesh" };
            _mesh.MarkDynamic();
            _root.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = _root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingOrder = 1;
            _root.SetActive(false);
        }

        /// <summary>开始新的绘制批次，提交前保留上一批的显示。</summary>
        public void Begin()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(GridOverlayRenderer));
            _vertices.Clear(); 
            _colors.Clear(); 
            _indices.Clear();
        }

        /// <summary>一次提交本批图形；没有图形时隐藏覆盖层。</summary>
        public void Apply()
        {
            _mesh.Clear();
            var format = _vertices.Count < ushort.MaxValue ? IndexFormat.UInt16 : IndexFormat.UInt32;
            if (_mesh.indexFormat != format) _mesh.indexFormat = format;
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_indices, 0);

            _root.SetActive(_indices.Count != 0);
        }

        /// <summary>描出格子集合的外沿和孔洞，不绘制相邻格的共边。</summary>
        public void DrawRegionOutline(HashSet<Vector2Int> cells, Color color, float width, float radius)
        {
            foreach (var p in cells) DrawEdges(p, cells, color, width, radius);
        }

        /// <summary>预先采样四个圆角的方向，供不同尺寸的格子复用。</summary>
        private static Vector2[] CreateCellArc()
        {
            var directions = new Vector2[4 * (ArcSteps + 1)];
            for (int q = 0; q < 4; q++)
                for (int i = 0; i <= ArcSteps; i++)
                    directions[q * (ArcSteps + 1) + i] = Direction((q + i / (float)ArcSteps) * Mathf.PI * .5f);
            return directions;
        }

        /// <summary>追加单格标记，使填充、描边和可选外短线保持各自的样式。</summary>
        public void DrawCell(Vector2Int cell, in GridOverlayCellShape shape, Color fill, Color ink)
        {
            var center = new Vector2(cell.x + .5f, cell.y + .5f);
            int middle = Vertex(center, fill), first = _vertices.Count;
            for (int q = 0; q < 4; q++)
            {
                var corner = center + new Vector2(q == 0 || q == 3 ? 1 : -1, q < 2 ? 1 : -1) * (shape.HalfSize - shape.Radius);
                for (int i = 0; i <= ArcSteps; i++)
                {
                    var dir = CellArc[q * (ArcSteps + 1) + i];
                    var inside = corner + dir * (shape.Radius - shape.Stroke);
                    // 填充和描边在同一位置各用一个顶点，避免两种颜色跨边界插值。
                    Vertex(inside, fill);
                    Vertex(inside, ink);
                    Vertex(corner + dir * shape.Radius, ink);
                }
            }
            int end = _vertices.Count;
            for (int a = first; a < end; a += 3)
            {
                int b = a + 3 == end ? first : a + 3;
                Triangle(middle, b, a);
                Quad(a + 1, b + 1, b + 2, a + 2);
            }
            if (shape.AccentWidth > 0f) foreach (var side in Sides) DrawAccent(center, side, shape);
        }

        /// <summary>追加一侧独立的外短线，不依赖邻格是否也有标记。</summary>
        private void DrawAccent(Vector2 center, Vector2Int side, in GridOverlayCellShape shape)
        {
            var normal = new Vector2(side.x, side.y);
            var innerEdge = center + normal * (shape.HalfSize + shape.AccentGap);
            var outerEdge = innerEdge + normal * shape.AccentWidth;
            var tangent = new Vector2(-normal.y, normal.x) * (shape.AccentLength * .5f);
            Quad(Vertex(innerEdge - tangent, shape.AccentColor), Vertex(innerEdge + tangent, shape.AccentColor),
                Vertex(outerEdge + tangent, shape.AccentColor), Vertex(outerEdge - tangent, shape.AccentColor));
        }

        /// <summary>下、右、上、左四个边法向。</summary>
        private static readonly Vector2Int[] Sides = { new(0,-1), new(1,0), new(0,1), new(-1,0) };

        /// <summary>绘制本格露出的边，使相邻边在转角处连续。</summary>
        private void DrawEdges(Vector2Int p, HashSet<Vector2Int> cells, Color color, float width, float radius)
        {
            var center = new Vector2(p.x + .5f, p.y + .5f);
            for (int i = 0; i < 4; i++)
            {
                var across = Sides[i];
                if (cells.Contains(p + across)) continue;
                // 沿边前进时让区域位于左侧，以同一绕向处理外圈和孔洞。
                var along = Sides[(i + 1) % 4];
                var tangent = new Vector2(along.x, along.y);
                var outward = new Vector2(across.x, across.y);
                var start = center + (outward - tangent) * .5f;
                var end = start + tangent;
                int from = Turn(cells, p, across, new Vector2Int(-along.x, -along.y));
                int to = Turn(cells, p, across, along);
                // 两端为圆弧留出半径；每条边只补终点的弧，避免转角重复绘制。
                var a = start + tangent * (from == 0 ? 0 : radius);
                var b = end - tangent * (to == 0 ? 0 : radius);
                float half = width * .5f;
                var n = outward * half;
                Ribbon(a, n, b, n, color);
                if (to == 0) continue;
                var pivot = b - outward * (radius * to);
                var radial = outward * to;
                var angle = Mathf.Atan2(radial.y, radial.x);
                for (int j = 1; j <= ArcSteps; j++)
                {
                    var dir = Direction(angle + to * j * Mathf.PI / (2 * ArcSteps));
                    var next = pivot + dir * radius;
                    var nextNormal = dir * (half * to);
                    Ribbon(b, n, next, nextNormal, color);
                    b = next;
                    n = nextNormal;
                }
            }
        }

        /// <summary>判断边端的转向：凸角为 1，凹角为 -1，直连为 0。</summary>
        private static int Turn(HashSet<Vector2Int> cells, Vector2Int p, Vector2Int across, Vector2Int along) =>
            !cells.Contains(p + along) ? 1 : cells.Contains(p + along + across) ? -1 : 0;

        /// <summary>连接两端截面，让直线和圆弧共用同一条轮廓带。</summary>
        private void Ribbon(Vector2 a, Vector2 na, Vector2 b, Vector2 nb, Color color) =>
            Quad(Vertex(a - na, color), Vertex(b - nb, color), Vertex(b + nb, color), Vertex(a + na, color));

        private static Vector2 Direction(float angle) => new(Mathf.Cos(angle), Mathf.Sin(angle));
        private int Vertex(Vector2 p, Color color)
        {
            _vertices.Add(new Vector3(p.x, 0, p.y));
            _colors.Add(color);
            return _vertices.Count - 1;
        }
        private void Triangle(int a, int b, int c) { _indices.Add(a); _indices.Add(b); _indices.Add(c); }
        private void Quad(int a, int b, int c, int d) { Triangle(a, b, c); Triangle(a, c, d); }

        /// <summary>隐藏当前标记，保留绘制资源供下次显示。</summary>
        public void Clear()
        {
            Begin();
            _root.SetActive(false);
        }

        /// <summary>释放自有网格和场景节点，不销毁调用方传入的材质。</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            // 退出 Play 时场景节点可能先于战斗流程销毁，仍需释放自建网格。
            if (_root) _root.SetActive(false);
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(_mesh);
                UnityEngine.Object.Destroy(_root);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(_mesh);
                UnityEngine.Object.DestroyImmediate(_root);
            }
        }
    }
}
