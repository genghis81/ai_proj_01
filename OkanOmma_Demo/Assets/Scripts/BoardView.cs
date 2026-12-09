using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Okan
{
    // 3D 보드, 말, 주사위, 건물 연출 담당
    public class BoardView : MonoBehaviour
    {
        public const float Half = 6.2f;
        public Camera Cam;
        public Action<int> OnTileClicked;

        Material _lit;
        readonly Transform[] _tiles = new Transform[GameData.BoardSize];
        readonly Renderer[] _tileTops = new Renderer[GameData.BoardSize];
        readonly Color[] _tileBase = new Color[GameData.BoardSize];
        readonly GameObject[] _buildings = new GameObject[GameData.BoardSize];
        readonly GameObject[] _festival = new GameObject[GameData.BoardSize];
        readonly HashSet<int> _highlight = new HashSet<int>();
        readonly GameObject[] _pieces = new GameObject[2];
        readonly int[] _pieceTile = new int[2];
        Transform _dice1, _dice2;
        Transform _water;
        Transform _mascot;
        Vector3 _camBasePos;
        Vector3 _camLook = Vector3.zero, _camLookTarget = Vector3.zero;

        public Vector3 TilePos(int i)
        {
            i = ((i % 20) + 20) % 20;
            Vector3 c0 = new Vector3(Half, 0, -Half), c1 = new Vector3(-Half, 0, -Half), c2 = new Vector3(-Half, 0, Half), c3 = new Vector3(Half, 0, Half);
            int side = i / 5; float t = (i % 5) / 5f;
            switch (side)
            {
                case 0: return Vector3.Lerp(c0, c1, t);
                case 1: return Vector3.Lerp(c1, c2, t);
                case 2: return Vector3.Lerp(c2, c3, t);
                default: return Vector3.Lerp(c3, c0, t);
            }
        }

        public Material Mat(Color c, float smooth = 0.2f)
        {
            var m = new Material(_lit) { color = c };
            m.SetFloat("_Glossiness", smooth);
            return m;
        }

        GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color c, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            if (!keepCollider) Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = Mat(c);
            return go;
        }

        public void Build()
        {
            _lit = Resources.Load<Material>("Materials/Lit");

            // 카메라·조명
            Cam = Camera.main;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(0.96f, 0.89f, 0.78f);
            Cam.fieldOfView = 38;
            _camBasePos = new Vector3(0, 19.5f, -17.5f);
            Cam.transform.position = _camBasePos;
            Cam.transform.LookAt(Vector3.zero);
            var light = FindAnyObjectByType<Light>();
            if (light == null) light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(52, -35, 0);
            light.intensity = 1.0f;
            light.color = new Color(1f, 0.96f, 0.9f);
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.55f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.48f, 0.5f);

            // 배경(바다·부산·오사카 원경)과 연출
            gameObject.AddComponent<Fx>();
            var scenery = new GameObject("Scenery").AddComponent<Scenery>();
            scenery.Build();
            // 보드 판
            Prim(PrimitiveType.Cube, transform, new Vector3(0, -0.15f, 0), new Vector3(Half * 2 + 3.4f, 0.3f, Half * 2 + 3.4f), new Color(0.98f, 0.95f, 0.86f));

            // 가운데 물길
            var water = Prim(PrimitiveType.Cube, transform, new Vector3(0, -0.02f, 0), new Vector3(Half * 2 - 3.0f, 0.1f, Half * 2 - 3.0f), new Color(0.35f, 0.68f, 0.9f));
            water.GetComponent<Renderer>().sharedMaterial.SetFloat("_Glossiness", 0.85f);
            _water = water.transform;
            // 두 도시 육지(대각선 양쪽)
            MakeIsland(new Vector3(-3.1f, 0.05f, -3.1f), GameData.BusanColor, "부산");
            MakeIsland(new Vector3(3.1f, 0.05f, 3.1f), GameData.OsakaColor, "오사카");

            for (int i = 0; i < GameData.BoardSize; i++) BuildTile(i);

            // 페리 모델 (NAS: vehicle_warship_001)
            var ferry = SpawnModel("Ferry", 1.6f);
            if (ferry != null)
            {
                ferry.transform.SetParent(transform, false);
                ferry.transform.position = new Vector3(-3.4f, 0.0f, 3.0f);
                ferry.transform.rotation = Quaternion.Euler(0, 135, 0);
                ferry.AddComponent<Bobber>().amp = 0.06f;
            }
            // 마스코트 (NAS: vehicle_goldporing_001)
            var mascot = SpawnModel("Mascot", 1.3f);
            if (mascot != null)
            {
                mascot.transform.SetParent(transform, false);
                mascot.transform.position = new Vector3(3.0f, 0.1f, -3.0f);
                mascot.transform.rotation = Quaternion.Euler(0, 200, 0);
                mascot.AddComponent<Bobber>().amp = 0.05f;
                _mascot = mascot.transform;
            }

            // 주사위
            _dice1 = MakeDie(new Vector3(-0.7f, 0.6f, 0f));
            _dice2 = MakeDie(new Vector3(0.7f, 0.6f, 0f));
        }

        void MakeIsland(Vector3 pos, Color c, string label)
        {
            var g = new GameObject("Island_" + label).transform;
            g.SetParent(transform, false);
            g.localPosition = pos;
            var land = Prim(PrimitiveType.Cylinder, g, Vector3.zero, new Vector3(3.2f, 0.08f, 3.2f), Color.Lerp(c, Color.white, 0.72f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad + (label == "부산" ? 0.3f : 0f);
                var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.05f;
                float h = UnityEngine.Random.Range(0.3f, 0.9f);
                Prim(PrimitiveType.Cube, g, p + Vector3.up * h / 2, new Vector3(0.35f, h, 0.35f), Color.Lerp(c, Color.white, 0.35f + i * 0.05f));
            }
            WorldLabel(g, label, new Vector3(0, 0.12f, 0), 0.9f, new Color(1, 1, 1, 0.95f), 110);
        }

        void BuildTile(int i)
        {
            var def = GameData.Tiles[i];
            bool corner = i % 5 == 0;
            var root = new GameObject("Tile" + i).transform;
            root.SetParent(transform, false);
            root.localPosition = TilePos(i);
            _tiles[i] = root;
            float s = corner ? 2.35f : 2.25f;
            Color c = def.city == City.Busan ? GameData.BusanColor : def.city == City.Osaka ? GameData.OsakaColor : GameData.SpecialColor;
            if (def.type == TileType.MomCard) c = new Color(0.98f, 0.62f, 0.75f);
            if (def.type == TileType.Cook) c = new Color(0.98f, 0.70f, 0.38f);
            var baseBox = Prim(PrimitiveType.Cube, root, new Vector3(0, 0.1f, 0), new Vector3(s, 0.2f, s), new Color(1f, 0.99f, 0.95f), true);
            baseBox.AddComponent<TileClick>().Init(this, i);
            var top = Prim(PrimitiveType.Cube, root, new Vector3(0, 0.205f, 0), new Vector3(s - 0.2f, 0.02f, s - 0.2f), Color.Lerp(c, Color.white, 0.45f));
            _tileTops[i] = top.GetComponent<Renderer>();
            _tileBase[i] = Color.Lerp(c, Color.white, 0.45f);
            // 색 띠 (안쪽)
            Vector3 inward = (-TilePos(i)).normalized;
            if (!corner)
            {
                Vector3 band = SideInward(i);
                var strip = Prim(PrimitiveType.Cube, root, band * (s / 2 - 0.25f) + Vector3.up * 0.22f,
                    Mathf.Abs(band.x) > 0.5f ? new Vector3(0.4f, 0.04f, s - 0.2f) : new Vector3(s - 0.2f, 0.04f, 0.4f), c);
            }

            string label = def.name;
            if (def.type == TileType.Landmark) label = $"{def.name}\n<size=34>{def.price}</size>";
            WorldLabel(root, label, new Vector3(0, 0.23f, 0f) - SideInward(i) * (corner ? 0 : 0.3f), 0.78f, UIKit.Ink, 46);

            // 특수 칸 장식
            switch (def.type)
            {
                case TileType.Start:
                    Prim(PrimitiveType.Cylinder, root, new Vector3(0.75f, 0.35f, 0.75f), new Vector3(0.12f, 0.3f, 0.12f), Color.white);
                    Prim(PrimitiveType.Cube, root, new Vector3(0.95f, 0.55f, 0.75f), new Vector3(0.4f, 0.25f, 0.03f), UIKit.Accent);
                    break;
                case TileType.Spa:
                    for (int k = 0; k < 3; k++) Prim(PrimitiveType.Sphere, root, new Vector3(-0.6f + k * 0.18f, 0.4f + k * 0.15f, 0.7f), Vector3.one * (0.18f + k * 0.05f), new Color(1, 1, 1, 0.8f));
                    break;
                case TileType.Cook:
                    if (i == 7)
                    {   // 어묵 꼬치
                        Prim(PrimitiveType.Cylinder, root, new Vector3(0.7f, 0.6f, 0.7f), new Vector3(0.04f, 0.45f, 0.04f), new Color(0.8f, 0.65f, 0.4f));
                        for (int k = 0; k < 3; k++) Prim(PrimitiveType.Cube, root, new Vector3(0.7f, 0.45f + k * 0.2f, 0.7f), new Vector3(0.25f, 0.13f, 0.06f), new Color(0.93f, 0.78f, 0.5f));
                    }
                    else
                    {   // 타코야키
                        for (int k = 0; k < 4; k++) Prim(PrimitiveType.Sphere, root, new Vector3(0.55f + (k % 2) * 0.28f, 0.36f, 0.55f + (k / 2) * 0.28f), Vector3.one * 0.26f, new Color(0.85f, 0.55f, 0.25f));
                    }
                    break;
                case TileType.MomCard:
                    var card = Prim(PrimitiveType.Cube, root, new Vector3(0.65f, 0.4f, 0.65f), new Vector3(0.45f, 0.04f, 0.6f), new Color(0.95f, 0.4f, 0.55f));
                    card.transform.localRotation = Quaternion.Euler(0, 20, 0);
                    card.AddComponent<Spinner>().speed = 40;
                    break;
                case TileType.Festival:
                    for (int k = 0; k < 4; k++) Prim(PrimitiveType.Sphere, root, new Vector3(-0.8f + k * 0.5f, 0.75f, 0.85f), new Vector3(0.22f, 0.3f, 0.22f), k % 2 == 0 ? new Color(1f, 0.4f, 0.3f) : new Color(1f, 0.9f, 0.4f));
                    break;
            }
        }

        Vector3 SideInward(int i)
        {
            int side = (i % 20) / 5;
            switch (side)
            {
                case 0: return Vector3.forward;
                case 1: return Vector3.right;
                case 2: return Vector3.back;
                default: return Vector3.left;
            }
        }

        public void WorldLabel(Transform parent, string text, Vector3 localPos, float worldWidth, Color color, int fontSize)
        {
            var cgo = new GameObject("Label", typeof(Canvas));
            cgo.transform.SetParent(parent, false);
            var c = cgo.GetComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)cgo.transform;
            rt.sizeDelta = new Vector2(400, 220);
            float scale = worldWidth * 4f / 400f;
            rt.localScale = Vector3.one * scale;
            rt.localPosition = localPos + Vector3.up * 0.01f;
            rt.rotation = Quaternion.Euler(90, 0, 0);
            var t = UIKit.Label(cgo.transform, text, fontSize, color);
            t.rectTransform.Stretch();
            t.lineSpacing = 0.9f;
        }

        Transform MakeDie(Vector3 pos)
        {
            var die = Prim(PrimitiveType.Cube, transform, pos, Vector3.one * 0.9f, Color.white).transform;
            die.GetComponent<Renderer>().sharedMaterial.SetFloat("_Glossiness", 0.5f);
            Color pip = new Color(0.15f, 0.15f, 0.2f);
            Color red = new Color(0.85f, 0.15f, 0.2f);
            // 면 배치: 위1 아래6 앞(-Z)2 뒤(+Z)5 오른쪽3 왼쪽4
            AddPips(die, Vector3.up, 1, red);
            AddPips(die, Vector3.down, 6, pip);
            AddPips(die, Vector3.back, 2, pip);
            AddPips(die, Vector3.forward, 5, pip);
            AddPips(die, Vector3.right, 3, pip);
            AddPips(die, Vector3.left, 4, pip);
            die.gameObject.SetActive(false);
            return die;
        }

        static readonly Vector3 UpN = Vector3.up, DownN = Vector3.down, BackN = Vector3.back, FwdN = Vector3.forward, RightN = Vector3.right, LeftN = Vector3.left;
        static Vector3 FaceNormal(int v)
        {
            switch (v) { case 1: return UpN; case 6: return DownN; case 2: return BackN; case 5: return FwdN; case 3: return RightN; default: return LeftN; }
        }

        void AddPips(Transform die, Vector3 n, int count, Color c)
        {
            Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
            Vector3 v = Vector3.Cross(n, u);
            float d = 0.27f;
            var pts = new List<Vector2>();
            switch (count)
            {
                case 1: pts.Add(Vector2.zero); break;
                case 2: pts.Add(new Vector2(-1, -1)); pts.Add(new Vector2(1, 1)); break;
                case 3: pts.Add(new Vector2(-1, -1)); pts.Add(Vector2.zero); pts.Add(new Vector2(1, 1)); break;
                case 4: pts.Add(new Vector2(-1, -1)); pts.Add(new Vector2(1, 1)); pts.Add(new Vector2(-1, 1)); pts.Add(new Vector2(1, -1)); break;
                case 5: pts.Add(new Vector2(-1, -1)); pts.Add(new Vector2(1, 1)); pts.Add(new Vector2(-1, 1)); pts.Add(new Vector2(1, -1)); pts.Add(Vector2.zero); break;
                default: for (int k = -1; k <= 1; k++) { pts.Add(new Vector2(-1, k)); pts.Add(new Vector2(1, k)); } break;
            }
            float size = count == 1 ? 0.3f : 0.17f;
            foreach (var p in pts)
            {
                var pos = n * 0.5f + (u * p.x + v * p.y) * d;
                var s = Prim(PrimitiveType.Sphere, die, pos, new Vector3(size, size, size), c);
                s.transform.localScale = new Vector3(n.x != 0 ? 0.05f : size, n.y != 0 ? 0.05f : size, n.z != 0 ? 0.05f : size);
            }
        }

        public IEnumerator RollDice(int a, int b, bool single)
        {
            _dice1.gameObject.SetActive(true);
            _dice2.gameObject.SetActive(!single);
            Vector3 p1 = single ? new Vector3(0, 0.6f, 0) : new Vector3(-0.7f, 0.6f, 0), p2 = new Vector3(0.7f, 0.6f, 0);
            float t = 0;
            var spin1 = UnityEngine.Random.onUnitSphere * 900; var spin2 = UnityEngine.Random.onUnitSphere * 900;
            while (t < 0.75f)
            {
                t += Time.deltaTime;
                float h = Mathf.Abs(Mathf.Sin(t * 9f)) * (1 - t / 0.75f) * 1.6f;
                _dice1.localPosition = p1 + Vector3.up * h;
                _dice2.localPosition = p2 + Vector3.up * h * 0.9f;
                _dice1.Rotate(spin1 * Time.deltaTime, Space.World);
                _dice2.Rotate(spin2 * Time.deltaTime, Space.World);
                yield return null;
            }
            var r1 = Quaternion.AngleAxis(UnityEngine.Random.Range(-25, 25), Vector3.up) * Quaternion.FromToRotation(FaceNormal(a), Vector3.up);
            var r2 = Quaternion.AngleAxis(UnityEngine.Random.Range(-25, 25), Vector3.up) * Quaternion.FromToRotation(FaceNormal(b), Vector3.up);
            var s1 = _dice1.rotation; var s2 = _dice2.rotation;
            t = 0;
            while (t < 0.2f)
            {
                t += Time.deltaTime;
                _dice1.rotation = Quaternion.Slerp(s1, r1, t / 0.2f);
                _dice2.rotation = Quaternion.Slerp(s2, r2, t / 0.2f);
                _dice1.localPosition = p1; _dice2.localPosition = p2;
                yield return null;
            }
            Fx.Dust(_dice1.position);
            if (!single) Fx.Dust(_dice2.position);
        }

        public void HideDice() { _dice1.gameObject.SetActive(false); _dice2.gameObject.SetActive(false); }

        public GameObject SpawnModel(string name, float height)
        {
            var prefab = Resources.Load<GameObject>("Models/" + name);
            if (prefab == null) { Debug.LogWarning("Model missing " + name); return null; }
            var go = Instantiate(prefab);
            var anim = go.GetComponent<Animation>();
            if (anim != null)
            {
                anim.cullingType = AnimationCullingType.AlwaysAnimate;
                string first = null;
                foreach (AnimationState st in anim) if (st.name.ToLower().EndsWith("_idle")) first = st.name;
                if (first == null) foreach (AnimationState st in anim) if (st.name.ToLower().EndsWith("_stand")) first = st.name;
                if (first != null) { anim[first].wrapMode = WrapMode.Loop; anim.Play(first); }            }
            // 높이 맞추기
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float hgt = Mathf.Max(b.size.y, 0.01f);
                go.transform.localScale *= height / hgt;
            }
            foreach (var r in rs) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true; }
            return go;
        }

        public void SetupPieces(CharDef[] chars)
        {
            for (int p = 0; p < 2; p++)
            {
                if (_pieces[p] != null) Destroy(_pieces[p]);
                var go = SpawnModel(chars[p].model, 1.9f);
                if (go == null) go = Prim(PrimitiveType.Capsule, transform, Vector3.zero, Vector3.one * 0.6f, chars[p].color);
                go.transform.SetParent(transform, true);
                // 발밑 링 (진영 색)
                var ring = Prim(PrimitiveType.Cylinder, go.transform, Vector3.zero, Vector3.one, chars[p].color);
                ring.transform.SetParent(transform, true);
                ring.transform.localScale = new Vector3(0.9f, 0.02f, 0.9f);
                ring.transform.SetParent(go.transform, true);
                ring.transform.localPosition = Vector3.up * 0.01f / go.transform.localScale.y;
                _pieces[p] = go;
                _pieceTile[p] = 0;
                PlacePiece(p, 0, true);
            }
        }

        Vector3 PieceSpot(int p, int tile)
        {
            bool shared = _pieceTile[0] == _pieceTile[1];
            Vector3 basePos = TilePos(tile) + Vector3.up * 0.22f;
            Vector3 side = Vector3.Cross(SideInward(tile), Vector3.up);
            if (tile % 5 == 0) side = new Vector3(1, 0, 1).normalized;
            float off = shared ? (p == 0 ? -0.45f : 0.45f) : 0f;
            return basePos + side * off - SideInward(tile) * 0.2f;
        }

        void FaceCamera(GameObject go) { go.transform.rotation = Quaternion.Euler(0, 180, 0); }

        public void PlacePiece(int p, int tile, bool instant)
        {
            _pieceTile[p] = tile;
            for (int k = 0; k < 2; k++)
                if (_pieces[k] != null)
                {
                    _pieces[k].transform.position = PieceSpot(k, _pieceTile[k]);
                    FaceCamera(_pieces[k]);
                }
        }

        public IEnumerator MovePiece(int p, int from, int steps, Action<int> onPass)
        {
            var go = _pieces[p];
            PlayAnim(p, "walk");
            int cur = from;
            for (int s = 0; s < steps; s++)
            {
                int next = (cur + 1) % 20;
                _pieceTile[p] = next;
                Vector3 a = go.transform.position, b = PieceSpot(p, next);
                Vector3 dir = b - a; dir.y = 0;
                if (dir.sqrMagnitude > 0.001f) go.transform.rotation = Quaternion.LookRotation(dir);
                float t = 0, dur = 0.2f;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / dur);
                    go.transform.position = Vector3.Lerp(a, b, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.45f;
                    yield return null;
                }
                cur = next;
                if (cur == 0 && s < steps - 1) onPass?.Invoke(cur);
                Pulse(cur);
            }
            PlacePiece(p, cur, true);
            PlayAnim(p, "idle");
        }

        public IEnumerator JumpPiece(int p, int to)
        {
            var go = _pieces[p];
            Vector3 a = go.transform.position;
            _pieceTile[p] = to;
            Vector3 b = PieceSpot(p, to);
            float t = 0, dur = 0.7f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0, 1, t / dur);
                go.transform.position = Vector3.Lerp(a, b, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 3f;
                yield return null;
            }
            PlacePiece(p, to, true);
            Fx.Poof(b + Vector3.up * 0.3f, 1.6f, new Color(1, 1, 1, 0.9f));
            Fx.Dust(b);
            Shake(0.15f, 0.25f);
        }

        // 카메라 흔들림
        float _shakeAmp, _shakeEnd, _shakeDur = 1;
        public void Shake(float amp, float dur) { _shakeAmp = amp; _shakeDur = dur; _shakeEnd = Time.time + dur; }

        public void PlayAnim(int p, string kind)
        {
            var go = _pieces[p];
            if (go == null) return;
            var anim = go.GetComponent<Animation>();
            if (anim == null) return;
            string pick = null;
            foreach (AnimationState st in anim)
            {
                if (st.name.ToLower().Contains(kind)) { pick = st.name; break; }
            }
            if (pick == null && kind == "walk") return;
            if (pick == null) foreach (AnimationState st in anim) if (st.name.ToLower().Contains("idle")) { pick = st.name; break; }
            if (pick != null) { anim[pick].wrapMode = kind == "talk" ? WrapMode.Once : WrapMode.Loop; anim.CrossFade(pick, 0.15f); if (kind == "talk") anim.CrossFadeQueued(FindIdle(anim), 0.2f); }
        }

        string FindIdle(Animation anim)
        {
            foreach (AnimationState st in anim) if (st.name.ToLower().Contains("idle")) return st.name;
            foreach (AnimationState st in anim) return st.name;
            return null;
        }

        public void Pulse(int tile) { if (_tiles[tile] != null) StartCoroutine(PulseCo(_tiles[tile])); }

        IEnumerator PulseCo(Transform t)
        {
            float k = 0;
            Vector3 basePos = t.localPosition;
            while (k < 0.25f)
            {
                k += Time.deltaTime;
                t.localPosition = basePos + Vector3.down * Mathf.Sin(k / 0.25f * Mathf.PI) * 0.08f;
                yield return null;
            }
            t.localPosition = basePos;
        }

        readonly int[] _shownLevel = new int[GameData.BoardSize];
        readonly bool[] _shownFest = new bool[GameData.BoardSize];

        public void SetBuilding(int tile, int level, Color ownerColor, bool festival)
        {
            // 단계가 올라가면 반짝이 연출, 잔치가 새로 열리면 꽃가루
            if (level > _shownLevel[tile]) Fx.Build(TilePos(tile), ownerColor);
            if (festival && !_shownFest[tile]) Fx.Confetti(TilePos(tile) + Vector3.up * 0.5f);
            _shownLevel[tile] = level; _shownFest[tile] = festival;
            if (_buildings[tile] != null) Destroy(_buildings[tile]);
            _buildings[tile] = null;
            if (_festival[tile] != null) Destroy(_festival[tile]);
            _festival[tile] = null;
            if (level <= 0) { _tileTops[tile].sharedMaterial.color = _tileBase[tile]; return; }
            _tileTops[tile].sharedMaterial.color = Color.Lerp(ownerColor, Color.white, 0.25f);
            var root = new GameObject("Bld").transform;
            root.SetParent(_tiles[tile], false);
            Vector3 inward = SideInward(tile);
            root.localPosition = inward * 0.62f + Vector3.up * 0.22f;
            root.localRotation = Quaternion.LookRotation(-inward);
            Color wall = Color.Lerp(ownerColor, Color.white, 0.55f);
            Color roof = Color.Lerp(ownerColor, Color.black, 0.15f);
            switch (level)
            {
                case 1: // 노점: 테이블 + 차양
                    Prim(PrimitiveType.Cube, root, new Vector3(0, 0.2f, 0), new Vector3(0.9f, 0.4f, 0.5f), wall);
                    Prim(PrimitiveType.Cube, root, new Vector3(0, 0.75f, 0.05f), new Vector3(1.05f, 0.08f, 0.7f), roof);
                    Prim(PrimitiveType.Cylinder, root, new Vector3(-0.45f, 0.45f, 0.3f), new Vector3(0.05f, 0.3f, 0.05f), Color.white);
                    Prim(PrimitiveType.Cylinder, root, new Vector3(0.45f, 0.45f, 0.3f), new Vector3(0.05f, 0.3f, 0.05f), Color.white);
                    break;
                case 2: // 가게
                    Prim(PrimitiveType.Cube, root, new Vector3(0, 0.4f, 0), new Vector3(1.0f, 0.8f, 0.7f), wall);
                    var r2 = Prim(PrimitiveType.Cube, root, new Vector3(0, 0.9f, 0), new Vector3(1.1f, 0.15f, 0.8f), roof);
                    Prim(PrimitiveType.Cube, root, new Vector3(0, 0.35f, -0.36f), new Vector3(0.35f, 0.5f, 0.02f), new Color(0.4f, 0.3f, 0.25f));
                    break;
                case 3: // 맛집
                    Prim(PrimitiveType.Cube, root, new Vector3(0, 0.55f, 0), new Vector3(1.1f, 1.1f, 0.8f), wall);
                    var rf = Prim(PrimitiveType.Cube, root, new Vector3(0, 1.25f, 0), new Vector3(0.8f, 0.8f, 0.85f), roof);
                    rf.transform.localRotation = Quaternion.Euler(0, 0, 45);
                    rf.transform.localScale = new Vector3(0.75f, 0.75f, 0.85f);
                    Prim(PrimitiveType.Cube, root, new Vector3(0, 0.95f, -0.42f), new Vector3(0.7f, 0.22f, 0.04f), new Color(1f, 0.9f, 0.5f));
                    break;
                default: // 명가: 탑 + 금장식
                    Prim(PrimitiveType.Cube, root, new Vector3(0, 0.6f, 0), new Vector3(1.15f, 1.2f, 0.85f), wall);
                    Prim(PrimitiveType.Cube, root, new Vector3(0, 1.3f, 0), new Vector3(1.3f, 0.12f, 1.0f), roof);
                    Prim(PrimitiveType.Cube, root, new Vector3(0, 1.65f, 0), new Vector3(0.8f, 0.6f, 0.6f), wall);
                    Prim(PrimitiveType.Cube, root, new Vector3(0, 2.0f, 0), new Vector3(0.95f, 0.1f, 0.75f), roof);
                    Prim(PrimitiveType.Sphere, root, new Vector3(0, 2.2f, 0), Vector3.one * 0.25f, new Color(1f, 0.82f, 0.2f));
                    break;
            }
            // 깃발
            Prim(PrimitiveType.Cylinder, root, new Vector3(0.6f, 0.5f, 0.3f), new Vector3(0.03f, 0.5f, 0.03f), Color.white);
            Prim(PrimitiveType.Cube, root, new Vector3(0.72f, 0.88f, 0.3f), new Vector3(0.22f, 0.15f, 0.02f), ownerColor);
            root.localScale = Vector3.one * 0.68f;
            _buildings[tile] = root.gameObject;
            StartCoroutine(PopIn(root));
            if (festival)
            {
                var f = new GameObject("Fest").transform;
                f.SetParent(_tiles[tile], false);
                f.localPosition = Vector3.up * 0.25f;
                for (int k = 0; k < 6; k++)
                {
                    float a = k * 60 * Mathf.Deg2Rad;
                    Prim(PrimitiveType.Sphere, f, new Vector3(Mathf.Cos(a), 1.6f + (k % 2) * 0.1f, Mathf.Sin(a)) * 1f, new Vector3(0.18f, 0.24f, 0.18f), k % 2 == 0 ? new Color(1, 0.35f, 0.3f) : new Color(1, 0.88f, 0.35f));
                }
                f.gameObject.AddComponent<Spinner>().speed = 30;
                _festival[tile] = f.gameObject;
            }
        }

        IEnumerator PopIn(Transform t)
        {
            Vector3 target = t.localScale; float k = 0;
            while (k < 0.35f)
            {
                k += Time.deltaTime;
                if (t == null) yield break;
                float s = Mathf.Sin(Mathf.Clamp01(k / 0.35f) * Mathf.PI * 0.75f) / Mathf.Sin(Mathf.PI * 0.75f);
                t.localScale = target * Mathf.LerpUnclamped(0.1f, 1f, s);
                yield return null;
            }
            if (t != null) t.localScale = target;
        }

        public void SetHighlights(IEnumerable<int> tiles)
        {
            _highlight.Clear();
            if (tiles != null) foreach (var t in tiles) _highlight.Add(t);
        }

        public void LookAtTile(int tile) { _camLookTarget = TilePos(tile) * 0.25f; }
        public void LookCenter() { _camLookTarget = Vector3.zero; }

        public Vector3 PieceWorld(int p) => _pieces[p] != null ? _pieces[p].transform.position + Vector3.up * 1.9f : Vector3.zero;
        public Vector3 TileWorld(int t) => TilePos(t) + Vector3.up * 0.6f;

        void Update()
        {
            if (Cam == null) return;
            // 화면 비율에 맞춰 거리 조정
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            float dist = aspect < 1.4f ? Mathf.Lerp(1.45f, 1f, Mathf.InverseLerp(0.5f, 1.4f, aspect)) : 1f;
            _camLook = Vector3.Lerp(_camLook, _camLookTarget, Time.deltaTime * 2f);
            // 은은하게 숨 쉬는 카메라 + 흔들림
            var sway = new Vector3(Mathf.Sin(Time.time * 0.23f) * 0.35f, Mathf.Sin(Time.time * 0.31f) * 0.15f, 0);
            if (Time.time < _shakeEnd) sway += UnityEngine.Random.insideUnitSphere * _shakeAmp * ((_shakeEnd - Time.time) / _shakeDur);
            Cam.transform.position = _camLook + _camBasePos * dist + new Vector3(0, 0, -0.6f) + sway;
            Cam.transform.LookAt(_camLook + new Vector3(0, 0, 0.9f) + sway * 0.3f);

            float pulse = (Mathf.Sin(Time.time * 6f) + 1) * 0.5f;
            for (int i = 0; i < 20; i++)
            {
                if (_tileTops[i] == null) continue;
                if (_highlight.Contains(i))
                    _tileTops[i].transform.localPosition = new Vector3(0, 0.205f + pulse * 0.08f, 0);
                else
                    _tileTops[i].transform.localPosition = new Vector3(0, 0.205f, 0);
            }
            if (_water != null)
            {
                var m = _water.GetComponent<Renderer>().sharedMaterial;
                m.color = Color.Lerp(new Color(0.33f, 0.66f, 0.9f), new Color(0.42f, 0.74f, 0.93f), (Mathf.Sin(Time.time * 0.8f) + 1) * 0.5f);
            }
            if (Input.GetMouseButtonDown(0) && OnTileClicked != null && !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                var ray = Cam.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out var hit, 100f))
                {
                    var tc = hit.collider.GetComponent<TileClick>();
                    if (tc != null) OnTileClicked(tc.index);
                }
            }
        }
    }

    public class TileClick : MonoBehaviour
    {
        public int index;
        public void Init(BoardView v, int i) { index = i; }
    }

    public class Spinner : MonoBehaviour
    {
        public float speed = 30;
        void Update() { transform.Rotate(0, speed * Time.deltaTime, 0, Space.World); }
    }

    public class Bobber : MonoBehaviour
    {
        public float amp = 0.05f;
        Vector3 _base; float _seed;
        void Start() { _base = transform.localPosition; _seed = UnityEngine.Random.value * 10; }
        void Update() { transform.localPosition = _base + Vector3.up * Mathf.Sin(Time.time * 1.5f + _seed) * amp; }
    }
}
