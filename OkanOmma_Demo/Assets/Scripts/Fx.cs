using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Okan
{
    // 게임 연출: NAS 이펙트 텍스처로 만든 파티클 버스트, 동전 비행, 불꽃놀이
    public class Fx : MonoBehaviour
    {
        public static Fx I;
        static readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
        Material _coinMat;

        public static Material Mat(string name)
        {
            if (!_mats.TryGetValue(name, out var m) || m == null)
            {
                m = Resources.Load<Material>("Materials/" + name);
                _mats[name] = m;
            }
            return m;
        }

        void Awake() { I = this; }

        // ---------------------------------------------------------------- 파티클 생성기
        public static ParticleSystem Make(string mat, Vector3 pos, bool loop, Transform parent = null)
        {
            var go = new GameObject("FX_" + mat);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = loop;
            main.duration = loop ? 5f : 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            if (!loop) main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission;
            em.rateOverTime = 0;
            var shape = ps.shape;
            shape.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Mat(mat);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static void Burst(ParticleSystem ps, int count)
        {
            var em = ps.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            ps.Play();
        }

        static void Sheet(ParticleSystem ps, int x, int y, bool animate, float fixedFrame = -1)
        {
            var t = ps.textureSheetAnimation;
            t.enabled = true;
            t.numTilesX = x;
            t.numTilesY = y;
            if (!animate)
            {
                t.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
                t.startFrame = fixedFrame >= 0 ? new ParticleSystem.MinMaxCurve(fixedFrame / (x * y)) : new ParticleSystem.MinMaxCurve(0f, (x * y - 1f) / (x * y));
            }
        }

        static void FadeOut(ParticleSystem ps, Color c)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0), new GradientColorKey(c, 1) },
                      new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = g;
        }

        // ---------------------------------------------------------------- 이벤트 연출
        // 명소 구매·키우기: 바닥 링 + 반짝이 + 펑
        public static void Build(Vector3 pos, Color c)
        {
            if (I == null) return;
            var ring = Make("FxRing", pos + Vector3.up * 0.25f, false);
            var m = ring.main;
            m.startLifetime = 0.7f; m.startSpeed = 0; m.startSize = 0.5f; m.startColor = Color.Lerp(c, Color.white, 0.4f);
            ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            var sz = ring.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.4f, 1, 6f));
            FadeOut(ring, Color.Lerp(c, Color.white, 0.4f));
            Burst(ring, 1);

            var sp = Make("FxGlow", pos + Vector3.up * 0.4f, false);
            m = sp.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            m.gravityModifier = 0.9f;
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.4f), Color.Lerp(c, Color.white, 0.3f));
            var sh = sp.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35; sh.radius = 0.3f;
            sh.rotation = new Vector3(-90, 0, 0);
            Sheet(sp, 2, 2, false, 3);
            FadeOut(sp, Color.white);
            Burst(sp, 28);

            Poof(pos + Vector3.up * 0.3f, 1.4f, new Color(1, 1, 1, 0.9f));
        }

        // 만화풍 펑 (NAS b_explode001 3x3 시트)
        public static void Poof(Vector3 pos, float size, Color c)
        {
            if (I == null) return;
            var ps = Make("FxPoof", pos, false);
            var m = ps.main;
            m.startLifetime = 0.45f; m.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f); m.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2); m.startColor = c;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = size * 0.3f;
            Sheet(ps, 3, 3, true);
            Burst(ps, 4);
        }

        // 흙먼지 (말 착지)
        public static void Dust(Vector3 pos)
        {
            if (I == null) return;
            var ps = Make("FxSmoke", pos + Vector3.up * 0.1f, false);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.8f); m.startColor = new Color(0.95f, 0.9f, 0.82f, 0.75f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.4f; sh.rotation = new Vector3(90, 0, 0);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.6f));
            FadeOut(ps, new Color(0.95f, 0.9f, 0.82f));
            Burst(ps, 8);
        }

        // 물보라 (페리·바다)
        public static void Splash(Vector3 pos)
        {
            if (I == null) return;
            var ps = Make("FxSplash", pos, false);
            var m = ps.main;
            m.startLifetime = 0.7f; m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            m.startColor = new Color(0.85f, 0.95f, 1f, 0.95f);
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.6f; sh.rotation = new Vector3(90, 0, 0);
            Sheet(ps, 4, 4, true);
            Burst(ps, 5);
        }

        // 꽃가루·색종이 (동네잔치)
        public static void Confetti(Vector3 pos, float power = 1f)
        {
            if (I == null) return;
            var ps = Make("FxPetal", pos, false);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(4f * power, 8f * power);
            m.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.38f);
            m.gravityModifier = 0.55f;
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.45f, 0.6f), 0), new GradientColorKey(new Color(1f, 0.85f, 0.3f), 0.33f),
                                 new GradientColorKey(new Color(0.4f, 0.8f, 1f), 0.66f), new GradientColorKey(new Color(0.5f, 0.95f, 0.5f), 1f) },
                         new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            m.startColor = new ParticleSystem.MinMaxGradient(grad) { mode = ParticleSystemGradientMode.RandomColor };
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 30; sh.radius = 0.3f; sh.rotation = new Vector3(-90, 0, 0);
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 1.2f; noise.frequency = 0.6f;
            Sheet(ps, 2, 2, false);
            Burst(ps, (int)(60 * power));
        }

        // 하트 (중재 편지·아이 방문)
        public static void Hearts(Vector3 pos)
        {
            if (I == null) return;
            var ps = Make("FxHeart", pos + Vector3.up * 0.6f, false);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f); m.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.75f); m.startColor = new Color(1f, 0.5f, 0.7f, 1f);
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 25; sh.radius = 0.4f; sh.rotation = new Vector3(-90, 0, 0);
            FadeOut(ps, new Color(1f, 0.5f, 0.7f));
            Burst(ps, 10);
        }

        // 기 싸움 폭발: 큰 펑 + 충격파
        public static void Blast(Vector3 pos)
        {
            if (I == null) return;
            Poof(pos + Vector3.up * 0.8f, 4f, new Color(1f, 0.75f, 0.55f, 1f));
            var ring = Make("FxRing", pos + Vector3.up * 0.3f, false);
            var m = ring.main;
            m.startLifetime = 0.9f; m.startSpeed = 0; m.startSize = 1f; m.startColor = new Color(1f, 0.5f, 0.3f);
            ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            var sz = ring.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 1f, 1, 18f));
            FadeOut(ring, new Color(1f, 0.5f, 0.3f));
            Burst(ring, 1);
            var sp = Make("FxSparkle", pos + Vector3.up, false);
            m = sp.main;
            m.startLifetime = 0.9f; m.startSpeed = new ParticleSystem.MinMaxCurve(6f, 11f); m.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            m.startColor = new Color(1f, 0.6f, 0.3f);
            var sh = sp.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.5f;
            FadeOut(sp, new Color(1f, 0.6f, 0.3f));
            Burst(sp, 30);
        }

        // 불꽃놀이 (승리)
        public static void Fireworks(float seconds)
        {
            if (I != null) I.StartCoroutine(I.FireworksCo(seconds));
        }

        IEnumerator FireworksCo(float seconds)
        {
            float end = Time.unscaledTime + seconds;
            Color[] cols = { new Color(1f, 0.4f, 0.5f), new Color(1f, 0.85f, 0.3f), new Color(0.4f, 0.8f, 1f), new Color(0.6f, 1f, 0.5f), new Color(0.9f, 0.5f, 1f) };
            while (Time.unscaledTime < end)
            {
                var c = cols[Random.Range(0, cols.Length)];
                var pos = new Vector3(Random.Range(-7f, 7f), Random.Range(5f, 8f), Random.Range(-2f, 7f));
                var ps = Make("FxGlow", pos, false);
                var m = ps.main;
                m.useUnscaledTime = true;
                m.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.5f); m.startSpeed = new ParticleSystem.MinMaxCurve(4f, 6f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.45f); m.gravityModifier = 0.35f; m.startColor = c;
                var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.1f;
                var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 1.5f; lim.dampen = 0.08f;
                Sheet(ps, 2, 2, false, 3);
                FadeOut(ps, c);
                Burst(ps, 60);
                yield return new WaitForSecondsRealtime(Random.Range(0.25f, 0.6f));
            }
        }

        // 동전 비행 (기념품값 지불)
        public static void Coins(Vector3 from, Vector3 to, int amount)
        {
            if (I == null) return;
            int n = Mathf.Clamp(amount / 40, 3, 12);
            for (int i = 0; i < n; i++) I.StartCoroutine(I.CoinCo(from, to, i * 0.06f));
        }

        IEnumerator CoinCo(Vector3 from, Vector3 to, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (_coinMat == null)
            {
                _coinMat = new Material(Resources.Load<Material>("Materials/Lit")) { color = new Color(1f, 0.78f, 0.2f) };
                _coinMat.SetFloat("_Glossiness", 0.8f);
                _coinMat.SetFloat("_Metallic", 0.6f);
            }
            var coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(coin.GetComponent<Collider>());
            coin.GetComponent<Renderer>().sharedMaterial = _coinMat;
            coin.transform.localScale = new Vector3(0.38f, 0.04f, 0.38f);
            var a = from + Vector3.up * 1.6f + Random.insideUnitSphere * 0.3f;
            var b = to + Vector3.up * 1.4f + Random.insideUnitSphere * 0.3f;
            float t = 0, dur = 0.7f;
            var spin = Random.Range(500f, 900f);
            while (t < 1)
            {
                t += Time.deltaTime / dur;
                var p = Vector3.Lerp(a, b, t);
                p.y += Mathf.Sin(t * Mathf.PI) * 2.5f;
                coin.transform.position = p;
                coin.transform.rotation = Quaternion.Euler(t * spin, 0, 90);
                yield return null;
            }
            Destroy(coin);
        }
    }
}
