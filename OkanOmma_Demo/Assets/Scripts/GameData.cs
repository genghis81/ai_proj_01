using System.Collections.Generic;
using UnityEngine;

namespace Okan
{
    public enum City { None, Busan, Osaka }
    public enum TileType { Start, Landmark, MomCard, Spa, Cook, Ferry, Festival }

    public class TileDef
    {
        public int index;
        public TileType type;
        public string name;
        public string nameJp;
        public int price;
        public City city;
        public int line = -1;   // 라인(한 변) 번호 0~3
        public int sister = -1; // 자매 세트 번호 0~3
        public TileDef(int i, TileType t, string n, string jp, int p = 0, City c = City.None)
        { index = i; type = t; name = n; nameJp = jp; price = p; city = c; }
    }

    public class CharDef
    {
        public int id;
        public string name;
        public City city;
        public bool isMom;
        public string skillName;
        public string skillDesc;
        public string model;     // Resources/Models 프리팹 이름
        public Color color;
        public string[] goals;
        public CharDef(int id, string name, City city, bool mom, string sk, string sd, string model, Color col, string[] goals)
        { this.id = id; this.name = name; this.city = city; isMom = mom; skillName = sk; skillDesc = sd; this.model = model; color = col; this.goals = goals; }
    }

    public static class GameData
    {
        public const int BoardSize = 20;
        public const int StartMoney = 1000;
        public const int SecondBonus = 250;
        public const int PassStartBonus = 150;
        public const int GoalReward = 60;
        public static readonly float[] TollRate = { 0f, 0.3f, 0.7f, 1.3f, 2f };
        public static readonly string[] LevelName = { "", "노점", "가게", "맛집", "명가" };

        public static readonly Color BusanColor = new Color(0.25f, 0.52f, 0.92f);
        public static readonly Color OsakaColor = new Color(0.92f, 0.33f, 0.33f);
        public static readonly Color SpecialColor = new Color(0.98f, 0.80f, 0.30f);

        public static List<TileDef> Tiles;
        public static CharDef[] Chars;

        // 자매 세트: (부산, 오사카) 짝
        public static readonly int[][] SisterSets = {
            new[] { 1, 14 },  // 국제시장 + 오사카성
            new[] { 3, 13 },  // 자갈치 + 신세카이
            new[] { 4, 11 },  // 해운대 + 덴진바시
            new[] { 8, 19 },  // 태종대 + 도톤보리
        };
        public static readonly string[] SisterNames = { "성곽과 시장", "생선과 네온", "바다와 상점가", "절벽과 강변" };

        // 라인 독점: 한 변의 명소 3곳
        public static readonly int[][] Lines = {
            new[] { 1, 3, 4 },
            new[] { 6, 8, 9 },
            new[] { 11, 13, 14 },
            new[] { 16, 18, 19 },
        };

        static GameData() { Build(); }

        static void Build()
        {
            Tiles = new List<TileDef> {
                new TileDef(0, TileType.Start, "출발", "スタート"),
                new TileDef(1, TileType.Landmark, "국제시장", "国際市場", 100, City.Busan),
                new TileDef(2, TileType.MomCard, "엄마카드", "オカンカード"),
                new TileDef(3, TileType.Landmark, "자갈치", "チャガルチ", 120, City.Busan),
                new TileDef(4, TileType.Landmark, "해운대", "海雲台", 140, City.Busan),
                new TileDef(5, TileType.Spa, "찜질방·온천", "チムジルバン・温泉"),
                new TileDef(6, TileType.Landmark, "감천마을", "甘川文化村", 160, City.Busan),
                new TileDef(7, TileType.Cook, "어묵꼬치", "おでん串"),
                new TileDef(8, TileType.Landmark, "태종대", "太宗台", 180, City.Busan),
                new TileDef(9, TileType.Landmark, "광안리", "広安里", 200, City.Busan),
                new TileDef(10, TileType.Ferry, "부산↔오사카 페리", "釜山⇔大阪フェリー"),
                new TileDef(11, TileType.Landmark, "덴진바시", "天神橋筋", 140, City.Osaka),
                new TileDef(12, TileType.MomCard, "엄마카드", "オカンカード"),
                new TileDef(13, TileType.Landmark, "신세카이", "新世界", 120, City.Osaka),
                new TileDef(14, TileType.Landmark, "오사카성", "大阪城", 100, City.Osaka),
                new TileDef(15, TileType.Festival, "동네잔치", "町内の宴会"),
                new TileDef(16, TileType.Landmark, "구로몬", "黒門市場", 160, City.Osaka),
                new TileDef(17, TileType.Cook, "타코야키", "たこ焼き"),
                new TileDef(18, TileType.Landmark, "나카자키", "中崎町", 200, City.Osaka),
                new TileDef(19, TileType.Landmark, "도톤보리", "道頓堀", 180, City.Osaka),
            };
            for (int l = 0; l < Lines.Length; l++) foreach (var i in Lines[l]) Tiles[i].line = l;
            for (int s = 0; s < SisterSets.Length; s++) foreach (var i in SisterSets[s]) Tiles[i].sister = s;

            Chars = new[] {
                new CharDef(0, "부산 엄마", City.Busan, true, "흥정 9할", "명소 찜 비용 10% 할인", "BusanMom", BusanColor,
                    new[] { "부산 명소 3곳 차지", "상대 명소 인수·습격 1번", "기념품값 300 받기" }),
                new CharDef(1, "민준", City.Busan, false, "측량 수당", "처음 가 보는 명소마다 여비 +20", "Minjun", new Color(0.3f, 0.7f, 0.95f),
                    new[] { "명소 6곳 측량(방문)", "타코야키 한 끼", "페리로 두 도시 잇기" }),
                new CharDef(2, "오사카 오캉", City.Osaka, true, "장사 수완", "내 명소 기념품값 +10%", "OsakaOkan", OsakaColor,
                    new[] { "오사카 명소 3곳 차지", "상대 명소 인수·습격 1번", "기념품값 300 받기" }),
                new CharDef(3, "하즈키", City.Osaka, false, "통역 흥정", "상대 명소 기념품값 10% 덜 냄", "Hazuki", new Color(0.95f, 0.55f, 0.6f),
                    new[] { "두 도시에서 2곳씩 발굴", "어묵 꼬치 한 끼", "중재 편지 전하기" }),
            };
        }

        public static string Money(int v) => v.ToString("N0");
    }
}
