using UnityEngine;

/// <summary>
/// リアル寄せパス：プロシージャルテクスチャ（石・木・絨毯・柄巻き）、
/// 霧と環境光、反りのある刀身メッシュを起動時に適用する。
/// Blenderなしでも本格寄りにするための土台。
/// </summary>
public class RealismPass : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        var go = new GameObject("RealismPass");
        go.AddComponent<RealismPass>();
    }

    private void Start()
    {
        ApplyAtmosphere();
        ApplyTextures();
        RebuildKatanaBlade();
        StartCoroutine(ReapplyLater());
    }

    private System.Collections.IEnumerator ReapplyLater()
    {
        yield return new WaitForSeconds(0.6f);
        ApplyTextures();
    }

    private void ApplyAtmosphere()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.07f, 0.06f, 0.1f);
        RenderSettings.fogDensity = 0.018f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.3f, 0.24f, 0.2f);
    }

    private void ApplyTextures()
    {
        Texture2D stone = MakeStoneTexture(new Color(0.66f, 0.54f, 0.4f));
        Texture2D darkStone = MakeStoneTexture(new Color(0.48f, 0.39f, 0.29f));
        Texture2D floor = MakeFloorTexture();
        Texture2D wood = MakeWoodTexture();
        Texture2D carpet = MakeCarpetTexture();
        Texture2D wrap = MakeWrapTexture();

        foreach (var renderer in FindObjectsOfType<Renderer>())
        {
            foreach (var mat in renderer.materials)
            {
                string n = mat.name;
                if (n.StartsWith("Stone")) SetTex(mat, stone, 3f);
                else if (n.StartsWith("DarkStone")) SetTex(mat, darkStone, 3f);
                else if (n.StartsWith("Floor")) SetTex(mat, floor, 6f);
                else if (n.StartsWith("Wood")) SetTex(mat, wood, 2f);
                else if (n.StartsWith("Crimson")) SetTex(mat, carpet, 2f);
                else if (n.StartsWith("Handle")) SetTex(mat, wrap, 1f);
                else if (n.StartsWith("Gold"))
                {
                    mat.SetFloat("_Metallic", 0.9f);
                    mat.SetFloat("_Glossiness", 0.75f);
                }
            }
        }
    }

    private static void SetTex(Material mat, Texture2D tex, float tiling)
    {
        mat.mainTexture = tex;
        mat.mainTextureScale = new Vector2(tiling, tiling);
        mat.color = Color.white;
    }

    private static float Noise(int x, int y, int seed)
    {
        int h = x * 374761393 + y * 668265263 + seed * 1274126177;
        h = (h ^ (h >> 13)) * 1274126177;
        return ((h ^ (h >> 16)) & 0xffff) / 65535f;
    }

    private static float SmoothNoise(float x, float y, int seed)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float xf = x - xi, yf = y - yi;
        float a = Noise(xi, yi, seed), b = Noise(xi + 1, yi, seed);
        float c = Noise(xi, yi + 1, seed), d = Noise(xi + 1, yi + 1, seed);
        float u = xf * xf * (3f - 2f * xf), v = yf * yf * (3f - 2f * yf);
        return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
    }

    private static float Fbm(float x, float y, int seed)
    {
        float v = 0f, amp = 0.5f;
        for (int o = 0; o < 4; o++)
        {
            v += amp * SmoothNoise(x, y, seed + o);
            x *= 2.1f; y *= 2.1f; amp *= 0.5f;
        }
        return v;
    }

    private static Texture2D MakeStoneTexture(Color baseColor)
    {
        const int size = 256;
        var tex = new Texture2D(size, size);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float n = Fbm(x / 32f, y / 32f, 3);
            float brick = ((y / 32) % 2 == 0 ? x : x + 32) % 64;
            float mortar = (y % 32 < 3 || brick < 3) ? 0.45f : 1f;
            float v = (0.65f + 0.55f * n) * mortar;
            tex.SetPixel(x, y, baseColor * v);
        }
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Repeat;
        return tex;
    }

    private static Texture2D MakeFloorTexture()
    {
        const int size = 256;
        var tex = new Texture2D(size, size);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float n = Fbm(x / 24f, y / 24f, 9);
            float tile = (x % 64 < 3 || y % 64 < 3) ? 0.4f : 1f;
            float checker = ((x / 64 + y / 64) % 2 == 0) ? 1f : 0.82f;
            float v = (0.6f + 0.5f * n) * tile * checker;
            tex.SetPixel(x, y, new Color(0.6f, 0.5f, 0.38f) * v);
        }
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Repeat;
        return tex;
    }

    private static Texture2D MakeWoodTexture()
    {
        const int size = 256;
        var tex = new Texture2D(size, size);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float grain = Mathf.Sin((x + Fbm(x / 16f, y / 64f, 5) * 40f) * 0.55f);
            float plank = (y % 64 < 3) ? 0.45f : 1f;
            float v = (0.75f + 0.3f * grain) * plank;
            tex.SetPixel(x, y, new Color(0.42f, 0.27f, 0.15f) * v);
        }
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Repeat;
        return tex;
    }

    private static Texture2D MakeCarpetTexture()
    {
        const int size = 256;
        var tex = new Texture2D(size, size);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float n = Fbm(x / 8f, y / 8f, 11);
            float diamond = Mathf.Abs(((x + y) % 64) - 32) + Mathf.Abs(((x - y) % 64) - 32);
            float pattern = diamond < 10 ? 1.35f : 1f;
            float v = (0.7f + 0.45f * n) * pattern;
            tex.SetPixel(x, y, new Color(0.5f, 0.06f, 0.1f) * v);
        }
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Repeat;
        return tex;
    }

    private static Texture2D MakeWrapTexture()
    {
        const int size = 128;
        var tex = new Texture2D(size, size);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float diamond = Mathf.Abs(((x + y) % 32) - 16) + Mathf.Abs(((x - y) % 32) - 16);
            Color c = diamond < 9
                ? new Color(0.75f, 0.7f, 0.6f)
                : new Color(0.35f, 0.04f, 0.07f);
            tex.SetPixel(x, y, c);
        }
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Repeat;
        return tex;
    }

    /// <summary>刀身を反りのあるテーパーメッシュに差し替える</summary>
    private void RebuildKatanaBlade()
    {
        var katana = FindObjectOfType<KatanaController>();
        if (katana == null) return;
        var bladeObj = katana.transform.Find("Blade");
        if (bladeObj == null) return;

        const int segments = 20;
        const float length = 0.84f;
        var vertices = new System.Collections.Generic.List<Vector3>();
        var triangles = new System.Collections.Generic.List<int>();
        var uvs = new System.Collections.Generic.List<Vector2>();

        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float z = -length / 2f + t * length;
            float curve = Mathf.Sin(t * Mathf.PI * 0.5f) * 0.035f; // 反り
            float width = Mathf.Lerp(0.035f, 0.004f, Mathf.Pow(t, 2.2f));
            float thick = Mathf.Lerp(0.008f, 0.0015f, t);
            // 断面：刃側(y-)が薄く、峰側(y+)が厚い
            vertices.Add(new Vector3(-thick / 2f, curve - width / 2f, z));
            vertices.Add(new Vector3(thick / 2f, curve - width / 2f, z));
            vertices.Add(new Vector3(thick / 2f, curve + width / 2f, z));
            vertices.Add(new Vector3(-thick / 2f, curve + width / 2f, z));
            for (int k = 0; k < 4; k++) uvs.Add(new Vector2(k / 3f, t));
        }
        for (int i = 0; i < segments; i++)
        {
            int a = i * 4, b = (i + 1) * 4;
            for (int side = 0; side < 4; side++)
            {
                int s0 = side, s1 = (side + 1) % 4;
                triangles.Add(a + s0); triangles.Add(b + s0); triangles.Add(b + s1);
                triangles.Add(a + s0); triangles.Add(b + s1); triangles.Add(a + s1);
            }
        }

        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.SetUVs(0, uvs);
        mesh.RecalculateNormals();

        var filter = bladeObj.GetComponent<MeshFilter>();
        if (filter != null) filter.mesh = mesh;
        bladeObj.localScale = Vector3.one;
        var renderer = bladeObj.GetComponent<Renderer>();
        if (renderer != null)
        {
            var mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.85f, 0.88f, 0.93f);
            mat.SetFloat("_Metallic", 0.95f);
            mat.SetFloat("_Glossiness", 0.9f);
            renderer.material = mat;
        }
    }
}
