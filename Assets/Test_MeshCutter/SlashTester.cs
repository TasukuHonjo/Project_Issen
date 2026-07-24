using UnityEngine;
using UnityEngine.InputSystem;

public class SlashTester : MonoBehaviour
{
    Vector2 start;
    Vector2 end;
    bool dragging;

    void Update()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            dragging = true;
            // カメラの奥行き(Z)を考慮してワールド座標（Z=0）を取得
            Vector3 mousePos = Mouse.current.position.ReadValue();
            mousePos.z = -Camera.main.transform.position.z;
            start = Camera.main.ScreenToWorldPoint(mousePos);
        }

        if (dragging)
        {
            Vector3 mousePos = Mouse.current.position.ReadValue();
            mousePos.z = -Camera.main.transform.position.z;
            end = Camera.main.ScreenToWorldPoint(mousePos);
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            dragging = false;

            Debug.Log($"Slash: Start {start} -> End {end}");

            // シーン内のすべての MeshCutterTest を取得
            MeshCutterTest[] cutters = FindObjectsByType<MeshCutterTest>(FindObjectsSortMode.None);

            Ray ray = new Ray(start, (end - start).normalized);
            float lineLength = Vector2.Distance(start, end);

            foreach (var cutter in cutters)
            {
                Renderer rend = cutter.GetComponent<Renderer>();
                if (rend != null)
                {
                    // 標準の Bounds.IntersectRay で判定
                    Bounds bounds = rend.bounds;
                    // 厚み(Z)を持たせてレイが確実に当たるように拡張
                    bounds.extents = new Vector3(bounds.extents.x, bounds.extents.y, 10f);

                    if (bounds.IntersectRay(ray, out float distance))
                    {
                        // 描いた線の長さの範囲内にオブジェクトがあれば切断を実行
                        if (distance <= lineLength)
                        {
                            cutter.Cut(start, end);
                        }
                    }
                }
                else
                {
                    // Rendererが取れない場合の予備
                    cutter.Cut(start, end);
                }
            }
        }
    }

    void OnDrawGizmos()
    {
        if (!dragging) return;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(start, end);
    }
}