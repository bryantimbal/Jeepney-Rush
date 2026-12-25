using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// All particle effects built in code (no prefab dependencies): coin sparkle, crash
    /// sparks + smoke, landing dust, boarding confetti, diesel exhaust and speed lines.
    /// Each effect is one pooled ParticleSystem using Emit() bursts.
    /// </summary>
    public sealed class EffectsManager : MonoBehaviour
    {
        private ParticleSystem _sparks, _smoke, _sparkle, _confetti, _dust, _exhaust, _diesel, _speedLines, _splash, _ash;
        private float _exhaustTimer;
        /// <summary>Exhaust amount for the current jeepney (1 = old diesel, 0.3 = modern, 0 = electric).</summary>
        public float SmokeFactor = 1f;

        public void Build()
        {
            _sparks = Make("Sparks", 200, 0.5f, 0.12f, new Color(1f, 0.82f, 0.3f), 18f);
            _smoke = Make("Smoke", 100, 1.0f, 0.6f, new Color(0.45f, 0.45f, 0.45f, 0.8f), -1.5f, true);
            _sparkle = Make("CoinSparkle", 150, 0.35f, 0.12f, new Color(1f, 0.95f, 0.6f), 4f);
            _confetti = Make("Confetti", 300, 1.2f, 0.14f, Color.white, 9f);
            _dust = Make("Dust", 100, 0.6f, 0.45f, new Color(0.8f, 0.72f, 0.6f, 0.7f), -0.5f, true);
            _exhaust = Make("Exhaust", 120, 0.7f, 0.22f, new Color(0.6f, 0.6f, 0.6f, 0.6f), -1.5f, true);
            // thick black diesel smoke ("usok") when stepping on the gas
            _diesel = Make("DieselSmoke", 260, 1.3f, 0.55f, new Color(0.13f, 0.12f, 0.12f, 0.85f), -1.2f, true);
            _splash = Make("Splash", 260, 0.7f, 0.18f, new Color(0.75f, 0.88f, 0.95f, 0.85f), 14f);
            _ash = Make("AshPoof", 160, 1.4f, 0.9f, new Color(0.55f, 0.53f, 0.5f, 0.85f), -0.6f, true); // Mayon ash drift
            _speedLines = Make("SpeedLines", 80, 0.4f, 0.06f, new Color(1, 1, 1, 0.5f), 0f);
            var r = _speedLines.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 6f;
        }

        private ParticleSystem Make(string name, int max, float life, float size, Color color, float gravity, bool grow = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; // keeps simulating Emit() bursts; emission itself is disabled
            main.playOnAwake = false;
            main.maxParticles = max;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f);
            main.startColor = color;
            main.gravityModifier = gravity / 9.81f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.enabled = false;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.3f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, grow ? AnimationCurve.Linear(0, 0.6f, 1, 2.2f) : AnimationCurve.Linear(0, 1, 1, 0));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = MaterialLibrary.Particle();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        private static void Burst(ParticleSystem ps, Vector3 pos, int count, Vector3 velocity, float spread, Color? color = null)
        {
            if (ps == null) return;
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = true };
            for (int i = 0; i < count; i++)
            {
                ep.position = pos;
                ep.velocity = velocity + Random.insideUnitSphere * spread;
                if (color.HasValue) ep.startColor = color.Value;
                ps.Emit(ep, 1);
            }
        }

        private static readonly Color[] Flag = { new Color(0.81f, 0.07f, 0.15f), new Color(0.99f, 0.82f, 0.09f), new Color(0f, 0.22f, 0.66f), Color.white, new Color(0.02f, 0.84f, 0.63f) };

        public void Crash(Vector3 pos)
        {
            Burst(_sparks, pos, 26, new Vector3(0, 4, -3), 7f);
            Burst(_smoke, pos, 10, new Vector3(0, 1.5f, -4), 1.5f);
        }

        public void CoinSparkle(Vector3 pos)
        {
            Burst(_sparkle, pos, 10, Vector3.up * 2.5f, 4f, new Color(1f, 0.82f, 0.2f));
            Burst(_sparkle, pos, 5, Vector3.up * 4f, 2f, Color.white);
        }

        public void Confetti(Vector3 pos, int n = 30)
        {
            for (int i = 0; i < n; i++) Burst(_confetti, pos, 1, new Vector3(0, 5, -2), 5f, Flag[i % Flag.Length]);
        }

        /// <summary>Turbo flames from the tail pipe.</summary>
        public void Turbo(Vector3 playerPos) =>
            Burst(_sparks, playerPos + new Vector3(0.55f, 0.5f, -3.2f), 2, new Vector3(0, 1f, -12f), 1.5f, new Color(1f, 0.55f, 0.1f));

        /// <summary>COIN RUSH celebration: a golden fountain of sparkles.</summary>
        public void CoinRush(Vector3 pos)
        {
            for (int i = 0; i < 40; i++)
            {
                float a = i / 40f * Mathf.PI * 2f;
                Burst(_sparkle, pos, 1, new Vector3(Mathf.Cos(a) * 6f, 7f, Mathf.Sin(a) * 6f), 1.5f, new Color(1f, 0.85f, 0.2f));
            }
            Confetti(pos, 20);
        }

        private static readonly Vector3 Pipe = new Vector3(0.55f, 0.42f, -3.35f);

        /// <summary>The first press of the accelerator: a fat black cough of diesel smoke.</summary>
        public void GasPuff(Vector3 playerPos, float worldSpeed)
        {
            if (SmokeFactor <= 0f) return; // electric: no tail pipe, no smoke
            if (SmokeFactor < 1f)
            {
                // modern engine: a small, light grey breath instead of the black diesel cough
                Burst(_exhaust, playerPos + Pipe, Mathf.Max(1, Mathf.RoundToInt(10 * SmokeFactor)), new Vector3(0.3f, 0.8f, -worldSpeed * 0.4f - 2f), 0.6f);
                return;
            }
            Burst(_diesel, playerPos + Pipe, 14, new Vector3(0.6f, 1.4f, -worldSpeed * 0.35f - 3f), 1.4f);
        }

        /// <summary>Swung wide on a hairpin: sparks off the side that scraped (+1 = right).</summary>
        public void Scrape(Vector3 playerPos, int side)
        {
            Burst(_sparks, playerPos + new Vector3(side * 1.1f, 0.5f, -1f), 22, new Vector3(side * 2f, 2.5f, -8f), 3f, new Color(1f, 0.65f, 0.15f));
        }

        /// <summary>Climbing a steep hill: puffs from the tail pipe (diesel black, modern light grey, electric none).</summary>
        public void ClimbPuff(Vector3 playerPos, float worldSpeed, float strain)
        {
            if (SmokeFactor <= 0f) return;
            var ps = SmokeFactor < 1f ? _exhaust : _diesel;
            int n = Mathf.Max(1, Mathf.RoundToInt((2f + 5f * strain) * Mathf.Min(1f, SmokeFactor * 1.5f)));
            Burst(ps, playerPos + Pipe, n, new Vector3(0.4f, 1.1f, -worldSpeed * 0.35f - 2.5f), 0.9f);
        }

        /// <summary>Water thrown up by the wheels when driving through a flood.</summary>
        public void Splash(Vector3 pos, float worldSpeed, bool big)
        {
            foreach (float side in new[] { -1.1f, 1.1f })
                Burst(_splash, pos + new Vector3(side, 0.2f, 0.5f), big ? 22 : 12, new Vector3(side * 3.5f, 5f, -worldSpeed * 0.3f), 2.2f);
        }

        /// <summary>Brown mud thrown up by the tyres ("putik").</summary>
        public void MudSplash(Vector3 pos, float worldSpeed)
        {
            foreach (float side in new[] { -1.1f, 1.1f })
                Burst(_splash, pos + new Vector3(side, 0.2f, 0.3f), 16, new Vector3(side * 3f, 4f, -worldSpeed * 0.3f), 2f, new Color(0.36f, 0.25f, 0.15f, 0.95f));
        }

        /// <summary>Small spray behind the tyres on a wet road.</summary>
        public void Spray(Vector3 pos, float worldSpeed)
        {
            foreach (float side in new[] { -0.95f, 0.95f })
                Burst(_splash, pos + new Vector3(side, 0.15f, -2.2f), 1, new Vector3(side * 0.6f, 1.6f, -worldSpeed * 0.35f), 0.6f, new Color(0.85f, 0.9f, 0.95f, 0.45f));
        }

        public void Dust(Vector3 pos) => Burst(_dust, pos, 10, new Vector3(0, 0.5f, -4), 2f);

        /// <summary>Driving into an ash drift: a big grey cloud over the bonnet, two tones.</summary>
        public void AshPoof(Vector3 pos)
        {
            Burst(_ash, pos, 26, new Vector3(0, 2.2f, -3f), 3.2f, new Color(0.58f, 0.56f, 0.53f, 0.9f));
            Burst(_ash, pos + Vector3.up * 0.6f, 14, new Vector3(0, 1.4f, -1.5f), 2.4f, new Color(0.36f, 0.35f, 0.34f, 0.85f));
        }

        /// <summary>Called every frame: diesel puffs from the tail pipe and speed lines at high speed.</summary>
        public void Tick(float dt, Vector3 playerPos, float worldSpeed, float speed01, bool gas = false, float wetness = 0f)
        {
            _exhaustTimer -= dt;
            if (_exhaustTimer <= 0 && SmokeFactor <= 0f) _exhaustTimer = 1f; // electric: no exhaust at all
            else if (_exhaustTimer <= 0 && Random.value > SmokeFactor) _exhaustTimer = gas ? 0.035f : 0.12f; // modern engine: most puffs skipped
            else if (_exhaustTimer <= 0)
            {
                if (gas && SmokeFactor >= 1f)
                {
                    // accelerating: dense, dark, rolling diesel smoke
                    _exhaustTimer = 0.035f;
                    Burst(_diesel, playerPos + Pipe, 2, new Vector3(0.5f, 1.1f, -worldSpeed * 0.45f - 2.5f), 0.8f);
                }
                else
                {
                    _exhaustTimer = 0.12f;
                    Burst(_exhaust, playerPos + Pipe, 1, new Vector3(0, 0.6f, -worldSpeed * 0.5f - 2f), 0.4f);
                }
            }
            if (wetness > 0.2f && Random.value < wetness * dt * 30f) Spray(playerPos, worldSpeed);
            if (speed01 > 0.7f && Random.value < (speed01 - 0.65f) * dt * 18f)
            {
                float side = Random.value < 0.5f ? -1 : 1;
                var pos = new Vector3(side * Random.Range(3.5f, 7f), Random.Range(0.5f, 5f), Random.Range(15f, 35f));
                Burst(_speedLines, pos, 1, new Vector3(0, 0, -worldSpeed * 2.5f), 0f);
            }
        }

        /// <summary>Pasada Fever: a steady rush of speed lines down both sides of the road.</summary>
        public void FeverLines(Vector3 playerPos, float worldSpeed, float dt)
        {
            if (Random.value > dt * 24f) return;
            float side = Random.value < 0.5f ? -1 : 1;
            var pos = new Vector3(side * Random.Range(2.8f, 6.5f), Random.Range(0.4f, 4.5f), Random.Range(12f, 30f));
            Burst(_speedLines, pos, 1, new Vector3(0, 0, -worldSpeed * 2.5f - 10f), 0f);
        }

        public void Clear()
        {
            foreach (var ps in new[] { _sparks, _smoke, _sparkle, _confetti, _dust, _exhaust, _diesel, _speedLines, _splash, _ash })
                if (ps != null) ps.Clear();
        }
    }
}
