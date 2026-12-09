using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Okan
{
    // 화면 위에 띄우는 미니게임들 (요리 타이밍, 시장 흥정 뽑기, 룰렛)
    public class Minigames : MonoBehaviour
    {
        public GameUI UI;

        Image MakeFrame(string title, Color accent, float w, float h, out RectTransform body)
        {
            var dim = UIKit.Panel(UI.Popup, "MiniDim", new Color(0, 0, 0, 0.45f), false);
            dim.rectTransform.Stretch();
            var card = UIKit.Panel(dim.transform, "Mini", UIKit.Paper);
            card.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(w, h));
            UIKit.AddShadow(card, 8);
            var head = UIKit.Panel(card.transform, "Head", accent);
            head.rectTransform.anchorMin = new Vector2(0, 1); head.rectTransform.anchorMax = new Vector2(1, 1); head.rectTransform.pivot = new Vector2(0.5f, 1);
            head.rectTransform.sizeDelta = new Vector2(0, 72); head.rectTransform.anchoredPosition = Vector2.zero;
            var t = UIKit.Label(head.transform, title, 34, Color.white); t.rectTransform.Stretch(); t.fontStyle = FontStyle.Bold;
            body = UIKit.Rect(card.transform, "Body");
            body.anchorMin = Vector2.zero; body.anchorMax = Vector2.one; body.offsetMin = new Vector2(24, 24); body.offsetMax = new Vector2(-24, -84);
            return dim;
        }

        // ── 요리: 노릇할 때 꺼내기 ──
        public IEnumerator Cooking(bool odeng, bool ai, Ref<int> reward)
        {
            string food = odeng ? "어묵 꼬치" : "타코야키";
            var dim = MakeFrame($"요리 미니게임 · {food}", new Color(0.95f, 0.55f, 0.2f), 760, 520, out var body);
            var guide = UIKit.Label(body, ai ? "컴퓨터가 요리 중…" : "노릇해지면 누르세요! (Space / 클릭)", 26, UIKit.Ink);
            guide.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(700, 40));
            // 음식 그림 (원형 이미지 색 변화)
            var items = new List<Image>();
            int n = odeng ? 3 : 6;
            for (int i = 0; i < n; i++)
            {
                var im = UIKit.Panel(body, "Food", Color.white);
                im.sprite = odeng ? UIKit.Round : UIKit.Circle;
                im.type = Image.Type.Simple;
                Vector2 pos = odeng ? new Vector2(0, 30 - i * 62 + 60) : new Vector2(-150 + (i % 3) * 150, (i / 3) * -110 + 50);
                Vector2 size = odeng ? new Vector2(200, 52) : new Vector2(110, 110);
                im.rectTransform.Place(new Vector2(0.5f, 0.5f), pos, size);
                items.Add(im);
            }
            if (odeng)
            {
                var stick = UIKit.Panel(body, "Stick", new Color(0.8f, 0.65f, 0.4f), false);
                stick.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(10, 260));
                stick.transform.SetAsFirstSibling();
            }
            // 게이지
            var bar = UIKit.Panel(body, "Bar", new Color(0.85f, 0.82f, 0.78f));
            bar.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(620, 40));
            float okA = 0.42f, okB = 0.80f, pA = 0.56f, pB = 0.68f;
            var ok = UIKit.Panel(bar.transform, "Ok", new Color(0.98f, 0.78f, 0.35f), false);
            ok.rectTransform.anchorMin = new Vector2(okA, 0); ok.rectTransform.anchorMax = new Vector2(okB, 1); ok.rectTransform.offsetMin = ok.rectTransform.offsetMax = Vector2.zero;
            var pf = UIKit.Panel(bar.transform, "Perfect", new Color(0.95f, 0.5f, 0.15f), false);
            pf.rectTransform.anchorMin = new Vector2(pA, 0); pf.rectTransform.anchorMax = new Vector2(pB, 1); pf.rectTransform.offsetMin = pf.rectTransform.offsetMax = Vector2.zero;
            var marker = UIKit.Panel(bar.transform, "Marker", UIKit.Ink, false);
            marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(0, 0.5f);
            marker.rectTransform.sizeDelta = new Vector2(8, 60);
            var lbl = UIKit.Label(body, "덜 익음          노릇!          탐", 20, new Color(0.4f, 0.35f, 0.3f));
            lbl.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(620, 30));

            float speed = Random.Range(0.36f, 0.46f);
            float aiStop = ai ? Pick(new[] { 0.62f, 0.5f, 0.75f, 0.3f }, new[] { 0.35f, 0.3f, 0.2f, 0.15f }) : 2f;
            float x = 0; bool stopped = false;
            yield return null;
            while (!stopped)
            {
                x += Time.deltaTime * speed;
                if (x >= 1f) { x = 1f; stopped = true; }
                if (!ai && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0))) stopped = true;
                if (ai && x >= aiStop) stopped = true;
                marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(x, 0.5f);
                Color raw = odeng ? new Color(0.97f, 0.93f, 0.82f) : new Color(0.98f, 0.9f, 0.75f);
                Color gold = odeng ? new Color(0.9f, 0.68f, 0.35f) : new Color(0.82f, 0.52f, 0.22f);
                Color burnt = new Color(0.25f, 0.17f, 0.12f);
                Color c = x < 0.62f ? Color.Lerp(raw, gold, x / 0.62f) : Color.Lerp(gold, burnt, (x - 0.62f) / 0.38f);
                foreach (var im in items) im.color = c;
                yield return null;
            }
            string res;
            if (x >= pA && x <= pB) { reward.v = 150; res = "대성공! 딱 노릇 +150"; }
            else if (x >= okA && x <= okB) { reward.v = 80; res = "성공! 조금 " + (x < pA ? "이르지만" : "늦었지만") + " +80"; }
            else { reward.v = 30; res = (x < okA ? "덜 익음…" : "탔다…") + " +30"; }
            guide.text = "<b>" + res + "</b>";
            guide.fontSize = 34;
            yield return new WaitForSeconds(1.3f);
            Destroy(dim.gameObject);
        }

        static float Pick(float[] vals, float[] w)
        {
            float r = Random.value, acc = 0;
            for (int i = 0; i < vals.Length; i++) { acc += w[i]; if (r <= acc) return vals[i]; }
            return vals[vals.Length - 1];
        }

        // ── 시장 흥정 뽑기: 바구니 12개 ──
        public IEnumerator Basket(bool ai, Ref<int> reward, Ref<string> foodName)
        {
            string[] foods = { "도미", "어묵", "떡", "귤" };
            int[] vals = { 150, 100, 70, 40 };
            Color[] cols = { new Color(0.95f, 0.45f, 0.45f), new Color(0.95f, 0.8f, 0.5f), new Color(0.95f, 0.95f, 0.95f), new Color(1f, 0.62f, 0.2f) };
            var deck = new List<int>();
            for (int f = 0; f < 4; f++) for (int k = 0; k < 3; k++) deck.Add(f);
            for (int i = 0; i < deck.Count; i++) { int j = Random.Range(i, deck.Count); (deck[i], deck[j]) = (deck[j], deck[i]); }

            var dim = MakeFrame("시장 흥정 뽑기", new Color(0.3f, 0.65f, 0.45f), 860, 600, out var body);
            var guide = UIKit.Label(body, ai ? "컴퓨터가 바구니를 뒤집는 중…" : "바구니를 하나씩 뒤집어요. 같은 음식 3개가 먼저 나오면 그 값을 받아요!\n<size=20>도미 150 · 어묵 100 · 떡 70 · 귤 40   (클릭 / Space)</size>", 24, UIKit.Ink);
            guide.rectTransform.Place(new Vector2(0.5f, 1), Vector2.zero, new Vector2(800, 70));
            var counts = new int[4];
            var opened = new bool[12];
            var btns = new Image[12];
            int clicked = -1;
            for (int i = 0; i < 12; i++)
            {
                int idx = i;
                var b = UIKit.Button(body, "?", new Color(0.72f, 0.52f, 0.32f), () => { if (!ai && !opened[idx]) clicked = idx; }, 40);
                btns[i] = b.GetComponent<Image>();
                btns[i].rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-270 + (i % 4) * 180, 75 - (i / 4) * 112), new Vector2(160, 100));
            }
            var tally = UIKit.Label(body, "", 22, UIKit.Ink);
            tally.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, -4), new Vector2(800, 34));
            int winner = -1;
            yield return null;
            while (winner < 0)
            {
                int pick = -1;
                if (ai)
                {
                    yield return new WaitForSeconds(0.45f);
                    var closed = new List<int>(); for (int i = 0; i < 12; i++) if (!opened[i]) closed.Add(i);
                    pick = closed[Random.Range(0, closed.Count)];
                }
                else
                {
                    if (clicked >= 0) { pick = clicked; clicked = -1; }
                    else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                    {
                        var closed = new List<int>(); for (int i = 0; i < 12; i++) if (!opened[i]) closed.Add(i);
                        pick = closed[Random.Range(0, closed.Count)];
                    }
                }
                if (pick >= 0)
                {
                    opened[pick] = true;
                    int f = deck[pick];
                    counts[f]++;
                    btns[pick].color = cols[f];
                    btns[pick].GetComponentInChildren<Text>().text = $"<b>{foods[f]}</b>\n<size=22>{vals[f]}</size>";
                    btns[pick].GetComponentInChildren<Text>().color = UIKit.Ink;
                    btns[pick].GetComponentInChildren<Text>().fontSize = 32;
                    tally.text = $"도미 {counts[0]} · 어묵 {counts[1]} · 떡 {counts[2]} · 귤 {counts[3]}";
                    if (counts[f] >= 3) winner = f;
                }
                yield return null;
            }
            reward.v = vals[winner]; foodName.v = foods[winner];
            guide.text = $"<b>{foods[winner]} 3개! +{vals[winner]}</b>";
            guide.fontSize = 36;
            yield return new WaitForSeconds(1.4f);
            Destroy(dim.gameObject);
        }

        // ── 룰렛 (6칸) ──
        public IEnumerator Roulette(string title, string[] slots, bool ai, Ref<int> result)
        {
            var dim = MakeFrame(title, new Color(0.6f, 0.4f, 0.85f), 900, 440, out var body);
            var guide = UIKit.Label(body, ai ? "컴퓨터가 룰렛을 돌려요…" : "Space / 클릭으로 멈춰요!", 26, UIKit.Ink);
            guide.rectTransform.Place(new Vector2(0.5f, 1), Vector2.zero, new Vector2(800, 40));
            var cells = new Image[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                cells[i] = UIKit.Panel(body, "Slot", new Color(0.92f, 0.88f, 0.98f));
                cells[i].rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-340 + (i % 3) * 340 * 1f, 40 - (i / 3) * 120) * new Vector2(1, 1), new Vector2(260, 100));
                cells[i].rectTransform.anchoredPosition = new Vector2(-280 + (i % 3) * 280, 20 - (i / 3) * 115);
                var t = UIKit.Label(cells[i].transform, slots[i], 24, UIKit.Ink); t.rectTransform.Stretch(6);
            }
            int cur = 0; float interval = 0.06f, timer = 0; bool stopping = false; float slow = 0;
            int target = Random.Range(0, slots.Length);
            float aiTime = 1.4f, t0 = 0;
            yield return null;
            while (true)
            {
                t0 += Time.deltaTime;
                if (!stopping && ((!ai && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0))) || (ai && t0 > aiTime))) stopping = true;
                timer += Time.deltaTime;
                if (timer >= interval)
                {
                    timer = 0;
                    cur = (cur + 1) % slots.Length;
                    for (int i = 0; i < cells.Length; i++) cells[i].color = i == cur ? new Color(0.98f, 0.8f, 0.3f) : new Color(0.92f, 0.88f, 0.98f);
                    if (stopping)
                    {
                        slow += 1; interval *= 1.22f;
                        if (slow > 8 && cur == target) break;
                    }
                }
                yield return null;
            }
            result.v = cur;
            cells[cur].rectTransform.localScale = Vector3.one * 1.1f;
            guide.text = "<b>" + slots[cur].Replace("\n", " ") + "</b>";
            guide.fontSize = 34;
            yield return new WaitForSeconds(1.2f);
            Destroy(dim.gameObject);
        }
    }
}
