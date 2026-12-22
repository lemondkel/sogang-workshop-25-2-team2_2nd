using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// MainScene의 게임 화면 UI를 코드로 만듭니다.
/// - 미션 안내 화면 (찾을 고양이 사진)
/// - HUD (레벨, 타이머, 찾은 고양이 수, 단서 수, 힌트)
/// - 알림 토스트, 힌트 방향 화살표
/// - 일시정지 / 설정 / 결과 / 시간 초과 화면
/// </summary>
public class GameHUD : MonoBehaviour
{
    private GameManager gm;
    private Canvas canvas;
    private RectTransform overlayRoot;
    private RectTransform hudRoot; // 플레이 중 보이는 HUD (오버레이 화면이 뜨면 숨깁니다)

    private Text timerText;
    private Text catsText;
    private Text cluesText;
    private Text hintText;
    private Text toastText;
    private CanvasGroup toastGroup;
    private RectTransform hintArrow;
    private Text hintDistance;
    private Transform hintTarget;
    private float hintUntil;
    private Coroutine toastRoutine;
    private CanvasGroup promptGroup;
    private RectTransform promptRect;
    private Text promptLabel;
    private string promptText;
    private float promptPulse;
    private RectTransform achievementRoot;
    private readonly System.Collections.Generic.Queue<Achievement> achievementQueue = new System.Collections.Generic.Queue<Achievement>();
    private bool achievementShowing;

    public void Build(GameManager manager)
    {
        gm = manager;
        canvas = UIKit.CreateCanvas("GameHUD", 50);
        canvas.transform.SetParent(transform, false);

        hudRoot = UIKit.Stretch(UIKit.Rect(canvas.transform, "HUD"));
        BuildTopBar();
        BuildToast();
        BuildHintArrow();
        BuildInteractPrompt();

        overlayRoot = UIKit.Stretch(UIKit.Rect(canvas.transform, "Overlays"));
        // 업적 알림은 결과 화면 위에도 보이도록 오버레이보다 앞에 둡니다.
        achievementRoot = UIKit.Stretch(UIKit.Rect(canvas.transform, "Achievements"));
    }

    // ===== 업적 알림 (오른쪽에서 미끄러져 들어왔다가 나갑니다) =====

    public void ShowAchievement(Achievement a)
    {
        achievementQueue.Enqueue(a);
        if (!achievementShowing) StartCoroutine(AchievementRoutine());
    }

    IEnumerator AchievementRoutine()
    {
        achievementShowing = true;
        while (achievementQueue.Count > 0)
        {
            Achievement a = achievementQueue.Dequeue();

            Image card = UIKit.Card(achievementRoot, "Achievement");
            RectTransform rt = UIKit.Fixed(card.rectTransform, new Vector2(1, 1), new Vector2(560, -200), new Vector2(520, 120));

            Image badge = UIKit.Panel(card.transform, "Badge", UIKit.Star);
            UIKit.Fixed(badge.rectTransform, new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(88, 88));
            Text icon = UIKit.Label(badge.transform, a.icon, 30, UIKit.Brown);
            UIKit.Stretch(icon.rectTransform);
            icon.resizeTextForBestFit = true;
            icon.resizeTextMinSize = 16;
            icon.resizeTextMaxSize = 30;

            Text text = UIKit.Label(card.transform, $"<size=24><color=#F08048>업적 달성!</color></size>\n{a.title}", 34, UIKit.Brown, TextAnchor.MiddleLeft);
            UIKit.Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(124, 8), new Vector2(-16, -8));
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 22;
            text.resizeTextMaxSize = 34;

            UIKit.PlayOneShot(LevelDatabase.Load().successClip, 0.35f);

            // 들어오기 → 2.6초 머물기 → 나가기
            yield return Slide(rt, 560, -30, 0.35f);
            yield return new WaitForSecondsRealtime(2.6f);
            yield return Slide(rt, -30, 560, 0.3f);
            Destroy(card.gameObject);
        }
        achievementShowing = false;
    }

    IEnumerator Slide(RectTransform rt, float fromX, float toX, float duration)
    {
        float t = 0f;
        while (t < duration && rt != null)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            k = 1f - (1f - k) * (1f - k) * (1f - k);
            rt.anchoredPosition = new Vector2(Mathf.Lerp(fromX, toX, k), rt.anchoredPosition.y);
            yield return null;
        }
    }

    // ===== 안아줄 때 화면 가운데에서 하트가 몽글몽글 떠오릅니다 =====

    public void HugHearts()
    {
        for (int i = 0; i < 7; i++) StartCoroutine(Heart(i * 0.12f));
    }

    IEnumerator Heart(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        Text heart = UIKit.Label(hudRoot, "♥", Random.Range(40, 72), Random.value < 0.5f ? UIKit.Pink : UIKit.Orange);
        RectTransform rt = UIKit.Fixed(heart.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 100));
        heart.gameObject.AddComponent<Outline>().effectColor = new Color(1, 1, 1, 0.8f);
        Vector2 start = new Vector2(Random.Range(-160f, 160f), Random.Range(-80f, 20f));
        float drift = Random.Range(-60f, 60f);
        float t = 0f;
        const float duration = 1.4f;
        while (t < duration && heart != null)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            rt.anchoredPosition = start + new Vector2(drift * k + Mathf.Sin(k * 9f) * 12f, 260f * k);
            rt.localScale = Vector3.one * Mathf.Lerp(0.4f, 1.1f, Mathf.Min(1f, k * 4f));
            Color c = heart.color;
            c.a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
            heart.color = c;
            yield return null;
        }
        if (heart != null) Destroy(heart.gameObject);
    }

    // ===== 숫자가 바뀔 때 살짝 튀는 효과 =====

    public void PunchCatCounter()
    {
        if (catsText != null) StartCoroutine(Punch(catsText.rectTransform, 1.35f));
    }

    public void PunchClueCounter()
    {
        if (cluesText != null) StartCoroutine(Punch(cluesText.rectTransform, 1.3f));
    }

    IEnumerator Punch(RectTransform rt, float peak)
    {
        float t = 0f;
        const float duration = 0.45f;
        while (t < duration && rt != null)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            rt.localScale = Vector3.one * (1f + (peak - 1f) * Mathf.Sin(k * Mathf.PI) * (1f - k * 0.5f));
            yield return null;
        }
        if (rt != null) rt.localScale = Vector3.one;
    }

    // ===== HUD =====

    void BuildTopBar()
    {
        CatLevel level = gm.Level;

        // 왼쪽 위: 찾을 고양이 사진 + 레벨 이름
        Image left = UIKit.Card(hudRoot, "LevelInfo");
        UIKit.Fixed(left.rectTransform, new Vector2(0, 1), new Vector2(30, -30), new Vector2(520, 150));
        RawImage photo = UIKit.Photo(left.transform, level.photo);
        UIKit.Fixed((RectTransform)photo.transform.parent, new Vector2(0, 0.5f), new Vector2(15, 0), new Vector2(120, 120));
        Text levelName = UIKit.Label(left.transform, $"LEVEL {gm.LevelIndex + 1}\n<size=40>{level.title}</size>", 28, UIKit.Brown, TextAnchor.MiddleLeft);
        UIKit.Place(levelName.rectTransform, Vector2.zero, Vector2.one, new Vector2(150, 10), new Vector2(-15, -10));

        // 가운데 위: 타이머
        Image timerBox = UIKit.Card(hudRoot, "Timer");
        UIKit.Fixed(timerBox.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(260, 100));
        timerText = UIKit.Label(timerBox.transform, "00:00", 56, UIKit.Brown);
        UIKit.Stretch(timerText.rectTransform);

        // 오른쪽 위: 고양이/단서 카운트
        Image right = UIKit.Card(hudRoot, "Counters");
        UIKit.Fixed(right.rectTransform, new Vector2(1, 1), new Vector2(-30, -30), new Vector2(380, 150));
        catsText = UIKit.Label(right.transform, "", 40, UIKit.Brown, TextAnchor.MiddleLeft);
        UIKit.Place(catsText.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 1), new Vector2(25, 0), new Vector2(-15, -8));
        cluesText = UIKit.Label(right.transform, "", 32, UIKit.BrownLight, TextAnchor.MiddleLeft);
        UIKit.Place(cluesText.rectTransform, new Vector2(0, 0), new Vector2(1, 0.5f), new Vector2(25, 8), new Vector2(-15, 0));
        // 숫자가 바뀔 때 튀는 효과가 왼쪽 글자 시작점을 기준으로 커지도록
        catsText.rectTransform.pivot = new Vector2(0, 0.5f);
        cluesText.rectTransform.pivot = new Vector2(0, 0.5f);

        // 아래: 조작 안내 + 힌트
        Image bottom = UIKit.Panel(hudRoot, "Controls", new Color(0, 0, 0, 0.35f));
        UIKit.Fixed(bottom.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(1560, 60));
        hintText = UIKit.Label(bottom.transform, "", 28, Color.white);
        UIKit.Stretch(hintText.rectTransform);
    }

    void BuildToast()
    {
        Image toast = UIKit.Card(hudRoot, "Toast");
        UIKit.Fixed(toast.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 220), new Vector2(900, 110));
        toastText = UIKit.Label(toast.transform, "", 44, UIKit.Brown);
        UIKit.Stretch(toastText.rectTransform);
        toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        toastGroup.blocksRaycasts = false;
    }

    // 화면 아래쪽 "[E] 안아주기" 안내. 바라보는 대상이 생기면 서서히 나타나고, 사라지면 서서히 꺼집니다.
    void BuildInteractPrompt()
    {
        Image card = UIKit.Card(hudRoot, "InteractPrompt");
        promptRect = UIKit.Fixed(card.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(360, 86));
        promptGroup = card.gameObject.AddComponent<CanvasGroup>();
        promptGroup.alpha = 0f;
        promptGroup.blocksRaycasts = false;

        // 키캡
        Image key = UIKit.Panel(card.transform, "Key", Color.white);
        UIKit.Fixed(key.rectTransform, new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(58, 58));
        Outline keyOutline = key.gameObject.AddComponent<Outline>();
        keyOutline.effectColor = UIKit.Brown;
        keyOutline.effectDistance = new Vector2(3, -3);
        Text keyText = UIKit.Label(key.transform, "E", 36, UIKit.Brown);
        UIKit.Stretch(keyText.rectTransform);

        promptLabel = UIKit.Label(card.transform, "", 34, UIKit.Brown, TextAnchor.MiddleLeft);
        UIKit.Place(promptLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(88, 0), new Vector2(-16, 0));
    }

    public void SetInteractPrompt(string label)
    {
        if (!string.IsNullOrEmpty(label))
        {
            promptText = label;
            promptLabel.text = label;
        }
        else
        {
            promptText = null;
        }
    }

    // E를 눌렀을 때 살짝 튀는 효과
    public void PulseInteractPrompt()
    {
        promptPulse = 1f;
    }

    void UpdateInteractPrompt()
    {
        if (promptGroup == null) return;
        bool show = promptText != null && gm.CurrentGameState == GameManager.GameState.Playing;
        float target = show ? 1f : 0f;
        float speed = show ? 7f : 4f; // 나타날 때는 빠르게, 사라질 때는 천천히
        promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, target, Time.unscaledDeltaTime * speed);

        promptPulse = Mathf.MoveTowards(promptPulse, 0f, Time.unscaledDeltaTime * 5f);
        float scale = Mathf.Lerp(0.9f, 1f, promptGroup.alpha) + Mathf.Sin(promptPulse * Mathf.PI) * 0.12f;
        promptRect.localScale = Vector3.one * scale;
        promptRect.anchoredPosition = new Vector2(0, 110 + (1f - promptGroup.alpha) * -16f);
    }

    void BuildHintArrow()
    {
        RectTransform root = UIKit.Fixed(UIKit.Rect(hudRoot, "HintArrow"), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(240, 240));
        hintArrow = UIKit.Fixed(UIKit.Rect(root, "Arrow"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240, 240));
        Text arrow = UIKit.Label(hintArrow, "▲", 110, UIKit.Orange);
        UIKit.Place(arrow.rectTransform, new Vector2(0, 0.55f), new Vector2(1, 1), Vector2.zero, Vector2.zero);
        Outline o = arrow.gameObject.AddComponent<Outline>();
        o.effectColor = Color.white;
        o.effectDistance = new Vector2(3, -3);
        hintDistance = UIKit.Label(root, "", 34, Color.white);
        UIKit.Fixed(hintDistance.rectTransform, new Vector2(0.5f, 0), new Vector2(0, -60), new Vector2(400, 60));
        hintDistance.gameObject.AddComponent<Outline>().effectColor = UIKit.Brown;
        root.gameObject.SetActive(false);
    }

    void Update()
    {
        if (gm == null) return;

        float left = gm.TimeLeft;
        if (left >= 0f)
        {
            timerText.text = GameSession.FormatTime(Mathf.Ceil(left));
            timerText.color = left <= 20f && Mathf.FloorToInt(Time.unscaledTime * 2) % 2 == 0 ? UIKit.Pink : UIKit.Brown;
        }
        else
        {
            timerText.text = GameSession.FormatTime(gm.ElapsedTime + gm.PenaltyTime);
        }

        catsText.text = $"고양이  <color=#F08048>{gm.CatsFound}</color> / {gm.CatsTotal}";
        cluesText.text = $"단서  {gm.CluesFound} / {GameManager.ClueCount}";
        hintText.text = $"WASD·방향키 이동 · 마우스/←→ 둘러보기 · E 상호작용 · Space 점프 · Ctrl 앉기 · <color=#FFC428>H 힌트 ({gm.HintsLeft})</color> · V 시점 · ESC";

        UpdateHintArrow();
        UpdateInteractPrompt();
    }

    void UpdateHintArrow()
    {
        GameObject root = hintArrow.parent.gameObject;
        bool show = hintTarget != null && Time.unscaledTime < hintUntil && gm.CurrentGameState == GameManager.GameState.Playing;
        if (root.activeSelf != show) root.SetActive(show);
        if (!show) return;

        Transform viewer = gm.PlayerTransform;
        if (viewer == null) return;
        Vector3 to = hintTarget.position - viewer.position;
        Vector3 flat = new Vector3(to.x, 0, to.z);
        Vector3 forward = new Vector3(viewer.forward.x, 0, viewer.forward.z);
        float angle = Vector3.SignedAngle(forward, flat, Vector3.up);
        hintArrow.localRotation = Quaternion.Euler(0, 0, -angle);

        string height = to.y > 0.8f ? " (위쪽)" : (to.y < -1.2f ? " (아래쪽)" : "");
        hintDistance.text = $"약 {flat.magnitude:0}m{height}";
    }

    public void ShowHintArrow(Transform target)
    {
        hintTarget = target;
        hintUntil = Time.unscaledTime + 2.5f;
        Toast("야옹~ 소리가 나는 쪽을 찾아보세요!", UIKit.Orange);
    }

    public void Toast(string message, Color color)
    {
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine(message, color));
    }

    IEnumerator ToastRoutine(string message, Color color)
    {
        toastText.text = message;
        toastText.color = color;
        float t = 0f;
        while (t < 0.15f) { t += Time.unscaledDeltaTime; toastGroup.alpha = t / 0.15f; yield return null; }
        toastGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(1.8f);
        t = 0f;
        while (t < 0.4f) { t += Time.unscaledDeltaTime; toastGroup.alpha = 1f - t / 0.4f; yield return null; }
        toastGroup.alpha = 0f;
    }

    // ===== 오버레이 화면 =====

    public void HideOverlays()
    {
        hudRoot.gameObject.SetActive(true);
        for (int i = overlayRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(overlayRoot.GetChild(i).gameObject);
        }
    }

    Image NewScreen(string name, Vector2 cardSize, out Image card)
    {
        HideOverlays();
        hudRoot.gameObject.SetActive(false); // 위쪽 HUD 상자와 카드가 겹치지 않도록
        Image dim = UIKit.Panel(overlayRoot, name, UIKit.Dim);
        UIKit.Stretch(dim.rectTransform);
        card = UIKit.Card(dim.transform, "Card");
        UIKit.Fixed(card.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, cardSize);
        return dim;
    }

    /// <summary>
    /// 미션 안내: 이번 레벨에서 찾을 고양이 사진과 규칙을 보여줍니다.
    /// </summary>
    public void ShowBriefing()
    {
        CatLevel level = gm.Level;
        Image card;
        NewScreen("Briefing", new Vector2(1300, 760), out card);

        RawImage photo = UIKit.Photo(card.transform, level.photo);
        UIKit.Fixed((RectTransform)photo.transform.parent, new Vector2(0, 0.5f), new Vector2(50, 30), new Vector2(520, 560));

        RectTransform right = UIKit.Place(UIKit.Rect(card.transform, "Info"), new Vector2(0, 0), new Vector2(1, 1), new Vector2(610, 170), new Vector2(-50, -50));
        Text header = UIKit.Label(right, $"<size=34><color=#F08048>LEVEL {gm.LevelIndex + 1}</color></size>\n{level.title}", 60, UIKit.Brown, TextAnchor.UpperLeft);
        UIKit.Place(header.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -170), Vector2.zero);

        string names = "";
        foreach (CatTarget t in level.targets) names += (names.Length > 0 ? ", " : "") + t.catName;

        string rules = $"<color=#F08048>찾을 고양이</color>  {names}  ({level.targets.Length}마리)\n";
        rules += $"<color=#F08048>제한 시간</color>  {(level.timeLimit > 0 ? GameSession.FormatTime(level.timeLimit) : "없음")}\n";
        rules += $"<color=#F08048>힌트</color>  {level.hintCount}번 (H 키)\n";
        if (level.decoyCount > 0)
            rules += $"<color=#F472B6>주의!</color>  사진과 다른 {LevelDatabase.Load().decoyName}가 {level.decoyCount}마리 섞여 있어요\n";
        rules += $"\n<size=30>{level.description}</size>";

        Text body = UIKit.Label(right, rules, 36, UIKit.Brown, TextAnchor.UpperLeft, false);
        UIKit.Place(body.rectTransform, Vector2.zero, new Vector2(1, 1), Vector2.zero, new Vector2(0, -190));
        body.lineSpacing = 1.15f;
        body.verticalOverflow = VerticalWrapMode.Truncate;
        body.resizeTextForBestFit = true;
        body.resizeTextMinSize = 26;
        body.resizeTextMaxSize = 36;

        // 사진 아래: 고양이 상식 한 줄
        Text fact = UIKit.Label(card.transform, $"<color=#F08048>고양이 상식</color>  {GameStats.RandomCatFact()}", 24, UIKit.BrownLight, TextAnchor.UpperLeft, false);
        UIKit.Place(fact.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(50, 18), new Vector2(570, 120));
        fact.verticalOverflow = VerticalWrapMode.Truncate;
        fact.resizeTextForBestFit = true;
        fact.resizeTextMinSize = 18;
        fact.resizeTextMaxSize = 24;

        Button back = UIKit.Button(card.transform, "레벨 선택", () => gm.GoToLevelSelect(), UIKit.Gray, 38);
        UIKit.Fixed((RectTransform)back.transform, new Vector2(1, 0), new Vector2(-440, 50), new Vector2(280, 100));
        Button start = UIKit.Button(card.transform, "찾으러 가기!", () =>
        {
            HideOverlays();
            gm.BeginPlay();
        }, UIKit.Orange, 44);
        UIKit.Fixed((RectTransform)start.transform, new Vector2(1, 0), new Vector2(-50, 50), new Vector2(360, 100));
    }

    public void ShowPause()
    {
        Image card;
        NewScreen("Pause", new Vector2(700, 760), out card);

        Text title = UIKit.Label(card.transform, "일시정지", 64, UIKit.Brown);
        UIKit.Place(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -130), new Vector2(0, -30));

        // 지금까지의 진행 상황
        string time = gm.TimeLeft >= 0f ? $"남은 시간 {GameSession.FormatTime(Mathf.Ceil(gm.TimeLeft))}" : $"{GameSession.FormatTime(gm.ElapsedTime + gm.PenaltyTime)} 경과";
        Text status = UIKit.Label(card.transform, $"고양이 <color=#F08048>{gm.CatsFound}</color>/{gm.CatsTotal} · 단서 {gm.CluesFound}/{GameManager.ClueCount} · 힌트 {gm.HintsLeft} · {time}", 28, UIKit.BrownLight);
        UIKit.Place(status.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -190), new Vector2(-30, -130));
        status.resizeTextForBestFit = true;
        status.resizeTextMinSize = 20;
        status.resizeTextMaxSize = 28;

        RectTransform list = UIKit.Place(UIKit.Rect(card.transform, "Buttons"), Vector2.zero, Vector2.one, new Vector2(90, 60), new Vector2(-90, -205));
        UIKit.VerticalLayout(list.gameObject, 22, 0);

        UIKit.Height(UIKit.Button(list, "계속하기", () => gm.Resume(), UIKit.Orange, 42), 96);
        UIKit.Height(UIKit.Button(list, "다시 시작", () => gm.RestartLevel(), UIKit.BrownLight, 42), 96);
        UIKit.Height(UIKit.Button(list, "설정", () =>
        {
            SettingsPanel.Build(overlayRoot, null, () =>
            {
                FirstPersonController p = FindObjectOfType<FirstPersonController>();
                if (p != null) p.ApplySettings();
            });
        }, UIKit.BrownLight, 42), 96);
        UIKit.Height(UIKit.Button(list, "레벨 선택으로", () => gm.GoToLevelSelect(), UIKit.Gray, 42), 96);
    }

    public void ShowResult(LevelResult r)
    {
        Image card;
        Image dim = NewScreen(r.cleared ? "Result" : "GameOver", new Vector2(1000, 900), out card);

        string titleText = r.cleared ? "찾았다!" : "시간 초과...";
        Text title = UIKit.Label(card.transform, titleText, 80, r.cleared ? UIKit.Orange : UIKit.BrownLight);
        UIKit.Place(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -150), new Vector2(0, -30));

        if (r.cleared)
        {
            // 별은 하나씩 '톡톡' 튀어나옵니다.
            RectTransform starRow = UIKit.Place(UIKit.Rect(card.transform, "Stars"), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-210, -290), new Vector2(210, -150));
            for (int i = 0; i < 3; i++)
            {
                bool on = i < r.stars;
                Text star = UIKit.Label(starRow, "★", 110, on ? UIKit.Star : new Color32(216, 207, 192, 255));
                UIKit.Place(star.rectTransform, new Vector2(i / 3f, 0), new Vector2((i + 1) / 3f, 1), Vector2.zero, Vector2.zero);
                if (on)
                {
                    star.gameObject.AddComponent<Outline>().effectColor = new Color(0.84f, 0.38f, 0.18f, 0.6f);
                    star.rectTransform.localScale = Vector3.zero;
                    StartCoroutine(StarPop(star.rectTransform, 0.35f + i * 0.28f));
                }
            }
        }
        else
        {
            Text sub = UIKit.Label(card.transform, "고양이가 아직 숨어 있어요. 다시 찾아볼까요?", 38, UIKit.Brown);
            UIKit.Place(sub.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -260), new Vector2(0, -160));
        }

        float best = GameSession.GetBestTime(r.levelIndex);
        string stats = "";
        stats += $"걸린 시간   <color=#F08048>{GameSession.FormatTime(r.time)}</color>{(r.newBest ? "  <color=#F472B6>최고 기록!</color>" : "")}\n";
        stats += $"최고 기록   {GameSession.FormatTime(best)}\n";
        stats += $"찾은 고양이   {gm.CatsFound} / {gm.CatsTotal}\n";
        stats += $"찾은 단서   {r.cluesFound} / {GameManager.ClueCount}\n";
        stats += $"힌트 사용   {r.hintsUsed}번" + (r.wrongClicks > 0 ? $"   ·   잘못 누름 {r.wrongClicks}번" : "") + "\n";
        stats += $"점수   <color=#F08048>{r.score}</color>";

        Text body = UIKit.Label(card.transform, stats, 38, UIKit.Brown, TextAnchor.UpperCenter, false);
        UIKit.Place(body.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(60, 250), new Vector2(-60, -310));
        body.lineSpacing = 1.2f;
        body.verticalOverflow = VerticalWrapMode.Truncate;
        body.resizeTextForBestFit = true;
        body.resizeTextMinSize = 28;
        body.resizeTextMaxSize = 38;

        // 버튼 위 한 줄: 새로 받은 업적, 없으면 고양이 상식
        string footer;
        if (r.achievements != null && r.achievements.Count > 0)
        {
            string names = "";
            foreach (Achievement a in r.achievements) names += (names.Length > 0 ? ", " : "") + a.title;
            footer = $"<color=#F472B6>새 업적!</color>  {names}";
        }
        else
        {
            footer = $"<color=#F08048>고양이 상식</color>  {GameStats.RandomCatFact()}";
        }
        Text footerText = UIKit.Label(card.transform, footer, 28, UIKit.BrownLight, TextAnchor.MiddleCenter, false);
        UIKit.Place(footerText.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(60, 165), new Vector2(-60, 240));
        footerText.verticalOverflow = VerticalWrapMode.Truncate;
        footerText.resizeTextForBestFit = true;
        footerText.resizeTextMinSize = 20;
        footerText.resizeTextMaxSize = 28;

        RectTransform buttons = UIKit.Place(UIKit.Rect(card.transform, "Buttons"), new Vector2(0, 0), new Vector2(1, 0), new Vector2(50, 50), new Vector2(-50, 150));
        HorizontalLayoutGroup h = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 24;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = true;
        h.childForceExpandHeight = true;

        UIKit.Button(buttons, "레벨 선택", () => gm.GoToLevelSelect(), UIKit.Gray, 38);
        UIKit.Button(buttons, "다시 하기", () => gm.RestartLevel(), UIKit.BrownLight, 38);
        if (r.cleared)
        {
            if (gm.IsLastLevel) UIKit.Button(buttons, "엔딩 보기", () => gm.GoToEnding(), UIKit.Orange, 38);
            else UIKit.Button(buttons, "다음 레벨", () => gm.PlayNextLevel(), UIKit.Orange, 38);
        }

        StartCoroutine(PopIn(card.rectTransform));
    }

    IEnumerator StarPop(RectTransform rt, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (rt == null) yield break;
        UIKit.PlayClick();
        float t = 0f;
        const float duration = 0.3f;
        while (t < duration && rt != null)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            // 0 → 1.25 → 1 로 튀어나오기
            float s = k < 0.6f ? Mathf.Lerp(0f, 1.25f, k / 0.6f) : Mathf.Lerp(1.25f, 1f, (k - 0.6f) / 0.4f);
            rt.localScale = Vector3.one * s;
            yield return null;
        }
        if (rt != null) rt.localScale = Vector3.one;
    }

    IEnumerator PopIn(RectTransform rt)
    {
        float t = 0f;
        while (t < 0.25f && rt != null)
        {
            t += Time.unscaledDeltaTime;
            float k = t / 0.25f;
            rt.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, 1f - (1f - k) * (1f - k));
            yield return null;
        }
        if (rt != null) rt.localScale = Vector3.one;
    }
}
