using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// IntroScene의 추가 화면들을 코드로 만듭니다.
/// - 타이틀 하단 메뉴 (고양이 앨범 / 게임 방법 / 설정)
/// - 레벨 선택 (고양이 사진 카드, 별, 최고 기록, 잠금)
/// - 고양이 앨범 (찾은 고양이 사진과 단서 모음)
/// - 게임 방법
/// - 기록·업적 (누적 기록과 업적 14개)
/// - 만든이 (이재선, 이두종 / 함께한 고양이 / 사용한 리소스)
/// </summary>
public class MenuUI : MonoBehaviour
{
    private Canvas canvas;
    private RectTransform titleBar;
    private RectTransform titleFooter;
    private RectTransform screenRoot;
    private Action onReplayStory;
    private Action onStart, onQuit;
    private string gameSceneName;

    /// <summary>화면(앨범/게임 방법/설정/레벨 선택)이 하나라도 열려 있는지</summary>
    public bool IsScreenOpen { get { return screenRoot != null && screenRoot.childCount > 0; } }

    public void Build(string gameScene, Action replayStory, Action start, Action quit)
    {
        gameSceneName = gameScene;
        onReplayStory = replayStory;
        onStart = start;
        onQuit = quit;

        canvas = UIKit.CreateCanvas("MenuUI", 60);
        canvas.transform.SetParent(transform, false);

        BuildTitleBar();
        screenRoot = UIKit.Stretch(UIKit.Rect(canvas.transform, "Screens"));
    }

    // 타이틀 화면에서만 보이는 메뉴. 오른쪽 아래 구석에 세로로 둡니다.
    // 시작하기/끝내기도 그림 버튼 대신 여기서 같은 모양(흰 바탕, 갈색 글씨)으로 만듭니다. 시작하기만 주황색으로 강조합니다.
    // 메뉴가 늘어나 화면을 너무 가리지 않도록 시작하기 아래 버튼들은 조금 낮게(70px) 만들고, 만든이·끝내기는 한 줄에 나란히 둡니다.
    void BuildTitleBar()
    {
        const float startHeight = 80, rowHeight = 70, spacing = 16;
        int rows = 0;

        titleBar = UIKit.Rect(canvas.transform, "TitleMenu");
        VerticalLayoutGroup v = titleBar.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        Button start = UIKit.Button(titleBar, "시작하기", () => { if (onStart != null) onStart(); }, UIKit.Orange, 40);
        UIKit.ButtonLabel(start).color = Color.white;
        UIKit.Height(start, startHeight);

        MenuButton(titleBar, "고양이 앨범", ShowAlbum, rowHeight); rows++;
        MenuButton(titleBar, "기록 · 업적", ShowRecords, rowHeight); rows++;
        MenuButton(titleBar, "게임 방법", ShowHowToPlay, rowHeight); rows++;
        MenuButton(titleBar, "설정", ShowSettings, rowHeight); rows++;

        // 만든이 | 끝내기 (웹(WebGL)에서는 '끝내기'가 동작하지 않으므로 만든이만 둡니다)
        RectTransform last = UIKit.Rect(titleBar, "CreditsQuit");
        UIKit.Height(last, rowHeight);
        HorizontalLayoutGroup h = last.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 14;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = true;
        h.childForceExpandHeight = true;
        MenuButton(last, "만든이", ShowCredits, rowHeight);
        if (!UIKit.IsWebGL) MenuButton(last, "끝내기", () => { if (onQuit != null) onQuit(); }, rowHeight);
        rows++;

        float height = startHeight + rows * (rowHeight + spacing);
        UIKit.Fixed(titleBar, new Vector2(1, 0), new Vector2(-40, 40), new Vector2(320, height));

        // 왼쪽 아래: 만든이 한 줄
        Image footer = UIKit.Panel(canvas.transform, "TitleFooter", new Color(0.29f, 0.2f, 0.15f, 0.55f));
        titleFooter = UIKit.Fixed(footer.rectTransform, new Vector2(0, 0), new Vector2(40, 40), new Vector2(470, 58));
        Text credit = UIKit.Label(footer.transform, "만든이  이재선 · 이두종", 28, Color.white);
        UIKit.Stretch(credit.rectTransform);
    }

    Button MenuButton(Transform parent, string text, Action onClick, float height)
    {
        Button b = UIKit.Button(parent, text, onClick, Color.white, 32);
        UIKit.ButtonLabel(b).color = UIKit.Brown;
        UIKit.Height(b, height);
        return b;
    }

    public void SetTitleMenuVisible(bool visible)
    {
        titleBar.gameObject.SetActive(visible);
        if (titleFooter != null) titleFooter.gameObject.SetActive(visible);
    }

    public void ShowSettings()
    {
        // 설정이 열려 있는 동안 뒤의 타이틀 메뉴는 숨기고, 닫히면 다시 보여줍니다 (ESC로 닫을 때는 CloseScreens가 처리).
        SetTitleMenuVisible(false);
        SettingsPanel.Build(screenRoot, () => SetTitleMenuVisible(true), null);
    }

    // 열려 있는 화면을 모두 닫고 타이틀로 돌아갑니다.
    public void CloseScreens()
    {
        Clear();
        SetTitleMenuVisible(true);
    }

    void Clear()
    {
        for (int i = screenRoot.childCount - 1; i >= 0; i--) Destroy(screenRoot.GetChild(i).gameObject);
    }

    Image FullScreen(string name, string title, Action onBack)
    {
        Clear();
        Image bg = UIKit.Panel(screenRoot, name, UIKit.CreamDark);
        UIKit.Stretch(bg.rectTransform);
        UIKit.FadeIn(bg.gameObject);

        Text header = UIKit.Label(bg.transform, title, 76, UIKit.Brown);
        UIKit.Place(header.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -150), new Vector2(0, -30));
        Outline o = header.gameObject.AddComponent<Outline>();
        o.effectColor = Color.white;
        o.effectDistance = new Vector2(3, -3);

        Button back = UIKit.Button(bg.transform, "◀ 뒤로", () =>
        {
            Destroy(bg.gameObject);
            if (onBack != null) onBack();
        }, UIKit.Gray, 36);
        UIKit.Fixed((RectTransform)back.transform, new Vector2(0, 1), new Vector2(40, -40), new Vector2(220, 90));
        return bg;
    }

    // ===== 레벨 선택 =====

    public void ShowLevelSelect()
    {
        SetTitleMenuVisible(false);
        LevelDatabase db = LevelDatabase.Load();
        Image bg = FullScreen("LevelSelect", "어떤 고양이를 찾을까?", () => SetTitleMenuVisible(true));

        // 카드는 기본 330x560이지만 좁은 화면(4:3)이나 낮은 화면(울트라와이드)에서는 min 크기까지 함께 줄어듭니다.
        RectTransform grid = UIKit.Place(UIKit.Rect(bg.transform, "Grid"), Vector2.zero, Vector2.one, new Vector2(80, 150), new Vector2(-80, -180));
        HorizontalLayoutGroup g = grid.gameObject.AddComponent<HorizontalLayoutGroup>();
        g.spacing = 30;
        g.childAlignment = TextAnchor.MiddleCenter;
        g.childControlWidth = true;
        g.childControlHeight = true;
        g.childForceExpandWidth = false;
        g.childForceExpandHeight = false;

        for (int i = 0; i < db.LevelCount; i++)
        {
            BuildLevelCard(grid, i, db.GetLevel(i));
        }

        // 하단: 진행도 + 스토리 다시 보기
        int totalStars = 0;
        for (int i = 0; i < db.LevelCount; i++) totalStars += GameSession.GetStars(i);
        Text progress = UIKit.Label(bg.transform, $"모은 별  <color=#FFC428>★</color> {totalStars} / {db.LevelCount * 3}", 40, UIKit.Brown);
        UIKit.Fixed(progress.rectTransform, new Vector2(0, 0), new Vector2(80, 40), new Vector2(600, 90));
        progress.alignment = TextAnchor.MiddleLeft;

        Button story = UIKit.Button(bg.transform, "스토리 다시 보기", () =>
        {
            Clear();
            if (onReplayStory != null) onReplayStory();
        }, UIKit.BrownLight, 34);
        UIKit.Fixed((RectTransform)story.transform, new Vector2(1, 0), new Vector2(-80, 40), new Vector2(360, 90));
    }

    void BuildLevelCard(Transform parent, int index, CatLevel level)
    {
        bool unlocked = GameSession.IsUnlocked(index);

        Image card = UIKit.Card(parent, "Level" + (index + 1));
        LayoutElement size = card.gameObject.AddComponent<LayoutElement>();
        size.preferredWidth = 330;
        size.minWidth = 230;
        size.preferredHeight = 560;
        size.minHeight = 460;

        Button button = card.gameObject.AddComponent<Button>();
        button.targetGraphic = card;
        button.interactable = unlocked;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.93f, 0.85f);
        colors.disabledColor = new Color(0.9f, 0.88f, 0.84f, 1f); // 잠긴 카드도 글자가 읽히도록 살짝만 어둡게
        button.colors = colors;
        button.onClick.AddListener(() =>
        {
            UIKit.PlayClick();
            GameSession.SelectedLevel = index;
            SceneManager.LoadScene(gameSceneName);
        });

        Text number = UIKit.Label(card.transform, $"LEVEL {index + 1}", 34, unlocked ? UIKit.Orange : UIKit.BrownLight);
        UIKit.Place(number.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -70), new Vector2(0, -15));

        // 사진: 위 75px, 아래 240px(제목/정보/기록 영역)를 뺀 나머지를 채웁니다.
        RawImage photo = UIKit.Photo(card.transform, level.photo);
        UIKit.Place((RectTransform)photo.transform.parent, Vector2.zero, Vector2.one, new Vector2(20, 240), new Vector2(-20, -75));
        if (!unlocked)
        {
            photo.color = new Color(0.25f, 0.22f, 0.2f);
            Text lockText = UIKit.Label(photo.transform.parent, "잠김", 48, Color.white);
            UIKit.Stretch(lockText.rectTransform);
            lockText.gameObject.AddComponent<Outline>().effectColor = UIKit.Brown;
        }

        Text title = UIKit.Label(card.transform, unlocked ? level.title : "???", 36, UIKit.Brown);
        UIKit.Place(title.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(15, 175), new Vector2(-15, 235));
        FitText(title, 26, 36);

        string info;
        if (unlocked)
        {
            info = $"고양이 {level.targets.Length}마리";
            info += level.timeLimit > 0 ? $" · {GameSession.FormatTime(level.timeLimit)}" : " · 시간 무제한";
            if (level.decoyCount > 0) info += $"\n<color=#F472B6>옆집 고양이 {level.decoyCount}마리 주의</color>";
        }
        else
        {
            info = "이전 레벨을 깨면 열려요";
        }
        Text infoText = UIKit.Label(card.transform, info, 26, UIKit.BrownLight, TextAnchor.UpperCenter, false);
        UIKit.Place(infoText.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(15, 100), new Vector2(-15, 175));
        FitText(infoText, 20, 26);

        // 열렸지만 아직 깨지 않은 레벨에는 'NEW' 딱지를 붙입니다.
        if (unlocked && !GameSession.IsCleared(index))
        {
            Image badge = UIKit.Panel(card.transform, "NewBadge", UIKit.Pink);
            UIKit.Fixed(badge.rectTransform, new Vector2(1, 1), new Vector2(14, 14), new Vector2(104, 50));
            badge.rectTransform.localRotation = Quaternion.Euler(0, 0, -8f);
            badge.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.25f);
            Text newText = UIKit.Label(badge.transform, "NEW", 30, Color.white);
            UIKit.Stretch(newText.rectTransform);
            badge.gameObject.AddComponent<UIBob>();
        }

        float best = GameSession.GetBestTime(index);
        string record = UIKit.Stars(GameSession.GetStars(index)) + (best >= 0 ? $"\n<size=24>최고 {GameSession.FormatTime(best)}</size>" : "");
        Text recordText = UIKit.Label(card.transform, record, 46, UIKit.Star, TextAnchor.UpperCenter);
        UIKit.Place(recordText.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 5), new Vector2(0, 105));
    }

    // 칸보다 글이 길면 글자 크기를 줄입니다.
    static void FitText(Text text, int min, int max)
    {
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = min;
        text.resizeTextMaxSize = max;
    }

    // ===== 고양이 앨범 =====

    public void ShowAlbum()
    {
        SetTitleMenuVisible(false);
        LevelDatabase db = LevelDatabase.Load();
        Image bg = FullScreen("Album", "고양이 앨범", () => SetTitleMenuVisible(true));

        // 화면 높이가 낮아도(울트라와이드) 다 들어가도록 세로는 비율(앵커)로 나눕니다.
        // 위: 레벨을 깨면 공개되는 고양이 사진
        Text catsHeader = UIKit.Label(bg.transform, "찾은 고양이", 40, UIKit.Orange, TextAnchor.MiddleLeft);
        UIKit.Place(catsHeader.rectTransform, new Vector2(0, 0.79f), new Vector2(1, 0.85f), new Vector2(100, 8), new Vector2(-100, 0));

        RectTransform catRow = UIKit.Place(UIKit.Rect(bg.transform, "Cats"), new Vector2(0, 0.5f), new Vector2(1, 0.79f), new Vector2(100, 0), new Vector2(-100, -4));
        HorizontalLayoutGroup h = catRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 30;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;

        for (int i = 0; i < db.LevelCount; i++)
        {
            CatLevel level = db.GetLevel(i);
            bool cleared = GameSession.IsCleared(i);

            Image card = UIKit.Card(catRow, "AlbumCat" + i);
            LayoutElement size = card.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = 300;
            size.minWidth = 200;
            size.preferredHeight = 300;
            size.minHeight = 200;

            // 찾은 고양이 카드를 누르면 크게 보기(고양이 프로필)가 열립니다.
            if (cleared)
            {
                int levelIndex = i;
                Button open = card.gameObject.AddComponent<Button>();
                open.targetGraphic = card;
                ColorBlock colors = open.colors;
                colors.highlightedColor = new Color(1f, 0.93f, 0.85f);
                open.colors = colors;
                open.onClick.AddListener(() =>
                {
                    UIKit.PlayClick();
                    ShowCatProfile(levelIndex);
                });
                card.gameObject.AddComponent<UIButtonFx>();
            }

            RawImage photo = UIKit.Photo(card.transform, cleared ? level.photo : null);
            UIKit.Place((RectTransform)photo.transform.parent, Vector2.zero, Vector2.one, new Vector2(15, 65), new Vector2(-15, -15));
            if (!cleared)
            {
                Text q = UIKit.Label(photo.transform.parent, "?", 100, UIKit.BrownLight);
                UIKit.Stretch(q.rectTransform);
            }

            string names = "";
            foreach (CatTarget t in level.targets) names += (names.Length > 0 ? ", " : "") + t.catName;
            Text caption = UIKit.Label(card.transform, cleared ? names : $"LEVEL {i + 1}", 30, UIKit.Brown);
            UIKit.Place(caption.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(10, 5), new Vector2(-10, 60));
            FitText(caption, 22, 30);
        }

        Text tip = UIKit.Label(bg.transform, "찾은 고양이 사진을 누르면 크게 볼 수 있어요", 26, UIKit.BrownLight, TextAnchor.MiddleRight, false);
        UIKit.Place(tip.rectTransform, new Vector2(0, 0.79f), new Vector2(1, 0.85f), new Vector2(100, 8), new Vector2(-100, 0));

        // 아래: 집 안에서 찾은 단서 (2칸 x 3줄, 화면 크기에 맞춰 늘어나고 줄어듭니다)
        int found = 0;
        for (int i = 0; i < db.clues.Count; i++) if (GameSession.IsClueFound(i)) found++;
        Text cluesHeader = UIKit.Label(bg.transform, $"집 안의 단서  {found} / {db.clues.Count}", 40, UIKit.Orange, TextAnchor.MiddleLeft);
        UIKit.Place(cluesHeader.rectTransform, new Vector2(0, 0.42f), new Vector2(1, 0.48f), new Vector2(100, 8), new Vector2(-100, 0));

        RectTransform clueGrid = UIKit.Place(UIKit.Rect(bg.transform, "Clues"), new Vector2(0, 0.04f), new Vector2(1, 0.42f), new Vector2(100, 0), new Vector2(-100, -4));
        VerticalLayoutGroup rows = UIKit.VerticalLayout(clueGrid.gameObject, 16, 0);
        rows.childForceExpandHeight = true;

        RectTransform row = null;
        for (int i = 0; i < db.clues.Count; i++)
        {
            if (i % 2 == 0)
            {
                row = UIKit.Rect(clueGrid, "Row" + (i / 2));
                HorizontalLayoutGroup cells = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                cells.spacing = 30;
                cells.childControlWidth = true;
                cells.childControlHeight = true;
                cells.childForceExpandWidth = true;
                cells.childForceExpandHeight = true;
            }

            bool isFound = GameSession.IsClueFound(i);
            Image clue = UIKit.Card(row, "Clue" + i);
            string text = isFound ? db.clues[i].text : "아직 찾지 못한 단서예요. 집 안을 잘 살펴보세요!";
            Text label = UIKit.Label(clue.transform, $"{i + 1}.  {text}", 30, isFound ? UIKit.Brown : UIKit.Gray, TextAnchor.MiddleLeft, isFound);
            UIKit.Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(30, 5), new Vector2(-30, -5));
            FitText(label, 22, 30);

            // 홀수 개일 때 마지막 줄의 빈칸
            if (i == db.clues.Count - 1 && i % 2 == 0) UIKit.Rect(row, "Spacer");
        }
    }

    // ===== 게임 방법 =====

    public void ShowHowToPlay()
    {
        SetTitleMenuVisible(false);
        Image bg = FullScreen("HowToPlay", "게임 방법", () => SetTitleMenuVisible(true));

        string left =
            "<color=#F08048>목표</color>\n" +
            "레벨마다 보여주는 사진 속 고양이를 집 안에서 모두 찾아주세요.\n" +
            "레벨 2부터는 고양이가 판마다 다른 곳에 숨어요!\n\n" +
            "<color=#F08048>조작</color>\n" +
            "WASD 또는 ↑↓ 로 걷기\n" +
            "마우스 또는 ←→ 로 둘러보기\n" +
            "V 로 1인칭/3인칭 시점 전환\n" +
            "Space 점프 · Ctrl 앉기 (가구 밑 들여다보기)\n" +
            "발바닥 커서가 주황색이 되고 [E] 안내가 뜨면 E 로 상호작용\n" +
            "ESC / P 일시정지";
        string right =
            "<color=#F08048>힌트 (H)</color>\n" +
            "가장 가까운 고양이가 \"야옹~\" 울고, 방향 화살표가 잠깐 나타나요.\n" +
            "힌트를 쓰지 않으면 별을 더 받을 수 있어요.\n\n" +
            "<color=#F472B6>옆집 고양이 주의</color>\n" +
            "사진과 다른 색의 고양이를 누르면 시간이 깎여요.\n\n" +
            "<color=#F08048>단서</color>\n" +
            "집 안 곳곳의 단서를 찾으면 점수와 앨범 기록이 남아요.\n\n" +
            "<color=#F08048>업적</color>\n" +
            "고양이를 안아주고 레벨을 깨면 업적 14개가 하나씩 열려요. 타이틀의 '기록 · 업적'에서 확인하세요.";

        HowToCard(bg.transform, "Left", left, new Vector2(0, 0), new Vector2(0.5f, 1), new Vector2(120, 70), new Vector2(-20, -190));
        HowToCard(bg.transform, "Right", right, new Vector2(0.5f, 0), new Vector2(1, 1), new Vector2(20, 70), new Vector2(-120, -190));
    }

    void HowToCard(Transform parent, string name, string text, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        Image card = UIKit.Card(parent, name);
        UIKit.Place(card.rectTransform, anchorMin, anchorMax, offsetMin, offsetMax);

        Text body = UIKit.Label(card.transform, text, 36, UIKit.Brown, TextAnchor.UpperLeft, false);
        UIKit.Place(body.rectTransform, Vector2.zero, Vector2.one, new Vector2(50, 40), new Vector2(-50, -40));
        body.lineSpacing = 1.1f;
        // 화면 비율이 달라도 카드 밖으로 넘치지 않게 글자 크기를 자동으로 줄입니다.
        body.verticalOverflow = VerticalWrapMode.Truncate;
        body.resizeTextForBestFit = true;
        body.resizeTextMinSize = 26;
        body.resizeTextMaxSize = 36;
    }

    // ===== 고양이 프로필 (앨범에서 사진을 눌렀을 때) =====

    public void ShowCatProfile(int levelIndex)
    {
        LevelDatabase db = LevelDatabase.Load();
        CatLevel level = db.GetLevel(levelIndex);

        Image dim = UIKit.Panel(screenRoot, "CatProfile", UIKit.Dim);
        UIKit.Stretch(dim.rectTransform);
        UIKit.FadeIn(dim.gameObject, 0.15f);
        // 바깥(어두운 곳)을 눌러도 닫힙니다.
        Button outside = dim.gameObject.AddComponent<Button>();
        outside.transition = Selectable.Transition.None;
        outside.onClick.AddListener(() => { UIKit.PlayClick(); Destroy(dim.gameObject); });

        Image card = UIKit.Card(dim.transform, "Card");
        UIKit.Fixed(card.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240, 720));
        card.gameObject.AddComponent<Button>().transition = Selectable.Transition.None; // 카드 안을 눌러서는 닫히지 않게

        RawImage photo = UIKit.Photo(card.transform, level.photo);
        UIKit.Fixed((RectTransform)photo.transform.parent, new Vector2(0, 0.5f), new Vector2(45, 0), new Vector2(560, 630));

        RectTransform right = UIKit.Place(UIKit.Rect(card.transform, "Info"), Vector2.zero, Vector2.one, new Vector2(650, 150), new Vector2(-50, -45));

        string names = "";
        foreach (CatTarget t in level.targets) names += (names.Length > 0 ? " · " : "") + t.catName;
        Text header = UIKit.Label(right, $"<size=30><color=#F08048>LEVEL {levelIndex + 1}  {level.title}</color></size>\n{names}", 64, UIKit.Brown, TextAnchor.UpperLeft);
        UIKit.Place(header.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -170), Vector2.zero);
        header.resizeTextForBestFit = true;
        header.resizeTextMinSize = 30;
        header.resizeTextMaxSize = 64;

        string body = "";
        foreach (CatTarget t in level.targets)
        {
            body += $"<color=#F08048>{t.catName}</color>  안아준 횟수 {GameStats.HugsOf(t.catName)}번\n";
        }
        body += $"\n<color=#F08048>받은 별</color>  {UIKit.Stars(GameSession.GetStars(levelIndex))}\n";
        body += $"<color=#F08048>최고 기록</color>  {GameSession.FormatTime(GameSession.GetBestTime(levelIndex))}\n";
        if (!string.IsNullOrEmpty(level.description)) body += $"\n<size=28>{level.description}</size>";

        Text info = UIKit.Label(right, body, 36, UIKit.Brown, TextAnchor.UpperLeft, false);
        UIKit.Place(info.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -185));
        info.lineSpacing = 1.15f;
        FitText(info, 24, 36);

        Button close = UIKit.Button(card.transform, "닫기", () => Destroy(dim.gameObject), UIKit.Orange, 40);
        UIKit.Fixed((RectTransform)close.transform, new Vector2(1, 0), new Vector2(-50, 45), new Vector2(260, 90));
    }

    // ===== 기록 · 업적 =====

    public void ShowRecords()
    {
        SetTitleMenuVisible(false);
        LevelDatabase db = LevelDatabase.Load();
        Image bg = FullScreen("Records", "기록 · 업적", () => SetTitleMenuVisible(true));

        // 왼쪽: 누적 기록
        Image statsCard = UIKit.Card(bg.transform, "Stats");
        UIKit.Place(statsCard.rectTransform, new Vector2(0, 0), new Vector2(0.36f, 1), new Vector2(80, 50), new Vector2(-15, -180));

        Text statsTitle = UIKit.Label(statsCard.transform, "나의 기록", 44, UIKit.Orange);
        UIKit.Place(statsTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -90), new Vector2(0, -20));

        // 고양이별 안아준 횟수 (레벨에 나오는 고양이 이름을 순서대로 모읍니다)
        System.Collections.Generic.List<string> catNames = new System.Collections.Generic.List<string>();
        for (int i = 0; i < db.LevelCount; i++)
            foreach (CatTarget t in db.GetLevel(i).targets)
                if (!catNames.Contains(t.catName)) catNames.Add(t.catName);
        string perCat = "";
        foreach (string n in catNames) perCat += (perCat.Length > 0 ? "  " : "") + $"{n} {GameStats.HugsOf(n)}";

        string stats =
            StatLine("플레이", $"{GameStats.Plays}판") +
            StatLine("깬 판 / 시간 초과", $"{GameStats.Clears} / {GameStats.Fails}") +
            StatLine("안아준 고양이", $"{GameStats.CatsHugged}번") +
            $"<size=26>{perCat}</size>\n" +
            StatLine("모은 별", $"{GameStats.TotalStars} / {db.LevelCount * 3}") +
            StatLine("찾은 단서", $"{GameStats.CluesFound} / {GameManager.ClueCount}") +
            StatLine("힌트 사용", $"{GameStats.HintsUsed}번") +
            StatLine("옆집 고양이 착각", $"{GameStats.WrongClicks}번") +
            StatLine("가장 빠른 클리어", GameSession.FormatTime(GameStats.FastestClear)) +
            StatLine("최고 점수", $"{GameStats.BestScore}") +
            StatLine("함께한 시간", GameStats.FormatPlayTime(GameStats.PlaySeconds));

        Text statsText = UIKit.Label(statsCard.transform, stats, 32, UIKit.Brown, TextAnchor.UpperLeft, false);
        UIKit.Place(statsText.rectTransform, Vector2.zero, Vector2.one, new Vector2(45, 30), new Vector2(-45, -100));
        statsText.lineSpacing = 1.18f;
        FitText(statsText, 20, 32);

        // 오른쪽: 업적 (2칸씩)
        System.Collections.Generic.List<Achievement> list = GameStats.All;
        Text achTitle = UIKit.Label(bg.transform, $"업적  <color=#F08048>{GameStats.UnlockedCount}</color> / {list.Count}", 44, UIKit.Brown, TextAnchor.MiddleLeft);
        UIKit.Place(achTitle.rectTransform, new Vector2(0.36f, 1), new Vector2(1, 1), new Vector2(25, -245), new Vector2(-80, -180));

        RectTransform grid = UIKit.Place(UIKit.Rect(bg.transform, "Achievements"), new Vector2(0.36f, 0), new Vector2(1, 1), new Vector2(25, 50), new Vector2(-80, -255));
        VerticalLayoutGroup rows = UIKit.VerticalLayout(grid.gameObject, 12, 0);
        rows.childForceExpandHeight = true;

        RectTransform row = null;
        for (int i = 0; i < list.Count; i++)
        {
            if (i % 2 == 0)
            {
                row = UIKit.Rect(grid, "Row" + (i / 2));
                HorizontalLayoutGroup cells = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                cells.spacing = 18;
                cells.childControlWidth = true;
                cells.childControlHeight = true;
                cells.childForceExpandWidth = true;
                cells.childForceExpandHeight = true;
            }
            AchievementCard(row, list[i]);
            if (i == list.Count - 1 && i % 2 == 0) UIKit.Rect(row, "Spacer");
        }
    }

    static string StatLine(string label, string value)
    {
        return $"<color=#8C6C56>{label}</color>   {value}\n";
    }

    void AchievementCard(Transform parent, Achievement a)
    {
        bool done = a.Unlocked;
        Image card = UIKit.Panel(parent, "Ach_" + a.id, done ? UIKit.Cream : new Color32(236, 226, 206, 255));
        if (done)
        {
            Outline o = card.gameObject.AddComponent<Outline>();
            o.effectColor = UIKit.Star;
            o.effectDistance = new Vector2(3, -3);
        }

        // 왼쪽 배지
        Image badge = UIKit.Panel(card.transform, "Badge", done ? UIKit.Star : UIKit.Gray);
        UIKit.Fixed(badge.rectTransform, new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(76, 76));
        Text icon = UIKit.Label(badge.transform, a.icon, 30, done ? UIKit.Brown : Color.white);
        UIKit.Place(icon.rectTransform, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
        FitText(icon, 14, 30);

        int value = a.progress != null ? Mathf.Min(a.progress(), a.goal) : 0;
        string state = done ? "<color=#62B26E>달성!</color>" : (a.goal > 1 ? $"{value} / {a.goal}" : "");
        Text text = UIKit.Label(card.transform, $"{a.title}  <size=22>{state}</size>\n<size=22><color=#8C6C56>{a.description}</color></size>", 28, done ? UIKit.Brown : UIKit.BrownLight, TextAnchor.MiddleLeft);
        UIKit.Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(104, 4), new Vector2(-12, -4));
        FitText(text, 16, 28);
    }

    // ===== 만든이 =====

    public void ShowCredits()
    {
        SetTitleMenuVisible(false);
        LevelDatabase db = LevelDatabase.Load();
        Image bg = FullScreen("Credits", "만든이", () => SetTitleMenuVisible(true));
        Sprite paw = Resources.Load<Sprite>("UI/paw");

        // 만든 사람 두 명
        RectTransform makers = UIKit.Place(UIKit.Rect(bg.transform, "Makers"), new Vector2(0, 0.52f), new Vector2(1, 0.82f), new Vector2(100, 0), new Vector2(-100, 0));
        HorizontalLayoutGroup h = makers.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 70;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = true;

        string[] names = { "이재선", "이두종" };
        for (int i = 0; i < names.Length; i++)
        {
            Image card = UIKit.Card(makers, "Maker" + i);
            LayoutElement le = card.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 480;
            le.minWidth = 300;

            if (paw != null)
            {
                Image icon = UIKit.Panel(card.transform, "Paw", UIKit.Orange);
                icon.sprite = paw;
                icon.preserveAspect = true;
                UIKit.Fixed(icon.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(84, 84));
                UIBob bob = icon.gameObject.AddComponent<UIBob>();
                bob.phase = i * 1.3f;
            }

            Text name = UIKit.Label(card.transform, names[i], 76, UIKit.Brown);
            UIKit.Place(name.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(10, 20), new Vector2(-10, -100));
            FitText(name, 44, 76);
        }

        // 함께한 고양이 (레벨에 나오는 순서대로, 사진은 그 고양이가 처음 나오는 레벨 사진)
        Text catsHeader = UIKit.Label(bg.transform, "함께한 고양이", 38, UIKit.Orange);
        UIKit.Place(catsHeader.rectTransform, new Vector2(0, 0.44f), new Vector2(1, 0.5f), Vector2.zero, Vector2.zero);

        RectTransform catRow = UIKit.Place(UIKit.Rect(bg.transform, "Cats"), new Vector2(0, 0.2f), new Vector2(1, 0.44f), new Vector2(100, 0), new Vector2(-100, -4));
        HorizontalLayoutGroup cr = catRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        cr.spacing = 34;
        cr.childAlignment = TextAnchor.MiddleCenter;
        cr.childControlWidth = true;
        cr.childControlHeight = true;
        cr.childForceExpandWidth = false;
        cr.childForceExpandHeight = true;

        System.Collections.Generic.List<string> seen = new System.Collections.Generic.List<string>();
        for (int i = 0; i < db.LevelCount; i++)
        {
            CatLevel level = db.GetLevel(i);
            foreach (CatTarget t in level.targets)
            {
                if (seen.Contains(t.catName)) continue;
                seen.Add(t.catName);

                Image card = UIKit.Card(catRow, "Cat_" + t.catName);
                LayoutElement le = card.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 230;
                le.minWidth = 150;

                RawImage photo = UIKit.Photo(card.transform, level.photo);
                UIKit.Place((RectTransform)photo.transform.parent, Vector2.zero, Vector2.one, new Vector2(12, 56), new Vector2(-12, -12));
                Text label = UIKit.Label(card.transform, t.catName, 32, UIKit.Brown);
                UIKit.Place(label.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(5, 4), new Vector2(-5, 54));
            }
        }

        // 사용한 리소스 (메이플스토리 서체는 출처 표시가 필요합니다)
        string resources =
            "<color=#F08048>사용한 리소스</color>\n" +
            "글꼴 메이플스토리 서체 (넥슨코리아) · 3D 집 Apartment Kit (Brick Project Studio) · UI Cute GUI Pack Lite · 조준점 OccaSoftware Crosshairs\n" +
            "효과음 CC0 · 일부 3D 모델과 배경음악은 AI 도구로 만들었어요 · 고양이 사진과 고양이 집 모델은 만든이들이 직접 찍고 만들었어요";
        Text res = UIKit.Label(bg.transform, resources, 26, UIKit.BrownLight, TextAnchor.MiddleCenter, false);
        UIKit.Place(res.rectTransform, new Vector2(0, 0.075f), new Vector2(1, 0.19f), new Vector2(120, 0), new Vector2(-120, 0));
        FitText(res, 16, 26);

        Text thanks = UIKit.Label(bg.transform, "플레이해 주셔서 고마워요!  야옹~", 34, UIKit.Orange);
        UIKit.Place(thanks.rectTransform, new Vector2(0, 0.01f), new Vector2(1, 0.075f), Vector2.zero, Vector2.zero);
    }
}
