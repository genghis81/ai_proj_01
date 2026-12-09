using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Okan
{
    public class Ref<T> { public T v; }

    public class Opt
    {
        public string label;
        public string sub;
        public bool enabled = true;
        public Color color = new Color(0.95f, 0.45f, 0.25f);
        public KeyCode key = KeyCode.None;
        public Opt(string l, string s = null, bool e = true) { label = l; sub = s; enabled = e; }
    }

    public class GameUI : MonoBehaviour
    {
        public Canvas Canvas;
        public RectTransform Root, Hud, Popup, Top;
        public PortraitStudio Studio;
        public Camera Cam;

        // HUD
        Text _round, _act, _myMoney, _oppMoney, _myName, _oppName, _mySkill, _oppSkill, _warn, _lead, _gaugeLabel, _myItems, _oppItems;
        Image _leadMine, _gaugeFill;
        Text[] _goalTexts = new Text[3];
        RawImage _myPortrait, _oppPortrait;
        RectTransform _actions, _toasts, _tileInfo;
        Image _turnBadgeMine, _turnBadgeOpp;

        public void Init()
        {
            UIKit.EnsureEventSystem();
            Canvas = UIKit.MakeCanvas("UI", 10);
            Root = (RectTransform)Canvas.transform;
            Hud = UIKit.Rect(Root, "HUD").Stretch();
            Popup = UIKit.Rect(Root, "Popup").Stretch();
            Top = UIKit.Rect(Root, "Top").Stretch();
            _toasts = UIKit.Rect(Root, "Toasts").Place(new Vector2(0.5f, 1f), new Vector2(0, -170), new Vector2(900, 300));
            var vl = _toasts.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.childAlignment = TextAnchor.UpperCenter; vl.spacing = 8; vl.childForceExpandHeight = false; vl.childControlHeight = true; vl.childControlWidth = false;
            Hud.gameObject.SetActive(false);
        }

        // ───────── 공용 카드/대화 ─────────

        public IEnumerator Card(string title, string body, string button, Color? accent = null, RenderTexture art = null, float width = 860, float autoClose = 0f)
        {
            bool done = false;
            var dim = UIKit.Panel(Popup, "Dim", UIKit.Dim, false);
            dim.rectTransform.Stretch();
            var card = UIKit.Panel(dim.transform, "Card", UIKit.Paper);
            float h = art != null ? 560 : 480;
            card.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, h));
            UIKit.AddShadow(card, 8);
            var head = UIKit.Panel(card.transform, "Head", accent ?? UIKit.Accent);
            head.rectTransform.anchorMin = new Vector2(0, 1); head.rectTransform.anchorMax = new Vector2(1, 1); head.rectTransform.pivot = new Vector2(0.5f, 1);
            head.rectTransform.sizeDelta = new Vector2(0, 86); head.rectTransform.anchoredPosition = Vector2.zero;
            var tt = UIKit.Label(head.transform, title, 40, Color.white); tt.rectTransform.Stretch(); tt.fontStyle = FontStyle.Bold;
            float textLeft = 40;
            if (art != null)
            {
                var ri = UIKit.Rect(card.transform, "Art").Place(new Vector2(0, 0.5f), new Vector2(20, -20), new Vector2(280, 380)).gameObject.AddComponent<RawImage>();
                ri.texture = art;
                textLeft = 310;
            }
            var bt = UIKit.Label(card.transform, body, 29, UIKit.Ink, TextAnchor.MiddleLeft);
            bt.rectTransform.anchorMin = new Vector2(0, 0); bt.rectTransform.anchorMax = new Vector2(1, 1);
            bt.rectTransform.offsetMin = new Vector2(textLeft, 110); bt.rectTransform.offsetMax = new Vector2(-40, -100);
            bt.lineSpacing = 1.15f;
            var btn = UIKit.Button(card.transform, button + "  <size=20>(Space)</size>", accent ?? UIKit.Accent, () => done = true, 32);
            btn.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(360, 72));
            yield return PopScale(card.rectTransform);
            yield return null;
            float at = 0;
            while (!done)
            {
                at += Time.unscaledDeltaTime;
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) done = true;
                if (GameManager.AutoTest && at > 1.2f) done = true;
                if (autoClose > 0 && at > autoClose) done = true;
                yield return null;
            }
            Destroy(dim.gameObject);
            yield return null;
        }

        public IEnumerator Say(CharDef ch, string line, float auto = 0f, bool leftSide = true)
        {
            bool done = false;
            var box = UIKit.Panel(Popup, "Say", new Color(1, 1, 1, 0.97f));
            box.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(200, 190), new Vector2(980, 170));
            UIKit.AddShadow(box, 6);
            var stripe = UIKit.Panel(box.transform, "Stripe", ch != null ? ch.color : UIKit.Accent);
            stripe.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(14, 170));
            if (ch != null)
            {
                var ri = UIKit.Rect(box.transform, "Face").Place(new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(150, 150)).gameObject.AddComponent<RawImage>();
                ri.texture = Studio.Get(ch.model, false);
                var nm = UIKit.Label(box.transform, ch.name, 26, ch.color, TextAnchor.UpperLeft);
                nm.rectTransform.Place(new Vector2(0, 1), new Vector2(190, -14), new Vector2(500, 40)); nm.fontStyle = FontStyle.Bold;
            }
            var t = UIKit.Label(box.transform, "", 30, UIKit.Ink, TextAnchor.UpperLeft);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(ch != null ? 190 : 40, 16); t.rectTransform.offsetMax = new Vector2(-30, ch != null ? -56 : -24);
            var hint = UIKit.Label(box.transform, auto > 0 ? "" : "▼", 22, new Color(0.5f, 0.5f, 0.5f), TextAnchor.LowerRight);
            hint.rectTransform.Stretch(14);
            // 타자 효과
            float tm = 0; int shown = 0;
            yield return null;
            while (shown < line.Length)
            {
                tm += Time.deltaTime * 60f;
                int n = Mathf.Min(line.Length, (int)tm);
                if (n != shown) { shown = n; t.text = line.Substring(0, shown); }
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0)) { shown = line.Length; t.text = line; }
                yield return null;
            }
            yield return null;
            float wait = 0;
            while (!done)
            {
                wait += Time.deltaTime;
                if (auto > 0 && wait > auto) done = true;
                if (GameManager.AutoTest && wait > 0.8f) done = true;
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0)) done = true;
                yield return null;
            }
            Destroy(box.gameObject);
        }

        IEnumerator PopScale(RectTransform rt)
        {
            float k = 0;
            while (k < 0.18f)
            {
                k += Time.deltaTime;
                rt.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, k / 0.18f);
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        public void Toast(string msg, Color? color = null, float life = 2.2f)
        {
            var p = UIKit.Panel(_toasts, "Toast", color ?? new Color(0.2f, 0.17f, 0.15f, 0.88f));
            var le = p.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = 58;
            var t = UIKit.Label(p.transform, msg, 28, Color.white); t.rectTransform.Stretch(8);
            p.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(msg.Length * 26 + 80, 300, 880), 58);
            StartCoroutine(FadeOut(p, life));
            while (_toasts.childCount > 4) DestroyImmediate(_toasts.GetChild(0).gameObject);
        }

        IEnumerator FadeOut(Image p, float life)
        {
            yield return new WaitForSeconds(life);
            if (p == null) yield break;
            var cg = p.gameObject.AddComponent<CanvasGroup>();
            float k = 0;
            while (k < 0.4f && p != null) { k += Time.deltaTime; cg.alpha = 1 - k / 0.4f; yield return null; }
            if (p != null) Destroy(p.gameObject);
        }

        public void FloatText(Vector3 world, string text, Color color)
        {
            StartCoroutine(FloatCo(world, text, color));
        }

        IEnumerator FloatCo(Vector3 world, string text, Color color)
        {
            var t = UIKit.Label(Top, text, 40, color);
            t.fontStyle = FontStyle.Bold;
            UIKit.AddOutline(t, new Color(0, 0, 0, 0.6f), 2);
            t.rectTransform.sizeDelta = new Vector2(400, 60);
            float k = 0;
            while (k < 1.3f)
            {
                k += Time.deltaTime;
                Vector3 sp = Cam.WorldToScreenPoint(world);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(Top, sp, null, out var lp);
                t.rectTransform.anchoredPosition = lp + Vector2.up * (k * 70);
                var c = color; c.a = k < 0.9f ? 1 : 1 - (k - 0.9f) / 0.4f; t.color = c;
                yield return null;
            }
            Destroy(t.gameObject);
        }

        // ───────── HUD ─────────

        public void BuildHud(CharDef me, CharDef opp)
        {
            UIKit.Clear(Hud);
            Hud.gameObject.SetActive(true);

            // ② 위 가운데: 라운드·판세·기싸움
            var top = UIKit.Panel(Hud, "TopBar", new Color(1, 0.98f, 0.93f, 0.95f));
            top.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(720, 150));
            UIKit.AddShadow(top);
            _round = UIKit.Label(top.transform, "", 30, UIKit.Ink, TextAnchor.UpperLeft); _round.rectTransform.Place(new Vector2(0, 1), new Vector2(22, -10), new Vector2(330, 40)); _round.fontStyle = FontStyle.Bold;
            _act = UIKit.Label(top.transform, "", 24, UIKit.Accent, TextAnchor.UpperRight); _act.rectTransform.Place(new Vector2(1, 1), new Vector2(-22, -14), new Vector2(360, 36));
            var barBg = UIKit.Panel(top.transform, "LeadBg", GameData.Chars[(int)opp.id].color);
            barBg.color = opp.color;
            barBg.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -58), new Vector2(676, 30));
            _leadMine = UIKit.Panel(barBg.transform, "LeadMine", me.color);
            _leadMine.rectTransform.anchorMin = Vector2.zero; _leadMine.rectTransform.anchorMax = new Vector2(0.5f, 1); _leadMine.rectTransform.offsetMin = Vector2.zero; _leadMine.rectTransform.offsetMax = Vector2.zero;
            _lead = UIKit.Label(barBg.transform, "", 22, Color.white); _lead.rectTransform.Stretch(); _lead.fontStyle = FontStyle.Bold;
            UIKit.AddOutline(_lead, new Color(0, 0, 0, 0.45f), 1.5f);
            var gBg = UIKit.Panel(top.transform, "GaugeBg", new Color(0.85f, 0.82f, 0.78f));
            gBg.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(60, -100), new Vector2(556, 18));
            _gaugeFill = UIKit.Panel(gBg.transform, "Fill", new Color(0.95f, 0.35f, 0.2f));
            _gaugeFill.rectTransform.anchorMin = Vector2.zero; _gaugeFill.rectTransform.anchorMax = new Vector2(0, 1); _gaugeFill.rectTransform.offsetMin = _gaugeFill.rectTransform.offsetMax = Vector2.zero;
            _gaugeLabel = UIKit.Label(top.transform, "기 싸움", 20, UIKit.Ink, TextAnchor.MiddleLeft);
            _gaugeLabel.rectTransform.Place(new Vector2(0, 1), new Vector2(22, -92), new Vector2(110, 34));

            // ① 왼쪽 아래: 내 정보 + 목표
            BuildPlayerPanel(me, true);
            // ③ 오른쪽 위: 상대 정보
            BuildPlayerPanel(opp, false);

            // ④ 오른쪽 아래: 지금 할 수 있는 일
            _actions = UIKit.Rect(Hud, "Actions").Place(new Vector2(1, 0), new Vector2(-16, 16), new Vector2(560, 380));

            // 칸 정보
            _tileInfo = UIKit.Rect(Hud, "TileInfo").Place(new Vector2(0, 1), new Vector2(16, -16), new Vector2(360, 260));

            // 조작 힌트
            var hint = UIKit.Label(Hud, "Space: 굴리기·확인   1·2·3: 단계 선택   ←→: 선택 이동   칸 클릭: 정보   Esc: 타이틀", 18, new Color(0.3f, 0.25f, 0.2f, 0.75f), TextAnchor.LowerCenter);
            hint.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(-150, 4), new Vector2(900, 26));
        }

        void BuildPlayerPanel(CharDef ch, bool mine)
        {
            var panel = UIKit.Panel(Hud, mine ? "Me" : "Opp", new Color(1, 0.98f, 0.93f, 0.95f));
            if (mine) panel.rectTransform.Place(new Vector2(0, 0), new Vector2(16, 34), new Vector2(420, 330));
            else panel.rectTransform.Place(new Vector2(1, 1), new Vector2(-16, -16), new Vector2(420, 200));
            UIKit.AddShadow(panel);
            var band = UIKit.Panel(panel.transform, "Band", ch.color);
            band.rectTransform.anchorMin = new Vector2(0, 1); band.rectTransform.anchorMax = new Vector2(1, 1); band.rectTransform.pivot = new Vector2(0.5f, 1);
            band.rectTransform.sizeDelta = new Vector2(0, 50); band.rectTransform.anchoredPosition = Vector2.zero;
            var face = UIKit.Rect(panel.transform, "Face").Place(new Vector2(0, 1), new Vector2(8, -6), new Vector2(110, 110)).gameObject.AddComponent<RawImage>();
            face.texture = Studio.Get(ch.model, false);
            var name = UIKit.Label(band.transform, (mine ? "나 · " : "컴퓨터 · ") + ch.name, 26, Color.white, TextAnchor.MiddleLeft);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            name.rectTransform.Stretch(); name.rectTransform.offsetMin = new Vector2(126, 0); name.fontStyle = FontStyle.Bold;
            var badge = UIKit.Panel(band.transform, "Turn", Color.white);
            badge.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(92, 34));
            var bl = UIKit.Label(badge.transform, "내 차례", 20, ch.color); bl.rectTransform.Stretch(); bl.fontStyle = FontStyle.Bold;
            if (!mine) bl.text = "차례";
            var skill = UIKit.Label(panel.transform, $"<b>{ch.skillName}</b>\n<size=18>{ch.skillDesc}</size>", 22, UIKit.Ink, TextAnchor.UpperLeft);
            skill.lineSpacing = 0.95f;
            skill.rectTransform.Place(new Vector2(0, 1), new Vector2(126, -56), new Vector2(mine ? 286 : 306, 56));
            var money = UIKit.Label(panel.transform, "", 40, UIKit.Ink, TextAnchor.UpperLeft);
            money.rectTransform.Place(new Vector2(0, 1), new Vector2(126, mine ? -112 : -114), new Vector2(280, 50)); money.fontStyle = FontStyle.Bold;
            var items = UIKit.Label(panel.transform, "", 19, new Color(0.35f, 0.3f, 0.28f), TextAnchor.UpperLeft);
            items.rectTransform.Place(new Vector2(0, 1), new Vector2(mine ? 14 : 126, mine ? -160 : -164), new Vector2(mine ? 400 : 306, 26));
            if (mine)
            {
                _myName = name; _mySkill = skill; _myMoney = money; _myPortrait = face; _turnBadgeMine = badge; _myItems = items;
                _warn = UIKit.Label(panel.transform, "", 22, new Color(0.9f, 0.15f, 0.15f), TextAnchor.UpperRight);
                _warn.rectTransform.Place(new Vector2(1, 1), new Vector2(-14, -116), new Vector2(150, 34)); _warn.fontStyle = FontStyle.Bold;
                var gt = UIKit.Label(panel.transform, "개인 목표 (하나당 +60)", 20, UIKit.Accent, TextAnchor.UpperLeft);
                gt.rectTransform.Place(new Vector2(0, 1), new Vector2(14, -190), new Vector2(380, 28)); gt.fontStyle = FontStyle.Bold;
                for (int i = 0; i < 3; i++)
                {
                    _goalTexts[i] = UIKit.Label(panel.transform, "", 22, UIKit.Ink, TextAnchor.UpperLeft);
                    _goalTexts[i].rectTransform.Place(new Vector2(0, 1), new Vector2(14, -222 - i * 34), new Vector2(400, 32));
                }
            }
            else { _oppName = name; _oppSkill = skill; _oppMoney = money; _oppPortrait = face; _turnBadgeOpp = badge; _oppItems = items; }
        }

        public void UpdateHud(GameManager gm)
        {
            if (_round == null) return;
            var me = gm.Players[gm.Human]; var op = gm.Players[1 - gm.Human];
            _round.text = $"{Mathf.Min(gm.Round, gm.MaxRound)} / {gm.MaxRound} 라운드";
            _act.text = gm.ActName();
            _myMoney.text = "여비 " + GameData.Money(me.money);
            _oppMoney.text = "여비 " + GameData.Money(op.money);
            int diff = gm.TotalAsset(gm.Human) - gm.TotalAsset(1 - gm.Human);
            float share = 0.5f + Mathf.Clamp(diff / 3000f, -0.48f, 0.48f);
            _leadMine.rectTransform.anchorMax = new Vector2(share, 1);
            _lead.text = diff >= 0 ? $"판세: 내가 {GameData.Money(diff)} 앞섬" : $"판세: 내가 {GameData.Money(-diff)} 뒤짐";
            _gaugeFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(gm.Gauge / 100f), 1);
            _gaugeLabel.text = gm.Gauge >= 80 ? "<color=#E03A1E>기 싸움!</color>" : "기 싸움";
            int maxToll = gm.MaxTollAgainst(gm.Human);
            _warn.text = me.money < maxToll ? "여비 주의!" : "";
            for (int i = 0; i < 3; i++)
                _goalTexts[i].text = (me.goals[i] ? "<color=#2E9E4F>■</color> " : "□ ") + me.ch.goals[i] + gm.GoalProgress(gm.Human, i);
            _myItems.text = ItemLine(gm, gm.Human);
            _oppItems.text = ItemLine(gm, 1 - gm.Human);
            _turnBadgeMine.gameObject.SetActive(gm.Current == gm.Human);
            _turnBadgeOpp.gameObject.SetActive(gm.Current != gm.Human);
        }

        string ItemLine(GameManager gm, int p)
        {
            var pl = gm.Players[p];
            var parts = new List<string>();
            parts.Add($"명소 {gm.OwnedCount(p)}곳");
            if (pl.parasol) parts.Add("양산");
            if (pl.discountNext) parts.Add("흥정 30%");
            if (pl.oneDie) parts.Add("잔소리(주사위1)");
            if (pl.skipTurn) parts.Add("온천 휴식");
            if (pl.moveBonus != 0) parts.Add($"다음 이동 {pl.moveBonus:+0;-0}");
            int done = 0; foreach (var g in pl.goals) if (g) done++;
            if (p != gm.Human) parts.Add($"목표 {done}/3");
            return string.Join(" · ", parts);
        }

        // ───────── 선택 패널 ─────────

        public IEnumerator Choose(string title, string body, List<Opt> opts, Ref<int> result, bool ai, int aiPick, CharDef who)
        {
            UIKit.Clear(_actions);
            yield return null;
            var panel = UIKit.Panel(_actions, "Choose", new Color(1, 0.98f, 0.93f, 0.97f));
            UIKit.AddShadow(panel, 6);
            panel.rectTransform.anchorMin = Vector2.zero; panel.rectTransform.anchorMax = new Vector2(1, 0); panel.rectTransform.pivot = new Vector2(0.5f, 0);
            bool cards = opts.Count >= 3 && opts.Count <= 4 && opts.TrueForAll(o => o.sub != null);
            float h = 120 + (body != null ? 50 : 0) + (cards ? 170 : opts.Count * 74);
            panel.rectTransform.sizeDelta = new Vector2(0, h);
            panel.rectTransform.anchoredPosition = Vector2.zero;
            var head = UIKit.Panel(panel.transform, "Head", who != null ? who.color : UIKit.Accent);
            head.rectTransform.anchorMin = new Vector2(0, 1); head.rectTransform.anchorMax = new Vector2(1, 1); head.rectTransform.pivot = new Vector2(0.5f, 1);
            head.rectTransform.sizeDelta = new Vector2(0, 56); head.rectTransform.anchoredPosition = Vector2.zero;
            var tt = UIKit.Label(head.transform, (ai ? "[컴퓨터] " : "") + title, 28, Color.white); tt.rectTransform.Stretch(4); tt.fontStyle = FontStyle.Bold;
            float y = -66;
            if (body != null)
            {
                var bt = UIKit.Label(panel.transform, body, 22, UIKit.Ink, TextAnchor.UpperLeft);
                bt.rectTransform.Place(new Vector2(0, 1), new Vector2(18, y), new Vector2(524, 50));
                y -= 54;
            }
            int focus = -1;
            for (int i = 0; i < opts.Count; i++) if (opts[i].enabled) { focus = i; break; }
            var buttons = new List<Image>();
            int clicked = -1;
            for (int i = 0; i < opts.Count; i++)
            {
                int idx = i; var o = opts[i];
                Image img;
                if (cards)
                {
                    float w = (524 - (opts.Count - 1) * 10) / opts.Count;
                    var b = UIKit.Button(panel.transform, "", o.enabled ? o.color : new Color(0.75f, 0.72f, 0.7f), () => { if (opts[idx].enabled && !ai) clicked = idx; });
                    img = b.GetComponent<Image>();
                    img.rectTransform.Place(new Vector2(0, 1), new Vector2(18 + i * (w + 10), y), new Vector2(w, 160));
                    var l1 = b.GetComponentInChildren<Text>(); l1.text = $"<size=20>{(o.key != KeyCode.None ? (o.key - KeyCode.Alpha0).ToString() : "")}</size>\n<b>{o.label}</b>\n<size=22>{o.sub}</size>"; l1.fontSize = 28;
                }
                else
                {
                    var b = UIKit.Button(panel.transform, "", o.enabled ? o.color : new Color(0.75f, 0.72f, 0.7f), () => { if (opts[idx].enabled && !ai) clicked = idx; });
                    img = b.GetComponent<Image>();
                    img.rectTransform.Place(new Vector2(0, 1), new Vector2(18, y - i * 74), new Vector2(524, 66));
                    var l1 = b.GetComponentInChildren<Text>(); l1.text = o.sub != null ? $"<b>{o.label}</b>  <size=22>{o.sub}</size>" : $"<b>{o.label}</b>"; l1.fontSize = 28;
                }
                buttons.Add(img);
            }
            Image ring = null;
            Action refreshFocus = () =>
            {
                for (int i = 0; i < buttons.Count; i++)
                {
                    var ol = buttons[i].GetComponent<Outline>();
                    if (ol == null) ol = UIKit.AddOutline(buttons[i], UIKit.Ink, 4);
                    ol.enabled = i == focus;
                }
            };
            refreshFocus();
            yield return PopScale(panel.rectTransform);

            if (ai)
            {
                yield return new WaitForSeconds(0.7f);
                focus = aiPick; refreshFocus();
                yield return new WaitForSeconds(0.55f);
                result.v = aiPick;
            }
            else
            {
                while (clicked < 0)
                {
                    for (int i = 0; i < opts.Count; i++)
                        if (opts[i].enabled && opts[i].key != KeyCode.None && Input.GetKeyDown(opts[i].key)) clicked = i;
                    if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.DownArrow)) { focus = NextEnabled(opts, focus, 1); refreshFocus(); }
                    if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.UpArrow)) { focus = NextEnabled(opts, focus, -1); refreshFocus(); }
                    if ((Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) && focus >= 0) clicked = focus;
                    yield return null;
                }
                result.v = clicked;
            }
            UIKit.Clear(_actions);
        }

        int NextEnabled(List<Opt> opts, int cur, int dir)
        {
            for (int k = 1; k <= opts.Count; k++)
            {
                int i = ((cur + dir * k) % opts.Count + opts.Count) % opts.Count;
                if (opts[i].enabled) return i;
            }
            return cur;
        }

        public IEnumerator WaitGo(bool ai, CharDef who, string extra)
        {
            UIKit.Clear(_actions);
            yield return null;
            bool go = false;
            var b = UIKit.Button(_actions, ai ? $"{who.name} 굴리는 중…" : "GO!", ai ? new Color(0.6f, 0.58f, 0.56f) : who.color, () => go = true, 54);
            b.GetComponent<RectTransform>().Place(new Vector2(1, 0), Vector2.zero, new Vector2(300, 140));
            UIKit.AddShadow(b.GetComponent<Image>(), 6);
            if (!string.IsNullOrEmpty(extra))
            {
                var t = UIKit.Label(_actions, extra, 22, UIKit.Ink, TextAnchor.LowerRight);
                t.rectTransform.Place(new Vector2(1, 0), new Vector2(0, 150), new Vector2(540, 60));
            }
            if (ai) { yield return new WaitForSeconds(0.75f); }
            else
            {
                var rt = b.GetComponent<RectTransform>();
                while (!go)
                {
                    if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) go = true;
                    rt.localScale = Vector3.one * (1 + Mathf.Sin(Time.time * 5) * 0.03f);
                    yield return null;
                }
            }
            UIKit.Clear(_actions);
        }

        public void ClearActions() { if (_actions != null) UIKit.Clear(_actions); }

        public void ShowTileInfo(GameManager gm, int tile)
        {
            UIKit.Clear(_tileInfo);
            var def = GameData.Tiles[tile];
            var p = UIKit.Panel(_tileInfo, "Info", new Color(1, 1, 1, 0.96f));
            p.rectTransform.Stretch();
            UIKit.AddShadow(p);
            string body;
            if (def.type == TileType.Landmark)
            {
                var ts = gm.TileStates[tile];
                string owner = ts.owner < 0 ? "주인 없음" : gm.Players[ts.owner].ch.name + " · " + GameData.LevelName[ts.level];
                body = $"<b>{def.name}</b> <size=20>{def.nameJp}</size>\n가격 {def.price} · {owner}\n";
                body += $"기념품값: 노점 {Mathf.RoundToInt(def.price * 0.3f)} / 가게 {Mathf.RoundToInt(def.price * 0.7f)} / 맛집 {Mathf.RoundToInt(def.price * 1.3f)} / 명가 {def.price * 2}\n";
                if (def.sister >= 0) { int other = GameData.SisterSets[def.sister][0] == tile ? GameData.SisterSets[def.sister][1] : GameData.SisterSets[def.sister][0]; body += $"자매 세트: {GameData.Tiles[other].name}\n"; }
                if (ts.owner >= 0) body += $"지금 기념품값 <b>{gm.Toll(tile, 1 - ts.owner)}</b>";
            }
            else body = $"<b>{def.name}</b>\n" + SpecialDesc(def.type);
            var t = UIKit.Label(p.transform, body, 21, UIKit.Ink, TextAnchor.UpperLeft); t.rectTransform.Stretch(14);
            var close = UIKit.Button(p.transform, "닫기", new Color(0.6f, 0.58f, 0.56f), () => UIKit.Clear(_tileInfo), 20);
            close.GetComponent<RectTransform>().Place(new Vector2(1, 0), new Vector2(-10, 10), new Vector2(80, 36));
        }

        public static string SpecialDesc(TileType t)
        {
            switch (t)
            {
                case TileType.Start: return "지나가거나 설 때마다 출발 용돈 +150";
                case TileType.Spa: return "다음 턴은 쉬어요.\n처음 오면 양산(습격 막기)을 챙겨요";
                case TileType.Ferry: return "원하는 칸으로 바로 이동.\n상대 명소가 있으면 먼저 '엄마의 습격'";
                case TileType.Festival: return "내 명소 중 제일 비싼 곳 기념품값 2배\n(명소가 없으면 여비 +50)";
                case TileType.MomCard: return "엄마카드 한 장을 뽑아요";
                case TileType.Cook: return "타이밍 요리 미니게임\n노릇할 때 꺼내면 +150";
            }
            return "";
        }
    }
}
