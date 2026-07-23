using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class SquareMesh : MonoBehaviour
{
    void Start()
    {
        Mesh mesh = new Mesh();

        mesh.vertices = new Vector3[]
        {
            new(-1, -1, 0), // 左下
            new(-1,  1, 0), // 左上
            new( 1,  1, 0), // 右上
            new( 1, -1, 0)  // 右下
        };

        mesh.triangles = new int[]
        {
            0, 1, 2,
            0, 2, 3
        };

        mesh.uv = new Vector2[]
        {
            new(0, 0),
            new(0, 1),
            new(1, 1),
            new(1, 0)
        };

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().mesh = mesh;

        // 【重要】切断処理の邪魔にならないよう、メッシュ生成後に自身を削除する
        Destroy(this);
    }
}