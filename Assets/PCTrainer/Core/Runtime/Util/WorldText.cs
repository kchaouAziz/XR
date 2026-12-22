using UnityEngine;

namespace PCTrainer
{
    /// <summary>Creates 3D text labels (TextMesh) that are hidden correctly behind objects.</summary>
    public static class WorldText
    {
        static Font font;
        static Material material;

        /// <param name="height">Approximate letter height in metres.</param>
        public static TextMesh Create(Transform parent, Vector3 localPos, string text, float height = 0.1f, Color? color = null,
                                      TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            Ensure();
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = height * 10f / 64f;
            tm.anchor = anchor;
            tm.alignment = TextAlignment.Center;
            tm.color = color ?? Color.white;
            tm.text = text;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return tm;
        }

        static void Ensure()
        {
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                Font.textureRebuilt += OnRebuilt;
            }
            if (material == null)
            {
                material = Resources.Load<Material>("PCT_TextMaterial");
                if (material == null) material = font.material;
            }
            if (material != font.material && material.mainTexture != font.material.mainTexture)
                material.mainTexture = font.material.mainTexture;
        }

        static void OnRebuilt(Font f)
        {
            if (f == font && material != null && material != font.material)
                material.mainTexture = f.material.mainTexture;
        }
    }
}
