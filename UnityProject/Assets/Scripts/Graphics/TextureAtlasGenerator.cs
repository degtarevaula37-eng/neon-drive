using System;
using UnityEngine;

namespace NeonDrive.Graphics
{
    public sealed class TextureAtlasGenerator : MonoBehaviour
    {
        public const int DefaultSize = 1024;

        [Serializable]
        public sealed class PbrSet
        {
            public Texture2D Albedo;
            public Texture2D Normal;
            public Texture2D MetallicSmoothness;
        }

        public static PbrSet GenerateAsphalt(int size = DefaultSize, int seed = 173)
        {
            size = Mathf.Clamp(size, 64, 2048);
            var random = new System.Random(seed);
            var albedo = new Texture2D(size, size, TextureFormat.RGBA32, true, false)
            { name = "Asphalt_Albedo", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var heights = new float[size * size];
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float coarse = HashNoise(x / 8, y / 8, seed) * 0.55f;
                float fine = (float)random.NextDouble() * 0.45f;
                float grain = Mathf.Clamp01(coarse + fine);
                float crack = CrackMask(x, y, size, seed);
                float wet = Mathf.Clamp01((HashNoise(x / 29, y / 29, seed + 41) - 0.77f) * 4.2f);
                float value = Mathf.Lerp(39f, 92f, grain) - crack * 23f;
                value = Mathf.Lerp(value, 20f, wet * 0.75f);
                int i = y * size + x;
                pixels[i] = new Color32((byte)value, (byte)(value + 2f), (byte)(value + 5f), 255);
                heights[i] = grain * 0.72f + wet * 0.08f - crack * 0.12f;
            }

            albedo.SetPixels32(pixels);
            albedo.Apply(true, false);
            var normal = BuildNormalMap(heights, size, "Asphalt_Normal", 3.2f);
            var maskPixels = new Color32[size * size];
            for (int i = 0; i < maskPixels.Length; i++)
            {
                float wet = Mathf.Clamp01((HashNoise((i % size) / 29, (i / size) / 29, seed + 41) - 0.77f) * 4.2f);
                maskPixels[i] = new Color32(0, 0, (byte)Mathf.RoundToInt(Mathf.Lerp(15f, 8f, wet)), (byte)Mathf.RoundToInt(Mathf.Lerp(165f, 245f, wet)));
            }
            var mask = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            { name = "Asphalt_MetallicSmoothness", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            mask.SetPixels32(maskPixels); mask.Apply(true, false);
            return new PbrSet { Albedo = albedo, Normal = normal, MetallicSmoothness = mask };
        }

        public static Texture2D GenerateLaneMarking(int size = DefaultSize, bool dashed = true)
        {
            size = Mathf.Clamp(size, 64, 2048);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            { name = dashed ? "Road_Marking_Dashed" : "Road_Marking_Solid", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                bool visible = !dashed || (y % (size / 4) < size / 7);
                for (int x = 0; x < size; x++)
                {
                    bool line = visible && x >= size * 47 / 100 && x <= size * 53 / 100;
                    pixels[y * size + x] = line ? new Color32(242, 242, 226, 255) : new Color32(0, 0, 0, 0);
                }
            }
            texture.SetPixels32(pixels); texture.Apply(true, false);
            return texture;
        }

        public static Texture2D BuildNormalMap(float[] height, int size, string textureName, float strength)
        {
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int xm = (x - 1 + size) % size, xp = (x + 1) % size;
                int ym = (y - 1 + size) % size, yp = (y + 1) % size;
                float gx = height[ym * size + xp] + 2f * height[y * size + xp] + height[yp * size + xp]
                         - height[ym * size + xm] - 2f * height[y * size + xm] - height[yp * size + xm];
                float gy = height[yp * size + xm] + 2f * height[yp * size + x] + height[yp * size + xp]
                         - height[ym * size + xm] - 2f * height[ym * size + x] - height[ym * size + xp];
                Vector3 n = new Vector3(-gx * strength, -gy * strength, 1f).normalized;
                pixels[y * size + x] = new Color32((byte)((n.x * .5f + .5f) * 255f), (byte)((n.y * .5f + .5f) * 255f),
                    (byte)((n.z * .5f + .5f) * 255f), 255);
            }
            var result = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            { name = textureName, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            result.SetPixels32(pixels); result.Apply(true, false); return result;
        }

        private static float HashNoise(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                return (h ^ (h >> 16)) / (float)int.MaxValue * .5f + .5f;
            }
        }

        private static float CrackMask(int x, int y, int size, int seed)
        {
            float a = Mathf.Abs(Mathf.Sin((x + HashNoise(3, y / 32, seed) * 13f) * .025f));
            float b = Mathf.Abs(Mathf.Sin((y + HashNoise(x / 32, 7, seed) * 17f) * .019f));
            return a < .018f && b < .045f ? 1f : 0f;
        }
    }
}
