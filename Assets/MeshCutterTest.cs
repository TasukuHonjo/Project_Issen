using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class MeshCutterTest : MonoBehaviour
{
    [Header("生成設定")]
    [SerializeField] private Material customMaterial;
    [SerializeField] private bool addRigidbodyOnCut = false; // デフォルトはオフで検証推奨

    public void Cut(Vector2 startWorld, Vector2 endWorld)
    {
        MeshFilter filter = GetComponent<MeshFilter>();
        Mesh originalMesh = filter.sharedMesh;

        if (originalMesh == null) return;

        // ワールド座標の切断線を、オブジェクトのローカル座標に変換
        Vector2 startLocal = transform.InverseTransformPoint(startWorld);
        Vector2 endLocal = transform.InverseTransformPoint(endWorld);

        Vector3[] origVerts = originalMesh.vertices;
        Vector2[] origUVs = originalMesh.uv;
        int[] origTris = originalMesh.triangles;

        MeshData leftData = new MeshData();
        MeshData rightData = new MeshData();

        // 各ポリゴン（三角形）を切断線で分割
        for (int i = 0; i < origTris.Length; i += 3)
        {
            int idx0 = origTris[i];
            int idx1 = origTris[i + 1];
            int idx2 = origTris[i + 2];

            PolyVertex v0 = new PolyVertex(origVerts[idx0], GetUV(origUVs, idx0));
            PolyVertex v1 = new PolyVertex(origVerts[idx1], GetUV(origUVs, idx1));
            PolyVertex v2 = new PolyVertex(origVerts[idx2], GetUV(origUVs, idx2));

            v0.isLeft = IsLeft(startLocal, endLocal, v0.position);
            v1.isLeft = IsLeft(startLocal, endLocal, v1.position);
            v2.isLeft = IsLeft(startLocal, endLocal, v2.position);

            SplitTriangle(startLocal, endLocal, v0, v1, v2, leftData, rightData);
        }

        // 切断線がメッシュを横切っていない（どちらか一方にしかポリゴンがない）場合は処理しない
        if (leftData.triangles.Count == 0 || rightData.triangles.Count == 0) return;

        // それぞれの新しいメッシュをビルド
        Mesh leftMesh = leftData.ToMesh();
        Mesh rightMesh = rightData.ToMesh();

        // 自身のメッシュを左側に更新
        filter.mesh = leftMesh;
        UpdatePolygonCollider(gameObject, leftMesh);

        // 右側のオブジェクトを生成
        CreateCutPieceGameObject("CutPiece_Right", rightMesh);
    }

    private Vector2 GetUV(Vector2[] uvs, int index)
    {
        return (uvs != null && index < uvs.Length) ? uvs[index] : Vector2.zero;
    }

    private class PolyVertex
    {
        public Vector3 position;
        public Vector2 uv;
        public bool isLeft;

        public PolyVertex(Vector3 pos, Vector2 uv)
        {
            this.position = pos;
            this.uv = uv;
        }
    }

    private class MeshData
    {
        public List<Vector3> vertices = new List<Vector3>();
        public List<Vector2> uvs = new List<Vector2>();
        public List<int> triangles = new List<int>();

        // 頂点を追加してインデックスを返す（重複頂点の追加を自動防止）
        public int AddVertex(PolyVertex v)
        {
            vertices.Add(v.position);
            uvs.Add(v.uv);
            return vertices.Count - 1;
        }

        public void AddTriangle(PolyVertex a, PolyVertex b, PolyVertex c)
        {
            int idxA = AddVertex(a);
            int idxB = AddVertex(b);
            int idxC = AddVertex(c);

            triangles.Add(idxA);
            triangles.Add(idxB);
            triangles.Add(idxC);
        }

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

    private void SplitTriangle(Vector2 lineA, Vector2 lineB, PolyVertex v0, PolyVertex v1, PolyVertex v2, MeshData left, MeshData right)
    {
        // 1. 全頂点が同じ側にある場合（交差なし）
        if (v0.isLeft == v1.isLeft && v1.isLeft == v2.isLeft)
        {
            MeshData target = v0.isLeft ? left : right;
            target.AddTriangle(v0, v1, v2);
            return;
        }

        // 2. 切断線が三角形を横切る場合
        // 孤立した1頂点(single)と、反対側の2頂点(pair1, pair2)に整理する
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

        // 切断線との交点を計算
        PolyVertex cut1 = GetIntersectionVertex(lineA, lineB, single, pair1);
        PolyVertex cut2 = GetIntersectionVertex(lineA, lineB, single, pair2);

        // 孤立頂点側（1つの三角形を構成）
        MeshData singleSide = single.isLeft ? left : right;
        singleSide.AddTriangle(single, cut1, cut2);

        // 反対側のペア頂点側（四角形ができるため2つの三角形に正確な巻き順で分割）
        MeshData pairSide = single.isLeft ? right : left;
        pairSide.AddTriangle(cut1, pair1, pair2);
        pairSide.AddTriangle(cut1, pair2, cut2);
    }

    // 直線(lineA-lineB) と 線分(p1-p2) の幾何学的な交差点を正確に算出
    private PolyVertex GetIntersectionVertex(Vector2 lineA, Vector2 lineB, PolyVertex p1, PolyVertex p2)
    {
        Vector2 p1Pos = p1.position;
        Vector2 p2Pos = p2.position;

        Vector2 lineDir = lineB - lineA;
        Vector2 segDir = p2Pos - p1Pos;

        float denominator = lineDir.x * segDir.y - lineDir.y * segDir.x;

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

    private bool IsLeft(Vector2 a, Vector2 b, Vector2 c)
    {
        return ((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) > 0;
    }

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

        MeshCutterTest newCutter = piece.AddComponent<MeshCutterTest>();
        newCutter.customMaterial = renderer.material;
        newCutter.addRigidbodyOnCut = addRigidbodyOnCut;

        UpdatePolygonCollider(piece, mesh);
    }

    private void UpdatePolygonCollider(GameObject obj, Mesh mesh)
    {
        PolygonCollider2D polyCol = obj.GetComponent<PolygonCollider2D>();
        if (polyCol == null) polyCol = obj.AddComponent<PolygonCollider2D>();

        // コライダーのパスをメッシュのバウンディングボックス（外枠）から安全に再構築
        Bounds bounds = mesh.bounds;
        Vector2[] path = new Vector2[]
        {
            new Vector2(bounds.min.x, bounds.min.y),
            new Vector2(bounds.min.x, bounds.max.y),
            new Vector2(bounds.max.x, bounds.max.y),
            new Vector2(bounds.max.x, bounds.min.y)
        };

        polyCol.pathCount = 1;
        polyCol.SetPath(0, path);
    }
}