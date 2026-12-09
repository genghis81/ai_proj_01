using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Okan
{
    public class PlayerState
    {
        public CharDef ch;
        public bool isAI;
        public int money, pos, moveBonus, tollReceived;
        public bool skipTurn, oneDie, parasol, spaVisited, discountNext, extraRoll;
        public bool raidOrTake, ateTako, ateOdeng, ferryUsed, letterSent;
        public readonly HashSet<int> visited = new HashSet<int>();
        public readonly bool[] goals = new bool[3];
    }

    public class TileState { public int owner = -1, level, invested; }

    public class GameManager : MonoBehaviour
    {
        // 다시 하기용
        static int _restartChar = -1, _restartRounds = 10;

        public BoardView Board;
        public GameUI UI;
        public Minigames Mini;
        public PortraitStudio Studio;

        public PlayerState[] Players = new PlayerState[2];
        public TileState[] TileStates = new TileState[20];
        public int Human, Current, Round = 1, MaxRound = 10;
        public float Gauge;
        public int FestivalTile = -1;
        bool _gameOver; int _loser = -1;
        bool _pickingTile; int _pickedTile = -1; HashSet<int> _pickable;
        bool _inGame;

        // 자동 테스트 모드 (-autotest): 양쪽 모두 컴퓨터가 두고 스크린샷을 남김
        public static bool AutoTest;
        static int _autoPick = 0;
        static string _shotDir;
        int _shotNo;

        static readonly string[] ActNames = { "1막 첫인사", "2막 땅 경쟁", "3막 뒤집기", "4막 막판" };

        void Start()
        {
            Application.targetFrameRate = 60;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-autotest") AutoTest = true;
                if (args[i] == "-pick" && i + 1 < args.Length) int.TryParse(args[i + 1], out _autoPick);
                if (args[i] == "-shots" && i + 1 < args.Length) _shotDir = args[i + 1];
            }
            UIKit.Font = Resources.Load<Font>("Fonts/NotoSansCJKkr-Medium");
            Board = new GameObject("Board").AddComponent<BoardView>();
            Board.Build();
            Studio = new GameObject("Studio").AddComponent<PortraitStudio>();
            Studio.Board = Board;
            UI = gameObject.AddComponent<GameUI>();
            UI.Studio = Studio; UI.Cam = Board.Cam;
            UI.Init();
            Mini = gameObject.AddComponent<Minigames>();
            Mini.UI = UI;
            for (int i = 0; i < 20; i++) TileStates[i] = new TileState();
            Board.OnTileClicked = OnTileClicked;
            StartCoroutine(Flow());
            if (AutoTest) { Time.timeScale = 2.5f; StartCoroutine(Shots()); }
        }

        IEnumerator Shots()
        {
            if (string.IsNullOrEmpty(_shotDir)) _shotDir = Application.persistentDataPath;
            System.IO.Directory.CreateDirectory(_shotDir);
            while (true)
            {
                yield return new WaitForSecondsRealtime(_shotNo < 3 ? 1.5f : 3.5f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(_shotDir, $"shot_{_shotNo++:000}.png"));
                if (_shotNo > 120) Application.Quit();
            }
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { _restartChar = -1; SceneManager.LoadScene(0); }
        }

        void OnTileClicked(int t)
        {
            if (_pickingTile)
            {
                if (_pickable.Contains(t)) _pickedTile = t;
                return;
            }
            if (_inGame) UI.ShowTileInfo(this, t);
        }

        // ───────────────────────── 흐름 ─────────────────────────

        IEnumerator Flow()
        {
            int pick; int rounds;
            if (_restartChar >= 0) { pick = _restartChar; rounds = _restartRounds; }
            else
            {
                yield return Title();
                var sel = new Ref<int>(); var rr = new Ref<int>();
                yield return SelectScreen(sel, rr);
                pick = sel.v; rounds = rr.v;
            }
            _restartChar = pick; _restartRounds = rounds;
            SetupGame(pick, rounds);

            yield return Opening();
            yield return RuleCard();
            _inGame = true;
            UI.BuildHud(Players[Human].ch, Players[1 - Human].ch);
            UI.UpdateHud(this);

            int lastAct = -1;
            for (Round = 1; Round <= MaxRound && !_gameOver; Round++)
            {
                int act = ActIndex(Round);
                if (act != lastAct) { lastAct = act; UI.UpdateHud(this); yield return ActScene(act); }
                UI.Toast($"{Round} 라운드 시작", new Color(0.35f, 0.3f, 0.5f, 0.9f), 1.4f);
                for (int p = 0; p < 2 && !_gameOver; p++)
                {
                    Current = p;
                    UI.UpdateHud(this);
                    yield return TakeTurn(p);
                    UI.UpdateHud(this);
                }
            }
            Round = Mathf.Min(Round, MaxRound);
            _inGame = false;
            UI.ClearActions();
            yield return Ending();
        }

        void SetupGame(int pick, int rounds)
        {
            MaxRound = rounds;
            var me = GameData.Chars[pick];
            var opp = me.city == City.Busan ? GameData.Chars[2] : GameData.Chars[0];
            Human = me.city == City.Busan ? 0 : 1;
            var busan = Human == 0 ? me : opp; var osaka = Human == 0 ? opp : me;
            Players[0] = new PlayerState { ch = busan, isAI = Human != 0, money = GameData.StartMoney };
            Players[1] = new PlayerState { ch = osaka, isAI = Human != 1, money = GameData.StartMoney + GameData.SecondBonus };
            if (AutoTest) Players[0].isAI = Players[1].isAI = true;
            Board.SetupPieces(new[] { busan, osaka });
        }

        public int ActIndex(int round)
        {
            float f = (round - 1) / (float)MaxRound;
            if (f < 0.2f) return 0;
            if (f < 0.5f) return 1;
            if (f < 0.8f) return 2;
            return 3;
        }

        public string ActName() => ActNames[ActIndex(Mathf.Clamp(Round, 1, MaxRound))];

        // ───────────────────────── 화면들 ─────────────────────────

        IEnumerator Title()
        {
            bool go = false;
            var root = UIKit.Rect(UI.Popup, "Title").Stretch();
            var dim = UIKit.Panel(root, "Dim", new Color(0.1f, 0.06f, 0.04f, 0.35f), false); dim.rectTransform.Stretch();
            var title = UIKit.Label(root, "오캉과 엄마", 120, Color.white);
            title.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1200, 160)); title.fontStyle = FontStyle.Bold;
            UIKit.AddOutline(title, new Color(0.75f, 0.25f, 0.15f), 5); UIKit.AddShadow(title, 8);
            var sub = UIKit.Label(root, "オカンとオンマ · 부산 ↔ 오사카 여행 보드게임", 40, Color.white);
            sub.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1200, 60));
            UIKit.AddOutline(sub, new Color(0, 0, 0, 0.5f), 2);
            var desc = UIKit.Label(root, "자식들 혼사 문제로 맞붙은 두 엄마. 더 부자인 쪽이 신혼집 도시를 정한다!", 28, new Color(1, 0.95f, 0.85f));
            desc.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(1200, 50));
            UIKit.AddOutline(desc, new Color(0, 0, 0, 0.5f), 2);
            var b = UIKit.Button(root, "시작하기  <size=22>(Space)</size>", UIKit.Accent, () => go = true, 40);
            b.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(420, 96));
            UIKit.AddShadow(b.GetComponent<Image>(), 6);
            var foot = UIKit.Label(root, "데모 빌드 · 1대1 (나 vs 컴퓨터)", 22, new Color(1, 1, 1, 0.85f));
            foot.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(800, 40));
            yield return null;
            float at0 = 0;
            while (!go) { at0 += Time.unscaledDeltaTime; if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || (AutoTest && at0 > 2.5f)) go = true; yield return null; }
            Destroy(root.gameObject);
            yield return null;
        }

        IEnumerator SelectScreen(Ref<int> sel, Ref<int> rounds)
        {
            int focus = 0; int roundIdx = 0; int[] roundOpts = { 10, 20, 30 };
            bool confirm = false;
            var root = UIKit.Rect(UI.Popup, "Select").Stretch();
            var dim = UIKit.Panel(root, "Dim", new Color(0.12f, 0.08f, 0.06f, 0.55f), false); dim.rectTransform.Stretch();
            var head = UIKit.Label(root, "말 고르기: 4명, 저마다 특기 하나", 52, Color.white);
            head.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(1400, 80)); head.fontStyle = FontStyle.Bold;
            UIKit.AddShadow(head, 4);
            var note = UIKit.Label(root, "내가 한 명을 고르면, 반대편 도시의 엄마를 컴퓨터가 맡습니다.", 26, new Color(1, 0.92f, 0.8f));
            note.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -108), new Vector2(1400, 40));
            var cards = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                int idx = i; var ch = GameData.Chars[i];
                var b = UIKit.Button(root, "", new Color(1, 0.97f, 0.9f), () => { if (focus == idx) confirm = true; focus = idx; });
                cards[i] = b.GetComponent<Image>();
                cards[i].rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-540 + i * 360, 20), new Vector2(330, 540));
                UIKit.Clear(b.transform);
                var band = UIKit.Panel(b.transform, "Band", ch.color);
                band.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(330, 64));
                var nm = UIKit.Label(band.transform, ch.name, 32, Color.white); nm.rectTransform.Stretch(); nm.fontStyle = FontStyle.Bold;
                var city = UIKit.Label(b.transform, (ch.city == City.Busan ? "부산" : "오사카") + (ch.isMom ? "" : (ch.id == 1 ? " · 부산 엄마 아들" : " · 오캉 딸")), 22, new Color(0.4f, 0.35f, 0.3f));
                city.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(320, 30));
                var ri = UIKit.Rect(b.transform, "Art").Place(new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(240, 315)).gameObject.AddComponent<RawImage>();
                ri.texture = Studio.Get(ch.model, true); ri.raycastTarget = false;
                var sk = UIKit.Label(b.transform, $"<b>{ch.skillName}</b>\n<size=21>{ch.skillDesc}</size>", 26, UIKit.Ink);
                sk.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(310, 100));
            }
            var roundBtns = new Image[3];
            var rl = UIKit.Label(root, "라운드", 28, Color.white, TextAnchor.MiddleRight);
            rl.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(-330, 50), new Vector2(140, 60));
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var b = UIKit.Button(root, roundOpts[i] + "R", Color.white, () => roundIdx = idx, 30, UIKit.Ink);
                roundBtns[i] = b.GetComponent<Image>();
                roundBtns[i].rectTransform.Place(new Vector2(0.5f, 0), new Vector2(-210 + i * 120, 50), new Vector2(108, 60));
            }
            var go = UIKit.Button(root, "이 말로 시작 <size=20>(Space)</size>", UIKit.Accent, () => confirm = true, 32);
            go.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(260, 44), new Vector2(380, 72));
            yield return null;
            float at1 = 0;
            if (AutoTest) focus = _autoPick;
            while (!confirm)
            {
                at1 += Time.unscaledDeltaTime;
                if (AutoTest && at1 > 3f) confirm = true;
                if (Input.GetKeyDown(KeyCode.RightArrow)) focus = (focus + 1) % 4;
                if (Input.GetKeyDown(KeyCode.LeftArrow)) focus = (focus + 3) % 4;
                if (Input.GetKeyDown(KeyCode.UpArrow)) roundIdx = (roundIdx + 1) % 3;
                if (Input.GetKeyDown(KeyCode.DownArrow)) roundIdx = (roundIdx + 2) % 3;
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) confirm = true;
                for (int i = 0; i < 4; i++)
                {
                    cards[i].rectTransform.localScale = Vector3.one * (i == focus ? 1.05f : 0.94f);
                    cards[i].color = i == focus ? Color.white : new Color(0.85f, 0.82f, 0.78f);
                    Studio.SetSpin(GameData.Chars[i].model, i == focus ? 60 : 0);
                }
                for (int i = 0; i < 3; i++) roundBtns[i].color = i == roundIdx ? new Color(1f, 0.85f, 0.4f) : Color.white;
                yield return null;
            }
            for (int i = 0; i < 4; i++) Studio.SetSpin(GameData.Chars[i].model, 0);
            sel.v = focus; rounds.v = roundOpts[roundIdx];
            Destroy(root.gameObject);
            yield return null;
        }

        CharDef Busan => GameData.Chars[0];
        CharDef Osaka => GameData.Chars[2];

        IEnumerator Opening()
        {
            yield return UI.Say(null, "부산의 아들 민준과 오사카의 딸 하즈키가 \"결혼하겠습니다!\"라고 선언했다.");
            yield return UI.Say(Busan, "오사카? 마, 그 먼 데까지 우리 아들을 보낸다꼬? 택도 없다!");
            yield return UI.Say(Osaka, "なに言うてんの! 우리 하즈키를 부산에? 신혼집은 당연히 오사카제!");
            yield return UI.Say(GameData.Chars[1], "엄마들… 그럼 이렇게 해요. 두 도시를 돌면서 여비를 더 많이 불린 쪽이 신혼집을 정하는 걸로!");
            yield return UI.Say(GameData.Chars[3], "공평하게 한 판! 둘 다 약속이에요?");
        }

        IEnumerator RuleCard()
        {
            var me = Players[Human];
            string body =
                $"<b>출발</b>  여비 1,000으로 시작 (두 번째로 움직이는 오사카 쪽은 +250)\n" +
                $"<b>할 일</b>  명소를 여비로 찜하고 키우기. 상대가 내 명소에 서면 기념품값을 받아요\n" +
                $"<b>승리</b>  마지막 라운드가 끝났을 때 총자산(여비 + 명소 값)이 많으면 승리\n" +
                $"<b>패배</b>  기념품값을 못 내면 파산 = 바로 패배 (모자라면 명소를 급매로 먼저 팔아요)\n\n" +
                $"나: <color=#{UIKit.Hex(me.ch.color)}><b>{me.ch.name}</b></color> ({(Human == 0 ? "먼저" : "두 번째로")} 움직여요) · {MaxRound}라운드";
            yield return UI.Card("이기는 법, 지는 법", body, "게임 시작");
        }

        IEnumerator ActScene(int act)
        {
            var me = Players[Human].ch;
            UI.Toast(ActNames[act], new Color(0.75f, 0.3f, 0.2f, 0.92f), 2.4f);
            switch (act)
            {
                case 0:
                    yield return UI.Say(Busan, "반갑심더~ 근데 신혼집은 부산이 맞지예?", 2.2f);
                    yield return UI.Say(Osaka, "おおきに〜. 그건 해 봐야 아는 거 아이가?", 2.2f);
                    break;
                case 1:
                    yield return UI.Say(Osaka, "명소 하나라도 더 찜해야 해. 장사는 자리가 반이야!", 2.2f);
                    yield return UI.Say(Busan, "내 땅은 한 평도 못 준다. 시장 바닥에서 30년이다!", 2.2f);
                    break;
                case 2:
                    yield return UI.Say(Busan, "아직 안 끝났다. 지금부터 뒤집는 기다!", 2.2f);
                    yield return UI.Say(Osaka, "흥, 오사카 상인 근성 보여 줄게. ほな、いくで!", 2.2f);
                    break;
                default:
                    yield return UI.Say(GameData.Chars[1], "엄마들, 이제 막판이에요… 끝나면 다 같이 밥 먹어요.", 2.2f);
                    yield return UI.Say(GameData.Chars[3], "누가 이기든 원망 금지! 약속!", 2.2f);
                    yield return UI.Say(Players[1 - Human].ch, "…그래도 이기는 건 내다!", 1.8f);
                    break;
            }
        }

        IEnumerator Ending()
        {
            int a0 = TotalAsset(0), a1 = TotalAsset(1);
            int winner = _loser >= 0 ? 1 - _loser : (a0 >= a1 ? 0 : 1);
            var w = Players[winner];
            bool iWon = winner == Human;
            Board.LookCenter();
            Fx.Fireworks(14f);
            yield return new WaitForSeconds(0.6f);
            string reason = _loser >= 0 ? $"{Players[_loser].ch.name} 파산!" : "마지막 라운드 종료";
            yield return UI.Say(w.ch, w.ch.city == City.Busan ? "봤나? 신혼집은 부산이다! 우리 며느리 환영한데이~" : "ほら見てみ! 신혼집은 오사카! 사위 어서 와~", 2.6f);

            // 결과 화면
            var root = UIKit.Rect(UI.Popup, "Result").Stretch();
            var dim = UIKit.Panel(root, "Dim", new Color(0, 0, 0, 0.6f), false); dim.rectTransform.Stretch();
            var card = UIKit.Panel(root, "Card", UIKit.Paper);
            card.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100, 700));
            UIKit.AddShadow(card, 10);
            var head = UIKit.Label(card.transform, iWon ? "승리!" : "패배…", 64, iWon ? UIKit.Accent : new Color(0.4f, 0.4f, 0.5f));
            head.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(1000, 90)); head.fontStyle = FontStyle.Bold;
            var sub = UIKit.Label(card.transform, $"신혼집 판정 · {reason}", 30, UIKit.Ink);
            sub.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -108), new Vector2(1000, 44));
            for (int p = 0; p < 2; p++)
            {
                var pl = Players[p];
                var ri = UIKit.Rect(card.transform, "Art").Place(new Vector2(0.5f, 0.5f), new Vector2(p == 0 ? -330 : 330, 70), new Vector2(210, 276)).gameObject.AddComponent<RawImage>();
                ri.texture = Studio.Get(pl.ch.model, true);
                int done = pl.goals.Count(g => g);
                var info = UIKit.Label(card.transform, $"<color=#{UIKit.Hex(pl.ch.color)}><b>{pl.ch.name}</b></color>{(p == Human ? " (나)" : "")}\n총자산 <b>{GameData.Money(TotalAsset(p))}</b>\n<size=22>여비 {GameData.Money(pl.money)} · 명소 {OwnedCount(p)}곳 · 목표 {done}/3</size>", 28, UIKit.Ink);
                info.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(p == 0 ? -330 : 330, -150), new Vector2(420, 120));
            }
            string city = w.ch.city == City.Busan ? "부산" : "오사카";
            var stampText = UIKit.Label(card.transform, $"신혼집\n<size=64>{city}</size>", 40, new Color(0.85f, 0.12f, 0.12f));
            stampText.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(300, 220)); stampText.fontStyle = FontStyle.Bold;
            var ring = UIKit.Panel(card.transform, "Ring", new Color(0.85f, 0.12f, 0.12f, 0.12f));
            ring.sprite = UIKit.Circle; ring.type = Image.Type.Simple;
            ring.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(260, 260));
            UIKit.AddOutline(ring, new Color(0.85f, 0.12f, 0.12f), 4);
            ring.transform.SetSiblingIndex(stampText.transform.GetSiblingIndex());
            var tail = UIKit.Label(card.transform, "진짜 결말은 극장에서!  영화 『オカンとオンマ』", 24, new Color(0.45f, 0.4f, 0.35f));
            tail.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 104), new Vector2(1000, 36));
            bool again = false, toTitle = false;
            var b1 = UIKit.Button(card.transform, "다시 하기 <size=20>(Space)</size>", UIKit.Accent, () => again = true, 30);
            b1.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(-150, 24), new Vector2(280, 70));
            var b2 = UIKit.Button(card.transform, "타이틀", new Color(0.55f, 0.52f, 0.5f), () => toTitle = true, 30);
            b2.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(150, 24), new Vector2(280, 70));
            // 도장 연출
            float k = 0;
            while (k < 0.45f)
            {
                k += Time.deltaTime; float s = Mathf.Lerp(2.6f, 1f, Mathf.SmoothStep(0, 1, k / 0.45f));
                stampText.rectTransform.localScale = ring.rectTransform.localScale = Vector3.one * s;
                stampText.rectTransform.localRotation = ring.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-35, -12, k / 0.45f));
                yield return null;
            }
            float at2 = 0;
            while (!again && !toTitle)
            {
                at2 += Time.unscaledDeltaTime;
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) again = true;
                if (AutoTest && at2 > 5f) { Debug.Log("AUTOTEST DONE"); Application.Quit(); yield break; }
                yield return null;
            }
            if (toTitle) _restartChar = -1;
            SceneManager.LoadScene(0);
        }

        // ───────────────────────── 턴 ─────────────────────────

        IEnumerator TakeTurn(int p)
        {
            var pl = Players[p];
            Board.LookAtTile(pl.pos);
            if (pl.skipTurn)
            {
                pl.skipTurn = false;
                UI.Toast($"{pl.ch.name}: 온천에서 푹 쉬는 중… (한 턴 쉼)", null, 1.8f);
                yield return new WaitForSeconds(1.2f);
                yield break;
            }
            int doubles = 0;
            while (true)
            {
                string extra = pl.oneDie ? "잔소리 폭탄! 이번엔 주사위 1개만 굴려요" : (pl.moveBonus != 0 ? $"다음 이동 {pl.moveBonus:+0;-0}칸" : null);
                yield return UI.WaitGo(pl.isAI, pl.ch, p == Human ? extra : null);
                bool single = pl.oneDie; pl.oneDie = false;
                int a = Random.Range(1, 7), b = single ? 0 : Random.Range(1, 7);
                yield return Board.RollDice(a, single ? a : b, single);
                int steps = a + b + pl.moveBonus;
                if (pl.moveBonus != 0) UI.Toast($"자식 깜짝 방문 효과로 {pl.moveBonus:+0;-0}칸", null, 1.5f);
                pl.moveBonus = 0;
                steps = Mathf.Max(1, steps);
                UI.FloatText(new Vector3(0, 1.8f, 0), single ? $"{a}" : (a == b ? $"{a} + {b} 더블!" : $"{a} + {b} = {a + b}"), Color.white);
                yield return new WaitForSeconds(0.35f);
                yield return Move(p, steps);
                Board.HideDice();
                yield return Resolve(p);
                CheckGoals();
                yield return CheckGauge();
                UI.UpdateHud(this);
                if (_gameOver) yield break;
                if (pl.skipTurn) yield break;
                if (pl.extraRoll) { pl.extraRoll = false; UI.Toast("한 번 더 굴려요!", null, 1.5f); continue; }
                if (!single && a == b && doubles < 2) { doubles++; UI.Toast("더블! 한 번 더 굴려요", new Color(0.2f, 0.5f, 0.8f, 0.9f), 1.5f); continue; }
                break;
            }
            yield return new WaitForSeconds(0.25f);
        }

        IEnumerator Move(int p, int steps)
        {
            var pl = Players[p];
            int from = pl.pos;
            yield return Board.MovePiece(p, from, steps, _ => PassStart(p));
            pl.pos = (from + steps) % 20;
            if (pl.pos == 0) PassStart(p);
            Board.LookAtTile(pl.pos);
        }

        void PassStart(int p)
        {
            Players[p].money += GameData.PassStartBonus;
            UI.FloatText(Board.TileWorld(0), "출발 용돈 +150", new Color(0.3f, 0.85f, 0.4f));
            UI.UpdateHud(this);
        }

        IEnumerator Resolve(int p)
        {
            var pl = Players[p];
            var def = GameData.Tiles[pl.pos];
            switch (def.type)
            {
                case TileType.Landmark: yield return LandLandmark(p, pl.pos); break;
                case TileType.MomCard: yield return MomCard(p); break;
                case TileType.Spa:
                    pl.skipTurn = true;
                    if (!pl.spaVisited) { pl.spaVisited = true; pl.parasol = true; UI.Toast($"{pl.ch.name}: 온천 도착! 양산을 챙겼어요 (습격 1회 막기)", null, 2.2f); }
                    else UI.Toast($"{pl.ch.name}: 온천 도착! 다음 턴은 쉬어요", null, 2f);
                    yield return new WaitForSeconds(0.8f);
                    break;
                case TileType.Cook:
                    {
                        bool odeng = pl.pos == 7;
                        if (odeng) pl.ateOdeng = true; else pl.ateTako = true;
                        var r = new Ref<int>();
                        yield return Mini.Cooking(odeng, pl.isAI, r);
                        Earn(p, r.v, odeng ? "어묵 꼬치" : "타코야키");
                        break;
                    }
                case TileType.Ferry: yield return Ferry(p); break;
                case TileType.Festival:
                    {
                        int best = -1, bestToll = -1;
                        for (int i = 0; i < 20; i++) if (TileStates[i].owner == p) { int t = BaseToll(i); if (t > bestToll) { bestToll = t; best = i; } }
                        if (best < 0) { Earn(p, 50, "동네 잔치"); UI.Toast("명소가 없어 잔치 음식만 얻어 왔어요 +50", null, 2f); }
                        else
                        {
                            int old = FestivalTile; FestivalTile = best;
                            if (old >= 0) RefreshTile(old);
                            RefreshTile(best);
                            UI.Toast($"동네 잔치! {GameData.Tiles[best].name} 기념품값 2배", new Color(0.9f, 0.5f, 0.1f, 0.92f), 2.2f);
                        }
                        yield return new WaitForSeconds(0.8f);
                        break;
                    }
                case TileType.Start: break;
            }
        }

        // ───────────────────────── 명소 ─────────────────────────

        int BuyCost(int p, int tile, int level)
        {
            var def = GameData.Tiles[tile];
            float c = def.price * (1 + 0.5f * (level - 1));
            if (Players[p].ch.id == 0) c *= 0.9f;          // 부산 엄마: 흥정 9할
            if (Players[p].discountNext) c *= 0.7f;         // 엄마카드 흥정
            return Mathf.RoundToInt(c);
        }

        int UpgradeCost(int tile) => Mathf.RoundToInt(GameData.Tiles[tile].price * 0.5f);

        int TakeoverCost(int p, int tile)
        {
            float c = TileStates[tile].invested * 1.5f;
            if (Players[p].discountNext) c *= 0.7f;
            return Mathf.RoundToInt(c);
        }

        int BaseToll(int tile)
        {
            var ts = TileStates[tile];
            if (ts.owner < 0) return 0;
            return Mathf.RoundToInt(GameData.Tiles[tile].price * GameData.TollRate[ts.level]);
        }

        public bool HasSister(int owner, int tile)
        {
            int s = GameData.Tiles[tile].sister; if (s < 0) return false;
            return GameData.SisterSets[s].All(i => TileStates[i].owner == owner);
        }

        public bool HasLine(int owner, int tile)
        {
            int l = GameData.Tiles[tile].line; if (l < 0) return false;
            return GameData.Lines[l].All(i => TileStates[i].owner == owner);
        }

        public int Toll(int tile, int payer)
        {
            var ts = TileStates[tile];
            if (ts.owner < 0 || ts.owner == payer) return 0;
            float t = BaseToll(tile);
            if (HasSister(ts.owner, tile)) t *= 2;
            if (HasLine(ts.owner, tile)) t *= 2;
            if (FestivalTile == tile) t *= 2;
            if (Players[ts.owner].ch.id == 2) t *= 1.1f;   // 오캉: 장사 수완
            if (Players[payer].ch.id == 3) t *= 0.9f;      // 하즈키: 통역 흥정
            return Mathf.RoundToInt(t);
        }

        public int MaxTollAgainst(int payer)
        {
            int m = 0; for (int i = 0; i < 20; i++) if (TileStates[i].owner == 1 - payer) m = Mathf.Max(m, Toll(i, payer));
            return m;
        }

        public int TotalAsset(int p)
        {
            if (Players[p] == null) return 0;
            int s = Players[p].money;
            for (int i = 0; i < 20; i++) if (TileStates[i].owner == p) s += TileStates[i].invested;
            return s;
        }

        public int OwnedCount(int p) { int n = 0; for (int i = 0; i < 20; i++) if (TileStates[i].owner == p) n++; return n; }

        void RefreshTile(int t)
        {
            var ts = TileStates[t];
            Board.SetBuilding(t, ts.owner < 0 ? 0 : ts.level, ts.owner < 0 ? Color.white : Players[ts.owner].ch.color, FestivalTile == t && ts.owner >= 0);
        }

        IEnumerator LandLandmark(int p, int tile)
        {
            var pl = Players[p];
            var def = GameData.Tiles[tile];
            var ts = TileStates[tile];
            if (!pl.visited.Contains(tile))
            {
                pl.visited.Add(tile);
                if (pl.ch.id == 1) Earn(p, 20, "측량 수당");
            }
            Board.LookAtTile(tile);

            if (ts.owner < 0)
            {
                var opts = new List<Opt>();
                for (int lv = 1; lv <= 3; lv++)
                {
                    int c = BuyCost(p, tile, lv);
                    opts.Add(new Opt(GameData.LevelName[lv], $"{c}\n기념품 {Mathf.RoundToInt(def.price * GameData.TollRate[lv])}", pl.money >= c) { key = KeyCode.Alpha0 + lv });
                }
                opts.Add(new Opt("지나가기", "") { color = new Color(0.55f, 0.52f, 0.5f), key = KeyCode.Alpha4 });
                string disc = (pl.ch.id == 0 ? " · 흥정 9할" : "") + (pl.discountNext ? " · 흥정 카드 30%" : "");
                var r = new Ref<int>();
                yield return UI.Choose($"{def.name} 찜하기", $"빈 명소예요. 처음 단계를 골라 바로 열 수 있어요.{disc}", opts, r, pl.isAI, pl.isAI ? AiBuy(p, tile) : 0, pl.ch);
                if (r.v < 3)
                {
                    int lv = r.v + 1; int cost = BuyCost(p, tile, lv);
                    pl.money -= cost; pl.discountNext = false;
                    ts.owner = p; ts.level = lv; ts.invested = cost;
                    RefreshTile(tile);
                    UI.FloatText(Board.TileWorld(tile), $"-{cost}", new Color(1f, 0.45f, 0.35f));
                    Quip(p, "buy");
                    if (def.city != pl.ch.city) { AddGauge(15); UI.Toast($"{pl.ch.name}, 상대 도시에 깃발 꽂기!", null, 1.6f); }
                    yield return new WaitForSeconds(0.5f);
                    yield return SetCheck(p, tile, true);
                }
            }
            else if (ts.owner == p)
            {
                if (HasSister(p, tile) || HasLine(p, tile)) yield return Roulette(p, "보너스 룰렛! (세트 명소)");
                if (_gameOver) yield break;
                if (ts.level < 4)
                {
                    int cost = UpgradeCost(tile);
                    var opts = new List<Opt> {
                        new Opt($"키우기 → {GameData.LevelName[ts.level + 1]}", $"{cost} (기념품 {Mathf.RoundToInt(def.price * GameData.TollRate[ts.level + 1])})", pl.money >= cost) { key = KeyCode.Alpha1 },
                        new Opt("지나가기", null) { color = new Color(0.55f, 0.52f, 0.5f), key = KeyCode.Alpha2 }
                    };
                    var r = new Ref<int>();
                    yield return UI.Choose($"내 명소 · {def.name}", $"지금 {GameData.LevelName[ts.level]}. 가격의 절반을 내고 한 단계 올려요.", opts, r, pl.isAI, pl.isAI ? AiUpgrade(p, tile) : 0, pl.ch);
                    if (r.v == 0)
                    {
                        pl.money -= cost; ts.level++; ts.invested += cost;
                        RefreshTile(tile);
                        UI.FloatText(Board.TileWorld(tile), $"{GameData.LevelName[ts.level]}!", new Color(1f, 0.85f, 0.3f));
                    }
                }
                else UI.Toast($"{def.name}은(는) 이미 명가예요!", null, 1.5f);
            }
            else
            {
                int o = ts.owner;
                int toll = Toll(tile, p);
                bool canTake = ts.level < 4;
                int tcost = TakeoverCost(p, tile);
                var opts = new List<Opt>();
                opts.Add(new Opt("기념품값 내기", $"{toll}") { color = new Color(0.55f, 0.52f, 0.5f), key = KeyCode.Alpha1 });
                opts.Add(new Opt("인수하기", canTake ? $"{tcost} (상대가 들인 돈 ×1.5)" : "명가는 못 뺏어요", canTake && pl.money >= tcost) { key = KeyCode.Alpha2 });
                string mult = (HasSister(o, tile) ? " · 자매 세트 2배" : "") + (HasLine(o, tile) ? " · 라인 독점 2배" : "") + (FestivalTile == tile ? " · 잔치 2배" : "");
                var r = new Ref<int>();
                yield return UI.Choose($"상대 명소 · {def.name} ({GameData.LevelName[ts.level]})", $"{Players[o].ch.name}의 명소예요. 기념품값을 내거나 통째로 인수해요.{mult}", opts, r, pl.isAI, pl.isAI ? AiTakeover(p, tile, toll, tcost) : 0, pl.ch);
                if (r.v == 1)
                {
                    pl.money -= tcost; Players[o].money += tcost; pl.discountNext = false;
                    ts.owner = p; ts.invested = tcost;
                    if (FestivalTile == tile) FestivalTile = -1;
                    RefreshTile(tile);
                    pl.raidOrTake = true;
                    AddGauge(25);
                    UI.Toast($"{pl.ch.name}, {def.name} 인수! ({tcost})", new Color(0.8f, 0.3f, 0.2f, 0.92f), 2f);
                    Quip(p, "take");
                    yield return new WaitForSeconds(0.6f);
                    yield return SetCheck(p, tile, true);
                }
                else
                {
                    yield return Pay(p, o, toll, "기념품값");
                    Players[o].tollReceived += toll;
                    AddGauge(Mathf.Clamp(toll / 6f, 4, 30));
                    if (!_gameOver) Quip(p, "pay");
                }
            }
        }

        IEnumerator SetCheck(int p, int tile, bool announce)
        {
            if (HasSister(p, tile))
            {
                int s = GameData.Tiles[tile].sister;
                UI.Toast($"한일 자매 세트 완성! [{GameData.SisterNames[s]}] 기념품값 2배", new Color(0.55f, 0.3f, 0.75f, 0.93f), 2.6f);
                foreach (var i in GameData.SisterSets[s]) Board.Pulse(i);
                yield return new WaitForSeconds(0.6f);
            }
            if (HasLine(p, tile))
            {
                UI.Toast("라인 독점! 한 변의 명소 3곳 기념품값 2배", new Color(0.2f, 0.45f, 0.75f, 0.93f), 2.6f);
                foreach (var i in GameData.Lines[GameData.Tiles[tile].line]) Board.Pulse(i);
                yield return new WaitForSeconds(0.6f);
            }
        }

        // 돈 지불 (모자라면 급매 → 그래도 모자라면 파산)
        IEnumerator Pay(int from, int to, int amount, string reason)
        {
            var pl = Players[from];
            while (pl.money < amount)
            {
                int cheapest = -1;
                for (int i = 0; i < 20; i++) if (TileStates[i].owner == from && (cheapest < 0 || TileStates[i].invested < TileStates[cheapest].invested)) cheapest = i;
                if (cheapest < 0) break;
                int sale = Mathf.RoundToInt(TileStates[cheapest].invested * 0.7f);
                pl.money += sale;
                UI.Toast($"여비가 모자라 {GameData.Tiles[cheapest].name}을(를) 급매! +{sale}", new Color(0.7f, 0.2f, 0.2f, 0.92f), 2.2f);
                TileStates[cheapest] = new TileState();
                if (FestivalTile == cheapest) FestivalTile = -1;
                RefreshTile(cheapest);
                UI.UpdateHud(this);
                yield return new WaitForSeconds(0.7f);
            }
            if (pl.money < amount)
            {
                if (to >= 0) Players[to].money += pl.money;
                pl.money = 0;
                _gameOver = true; _loser = from;
                UI.Toast($"{pl.ch.name} 파산!", new Color(0.7f, 0.1f, 0.1f, 0.95f), 3f);
                yield return new WaitForSeconds(1.2f);
                yield break;
            }
            pl.money -= amount;
            if (to >= 0) Players[to].money += amount;
            UI.FloatText(Board.PieceWorld(from), $"-{amount}", new Color(1f, 0.4f, 0.35f));
            if (to >= 0) Fx.Coins(Board.PieceWorld(from) - Vector3.up * 1.6f, Board.PieceWorld(to) - Vector3.up * 1.6f, amount);
            if (to >= 0) UI.FloatText(Board.PieceWorld(to), $"+{amount}", new Color(0.35f, 0.9f, 0.45f));
            UI.UpdateHud(this);
            yield return new WaitForSeconds(0.5f);
        }

        void Earn(int p, int amount, string reason)
        {
            Players[p].money += amount;
            UI.FloatText(Board.PieceWorld(p), $"{reason} {(amount >= 0 ? "+" : "")}{amount}", amount >= 0 ? new Color(0.35f, 0.9f, 0.45f) : new Color(1f, 0.4f, 0.35f));
            UI.UpdateHud(this);
        }

        // ───────────────────────── 특수칸 ─────────────────────────

        static readonly string[] CardNames = { "반찬 보따리", "흥정", "잔소리 폭탄", "시장 흥정 뽑기", "상견례 소집", "룰렛" };
        static readonly string[] CardDescs = {
            "뒤지고 있는 쪽에 여비 +150",
            "다음 찜·인수 30% 할인\n깎아주이소~ / まけてや〜",
            "상대는 다음에 주사위 1개만 굴려요",
            "바구니 뒤집기 미니게임",
            "두 사람 모두 페리 칸으로 집합",
            "소금 세례, 엄마의 18번, 자식 깜짝 방문 등 6칸"
        };

        IEnumerator MomCard(int p)
        {
            var pl = Players[p];
            int c = Random.Range(0, CardNames.Length);
            yield return UI.Card($"엄마카드 · {CardNames[c]}" + (pl.isAI ? " (컴퓨터)" : ""), CardDescs[c], pl.isAI ? "확인" : "좋아요", new Color(0.92f, 0.4f, 0.55f), null, 640, pl.isAI ? 2.2f : 0f);
            switch (c)
            {
                case 0:
                    {
                        int behind = TotalAsset(0) <= TotalAsset(1) ? 0 : 1;
                        Earn(behind, 150, "반찬 보따리");
                        UI.Toast($"{Players[behind].ch.name}에게 반찬 보따리 +150", null, 2f);
                        break;
                    }
                case 1: pl.discountNext = true; break;
                case 2: Players[1 - p].oneDie = true; AddGauge(8); break;
                case 3:
                    {
                        var r = new Ref<int>(); var f = new Ref<string>();
                        yield return Mini.Basket(pl.isAI, r, f);
                        Earn(p, r.v, f.v);
                        break;
                    }
                case 4:
                    for (int k = 0; k < 2; k++) { Players[k].pos = 10; StartCoroutine(Board.JumpPiece(k, 10)); }
                    yield return new WaitForSeconds(0.9f);
                    UI.Toast("상견례 소집! 두 엄마 모두 페리 터미널로", null, 2f);
                    break;
                case 5: yield return Roulette(p, "엄마카드 룰렛"); break;
            }
            UI.UpdateHud(this);
        }

        static readonly string[] RouletteSlots = { "소금 세례\n상대 여비 -60", "엄마의 18번\n여비 +100", "자식 깜짝 방문", "용돈\n여비 +50", "앞으로 3칸", "한 번 더!" };

        IEnumerator Roulette(int p, string title)
        {
            var pl = Players[p];
            var r = new Ref<int>();
            yield return Mini.Roulette(title, RouletteSlots, pl.isAI, r);
            switch (r.v)
            {
                case 0:
                    {
                        int o = 1 - p; int amt = Mathf.Min(60, Players[o].money);
                        Players[o].money -= amt;
                        UI.FloatText(Board.PieceWorld(o), $"소금 세례 -{amt}", new Color(1f, 0.4f, 0.35f));
                        AddGauge(10);
                        break;
                    }
                case 1: Earn(p, 100, "엄마의 18번"); break;
                case 2: yield return ChildVisit(p); break;
                case 3: Earn(p, 50, "용돈"); break;
                case 4:
                    yield return Move(p, 3);
                    yield return Resolve(p);
                    break;
                case 5: pl.extraRoll = true; break;
            }
            UI.UpdateHud(this);
        }

        IEnumerator ChildVisit(int p)
        {
            string[] kids = { "민준", "민영", "하즈키", "유키" };
            string kid = kids[Random.Range(0, kids.Length)];
            int e = Random.Range(0, 4);
            var pl = Players[p];
            string msg;
            switch (e)
            {
                case 0: Earn(p, 80, "용돈"); msg = $"{kid}: \"엄마, 여행 경비 보태 쓰세요!\" (+80)"; break;
                case 1: { int amt = Mathf.Min(50, pl.money); pl.money -= amt; msg = $"{kid}: \"엄마, 기념품 좀 사다 줘~\" (-{amt})"; break; }
                case 2: pl.moveBonus = 2; msg = $"{kid}: \"제가 지름길 알아요!\" (다음 이동 +2)"; break;
                default: pl.moveBonus = -1; msg = $"{kid}: \"엄마 잠깐만, 사진 한 장만!\" (다음 이동 -1)"; break;
            }
            yield return UI.Say(null, "자식 깜짝 방문! " + msg, 2.2f);
        }

        IEnumerator Ferry(int p)
        {
            var pl = Players[p];
            int o = 1 - p;
            var oppTiles = Enumerable.Range(0, 20).Where(i => TileStates[i].owner == o).OrderByDescending(i => TileStates[i].invested).Take(3).ToList();
            if (!pl.ch.isMom)
            {
                // 민준·하즈키: 중재 편지
                pl.letterSent = true;
                Gauge = Mathf.Max(0, Gauge - 30);
                yield return UI.Say(pl.ch, pl.ch.id == 1 ? "엄마들 싸우지 마시고… 제가 쓴 중재 편지예요. 다 같이 잘 지내요!" : "두 분께 편지를 썼어요. 읽고 조금만 화해해요!", 2.2f);
                Fx.Hearts(Board.PieceWorld(p) - Vector3.up * 1.2f);
                Earn(p, 40, "중재 편지");
                UI.Toast("중재 편지: 기 싸움 게이지 -30, 여비 +40", null, 2f);
            }
            else if (oppTiles.Count > 0)
            {
                var opts = oppTiles.Select((t, k) => new Opt(GameData.Tiles[t].name, $"{GameData.LevelName[TileStates[t].level]}\n{Mathf.RoundToInt(TileStates[t].invested * 0.25f)} 뺏기") { key = KeyCode.Alpha1 + k, color = Players[o].ch.color }).ToList();
                while (opts.Count < 3) opts.Add(new Opt("-", "", false) { sub = "" });
                var r = new Ref<int>();
                yield return UI.Choose("엄마의 습격!", "상대 명소 하나를 골라 잔소리 폭탄! 들인 돈의 25%를 빼앗아요.", opts, r, pl.isAI, 0, pl.ch);
                int target = oppTiles[Mathf.Clamp(r.v, 0, oppTiles.Count - 1)];
                Board.LookAtTile(target);
                pl.raidOrTake = true;
                if (Players[o].parasol)
                {
                    Players[o].parasol = false;
                    UI.Toast($"{Players[o].ch.name}의 양산에 막혔다! 위로금 +30", new Color(0.4f, 0.4f, 0.6f, 0.92f), 2.2f);
                    Earn(p, 30, "위로금");
                }
                else
                {
                    int amt = Mathf.Min(Players[o].money, Mathf.RoundToInt(TileStates[target].invested * 0.25f));
                    Players[o].money -= amt; pl.money += amt;
                    UI.FloatText(Board.TileWorld(target), $"잔소리 폭탄! -{amt}", new Color(1f, 0.4f, 0.35f));
                    UI.Toast($"{GameData.Tiles[target].name}에 잔소리 폭탄! {amt} 빼앗음", new Color(0.8f, 0.3f, 0.2f, 0.92f), 2.2f);
                }
                AddGauge(20);
                yield return new WaitForSeconds(0.8f);
                yield return CheckGauge();
            }

            // 이동할 칸 고르기
            var pickable = new HashSet<int>(Enumerable.Range(0, 20).Where(i => i != 10));
            int dest;
            if (pl.isAI) { dest = AiFerryTarget(p); yield return new WaitForSeconds(0.6f); }
            else
            {
                var r2 = new Ref<int>();
                yield return PickTile("페리: 이동할 칸을 보드에서 클릭하세요 (←→ 이동, Space 확정)", pickable, r2);
                dest = r2.v;
            }
            pl.ferryUsed = true;
            UI.Toast($"{pl.ch.name}, 페리로 {GameData.Tiles[dest].name}(으)로!", null, 1.8f);
            if (dest < 10) PassStart(p);
            pl.pos = dest;
            yield return Board.JumpPiece(p, dest);
            Board.LookAtTile(dest);
            yield return Resolve(p);
        }

        IEnumerator PickTile(string prompt, HashSet<int> pickable, Ref<int> result)
        {
            _pickable = pickable; _pickedTile = -1; _pickingTile = true;
            var list = pickable.OrderBy(i => i).ToList();
            int focus = list.IndexOf(11) >= 0 ? list.IndexOf(11) : 0;
            UI.ClearActions();
            var hint = UIKit.Panel(UI.Hud, "PickHint", new Color(0.2f, 0.17f, 0.15f, 0.9f));
            hint.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(900, 70));
            var ht = UIKit.Label(hint.transform, prompt, 26, Color.white); ht.rectTransform.Stretch(6);
            var sel = UIKit.Label(UI.Hud, "", 30, UIKit.Ink);
            sel.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 116), new Vector2(900, 50)); sel.fontStyle = FontStyle.Bold;
            while (_pickedTile < 0)
            {
                if (Input.GetKeyDown(KeyCode.RightArrow)) focus = (focus + 1) % list.Count;
                if (Input.GetKeyDown(KeyCode.LeftArrow)) focus = (focus + list.Count - 1) % list.Count;
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) _pickedTile = list[focus];
                Board.SetHighlights(new[] { list[focus] });
                var d = GameData.Tiles[list[focus]];
                var ts = TileStates[list[focus]];
                string own = d.type == TileType.Landmark ? (ts.owner < 0 ? $" · 빈 명소 {d.price}" : $" · {Players[ts.owner].ch.name}의 {GameData.LevelName[ts.level]}") : "";
                sel.text = $"▶ {d.name}{own}";
                yield return null;
            }
            _pickingTile = false;
            Board.SetHighlights(null);
            Destroy(hint.gameObject); Destroy(sel.gameObject);
            result.v = _pickedTile;
        }

        // ───────────────────────── 기 싸움·목표 ─────────────────────────

        void AddGauge(float v) { Gauge = Mathf.Min(100, Gauge + v); UI.UpdateHud(this); }

        IEnumerator CheckGauge()
        {
            if (Gauge < 100 || _gameOver) yield break;
            Gauge = 0;
            int lead = TotalAsset(0) >= TotalAsset(1) ? 0 : 1;
            int diff = TotalAsset(lead) - TotalAsset(1 - lead);
            int amt = Mathf.Clamp(Mathf.RoundToInt(diff * 0.25f), 30, 120);
            amt = Mathf.Min(amt, Players[lead].money);
            Players[lead].money -= amt; Players[1 - lead].money += amt;
            Fx.Blast(Vector3.zero);
            Board.Shake(0.6f, 0.8f);
            yield return UI.Card("기 싸움 폭발!", $"두 엄마의 기 싸움이 폭발했어요!\n\n앞서던 <b>{Players[lead].ch.name}</b> 쪽이 체면값 <b>{amt}</b>을(를)\n<b>{Players[1 - lead].ch.name}</b> 쪽에 줍니다.", "알겠어요", new Color(0.9f, 0.3f, 0.2f), null, 700);
            UI.UpdateHud(this);
        }

        void CheckGoals()
        {
            for (int p = 0; p < 2; p++)
            {
                var pl = Players[p];
                for (int g = 0; g < 3; g++)
                {
                    if (pl.goals[g] || !GoalDone(p, g)) continue;
                    pl.goals[g] = true;
                    pl.money += GameData.GoalReward;
                    UI.Toast($"{pl.ch.name} 목표 달성: {pl.ch.goals[g]} (+60)", new Color(0.2f, 0.6f, 0.35f, 0.93f), 2.4f);
                    UI.FloatText(Board.PieceWorld(p), "목표 +60", new Color(0.4f, 1f, 0.5f));
                }
            }
            UI.UpdateHud(this);
        }

        int CityOwned(int p, City c) { int n = 0; for (int i = 0; i < 20; i++) if (TileStates[i].owner == p && GameData.Tiles[i].city == c) n++; return n; }
        int Visited(int p, City c) => Players[p].visited.Count(i => GameData.Tiles[i].city == c);

        bool GoalDone(int p, int g)
        {
            var pl = Players[p];
            switch (pl.ch.id)
            {
                case 0: return g == 0 ? CityOwned(p, City.Busan) >= 3 : g == 1 ? pl.raidOrTake : pl.tollReceived >= 300;
                case 2: return g == 0 ? CityOwned(p, City.Osaka) >= 3 : g == 1 ? pl.raidOrTake : pl.tollReceived >= 300;
                case 1: return g == 0 ? pl.visited.Count >= 6 : g == 1 ? pl.ateTako : pl.ferryUsed;
                default: return g == 0 ? Visited(p, City.Busan) >= 2 && Visited(p, City.Osaka) >= 2 : g == 1 ? pl.ateOdeng : pl.letterSent;
            }
        }

        public string GoalProgress(int p, int g)
        {
            var pl = Players[p];
            if (pl.goals[g]) return "";
            switch (pl.ch.id)
            {
                case 0: return g == 0 ? $" ({CityOwned(p, City.Busan)}/3)" : g == 2 ? $" ({pl.tollReceived}/300)" : "";
                case 2: return g == 0 ? $" ({CityOwned(p, City.Osaka)}/3)" : g == 2 ? $" ({pl.tollReceived}/300)" : "";
                case 1: return g == 0 ? $" ({pl.visited.Count}/6)" : "";
                default: return g == 0 ? $" ({Mathf.Min(2, Visited(p, City.Busan))}/2·{Mathf.Min(2, Visited(p, City.Osaka))}/2)" : "";
            }
        }

        // ───────────────────────── 대사 ─────────────────────────

        void Quip(int p, string kind)
        {
            var ch = Players[p].ch;
            string[] lines;
            switch (ch.id)
            {
                case 0:
                    lines = kind == "buy" ? new[] { "여기는 내 끼다!", "깎아주이소~ 이 정도면 껌값이제", "마, 자리 좋네!" }
                        : kind == "take" ? new[] { "이 집은 이제 부산 거다!", "오캉, 미안타~ 장사는 장사다!" }
                        : new[] { "아이고 내 돈…", "다음엔 니가 낼 차례다!" };
                    break;
                case 2:
                    lines = kind == "buy" ? new[] { "ここ、うちのもんや! 여기 내가 찜!", "まけてや〜 좀 깎아 줘!", "장사는 오사카가 한 수 위야" }
                        : kind == "take" ? new[] { "おおきに! 이 가게 이제 내 거!", "오사카 상인 근성이다!" }
                        : new[] { "あかん… 비싸다!", "이거 나중에 다 받아낼 거야!" };
                    break;
                case 1:
                    lines = kind == "buy" ? new[] { "측량 완료! 여기 좋네요", "엄마가 좋아하실 것 같아요" }
                        : kind == "take" ? new[] { "죄송해요 오캉… 공정한 거래예요!" }
                        : new[] { "용돈이 줄어든다…" };
                    break;
                default:
                    lines = kind == "buy" ? new[] { "여기 귀여워! 찜!", "통역은 저한테 맡기세요~" }
                        : kind == "take" ? new[] { "어머님, 이 가게 제가 잘 키울게요!" }
                        : new[] { "え〜 아까워…" };
                    break;
            }
            Board.PlayAnim(p, "talk");
            UI.Toast($"{ch.name}: \"{lines[Random.Range(0, lines.Length)]}\"", new Color(ch.color.r * 0.7f, ch.color.g * 0.7f, ch.color.b * 0.7f, 0.92f), 2f);
        }

        // ───────────────────────── AI ─────────────────────────

        int Reserve => 150 + Round * 10;

        int AiBuy(int p, int tile)
        {
            var pl = Players[p];
            int other = PairTile(tile);
            bool pairOwned = other >= 0 && TileStates[other].owner == p;
            for (int lv = 3; lv >= 1; lv--)
                if (pl.money - BuyCost(p, tile, lv) >= Reserve) return lv - 1;
            if (pairOwned && pl.money - BuyCost(p, tile, 1) >= 60) return 0;
            return 3;
        }

        int PairTile(int tile)
        {
            int s = GameData.Tiles[tile].sister; if (s < 0) return -1;
            return GameData.SisterSets[s][0] == tile ? GameData.SisterSets[s][1] : GameData.SisterSets[s][0];
        }

        int AiUpgrade(int p, int tile) => Players[p].money - UpgradeCost(tile) >= Reserve ? 0 : 1;

        int AiTakeover(int p, int tile, int toll, int cost)
        {
            if (TileStates[tile].level >= 4) return 0;
            var pl = Players[p];
            if (pl.money - cost < Reserve + 80) return 0;
            int other = PairTile(tile);
            bool completes = other >= 0 && TileStates[other].owner == p;
            return (completes || toll >= 60 || cost <= toll * 3) ? 1 : 0;
        }

        int AiFerryTarget(int p)
        {
            var pl = Players[p];
            int best = 0; float bestScore = -999;
            for (int i = 0; i < 20; i++)
            {
                if (i == 10) continue;
                var d = GameData.Tiles[i]; var ts = TileStates[i];
                float s = 0;
                if (d.type == TileType.Landmark)
                {
                    if (ts.owner < 0) s = pl.money - BuyCost(p, i, 1) >= Reserve ? d.price + (PairTile(i) >= 0 && TileStates[PairTile(i)].owner == p ? 150 : 0) : -50;
                    else if (ts.owner == p) s = ts.level < 4 && pl.money - UpgradeCost(i) >= Reserve ? 70 + d.price * 0.3f : 10;
                    else s = -Toll(i, p);
                }
                else if (d.type == TileType.Cook) s = 85;
                else if (d.type == TileType.MomCard) s = 60;
                else if (d.type == TileType.Start) s = 150;
                else if (d.type == TileType.Spa) s = -30;
                else if (d.type == TileType.Festival) s = OwnedCount(p) > 0 ? 70 : 40;
                if (i < 10) s += 40; // 출발 통과 보너스
                s += Random.Range(0f, 20f);
                if (s > bestScore) { bestScore = s; best = i; }
            }
            return best;
        }
    }
}
