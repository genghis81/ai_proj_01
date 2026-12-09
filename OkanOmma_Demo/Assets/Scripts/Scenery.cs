using UnityEngine;

namespace Okan
{
    // 보드 주변 배경: 바다 + 부산(왼쪽) · 오사카(오른쪽) 원경, 배·갈매기·구름·꽃잎 등 움직이는 요소
    // 건물·배·갈매기·구름 모델은 Tools/blender/make_scenery.py 로 Blender에서 만든 것(Resources/Scenery)
    public class Scenery : MonoBehaviour
    {
        Material _lit;
        Material _sea;

        GameObject Box(Vector3 pos, Vector3 size, Color c, float gloss = 0.15f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            var m = new Material(_lit) { color = c };
            m.SetFloat("_Glossiness", gloss);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        GameObject Model(string name, Vector3 pos, float yRot, float scale, bool shadows = true)
        {
            var prefab = Resources.Load<GameObject>("Scenery/" + name);
            if (prefab == null) { Debug.LogWarning("Scenery missing " + name); return null; }
            var go = Instantiate(prefab, transform);
            go.name = name;
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yRot, 0);
            go.transform.localScale = Vector3.one * scale;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public void Build()
        {
            _lit = Resources.Load<Material>("Materials/Lit");
            float edge = BoardView.Half + 1.7f;

            // 바다
            var sea = Box(new Vector3(0, -0.9f, 6), new Vector3(140, 0.5f, 110), new Color(0.27f, 0.6f, 0.84f), 0.75f);
            _sea = sea.GetComponent<Renderer>().sharedMaterial;
            // 보드가 올라앉은 모래섬 + 나무 테두리
            Box(new Vector3(0, -0.55f, 0), new Vector3(edge * 2 + 2.6f, 0.5f, edge * 2 + 2.6f), new Color(0.97f, 0.88f, 0.68f));
            Box(new Vector3(0, -0.4f, 0), new Vector3(edge * 2 + 0.7f, 0.4f, edge * 2 + 0.7f), new Color(0.62f, 0.42f, 0.28f));

            // ---------------- 부산 (왼쪽)
            var busanGreen = new Color(0.5f, 0.74f, 0.48f);
            Box(new Vector3(-26f, -0.5f, 4), new Vector3(24, 0.6f, 60), busanGreen);
            Box(new Vector3(-14.6f, -0.62f, 4), new Vector3(1.6f, 0.4f, 60), new Color(0.98f, 0.9f, 0.7f)); // 해운대 모래사장
            Model("Bridge", new Vector3(-11.2f, -0.7f, 0.5f), 90, 0.48f);
            Model("Skyline", new Vector3(-16.5f, -0.3f, 7.5f), 75, 0.5f);
            Model("Skyline", new Vector3(-18.5f, -0.3f, -3f), 100, 0.45f);
            Model("Lighthouse", new Vector3(-12.5f, -0.75f, 11.5f), 0, 0.55f);
            Model("Mountain", new Vector3(-24f, -0.3f, 14f), 20, 0.75f);
            Model("Mountain", new Vector3(-27f, -0.3f, -2f), 160, 0.6f);
            for (int i = 0; i < 9; i++)
                Model("PineTree", new Vector3(-16.2f - (i % 3) * 1.1f, -0.25f, -10f + i * 2.6f), i * 40, 0.45f + (i % 2) * 0.1f);

            // ---------------- 오사카 (오른쪽)
            var osakaGround = new Color(0.86f, 0.8f, 0.72f);
            Box(new Vector3(26f, -0.5f, 4), new Vector3(24, 0.6f, 60), osakaGround);
            Box(new Vector3(14.6f, -0.45f, 4), new Vector3(1.2f, 0.7f, 60), new Color(0.6f, 0.58f, 0.55f)); // 석축 호안
            // 오사카성: 해자 + 녹지 위
            Box(new Vector3(17.6f, -0.22f, 2.5f), new Vector3(6.4f, 0.12f, 6.4f), new Color(0.3f, 0.55f, 0.75f), 0.8f);
            Box(new Vector3(17.6f, -0.18f, 2.5f), new Vector3(4.8f, 0.2f, 4.8f), new Color(0.55f, 0.75f, 0.5f));
            Model("OsakaCastle", new Vector3(17.6f, -0.1f, 2.5f), -30, 0.42f);
            Model("Tower", new Vector3(19.5f, -0.2f, 10f), 15, 0.5f);
            Model("Shops", new Vector3(16.6f, -0.2f, -7f), -90, 0.45f);
            Model("Shops", new Vector3(23.5f, -0.2f, 13f), 180, 0.5f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                Model("CherryTree", new Vector3(17.6f + Mathf.Cos(a) * 3.9f, -0.2f, 2.5f + Mathf.Sin(a) * 3.9f), i * 45, 0.34f);
            }
            for (int i = 0; i < 4; i++)
                Model("CherryTree", new Vector3(15.6f, -0.2f, -10f + i * 2.4f), i * 80, 0.38f);

            // ---------------- 움직이는 요소
            // 배: 부산↔오사카 항로 (위쪽 바다), 양쪽 해안
            AddBoat(new Vector3(-30, -0.55f, 11.2f), new Vector3(30, -0.55f, 11.2f), 1.9f, 0.32f, 0f);
            AddBoat(new Vector3(30, -0.55f, 13.6f), new Vector3(-30, -0.55f, 13.6f), 1.5f, 0.28f, 0.45f);
            AddBoat(new Vector3(-12.8f, -0.55f, -18f), new Vector3(-12.8f, -0.55f, 22f), 1.2f, 0.26f, 0.2f);
            AddBoat(new Vector3(12.6f, -0.55f, 22f), new Vector3(12.6f, -0.55f, -18f), 1.1f, 0.24f, 0.7f);

            // 갈매기
            for (int i = 0; i < 6; i++)
            {
                var g = Model("Seagull", Vector3.zero, 0, 0.55f, false);
                if (g == null) break;
                var o = g.AddComponent<Orbiter>();
                o.center = new Vector3(i % 2 == 0 ? -10f : 10f, 0, Random.Range(-3f, 8f));
                o.radius = Random.Range(2.5f, 5f);
                o.height = Random.Range(4.5f, 7.5f);
                o.speed = Random.Range(0.35f, 0.6f) * (i % 3 == 0 ? -1 : 1);
                o.phase = i * 1.3f;
            }

            // 구름 (좌우 하늘가를 천천히 흐름)
            for (int i = 0; i < 5; i++)
            {
                var c = Model("Cloud", new Vector3(i % 2 == 0 ? Random.Range(-15f, -11f) : Random.Range(11f, 15f), Random.Range(5.5f, 7.5f), -14f + i * 8f), Random.Range(0, 360), Random.Range(0.6f, 0.9f), false);
                if (c == null) break;
                var d = c.AddComponent<Drifter>();
                d.velocity = new Vector3(0, 0, Random.Range(0.25f, 0.45f));
                d.wrapMin = -18; d.wrapMax = 30;
            }

            // 바다 물결·반짝임 (NAS 이펙트 텍스처)
            Ambient();
        }

        void AddBoat(Vector3 a, Vector3 b, float scale, float speed, float offset)
        {
            var boat = Model("Boat", a, 0, scale * 0.45f);
            if (boat == null) return;
            var s = boat.AddComponent<Sailer>();
            s.a = a; s.b = b; s.speed = speed / (b - a).magnitude * 8f; s.t = offset;
            // 뱃머리 물보라
            var wake = Fx.Make("FxFoam", a, true, boat.transform);
            wake.transform.localPosition = new Vector3(-2.2f, 0.5f, 0);
            var m = wake.main;
            m.startLifetime = 1.8f; m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
            m.startColor = new Color(1, 1, 1, 0.55f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            wake.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            var em = wake.emission; em.rateOverTime = 5;
            var col = wake.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.8f, 0.2f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var sz = wake.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2f));
            wake.Play();
        }

        void Ambient()
        {
            // 바다 거품 패치
            var foam = Fx.Make("FxFoam", new Vector3(0, -0.6f, 6), true, transform);
            var m = foam.main;
            m.startLifetime = 7f; m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(2.5f, 5f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            m.startColor = new Color(1, 1, 1, 0.35f);
            m.maxParticles = 120;
            foam.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            var sh = foam.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(46, 0.1f, 36);
            var em = foam.emission; em.rateOverTime = 12;
            var vel = foam.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.25f, 0.45f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            Fade(foam, 0.5f);
            foam.Simulate(7f, true, true);
            foam.Play();

            // 물 위 반짝임
            var glit = Fx.Make("FxGlow", new Vector3(0, -0.55f, 6), true, transform);
            m = glit.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f); m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
            m.startColor = new Color(1f, 1f, 0.9f, 1f);
            var sh2 = glit.shape; sh2.enabled = true; sh2.shapeType = ParticleSystemShapeType.Box; sh2.scale = new Vector3(46, 0.1f, 36);
            var t = glit.textureSheetAnimation; t.enabled = true; t.numTilesX = 2; t.numTilesY = 2;
            t.frameOverTime = new ParticleSystem.MinMaxCurve(0f); t.startFrame = new ParticleSystem.MinMaxCurve(0.75f);
            var em2 = glit.emission; em2.rateOverTime = 40;
            Fade(glit, 1f);
            glit.Play();

            // 흩날리는 꽃잎 (화면 전체)
            var pet = Fx.Make("FxPetal", new Vector3(-4, 11, 4), true, transform);
            m = pet.main;
            m.startLifetime = 12f; m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.72f, 0.82f, 0.95f), new Color(1f, 0.95f, 0.97f, 0.95f));
            m.gravityModifier = 0.03f;
            var sh3 = pet.shape; sh3.enabled = true; sh3.shapeType = ParticleSystemShapeType.Box; sh3.scale = new Vector3(40, 1, 26);
            var em3 = pet.emission; em3.rateOverTime = 5;
            var vel3 = pet.velocityOverLifetime; vel3.enabled = true; vel3.space = ParticleSystemSimulationSpace.World;
            vel3.x = new ParticleSystem.MinMaxCurve(0.6f, 1.2f); vel3.y = new ParticleSystem.MinMaxCurve(-0.5f, -0.9f); vel3.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            var rot = pet.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
            var noise = pet.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.3f;
            var tt = pet.textureSheetAnimation; tt.enabled = true; tt.numTilesX = 2; tt.numTilesY = 2;
            tt.frameOverTime = new ParticleSystem.MinMaxCurve(0f); tt.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.7f);
            Fade(pet, 0.95f);
            pet.Simulate(12f, true, true);
            pet.Play();
        }

        static void Fade(ParticleSystem ps, float peak)
        {
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(peak, 0.25f), new GradientAlphaKey(peak, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = g;
        }

        void Update()
        {
            if (_sea != null)
                _sea.color = Color.Lerp(new Color(0.26f, 0.58f, 0.83f), new Color(0.32f, 0.66f, 0.88f), (Mathf.Sin(Time.time * 0.5f) + 1) * 0.5f);
        }
    }

    // 원을 그리며 나는 갈매기 + 날갯짓
    public class Orbiter : MonoBehaviour
    {
        public Vector3 center; public float radius = 4, height = 6, speed = 0.5f, phase;
        Transform _wl, _wr;
        void Start()
        {
            foreach (var t in GetComponentsInChildren<Transform>())
            {
                if (t.name.StartsWith("WingL")) _wl = t;
                if (t.name.StartsWith("WingR")) _wr = t;
            }
        }
        void Update()
        {
            float a = Time.time * speed + phase;
            var p = center + new Vector3(Mathf.Cos(a) * radius, height + Mathf.Sin(a * 2.3f) * 0.5f, Mathf.Sin(a) * radius);
            var tangent = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * Mathf.Sign(speed);
            transform.position = p;
            // 모델 앞쪽은 +X
            transform.rotation = Quaternion.LookRotation(tangent) * Quaternion.Euler(0, -90, Mathf.Sign(speed) * -18f);
            float flap = Mathf.Sin(Time.time * 9f + phase) * 35f;
            if (_wl != null) _wl.localRotation = Quaternion.Euler(flap, 0, 0);
            if (_wr != null) _wr.localRotation = Quaternion.Euler(-flap, 0, 0);
        }
    }

    // A→B 반복 항해 + 파도에 흔들림
    public class Sailer : MonoBehaviour
    {
        public Vector3 a, b; public float speed = 0.05f, t;
        void Update()
        {
            t += Time.deltaTime * speed;
            if (t > 1) t -= 1;
            var p = Vector3.Lerp(a, b, t);
            p.y += Mathf.Sin(Time.time * 1.6f + a.x) * 0.06f;
            transform.position = p;
            var dir = (b - a).normalized;
            // 모델 앞쪽은 +X
            transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(Mathf.Sin(Time.time * 1.3f) * 3f, -90, Mathf.Sin(Time.time * 1.1f + 1) * 4f);
        }
    }

    // 일정 방향으로 흐르다가 범위를 벗어나면 되돌아옴
    public class Drifter : MonoBehaviour
    {
        public Vector3 velocity; public float wrapMin = -20, wrapMax = 20;
        void Update()
        {
            var p = transform.position + velocity * Time.deltaTime;
            if (p.z > wrapMax) p.z = wrapMin;
            transform.position = p;
        }
    }
}
