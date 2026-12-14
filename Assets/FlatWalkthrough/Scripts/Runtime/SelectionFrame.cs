using UnityEngine;
using UnityEngine.Rendering;

namespace FlatWalkthrough
{
    /// <summary>Glowing wire box drawn around the selected furniture.</summary>
    public class SelectionFrame : MonoBehaviour
    {
        readonly Transform[] edges = new Transform[12];
        float pulse;

        public static SelectionFrame Create()
        {
            var go = new GameObject("SelectionFrame");
            var f = go.AddComponent<SelectionFrame>();
            var mesh = MeshUtil.Box(Vector3.one);
            for (int i = 0; i < 12; i++)
            {
                var e = new GameObject("edge");
                e.transform.SetParent(go.transform, false);
                e.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = e.AddComponent<MeshRenderer>();
                r.sharedMaterial = MatLib.Fixed(S.Selection);
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                f.edges[i] = e.transform;
            }
            go.SetActive(false);
            return f;
        }

        public void Show(Bounds b)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            pulse += Time.deltaTime * 4f;
            float t = 0.018f + 0.006f * Mathf.Sin(pulse);
            b.Expand(0.06f);
            Vector3 mn = b.min, mx = b.max, c = b.center, s = b.size;
            int i = 0;
            // 4 edges along X
            foreach (float y in new[] { mn.y, mx.y })
                foreach (float z in new[] { mn.z, mx.z })
                    Set(i++, new Vector3(c.x, y, z), new Vector3(s.x + t, t, t));
            // 4 edges along Z
            foreach (float y in new[] { mn.y, mx.y })
                foreach (float x in new[] { mn.x, mx.x })
                    Set(i++, new Vector3(x, y, c.z), new Vector3(t, t, s.z + t));
            // 4 vertical edges
            foreach (float x in new[] { mn.x, mx.x })
                foreach (float z in new[] { mn.z, mx.z })
                    Set(i++, new Vector3(x, c.y, z), new Vector3(t, s.y + t, t));
        }

        void Set(int i, Vector3 pos, Vector3 scale)
        {
            edges[i].position = pos;
            edges[i].localScale = scale;
        }

        public void Hide()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }
    }
}
