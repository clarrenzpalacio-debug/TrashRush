using UnityEngine;

namespace TrashRush.UI
{
    /// <summary>
    /// Small particle effects created in code (no prefabs or scene setup needed).
    /// </summary>
    public static class GameFX
    {
        private static Material particleMaterial;
        private static Material dustMaterial;

        /// <summary>A quick burst of soft dots that fly out, fall and fade.</summary>
        public static void Burst(Vector3 position, Color color, int count, float speed, float size, float lifetime, float gravity)
        {
            Material mat = GetMaterial();
            if (mat == null) return;

            GameObject go = new GameObject("FX_Burst");
            go.transform.position = position;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // must be stopped before changing duration

            ParticleSystem.MainModule main = ps.main;
            main.duration = 1f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = lifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            main.maxParticles = 64;
            main.stopAction = ParticleSystemStopAction.Destroy;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)count) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;

            ParticleSystem.SizeOverLifetimeModule sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            ParticleSystemRenderer rend = go.GetComponent<ParticleSystemRenderer>();
            rend.material = mat;
            rend.renderMode = ParticleSystemRenderMode.Billboard;

            ps.Play();
        }

        /// <summary>
        /// A soft dust-puff emitter that stays idle until you call Emit() on it (used for sprinting).
        /// Particles live in world space, so the puffs stay behind where the character ran.
        /// </summary>
        public static ParticleSystem CreateDustSystem()
        {
            Material mat = GetDustMaterial();
            if (mat == null) return null;

            GameObject go = new GameObject("FX_SprintDust");

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 0.6f;
            main.startSpeed = 0f;
            main.startSize = 0.5f;
            main.startColor = new Color(0.93f, 0.90f, 0.80f, 0.85f);
            main.gravityModifier = -0.05f; // drifts up a tiny bit
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 160;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f; // only emitted by script

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.5f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;

            ParticleSystem.SizeOverLifetimeModule sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.7f)); // puffs grow as they fade

            ParticleSystemRenderer rend = go.GetComponent<ParticleSystemRenderer>();
            rend.material = mat;
            rend.renderMode = ParticleSystemRenderMode.Billboard;

            ps.Play();
            return ps;
        }

        /// <summary>A continuous water spray that shoots up and falls back down (for the fountain).</summary>
        public static GameObject Spray(Vector3 position)
        {
            Material mat = GetMaterial();
            if (mat == null) return null;

            GameObject go = new GameObject("FX_FountainSpray");
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // the cone shoots along its local forward, so this points it up

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.duration = 5f;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.4f, 5.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.20f);
            main.startColor = new Color(0.72f, 0.88f, 1f, 0.9f);
            main.gravityModifier = 1.0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 260;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 85f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = 0.06f;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;

            ParticleSystemRenderer rend = go.GetComponent<ParticleSystemRenderer>();
            rend.material = mat;
            rend.renderMode = ParticleSystemRenderMode.Billboard;

            ps.Play();
            return go;
        }

        private static Material GetDustMaterial()
        {
            if (dustMaterial != null) return dustMaterial;

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            if (shader == null) return null;

            dustMaterial = new Material(shader);
            dustMaterial.mainTexture = UITheme.PuffSprite().texture;
            return dustMaterial;
        }

        private static Material GetMaterial()
        {
            if (particleMaterial != null) return particleMaterial;

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            if (shader == null) return null;

            particleMaterial = new Material(shader);
            particleMaterial.mainTexture = UITheme.SoftCircleSprite().texture;
            return particleMaterial;
        }
    }
}
