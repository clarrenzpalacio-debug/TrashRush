using UnityEngine;

namespace TrashRush.UI
{
    /// <summary>One complete look for the sky, the light and the clouds.</summary>
    public class SkyPreset
    {
        public string Name;

        // Sky
        public Color SkyTint;
        public float AtmosphereThickness;
        public float Exposure;
        public float SunSize;
        public bool SunDisk;
        public Color GroundColor;

        // Fog (matches the horizon, so the distance fades into the sky)
        public Color FogColor;
        public float FogDensity;

        // Lights
        public Vector3 SunEuler;
        public Color SunColor;
        public float SunIntensity;
        public float SunShadowStrength;
        public Color FillColor;
        public float FillIntensity;
        public Color AmbientSky;
        public Color AmbientEquator;
        public Color AmbientGround;

        // Clouds
        public int CloudCount;
        public Color CloudColor;
        public float CloudHeightMin;
        public float CloudHeightMax;
    }

    /// <summary>
    /// Four friendly looks for the park. One is picked at random every time a game starts.
    /// They are all bright and pleasant, so they fit the cheerful low-poly park:
    ///   0 Sunny day, 1 Golden hour, 2 Soft morning, 3 Bright overcast.
    /// </summary>
    public static class SkyPresets
    {
        /// <summary>Set to 0, 1, 2 or 3 to always get the same look while testing. -1 = random.</summary>
        public const int ForcePreset = -1;

        public static SkyPreset Pick()
        {
            int index = ForcePreset;
            if (index < 0 || index > 3)
            {
                float roll = Random.value;
                index = roll < 0.35f ? 0 : (roll < 0.60f ? 1 : (roll < 0.80f ? 2 : 3));
            }

            switch (index)
            {
                case 1: return GoldenHour();
                case 2: return SoftMorning();
                case 3: return BrightOvercast();
                default: return SunnyDay();
            }
        }

        private static SkyPreset SunnyDay()
        {
            SkyPreset p = new SkyPreset();
            p.Name = "Sunny day";
            p.SkyTint = new Color(0.5f, 0.5f, 0.5f);
            p.AtmosphereThickness = 1.1f;
            p.Exposure = 1.25f;
            p.SunSize = 0.05f;
            p.SunDisk = true;
            p.GroundColor = new Color(0.68f, 0.80f, 0.84f);
            p.FogColor = new Color(0.76f, 0.87f, 0.94f);
            p.FogDensity = 0.009f;
            p.SunEuler = new Vector3(50f, -30f, 0f);
            p.SunColor = new Color(1f, 0.94f, 0.82f);
            p.SunIntensity = 1.25f;
            p.SunShadowStrength = 0.78f;
            p.FillColor = new Color(0.62f, 0.74f, 0.95f);
            p.FillIntensity = 0.35f;
            p.AmbientSky = new Color(0.62f, 0.74f, 0.94f);
            p.AmbientEquator = new Color(0.66f, 0.74f, 0.62f);
            p.AmbientGround = new Color(0.32f, 0.36f, 0.24f);
            p.CloudCount = 5;
            p.CloudColor = new Color(1f, 1f, 1f);
            p.CloudHeightMin = 22f;
            p.CloudHeightMax = 34f;
            return p;
        }

        private static SkyPreset GoldenHour()
        {
            SkyPreset p = new SkyPreset();
            p.Name = "Golden hour";
            p.SkyTint = new Color(0.55f, 0.50f, 0.48f);
            p.AtmosphereThickness = 1.45f;
            p.Exposure = 1.15f;
            p.SunSize = 0.06f;
            p.SunDisk = true;
            p.GroundColor = new Color(0.85f, 0.72f, 0.62f);
            p.FogColor = new Color(0.96f, 0.78f, 0.62f);
            p.FogDensity = 0.010f;
            p.SunEuler = new Vector3(22f, -55f, 0f);
            p.SunColor = new Color(1f, 0.74f, 0.48f);
            p.SunIntensity = 1.4f;
            p.SunShadowStrength = 0.70f;
            p.FillColor = new Color(0.55f, 0.62f, 0.85f);
            p.FillIntensity = 0.30f;
            p.AmbientSky = new Color(0.75f, 0.62f, 0.62f);
            p.AmbientEquator = new Color(0.80f, 0.66f, 0.52f);
            p.AmbientGround = new Color(0.38f, 0.32f, 0.22f);
            p.CloudCount = 6;
            p.CloudColor = new Color(1f, 0.80f, 0.66f);
            p.CloudHeightMin = 20f;
            p.CloudHeightMax = 32f;
            return p;
        }

        private static SkyPreset SoftMorning()
        {
            SkyPreset p = new SkyPreset();
            p.Name = "Soft morning";
            p.SkyTint = new Color(0.50f, 0.52f, 0.56f);
            p.AtmosphereThickness = 1.0f;
            p.Exposure = 1.15f;
            p.SunSize = 0.04f;
            p.SunDisk = true;
            p.GroundColor = new Color(0.80f, 0.84f, 0.90f);
            p.FogColor = new Color(0.86f, 0.88f, 0.95f);
            p.FogDensity = 0.012f; // a little misty
            p.SunEuler = new Vector3(30f, 40f, 0f);
            p.SunColor = new Color(1f, 0.92f, 0.82f);
            p.SunIntensity = 1.2f;
            p.SunShadowStrength = 0.60f;
            p.FillColor = new Color(0.70f, 0.78f, 0.98f);
            p.FillIntensity = 0.40f;
            p.AmbientSky = new Color(0.66f, 0.74f, 0.92f);
            p.AmbientEquator = new Color(0.72f, 0.76f, 0.72f);
            p.AmbientGround = new Color(0.34f, 0.38f, 0.30f);
            p.CloudCount = 4;
            p.CloudColor = new Color(1f, 0.93f, 0.93f);
            p.CloudHeightMin = 22f;
            p.CloudHeightMax = 34f;
            return p;
        }

        private static SkyPreset BrightOvercast()
        {
            SkyPreset p = new SkyPreset();
            p.Name = "Bright overcast";
            p.SkyTint = new Color(0.58f, 0.60f, 0.64f);
            p.AtmosphereThickness = 0.7f;
            p.Exposure = 1.05f;
            p.SunSize = 0f;
            p.SunDisk = false; // no sun disk behind the clouds
            p.GroundColor = new Color(0.78f, 0.82f, 0.86f);
            p.FogColor = new Color(0.80f, 0.84f, 0.88f);
            p.FogDensity = 0.010f;
            p.SunEuler = new Vector3(60f, -30f, 0f);
            p.SunColor = new Color(0.96f, 0.97f, 1f);
            p.SunIntensity = 0.9f;
            p.SunShadowStrength = 0.35f; // soft shadows
            p.FillColor = new Color(0.75f, 0.80f, 0.90f);
            p.FillIntensity = 0.45f;
            p.AmbientSky = new Color(0.70f, 0.76f, 0.86f);
            p.AmbientEquator = new Color(0.72f, 0.77f, 0.72f);
            p.AmbientGround = new Color(0.36f, 0.40f, 0.32f);
            p.CloudCount = 10;
            p.CloudColor = new Color(0.84f, 0.87f, 0.92f);
            p.CloudHeightMin = 16f;
            p.CloudHeightMax = 26f;
            return p;
        }
    }
}
