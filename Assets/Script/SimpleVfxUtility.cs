using UnityEngine;

namespace ScooterGame
{
    /// <summary>
    /// Builds lightweight particle effects at runtime for placeholder feedback.
    /// </summary>
    public static class SimpleVfxUtility
    {
        private static ParticleSystem _crashSparkTemplate;

        public static void PlayCrashSpark(Vector3 position)
        {
            EnsureCrashSparkTemplate();
            if (_crashSparkTemplate == null)
            {
                return;
            }

            ParticleSystem instance = Object.Instantiate(_crashSparkTemplate, position, Quaternion.identity);
            instance.gameObject.hideFlags = HideFlags.HideAndDontSave;
            // Oynatmadan önce ayarları yapılmış olmalı; main.duration vb. runtime'da değiştirilmiyor.
            instance.Play();
            var main = instance.main;
            float maxLifetime = 0f;
            if (main.startLifetime.mode == ParticleSystemCurveMode.TwoConstants)
            {
                maxLifetime = Mathf.Max(main.startLifetime.constantMin, main.startLifetime.constantMax);
            }
            else if (main.startLifetime.mode == ParticleSystemCurveMode.Constant)
            {
                maxLifetime = main.startLifetime.constant;
            }
            else
            {
                maxLifetime = 0.5f; // konservatif fallback
            }
            float lifetime = main.duration + maxLifetime + 0.5f;
            Object.Destroy(instance.gameObject, lifetime);
        }

        private static void EnsureCrashSparkTemplate()
        {
            if (_crashSparkTemplate != null)
            {
                return;
            }

            GameObject template = new GameObject("CrashSparkTemplate");
            template.hideFlags = HideFlags.HideAndDontSave;
            ParticleSystem ps = template.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            // duration ve lifetime ilk yaratımda ayarlanıyor; runtime'da değiştirmeye çalışmayacağız.
            main.duration = 0.4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 48;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 18, 24) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 25f;
            shape.radius = 0.05f;

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.9f, 0.4f), 0f),
                    new GradientColorKey(new Color(1f, 0.4f, 0.05f), 0.4f),
                    new GradientColorKey(new Color(0.15f, 0.15f, 0.15f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.9f, 0f),
                    new GradientAlphaKey(0.5f, 0.5f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystemRenderer psRenderer = ps.GetComponent<ParticleSystemRenderer>();
            psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            psRenderer.trailMaterial = null;

            _crashSparkTemplate = ps;
        }
    }
}
