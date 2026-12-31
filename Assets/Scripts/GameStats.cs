using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 업적 하나의 정보입니다.
/// </summary>
public class Achievement
{
    public string id;
    public string icon;   // 카드에 보여줄 글자 아이콘
    public string title;
    public string description;
    public Func<int> progress; // 현재 진행 값 (없으면 달성/미달성만)
    public int goal = 1;

    public bool Unlocked { get { return GameStats.IsUnlocked(id); } }
}

/// <summary>
/// 누적 기록(플레이 횟수, 안아준 고양이 수, 플레이 시간 등)과 업적을 PlayerPrefs에 저장합니다.
/// 기록 초기화(GameSession.ResetProgress)를 하면 함께 지워집니다.
/// </summary>
public static class GameStats
{
    private const string Prefix = "catgame.stats.";

    // ===== 누적 기록 =====

    public static int Plays { get { return GetInt("plays"); } }
    public static int Clears { get { return GetInt("clears"); } }
    public static int Fails { get { return GetInt("fails"); } }
    public static int CatsHugged { get { return GetInt("hugs"); } }
    public static int HintsUsed { get { return GetInt("hints"); } }
    public static int WrongClicks { get { return GetInt("wrong"); } }
    public static int NoHintClears { get { return GetInt("nohint"); } }
    public static int FirstPersonHugs { get { return GetInt("fphugs"); } }
    public static int CrouchHugs { get { return GetInt("crouchhugs"); } }
    public static float PlaySeconds { get { return PlayerPrefs.GetFloat(Prefix + "seconds", 0f); } }
    public static float FastestClear { get { return PlayerPrefs.GetFloat(Prefix + "fastest", -1f); } }
    public static int BestScore { get { return GetInt("bestscore"); } }

    public static int HugsOf(string catName)
    {
        return GetInt("hug." + catName);
    }

    public static int TotalStars
    {
        get
        {
            LevelDatabase db = LevelDatabase.Load();
            int total = 0;
            for (int i = 0; i < db.LevelCount; i++) total += GameSession.GetStars(i);
            return total;
        }
    }

    public static int ClearedLevels
    {
        get
        {
            LevelDatabase db = LevelDatabase.Load();
            int n = 0;
            for (int i = 0; i < db.LevelCount; i++) if (GameSession.IsCleared(i)) n++;
            return n;
        }
    }

    public static int PerfectLevels
    {
        get
        {
            LevelDatabase db = LevelDatabase.Load();
            int n = 0;
            for (int i = 0; i < db.LevelCount; i++) if (GameSession.GetStars(i) >= 3) n++;
            return n;
        }
    }

    public static int CluesFound
    {
        get
        {
            int n = 0;
            for (int i = 0; i < GameManager.ClueCount; i++) if (GameSession.IsClueFound(i)) n++;
            return n;
        }
    }

    // ===== 기록 남기기 (GameManager가 호출) =====

    public static void RecordLevelStart()
    {
        Add("plays");
    }

    public static void RecordHug(string catName, bool firstPerson, bool crouching)
    {
        Add("hugs");
        Add("hug." + catName);
        if (firstPerson) Add("fphugs");
        if (crouching) Add("crouchhugs");
    }

    public static void RecordHint() { Add("hints"); }
    public static void RecordWrongClick() { Add("wrong"); }

    public static void RecordPlayTime(float seconds)
    {
        if (seconds <= 0f) return;
        PlayerPrefs.SetFloat(Prefix + "seconds", PlaySeconds + seconds);
    }

    public static void RecordLevelEnd(LevelResult r, CatLevel level)
    {
        if (r.cleared)
        {
            Add("clears");
            if (r.hintsUsed == 0) Add("nohint");
            if (FastestClear < 0f || r.time < FastestClear) PlayerPrefs.SetFloat(Prefix + "fastest", r.time);
            if (level.decoyCount > 0 && r.wrongClicks == 0) SetFlag("sharpeye");
            if (r.time <= 60f) SetFlag("fast");
        }
        else
        {
            Add("fails");
        }
        if (r.score > BestScore) PlayerPrefs.SetInt(Prefix + "bestscore", r.score);
        PlayerPrefs.Save();
    }

    // ===== 업적 =====

    private static List<Achievement> all;

    public static List<Achievement> All
    {
        get
        {
            if (all == null) all = BuildAchievements();
            return all;
        }
    }

    static List<Achievement> BuildAchievements()
    {
        int levelCount = Mathf.Max(1, LevelDatabase.Load().LevelCount);
        return new List<Achievement>
        {
            new Achievement { id = "firsthug", icon = "포옹", title = "첫 포옹", description = "고양이를 처음으로 안아주기", progress = () => CatsHugged, goal = 1 },
            new Achievement { id = "tori5", icon = "토리", title = "토리 전담 집사", description = "토리를 5번 안아주기", progress = () => HugsOf("토리"), goal = 5 },
            new Achievement { id = "hug20", icon = "20", title = "고양이 부자", description = "고양이를 모두 합쳐 20번 안아주기", progress = () => CatsHugged, goal = 20 },
            new Achievement { id = "allcats", icon = "4", title = "네 마리 다 만났다", description = "토리·턱시·미미·여름을 모두 한 번씩 안아주기", progress = () => (HugsOf("토리") > 0 ? 1 : 0) + (HugsOf("턱시") > 0 ? 1 : 0) + (HugsOf("미미") > 0 ? 1 : 0) + (HugsOf("여름") > 0 ? 1 : 0), goal = 4 },
            new Achievement { id = "nohint", icon = "H", title = "힌트는 필요 없어", description = "힌트를 한 번도 쓰지 않고 레벨 깨기", progress = () => NoHintClears, goal = 1 },
            new Achievement { id = "sharpeye", icon = "눈", title = "매의 눈", description = "옆집 고양이가 있는 레벨을 한 번도 틀리지 않고 깨기", progress = () => HasFlag("sharpeye") ? 1 : 0, goal = 1 },
            new Achievement { id = "fast", icon = "1분", title = "번개 집사", description = "레벨을 1분 안에 깨기", progress = () => HasFlag("fast") ? 1 : 0, goal = 1 },
            new Achievement { id = "crouch", icon = "앉기", title = "낮은 자세", description = "앉은 채로(Ctrl) 고양이 안아주기", progress = () => CrouchHugs, goal = 1 },
            new Achievement { id = "firstperson", icon = "V", title = "고양이 눈높이", description = "1인칭 시점(V)으로 고양이 안아주기", progress = () => FirstPersonHugs, goal = 1 },
            new Achievement { id = "clues", icon = "단서", title = "집 안 탐정", description = $"집 안의 단서 {GameManager.ClueCount}개 모두 찾기", progress = () => CluesFound, goal = GameManager.ClueCount },
            new Achievement { id = "stars10", icon = "★", title = "별 수집가", description = "별 10개 모으기", progress = () => TotalStars, goal = 10 },
            new Achievement { id = "allclear", icon = "끝", title = "모두 모였다!", description = "모든 레벨 깨기", progress = () => ClearedLevels, goal = levelCount },
            new Achievement { id = "perfect", icon = "★★★", title = "완벽한 집사", description = "모든 레벨에서 별 3개 받기", progress = () => PerfectLevels, goal = levelCount },
            new Achievement { id = "plays10", icon = "10판", title = "숨바꼭질 단골", description = "10판 플레이하기", progress = () => Plays, goal = 10 },
        };
    }

    public static bool IsUnlocked(string id)
    {
        return PlayerPrefs.GetInt(Prefix + "ach." + id, 0) == 1;
    }

    public static int UnlockedCount
    {
        get
        {
            int n = 0;
            foreach (Achievement a in All) if (a.Unlocked) n++;
            return n;
        }
    }

    /// <summary>
    /// 아직 받지 않은 업적 중 조건을 채운 것을 달성 처리하고, 새로 달성한 업적 목록을 돌려줍니다.
    /// </summary>
    public static List<Achievement> CheckNewAchievements()
    {
        List<Achievement> fresh = new List<Achievement>();
        foreach (Achievement a in All)
        {
            if (a.Unlocked) continue;
            if (a.progress != null && a.progress() >= a.goal)
            {
                PlayerPrefs.SetInt(Prefix + "ach." + a.id, 1);
                fresh.Add(a);
            }
        }
        if (fresh.Count > 0) PlayerPrefs.Save();
        return fresh;
    }

    // ===== 고양이 상식 (미션 안내·결과 화면에 하나씩) =====

    public static readonly string[] CatFacts =
    {
        "고양이는 하루에 12~16시간 정도 잠을 자요.",
        "고양이는 상자처럼 좁은 곳에 쏙 들어가 있으면 마음이 편해진대요.",
        "꼬리를 바짝 세우고 다가오는 건 반갑다는 인사예요.",
        "고양이 수염은 좁은 틈을 지나갈 수 있는지 재는 데 도움을 줘요.",
        "고양이는 높은 곳에서 아래를 내려다보는 걸 좋아해요.",
        "고양이가 눈을 천천히 깜빡이면 '좋아해'라는 뜻이래요.",
        "고양이는 어두운 곳에서 사람보다 훨씬 잘 볼 수 있어요.",
        "다 큰 고양이끼리는 거의 '야옹' 하지 않아요. 야옹은 주로 사람에게 말을 걸 때 써요.",
        "꾹꾹이는 아기 고양이 때 엄마 젖을 먹던 습관에서 왔대요.",
        "고양이는 편안할 때 '골골' 소리를 내요.",
        "고양이는 하루의 많은 시간을 털 고르기(그루밍)에 써요.",
        "고양이는 새벽과 해 질 녘에 가장 활발해요.",
    };

    public static string RandomCatFact()
    {
        return CatFacts[UnityEngine.Random.Range(0, CatFacts.Length)];
    }

    public static string FormatPlayTime(float seconds)
    {
        int total = Mathf.FloorToInt(Mathf.Max(0f, seconds));
        int h = total / 3600;
        int m = (total % 3600) / 60;
        int s = total % 60;
        if (h > 0) return $"{h}시간 {m}분";
        if (m > 0) return $"{m}분 {s}초";
        return $"{s}초";
    }

    // ===== 내부 =====

    static int GetInt(string key) { return PlayerPrefs.GetInt(Prefix + key, 0); }
    static void Add(string key) { PlayerPrefs.SetInt(Prefix + key, GetInt(key) + 1); }
    static void SetFlag(string key) { PlayerPrefs.SetInt(Prefix + "flag." + key, 1); }
    static bool HasFlag(string key) { return PlayerPrefs.GetInt(Prefix + "flag." + key, 0) == 1; }
}
