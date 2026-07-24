using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 2Dメッシュを切断線で2つに分割し、ビジュアルとPolygonCollider2Dを同期・生成するコンポーネント
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class MeshCutterTest : MonoBehaviour
{
    [Header("生成設定")]
    [SerializeField] private Material customMaterial;
    [SerializeField] private bool addRigidbodyOnCut = false; // デフォルトはオフで検証推奨

    /// <summary>
    /// 指定したワールド座標の2点を結ぶ直線でメッシュを切断します。
    /// </summary>
    /// <param name="startWorld">切断線の始点（ワールド座標）</param>
    /// <param name="endWorld">切断線の終点（ワールド座標）</param>
    public void Cut(Vector2 startWorld, Vector2 endWorld)
    {
        MeshFilter filter = GetComponent<MeshFilter>();
        Mesh originalMesh = filter.sharedMesh;

        if (originalMesh == null) return;

        // ワールド座標の切断線を、オブジェクトのローカル座標系に変換
        Vector2 startLocal = transform.InverseTransformPoint(startWorld);
        Vector2 endLocal = transform.InverseTransformPoint(endWorld);

        Vector3[] origVerts = originalMesh.vertices;
        Vector2[] origUVs = originalMesh.uv;
        int[] origTris = originalMesh.triangles;

        MeshData leftData = new MeshData();
        MeshData rightData = new MeshData();

        // メッシュの全ポリゴン（三角形）を走査し、切断線との交差判定・分割を行う
        for (int i = 0; i < origTris.Length; i += 3)
        {
            int idx0 = origTris[i];
            int idx1 = origTris[i + 1];
            int idx2 = origTris[i + 2];

            PolyVertex v0 = new PolyVertex(origVerts[idx0], GetUV(origUVs, idx0));
            PolyVertex v1 = new PolyVertex(origVerts[idx1], GetUV(origUVs, idx1));
            PolyVertex v2 = new PolyVertex(origVerts[idx2], GetUV(origUVs, idx2));

            // 各頂点が切断線の左右どちら側にあるか判定
            v0.isLeft = IsLeft(startLocal, endLocal, v0.position);
            v1.isLeft = IsLeft(startLocal, endLocal, v1.position);
            v2.isLeft = IsLeft(startLocal, endLocal, v2.position);

            // 三角形を切断線で分割して左右のMeshDataへ追加
            SplitTriangle(startLocal, endLocal, v0, v1, v2, leftData, rightData);
        }

        // 切断線がメッシュを貫通していない（片側だけにしかポリゴンがない）場合は切断処理を行わない
        if (leftData.triangles.Count == 0 || rightData.triangles.Count == 0) return;

        // 分割後の左右それぞれの新規メッシュを生成
        Mesh leftMesh = leftData.ToMesh();
        Mesh rightMesh = rightData.ToMesh();

        // 自身のゲームオブジェクトには左側のメッシュを適用し、コライダーを更新
        filter.mesh = leftMesh;
        UpdatePolygonCollider(gameObject, leftMesh);

        // 右側のメッシュを持つ新しいゲームオブジェクトを生成
        CreateCutPieceGameObject("CutPiece_Right", rightMesh);
    }

    /// <summary>
    /// 安全にUV座標を取得するヘルパーメソッド
    /// </summary>
    private Vector2 GetUV(Vector2[] uvs, int index)
    {
        return (uvs != null && index < uvs.Length) ? uvs[index] : Vector2.zero;
    }

    /// <summary>
    /// 切断計算用の頂点データ構造
    /// </summary>
    private class PolyVertex
    {
        public Vector3 position;
        public Vector2 uv;
        public bool isLeft; // 切断線の左側に位置するかどうか

        public PolyVertex(Vector3 pos, Vector2 uv)
        {
            this.position = pos;
            this.uv = uv;
        }
    }

    /// <summary>
    /// 構築中のメッシュ情報を保持・構築するクラス
    /// </summary>
    private class MeshData
    {
        public List<Vector3> vertices = new List<Vector3>();
        public List<Vector2> uvs = new List<Vector2>();
        public List<int> triangles = new List<int>();

        /// <summary>
        /// 頂点バッファに頂点を追加し、そのインデックスを返します。
        /// </summary>
        public int AddVertex(PolyVertex v)
        {
            vertices.Add(v.position);
            uvs.Add(v.uv);
            return vertices.Count - 1;
        }

        /// <summary>
        /// 3頂点から三角形ポリゴンを形成して追加します。
        /// </summary>
        public void AddTriangle(PolyVertex a, PolyVertex b, PolyVertex c)
        {
            int idxA = AddVertex(a);
            int idxB = AddVertex(b);
            int idxC = AddVertex(c);

            triangles.Add(idxA);
            triangles.Add(idxB);
            triangles.Add(idxC);
        }

        /// <summary>
        /// 蓄積されたデータからUnityEngine.Meshオブジェクトを生成します。
        /// </summary>
        public Mesh ToMesh()
        {
            Mesh mesh = new Mesh();
            mesh.vertices = vertices.ToArray();
            mesh.uv = uvs.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>
    /// 単一の三角形ポリゴンを切断線で分割し、左右のMeshDataへ割り当てます。
    /// </summary>
    private void SplitTriangle(Vector2 lineA, Vector2 lineB, PolyVertex v0, PolyVertex v1, PolyVertex v2, MeshData left, MeshData right)
    {
        // 1. 全頂点が同じ側にある場合（切断線と交差しない）
        if (v0.isLeft == v1.isLeft && v1.isLeft == v2.isLeft)
        {
            MeshData target = v0.isLeft ? left : right;
            target.AddTriangle(v0, v1, v2);
            return;
        }

        // 2. 切断線が三角形を横切る場合
        // 孤立した1頂点(single)と、反対側にあるペアの2頂点(pair1, pair2)に分類・整列
        PolyVertex single, pair1, pair2;

        if (v1.isLeft != v0.isLeft && v1.isLeft != v2.isLeft)
        {
            single = v1; pair1 = v2; pair2 = v0;
        }
        else if (v2.isLeft != v0.isLeft && v2.isLeft != v1.isLeft)
        {
            single = v2; pair1 = v0; pair2 = v1;
        }
        else
        {
            single = v0; pair1 = v1; pair2 = v2;
        }

        // 切断線と各辺との交点を計算
        PolyVertex cut1 = GetIntersectionVertex(lineA, lineB, single, pair1);
        PolyVertex cut2 = GetIntersectionVertex(lineA, lineB, single, pair2);

        // 孤立頂点側（切断により三角形が1つ生成される）
        MeshData singleSide = single.isLeft ? left : right;
        singleSide.AddTriangle(single, cut1, cut2);

        // ペア頂点側（切断により四角形ができるため、正確な巻き順で2つの三角形に分割）
        MeshData pairSide = single.isLeft ? right : left;
        pairSide.AddTriangle(cut1, pair1, pair2);
        pairSide.AddTriangle(cut1, pair2, cut2);
    }

    /// <summary>
    /// 無限直線(lineA-lineB) と 線分(p1-p2) の幾何学的な交差点（位置とUV）を算出します。
    /// </summary>
    private PolyVertex GetIntersectionVertex(Vector2 lineA, Vector2 lineB, PolyVertex p1, PolyVertex p2)
    {
        Vector2 p1Pos = p1.position;
        Vector2 p2Pos = p2.position;

        Vector2 lineDir = lineB - lineA;
        Vector2 segDir = p2Pos - p1Pos;

        float denominator = lineDir.x * segDir.y - lineDir.y * segDir.x;

        // 直線と線分が平行な場合（念のための安全策）
        if (Mathf.Abs(denominator) < 1e-6f)
        {
            return new PolyVertex(p1.position, p1.uv);
        }

        Vector2 diff = p1Pos - lineA;
        float t = (diff.x * lineDir.y - diff.y * lineDir.x) / denominator;
        t = Mathf.Clamp01(t);

        Vector3 cutPos = Vector3.Lerp(p1.position, p2.position, t);
        Vector2 cutUV = Vector2.Lerp(p1.uv, p2.uv, t);

        return new PolyVertex(cutPos, cutUV);
    }

    /// <summary>
    /// 外積を利用して、点cが直線a-bの左側（CCW順で正の領域）にあるか判定します。
    /// </summary>
    private bool IsLeft(Vector2 a, Vector2 b, Vector2 c)
    {
        return ((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) > 0;
    }

    /// <summary>
    /// 切断された片方のメッシュを持つ新しいゲームオブジェクトを初期化・生成します。
    /// </summary>
    private void CreateCutPieceGameObject(string name, Mesh mesh)
    {
        GameObject piece = new GameObject(name);
        piece.transform.position = transform.position;
        piece.transform.rotation = transform.rotation;
        piece.transform.localScale = transform.localScale;

        MeshFilter filter = piece.AddComponent<MeshFilter>();
        MeshRenderer renderer = piece.AddComponent<MeshRenderer>();

        filter.mesh = mesh;
        renderer.material = customMaterial != null ? customMaterial : GetComponent<MeshRenderer>().sharedMaterial;

        if (addRigidbodyOnCut)
        {
            piece.AddComponent<Rigidbody2D>();
        }

        // 再切断できるようにMeshCutterTestコンポーネントを付与
        MeshCutterTest newCutter = piece.AddComponent<MeshCutterTest>();
        newCutter.customMaterial = renderer.material;
        newCutter.addRigidbodyOnCut = addRigidbodyOnCut;

        // 新規オブジェクトのコライダー形状を最適化
        UpdatePolygonCollider(piece, mesh);
    }

    /// <summary>
    /// メッシュの外周（アウトライン）を抽出し、PolygonCollider2Dのパスを正確に再構築します。
    /// </summary>
    private void UpdatePolygonCollider(GameObject obj, Mesh mesh)
    {
        PolygonCollider2D polyCol = obj.GetComponent<PolygonCollider2D>();
        if (polyCol == null) polyCol = obj.AddComponent<PolygonCollider2D>();

        // メッシュのアウトライン（1回しか使われていない外周エッジ）を取得
        List<List<Vector2>> paths = GetMeshOutlines2D(mesh);

        if (paths.Count > 0)
        {
            polyCol.pathCount = paths.Count;
            for (int i = 0; i < paths.Count; i++)
            {
                polyCol.SetPath(i, paths[i].ToArray());
            }
        }
    }

    /// <summary>
    /// メッシュの三角形インデックス構造から、外周（アウトライン）の頂点ループリストを抽出します。
    /// </summary>
    private List<List<Vector2>> GetMeshOutlines2D(Mesh mesh)
    {
        Vector3[] verts = mesh.vertices;
        int[] tris = mesh.triangles;

        // 全ポリゴンの各辺（Edge）の出現回数をカウント
        Dictionary<Edge, int> edgeCount = new Dictionary<Edge, int>();
        for (int i = 0; i < tris.Length; i += 3)
        {
            AddEdge(edgeCount, tris[i], tris[i + 1]);
            AddEdge(edgeCount, tris[i + 1], tris[i + 2]);
            AddEdge(edgeCount, tris[i + 2], tris[i]);
        }

        // 出現回数が「1回」の辺（＝内部で共有されていない外周エッジ）から隣接リストグラフを作成
        Dictionary<int, List<int>> adjacency = new Dictionary<int, List<int>>();
        foreach (var kvp in edgeCount)
        {
            if (kvp.Value == 1) // 外周エッジ
            {
                if (!adjacency.ContainsKey(kvp.Key.v1)) adjacency[kvp.Key.v1] = new List<int>();
                if (!adjacency.ContainsKey(kvp.Key.v2)) adjacency[kvp.Key.v2] = new List<int>();
                adjacency[kvp.Key.v1].Add(kvp.Key.v2);
                adjacency[kvp.Key.v2].Add(kvp.Key.v1);
            }
        }

        List<List<Vector2>> resultPaths = new List<List<Vector2>>();
        HashSet<int> visited = new HashSet<int>();

        // グラフを巡回し、外周頂点を一筆書きの要領で順番に並べ替えてパス（ループ）を構築
        foreach (var startNode in adjacency.Keys)
        {
            if (visited.Contains(startNode)) continue;

            List<Vector2> path = new List<Vector2>();
            int current = startNode;
            int previous = -1;

            while (current != -1 && !visited.Contains(current))
            {
                visited.Add(current);
                path.Add((Vector2)verts[current]);

                List<int> neighbors = adjacency[current];
                int next = -1;
                for (int i = 0; i < neighbors.Count; i++)
                {
                    if (neighbors[i] != previous && !visited.Contains(neighbors[i]))
                    {
                        next = neighbors[i];
                        break;
                    }
                }
                previous = current;
                current = next;
            }

            // ポリゴンとして成立する3頂点以上のループのみをパスに追加
            if (path.Count >= 3)
            {
                resultPaths.Add(path);
            }
        }

        return resultPaths;
    }

    /// <summary>
    /// 辺（Edge）の出現回数を辞書にカウント追加します。
    /// </summary>
    private void AddEdge(Dictionary<Edge, int> dict, int a, int b)
    {
        Edge e = new Edge(a, b);
        if (dict.ContainsKey(e)) dict[e]++;
        else dict[e] = 1;
    }

    /// <summary>
    /// 2頂点間の「辺」を表す構造体（頂点順序(a, b)に関わらず同一の辺として比較可能）
    /// </summary>
    private struct Edge
    {
        public int v1;
        public int v2;

        public Edge(int a, int b)
        {
            v1 = Mathf.Min(a, b);
            v2 = Mathf.Max(a, b);
        }

        public override bool Equals(object obj) => obj is Edge e && e.v1 == v1 && e.v2 == v2;
        public override int GetHashCode() => (v1, v2).GetHashCode();
    }
}