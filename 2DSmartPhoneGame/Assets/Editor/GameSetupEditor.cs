using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEditor.Events;

/// <summary>
/// Unityエディタ上でゲーム全体のシーン構成、UI生成、およびスクリプトの紐付けを1クリックで完了させるためのエディタ拡張クラスです。
/// ※このスクリプトは必ず Assets/Editor フォルダ内に配置してください。
/// </summary>
[InitializeOnLoad]
public class GameSetupEditor : EditorWindow
{
    private static DefaultControls.Resources uiResources;

    static GameSetupEditor()
    {
        // エディタ起動時およびスクリプトコンパイル時に自動的に再生開始シーンをTitleシーンに固定
        SetPlayModeStartScene();
    }

    public static void SetPlayModeStartScene()
    {
        SceneAsset titleScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Title.unity");
        if (titleScene != null)
        {
            if (EditorSceneManager.playModeStartScene != titleScene)
            {
                EditorSceneManager.playModeStartScene = titleScene;
            }
        }
    }

    private static void GetDefaultUIResources()
    {
        if (uiResources.standard == null)
        {
            // Unity組み込みのUI標準スプライトを取得して設定します。
            uiResources = new DefaultControls.Resources();
            uiResources.standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            uiResources.background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            uiResources.inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd");
            uiResources.knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            uiResources.checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
            uiResources.dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd");
            uiResources.mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd");
        }
    }

    [MenuItem("Tools/Setup 2D Tap Game")]
    public static void SetupGame()
    {
        if (!Application.isBatchMode)
        {
            bool confirm = EditorUtility.DisplayDialog(
                "ゲーム環境の自動構築",
                "Title, Game, Result シーンを自動的に新規作成し、必要なオブジェクト、UI、および各スクリプトの変数紐付けを自動で行います。よろしいですか？\n(既存の同名シーンファイルがある場合は上書きされます)",
                "はい", "いいえ"
            );

            if (!confirm) return;
        }

        // UI用デフォルトリソースの読み込み
        GetDefaultUIResources();

        // 1. 各シーンの作成
        CreateTitleScene();
        CreateGameScene();
        CreateResultScene();

        // 2. シーン内の Missing スクリプトを自動クリーンアップ (警告消去)
        CleanupMissingScriptsInAllScenes();

        // 3. Build Settings に登録
        RegisterScenesInBuildSettings();

        // 4. エディタの再生開始シーンをTitleシーンに固定する
        SetPlayModeStartScene();

        // 完了通知
        if (!Application.isBatchMode)
        {
            EditorUtility.DisplayDialog(
                "構築完了", 
                "ゲームの自動構築が完了しました！\n\n【次の手順】\n1. Projectウィンドウの Assets/Scenes/Title シーンをダブルクリックして開きます。\n2. Unityエディタ上部の Play ボタンを押してゲームを開始してください。", 
                "OK"
            );
        }
    }

    [MenuItem("Tools/Build Android APK")]
    public static void BuildAndroid()
    {
        BuildPlayerOptions options = new BuildPlayerOptions();
        options.scenes = new string[] {
            "Assets/Scenes/Title.unity",
            "Assets/Scenes/Game.unity",
            "Assets/Scenes/Result.unity"
        };
        options.locationPathName = "../exe/Reflex_Tap.apk";
        options.target = BuildTarget.Android;
        options.options = BuildOptions.None;
        BuildPipeline.BuildPlayer(options);
    }

    private static void CreateTitleScene()
    {
        // 既存のオブジェクトを含まないデフォルトシーンを作成
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        
        // Canvasの作成
        GameObject canvasObj = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        // CanvasScalerのスケール設定 (画面解像度に合わせてUIサイズを自動拡大縮小)
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        // EventSystemの作成
        CreateEventSystem();

        // 背景オブジェクトの作成 (ネオン背景エフェクトをアタッチ)
        GameObject bgObj = CreateSafeImage(uiResources);
        bgObj.transform.SetParent(canvasObj.transform, false);
        bgObj.name = "NeonBackground";
        bgObj.transform.SetAsFirstSibling(); // 最背面に設定
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        bgRect.anchoredPosition = Vector2.zero;
        
        Image bgImg = bgObj.GetComponent<Image>();
        if (bgImg != null)
        {
            bgImg.color = new Color(0.08f, 0.08f, 0.16f, 1f); // ディープネイビーで統一
        }
        
        var bgEffect = bgObj.AddComponent<Antigravity.UIEffects.NeonBackgroundEffect>();
        bgEffect.particleSprite = uiResources.knob;
        bgEffect.particleCount = 22;

        // タイトルテキスト作成
        GameObject titleTextObj = CreateSafeText(uiResources);
        titleTextObj.transform.SetParent(canvasObj.transform, false);
        titleTextObj.name = "TitleText";
        Text titleText = titleTextObj.GetComponent<Text>();
        titleText.text = "2D REFLEX TAP";
        titleText.fontSize = 88;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = Color.white;
        RectTransform titleRect = titleTextObj.GetComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0, 355);
        titleRect.sizeDelta = new Vector2(845, 169);

        // タイトルに豪華浮遊＆ネオンカラー回転を追加
        var titleJuice = titleTextObj.AddComponent<Antigravity.UIEffects.TextJuiceEffect>();
        titleJuice.floatAmplitude = 12f;
        titleJuice.floatSpeed = 1.6f;
        titleJuice.pulseAmplitude = 0.06f;
        titleJuice.pulseSpeed = 1.3f;
        titleJuice.enableRainbow = true;

        // 遊び方説明テキスト作成
        GameObject descTextObj = CreateSafeText(uiResources);
        descTextObj.transform.SetParent(canvasObj.transform, false);
        descTextObj.name = "DescriptionText";
        Text descText = descTextObj.GetComponent<Text>();
        descText.text = "中央に現れる円を最速でタップせよ！\n(制限時間 30 秒)";
        descText.fontSize = 40;
        descText.alignment = TextAnchor.MiddleCenter;
        descText.color = new Color(0.7f, 0.7f, 0.7f, 1f);
        RectTransform descRect = descTextObj.GetComponent<RectTransform>();
        descRect.anchoredPosition = new Vector2(0, 127);
        descRect.sizeDelta = new Vector2(845, 169);

        // 説明テキストにも軽めのバウンスを追加
        var descJuice = descTextObj.AddComponent<Antigravity.UIEffects.TextJuiceEffect>();
        descJuice.floatAmplitude = 4f;
        descJuice.floatSpeed = 2.0f;
        descJuice.enablePulse = false;
        descJuice.enableRainbow = false;

        // ハイスコア表示テキスト作成 (追加)
        GameObject highScoreTextObj = CreateSafeText(uiResources);
        highScoreTextObj.transform.SetParent(canvasObj.transform, false);
        highScoreTextObj.name = "HighScoreText";
        Text highScoreText = highScoreTextObj.GetComponent<Text>();
        highScoreText.text = "HIGH SCORE: 0";
        highScoreText.fontSize = 44;
        highScoreText.alignment = TextAnchor.MiddleCenter;
        highScoreText.color = new Color(1f, 0.85f, 0.1f, 1f);
        RectTransform highScoreRect = highScoreTextObj.GetComponent<RectTransform>();
        highScoreRect.anchoredPosition = new Vector2(0, -60);
        highScoreRect.sizeDelta = new Vector2(845, 85);

        // ハイスコアテキストに優雅なバウンスを追加
        var highScoreJuice = highScoreTextObj.AddComponent<Antigravity.UIEffects.TextJuiceEffect>();
        highScoreJuice.floatAmplitude = 5f;
        highScoreJuice.floatSpeed = 2.2f;
        highScoreJuice.pulseAmplitude = 0.03f;
        highScoreJuice.pulseSpeed = 1.8f;
        highScoreJuice.enableRainbow = false; // 黄色ネオンを固定

        // スタートボタン作成
        GameObject startBtnObj = CreateSafeButton(uiResources);
        startBtnObj.transform.SetParent(canvasObj.transform, false);
        startBtnObj.name = "StartButton";
        Button startButton = startBtnObj.GetComponent<Button>();
        RectTransform btnRect = startBtnObj.GetComponent<RectTransform>();
        btnRect.anchoredPosition = new Vector2(0, -253);
        btnRect.sizeDelta = new Vector2(372, 110);
        
        // スタートボタンの装飾
        Image startBtnImg = startBtnObj.GetComponent<Image>();
        if (startBtnImg != null) startBtnImg.color = new Color(0f, 0.8f, 0.4f, 1f); // ネオングリーン

        Text startBtnText = startBtnObj.GetComponentInChildren<Text>();
        startBtnText.text = "START";
        startBtnText.fontSize = 44;
        startBtnText.color = Color.white;

        // スタートボタンに鼓動パルスを追加
        startBtnObj.AddComponent<Antigravity.UIEffects.ButtonJuiceEffect>();

        // デバッグ用ハイスコアリセットボタン作成 (追加)
        GameObject resetBtnObj = CreateSafeButton(uiResources);
        resetBtnObj.transform.SetParent(canvasObj.transform, false);
        resetBtnObj.name = "ResetHighScoreButton";
        Button resetButton = resetBtnObj.GetComponent<Button>();
        RectTransform resetRect = resetBtnObj.GetComponent<RectTransform>();
        // 画面の右下に配置 (AnchorBottomRight, PivotRightBottom)
        resetRect.anchorMin = new Vector2(1, 0);
        resetRect.anchorMax = new Vector2(1, 0);
        resetRect.pivot = new Vector2(1, 0);
        resetRect.anchoredPosition = new Vector2(-26, 26);
        resetRect.sizeDelta = new Vector2(253, 55);

        Image resetImg = resetBtnObj.GetComponent<Image>();
        if (resetImg != null) resetImg.color = new Color(0.85f, 0.25f, 0.25f, 0.75f); // 薄赤

        Text resetTxt = resetBtnObj.GetComponentInChildren<Text>();
        resetTxt.text = "RESET SCORE (DEBUG)";
        resetTxt.fontSize = 18;
        resetTxt.color = Color.white;

        // --- ルール説明用UIの作成 (追加) ---
        
        // 1. 左上の「HOW TO PLAY」ボタンの作成
        GameObject ruleBtnObj = CreateSafeButton(uiResources);
        ruleBtnObj.transform.SetParent(canvasObj.transform, false);
        ruleBtnObj.name = "RuleButton";
        Button ruleButton = ruleBtnObj.GetComponent<Button>();
        RectTransform ruleRect = ruleBtnObj.GetComponent<RectTransform>();
        // アンカーを左上に固定 (AnchorTopLeft, PivotTopLeft)
        ruleRect.anchorMin = new Vector2(0, 1);
        ruleRect.anchorMax = new Vector2(0, 1);
        ruleRect.pivot = new Vector2(0, 1);
        ruleRect.anchoredPosition = new Vector2(34, -34);
        ruleRect.sizeDelta = new Vector2(270, 80);

        Image ruleBtnImg = ruleBtnObj.GetComponent<Image>();
        if (ruleBtnImg != null) ruleBtnImg.color = new Color(0f, 0.6f, 0.9f, 1f); // ネオンブルー

        Text ruleBtnText = ruleBtnObj.GetComponentInChildren<Text>();
        ruleBtnText.text = "HOW TO PLAY";
        ruleBtnText.fontSize = 30;
        ruleBtnText.color = Color.white;

        // ルールボタンにパルスアニメを追加
        ruleBtnObj.AddComponent<Antigravity.UIEffects.ButtonJuiceEffect>();

        // 2. ルール説明パネル（ポップアップモーダル）の作成
        GameObject rulePanelObj = new GameObject("RulePanel", typeof(RectTransform), typeof(Image));
        rulePanelObj.transform.SetParent(canvasObj.transform, false);
        RectTransform panelRect = rulePanelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.sizeDelta = Vector2.zero;
        panelRect.anchoredPosition = Vector2.zero;

        Image panelImg = rulePanelObj.GetComponent<Image>();
        panelImg.color = new Color(0f, 0f, 0f, 0.85f); // 画面全体を覆う半透明黒背景
        
        // タップ/クリックをパネル外に貫通させないための設定
        CanvasGroup panelGroup = rulePanelObj.AddComponent<CanvasGroup>();
        panelGroup.blocksRaycasts = true;

        // 3. ポップアップの中央ウィンドウ
        GameObject popupObj = CreateSafeImage(uiResources);
        popupObj.transform.SetParent(rulePanelObj.transform, false);
        popupObj.name = "PopupContent";
        RectTransform popupRect = popupObj.GetComponent<RectTransform>();
        popupRect.anchorMin = new Vector2(0.5f, 0.5f);
        popupRect.anchorMax = new Vector2(0.5f, 0.5f);
        popupRect.pivot = new Vector2(0.5f, 0.5f);
        popupRect.sizeDelta = new Vector2(642, 913); // 縦を少し伸ばす
        popupRect.anchoredPosition = Vector2.zero;

        Image popupImg = popupObj.GetComponent<Image>();
        if (popupImg != null)
        {
            popupImg.sprite = uiResources.background;
            popupImg.color = new Color(0.08f, 0.08f, 0.16f, 0.96f); // ダークネイビー
        }

        // 4. ポップアップのタイトル
        GameObject popupTitleObj = CreateSafeText(uiResources);
        popupTitleObj.transform.SetParent(popupObj.transform, false);
        popupTitleObj.name = "PopupTitle";
        Text popupTitle = popupTitleObj.GetComponent<Text>();
        popupTitle.text = "HOW TO PLAY";
        popupTitle.fontSize = 55;
        popupTitle.alignment = TextAnchor.MiddleCenter;
        popupTitle.color = Color.white;
        RectTransform popupTitleRect = popupTitleObj.GetComponent<RectTransform>();
        popupTitleRect.anchoredPosition = new Vector2(0, 381);
        popupTitleRect.sizeDelta = new Vector2(507, 101);

        // レインボー浮遊
        var popupTitleJuice = popupTitleObj.AddComponent<Antigravity.UIEffects.TextJuiceEffect>();
        popupTitleJuice.floatAmplitude = 6f;
        popupTitleJuice.floatSpeed = 2f;
        popupTitleJuice.pulseAmplitude = 0.03f;
        popupTitleJuice.pulseSpeed = 1.5f;
        popupTitleJuice.enableRainbow = true;

        // --- 図解エリア1: タップの判定 (Y: 100付近) ---
        
        // 判定タイトル
        GameObject timingTitleObj = CreateSafeText(uiResources);
        timingTitleObj.transform.SetParent(popupObj.transform, false);
        timingTitleObj.name = "TimingTitle";
        Text timingTitle = timingTitleObj.GetComponent<Text>();
        timingTitle.text = "【判定のタイミング】";
        timingTitle.fontSize = 26;
        timingTitle.alignment = TextAnchor.MiddleLeft;
        timingTitle.color = new Color(0f, 0.8f, 1f, 1f); // シアンネオン
        RectTransform timingTitleRect = timingTitleObj.GetComponent<RectTransform>();
        timingTitleRect.anchoredPosition = new Vector2(77, 246);
        timingTitleRect.sizeDelta = new Vector2(422, 40);

        // 図解グラフィックグループ
        GameObject timingVisualObj = new GameObject("TimingVisual", typeof(RectTransform));
        timingVisualObj.transform.SetParent(popupObj.transform, false);
        RectTransform timingVisualRect = timingVisualObj.GetComponent<RectTransform>();
        timingVisualRect.anchoredPosition = new Vector2(-186, 169);
        timingVisualRect.sizeDelta = new Vector2(152, 152);

        // 赤いターゲット球
        GameObject targetBallObj = CreateSafeImage(uiResources);
        targetBallObj.transform.SetParent(timingVisualObj.transform, false);
        targetBallObj.name = "TargetBall";
        RectTransform ballRect = targetBallObj.GetComponent<RectTransform>();
        ballRect.anchoredPosition = Vector2.zero;
        ballRect.sizeDelta = new Vector2(71, 71);
        Image ballImg = targetBallObj.GetComponent<Image>();
        ballImg.sprite = uiResources.knob;
        ballImg.color = new Color(0.9f, 0.25f, 0.25f, 1f); // 赤

        // 縮小リング用グループ
        GameObject ringGroupObj = new GameObject("TimingRingGroup", typeof(RectTransform));
        ringGroupObj.transform.SetParent(timingVisualObj.transform, false);
        RectTransform ringGroupRect = ringGroupObj.GetComponent<RectTransform>();
        ringGroupRect.anchoredPosition = Vector2.zero;
        ringGroupRect.sizeDelta = new Vector2(152, 152);

        // リングの外側 (白い円)
        GameObject outerCircleObj = CreateSafeImage(uiResources);
        outerCircleObj.transform.SetParent(ringGroupObj.transform, false);
        outerCircleObj.name = "OuterCircle";
        RectTransform outerRect = outerCircleObj.GetComponent<RectTransform>();
        outerRect.anchoredPosition = Vector2.zero;
        outerRect.sizeDelta = new Vector2(78, 78);
        Image outerImg = outerCircleObj.GetComponent<Image>();
        outerImg.sprite = uiResources.knob;
        outerImg.color = new Color(1f, 1f, 1f, 0.6f);

        // リングの内側 (ダークネイビーの円で中をくり抜く)
        GameObject innerCircleObj = CreateSafeImage(uiResources);
        innerCircleObj.transform.SetParent(ringGroupObj.transform, false);
        innerCircleObj.name = "InnerCircle";
        RectTransform innerRect = innerCircleObj.GetComponent<RectTransform>();
        innerRect.anchoredPosition = Vector2.zero;
        innerRect.sizeDelta = new Vector2(71, 71);
        Image innerImg = innerCircleObj.GetComponent<Image>();
        innerImg.sprite = uiResources.knob;
        innerImg.color = new Color(0.08f, 0.08f, 0.16f, 1f); // 背景と同色

        // 判定結果テキスト
        GameObject resultTextObj = CreateSafeText(uiResources);
        resultTextObj.transform.SetParent(timingVisualObj.transform, false);
        resultTextObj.name = "ResultText";
        Text resultText = resultTextObj.GetComponent<Text>();
        resultText.text = "PERFECT!";
        resultText.fontSize = 21;
        resultText.alignment = TextAnchor.MiddleCenter;
        resultText.color = new Color(1f, 0.85f, 0.1f, 1f);
        RectTransform resultTextRect = resultTextObj.GetComponent<RectTransform>();
        resultTextRect.anchoredPosition = new Vector2(0, -55);
        resultTextRect.sizeDelta = new Vector2(152, 34);

        // 説明文
        GameObject timingDescObj = CreateSafeText(uiResources);
        timingDescObj.transform.SetParent(popupObj.transform, false);
        timingDescObj.name = "TimingDesc";
        Text timingDesc = timingDescObj.GetComponent<Text>();
        timingDesc.text = "周りのリングが中心の球体と\nぴったり重なる瞬間にタップ！\n重なりが近いほど高得点になります。";
        timingDesc.fontSize = 21;
        timingDesc.alignment = TextAnchor.MiddleLeft;
        timingDesc.color = new Color(0.75f, 0.77f, 0.82f, 1f);
        RectTransform timingDescRect = timingDescObj.GetComponent<RectTransform>();
        timingDescRect.anchoredPosition = new Vector2(94, 152);
        timingDescRect.sizeDelta = new Vector2(389, 118);

        // --- 図解エリア2: フィーバーモード (Y: -55付近) ---
        
        // フィーバータイトル
        GameObject feverTitleObj = CreateSafeText(uiResources);
        feverTitleObj.transform.SetParent(popupObj.transform, false);
        feverTitleObj.name = "FeverTitle";
        Text feverTitle = feverTitleObj.GetComponent<Text>();
        feverTitle.text = "【フィーバーモード】";
        feverTitle.fontSize = 26;
        feverTitle.alignment = TextAnchor.MiddleLeft;
        feverTitle.color = new Color(0.75f, 0.25f, 0.9f, 1f); // ネオンパープル
        RectTransform feverTitleRect = feverTitleObj.GetComponent<RectTransform>();
        feverTitleRect.anchoredPosition = new Vector2(77, -26);
        feverTitleRect.sizeDelta = new Vector2(422, 40);

        // 図解グラフィックグループ
        GameObject feverVisualObj = new GameObject("FeverVisual", typeof(RectTransform));
        feverVisualObj.transform.SetParent(popupObj.transform, false);
        RectTransform feverVisualRect = feverVisualObj.GetComponent<RectTransform>();
        feverVisualRect.anchoredPosition = new Vector2(-186, -101);
        feverVisualRect.sizeDelta = new Vector2(152, 152);

        // ゴールド球
        GameObject feverBallObj = CreateSafeImage(uiResources);
        feverBallObj.transform.SetParent(feverVisualObj.transform, false);
        feverBallObj.name = "FeverBall";
        RectTransform feverBallRect = feverBallObj.GetComponent<RectTransform>();
        feverBallRect.anchoredPosition = Vector2.zero;
        feverBallRect.sizeDelta = new Vector2(71, 71);
        Image feverBallImg = feverBallObj.GetComponent<Image>();
        feverBallImg.sprite = uiResources.knob;
        feverBallImg.color = new Color(1f, 0.85f, 0f, 1f); // ゴールド

        // ガラスハイライト (右上)
        GameObject glossObj = CreateSafeImage(uiResources);
        glossObj.transform.SetParent(feverBallObj.transform, false);
        glossObj.name = "GlossHighlight";
        RectTransform glossRect = glossObj.GetComponent<RectTransform>();
        glossRect.anchoredPosition = new Vector2(11f, 11f);
        glossRect.sizeDelta = new Vector2(22, 22);
        Image glossImg = glossObj.GetComponent<Image>();
        glossImg.sprite = uiResources.knob;
        glossImg.color = new Color(1f, 1f, 1f, 0.25f);

        // フィーバーキラキラ
        GameObject feverShineObj = CreateSafeImage(uiResources);
        feverShineObj.transform.SetParent(feverVisualObj.transform, false);
        feverShineObj.name = "FeverShine";
        RectTransform feverShineRect = feverShineObj.GetComponent<RectTransform>();
        feverShineRect.anchoredPosition = Vector2.zero;
        feverShineRect.sizeDelta = new Vector2(69, 69);
        Image feverShineImg = feverShineObj.GetComponent<Image>();
        feverShineImg.sprite = uiResources.knob;
        feverShineImg.color = new Color(1f, 1f, 1f, 0f); // アニメ側で制御

        // 周りの火花 (3個)
        GameObject spark1Obj = CreateSafeImage(uiResources);
        spark1Obj.transform.SetParent(feverVisualObj.transform, false);
        spark1Obj.name = "Spark1";
        RectTransform spark1Rect = spark1Obj.GetComponent<RectTransform>();
        spark1Rect.sizeDelta = new Vector2(10, 10);
        Image spark1Img = spark1Obj.GetComponent<Image>();
        spark1Img.sprite = uiResources.knob;

        GameObject spark2Obj = CreateSafeImage(uiResources);
        spark2Obj.transform.SetParent(feverVisualObj.transform, false);
        spark2Obj.name = "Spark2";
        RectTransform spark2Rect = spark2Obj.GetComponent<RectTransform>();
        spark2Rect.sizeDelta = new Vector2(10, 10);
        Image spark2Img = spark2Obj.GetComponent<Image>();
        spark2Img.sprite = uiResources.knob;

        GameObject spark3Obj = CreateSafeImage(uiResources);
        spark3Obj.transform.SetParent(feverVisualObj.transform, false);
        spark3Obj.name = "Spark3";
        RectTransform spark3Rect = spark3Obj.GetComponent<RectTransform>();
        spark3Rect.sizeDelta = new Vector2(10, 10);
        Image spark3Img = spark3Obj.GetComponent<Image>();
        spark3Img.sprite = uiResources.knob;

        // 説明文
        GameObject feverDescObj = CreateSafeText(uiResources);
        feverDescObj.transform.SetParent(popupObj.transform, false);
        feverDescObj.name = "FeverDesc";
        Text feverDesc = feverDescObj.GetComponent<Text>();
        feverDesc.text = "PERFECT判定を 3回連続 で出すと\n突入！球体が黄金に輝き、音楽が\n1.3倍速にスピードアップします！";
        feverDesc.fontSize = 21;
        feverDesc.alignment = TextAnchor.MiddleLeft;
        feverDesc.color = new Color(0.75f, 0.77f, 0.82f, 1f);
        RectTransform feverDescRect = feverDescObj.GetComponent<RectTransform>();
        feverDescRect.anchoredPosition = new Vector2(94, -118);
        feverDescRect.sizeDelta = new Vector2(389, 118);

        // --- 判定スコア＆その他 (Y: -165付近) ---
        GameObject popupScoreObj = CreateSafeText(uiResources);
        popupScoreObj.transform.SetParent(popupObj.transform, false);
        popupScoreObj.name = "PopupScoreText";
        Text popupScore = popupScoreObj.GetComponent<Text>();
        popupScore.text = "【スコア】 PERFECT: 1000点 / GREAT: 850点 / GOOD: 600点\n※画面内のどこでも、タップ・クリックでプレイできます。";
        popupScore.fontSize = 18;
        popupScore.alignment = TextAnchor.MiddleCenter;
        popupScore.color = new Color(0f, 0.8f, 0.4f, 1f); // ネオングリーン
        RectTransform popupScoreRect = popupScoreObj.GetComponent<RectTransform>();
        popupScoreRect.anchoredPosition = new Vector2(0, -280);
        popupScoreRect.sizeDelta = new Vector2(575, 85);

        // アニメーターの追加とバインド
        Antigravity.UIEffects.RuleVisualAnimator animator = popupObj.AddComponent<Antigravity.UIEffects.RuleVisualAnimator>();
        var serializedAnim = new SerializedObject(animator);
        serializedAnim.FindProperty("timingRing").objectReferenceValue = ringGroupRect;
        serializedAnim.FindProperty("timingResultText").objectReferenceValue = resultText;
        serializedAnim.FindProperty("feverTarget").objectReferenceValue = feverBallImg;
        serializedAnim.FindProperty("feverShine").objectReferenceValue = feverShineImg;
        
        var sparksProp = serializedAnim.FindProperty("sparks");
        sparksProp.arraySize = 3;
        sparksProp.GetArrayElementAtIndex(0).objectReferenceValue = spark1Rect;
        sparksProp.GetArrayElementAtIndex(1).objectReferenceValue = spark2Rect;
        sparksProp.GetArrayElementAtIndex(2).objectReferenceValue = spark3Rect;
        serializedAnim.ApplyModifiedProperties();

        // 6. ポップアップの閉じる(CLOSE)ボタン
        GameObject closeBtnObj = CreateSafeButton(uiResources);
        closeBtnObj.transform.SetParent(popupObj.transform, false);
        closeBtnObj.name = "CloseButton";
        Button closeButton = closeBtnObj.GetComponent<Button>();
        RectTransform closeRect = closeBtnObj.GetComponent<RectTransform>();
        closeRect.anchoredPosition = new Vector2(0, -381); // 縦位置調整
        closeRect.sizeDelta = new Vector2(304, 74);

        Image closeBtnImg = closeBtnObj.GetComponent<Image>();
        if (closeBtnImg != null) closeBtnImg.color = new Color(0.7f, 0f, 1f, 1f); // ネオンパープル

        Text closeBtnText = closeBtnObj.GetComponentInChildren<Text>();
        closeBtnText.text = "CLOSE";
        closeBtnText.fontSize = 34;
        closeBtnText.color = Color.white;

        closeBtnObj.AddComponent<Antigravity.UIEffects.ButtonJuiceEffect>();

        // -------------------------------------

        // TitleUIController の作成
        GameObject controllerObj = new GameObject("TitleUIController", typeof(TitleUIController));
        TitleUIController controller = controllerObj.GetComponent<TitleUIController>();

        // TitleUIControllerにハイスコアテキストとルールパネル参照をバインド
        var serializedTitle = new SerializedObject(controller);
        serializedTitle.FindProperty("highScoreText").objectReferenceValue = highScoreText;
        serializedTitle.FindProperty("rulePanel").objectReferenceValue = rulePanelObj;
        serializedTitle.ApplyModifiedProperties();

        // 各ボタンのOnClickイベントを TitleUIController に接続
        UnityEventTools.AddVoidPersistentListener(startButton.onClick, controller.StartGame);
        UnityEventTools.AddVoidPersistentListener(resetButton.onClick, controller.ResetHighScore);
        UnityEventTools.AddVoidPersistentListener(ruleButton.onClick, controller.ShowRule);
        UnityEventTools.AddVoidPersistentListener(closeButton.onClick, controller.HideRule);

        // SceneTransitionManager (常駐フェード) の作成
        GameObject transitionManagerObj = new GameObject("SceneTransitionManager", typeof(SceneTransitionManager));
        SceneTransitionManager transitionManager = transitionManagerObj.GetComponent<SceneTransitionManager>();

        // フェード用UI (FadeCanvas)
        GameObject fadeCanvasObj = new GameObject("FadeCanvas", typeof(Canvas), typeof(CanvasGroup), typeof(GraphicRaycaster));
        fadeCanvasObj.transform.SetParent(transitionManagerObj.transform, false);
        Canvas fadeCanvas = fadeCanvasObj.GetComponent<Canvas>();
        fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        fadeCanvas.sortingOrder = 999; // 一番手前に描画
        CanvasGroup fadeCanvasGroup = fadeCanvasObj.GetComponent<CanvasGroup>();
        fadeCanvasGroup.alpha = 1f;

        // フェード用Image (FadeImage)
        GameObject fadeImageObj = CreateSafeImage(uiResources);
        fadeImageObj.transform.SetParent(fadeCanvasObj.transform, false);
        fadeImageObj.name = "FadeImage";
        Image fadeImage = fadeImageObj.GetComponent<Image>();
        fadeImage.color = Color.black;
        RectTransform imageRect = fadeImageObj.GetComponent<RectTransform>();
        // 画面全体に引き伸ばす設定 (stretch-stretch)
        imageRect.anchorMin = Vector2.zero;
        imageRect.anchorMax = Vector2.one;
        imageRect.sizeDelta = Vector2.zero;
        imageRect.anchoredPosition = Vector2.zero;

        // 遷移マネージャーにCanvasGroupを紐付け (SerializedObject経由で代入)
        var serializedTransition = new SerializedObject(transitionManager);
        serializedTransition.FindProperty("fadeCanvasGroup").objectReferenceValue = fadeCanvasGroup;
        serializedTransition.ApplyModifiedProperties();

        // シーン保存
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Title.unity");
    }

    private static void CreateGameScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Canvasの作成
        GameObject canvasObj = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        // CanvasScalerのスケール設定 (画面解像度に合わせてUIサイズを自動拡大縮小)
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        // EventSystemの作成
        CreateEventSystem();

        // ベース背景 (BaseBackground) 作成
        GameObject bgObj = CreateSafeImage(uiResources);
        bgObj.transform.SetParent(canvasObj.transform, false);
        bgObj.name = "BaseBackground";
        Image bgImage = bgObj.GetComponent<Image>();
        bgImage.color = new Color(0.05f, 0.35f, 0.05f, 1f); // 濃い緑色 (深緑、タイマー減少後に露出する背景)
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        bgRect.anchoredPosition = Vector2.zero;

        // タイマー用背景 (TimerBackground) 作成
        GameObject timerBgObj = CreateSafeImage(uiResources);
        timerBgObj.transform.SetParent(canvasObj.transform, false);
        timerBgObj.name = "TimerBackground";
        Image timerBackground = timerBgObj.GetComponent<Image>();
        timerBackground.color = new Color(0.35f, 0.75f, 0.35f, 1f); // 明るい緑色 (タイマー減少につれて上から削られていく色)
        RectTransform timerBgRect = timerBgObj.GetComponent<RectTransform>();
        timerBgRect.anchorMin = Vector2.zero;
        timerBgRect.anchorMax = Vector2.one;
        timerBgRect.sizeDelta = Vector2.zero;
        timerBgRect.anchoredPosition = Vector2.zero;

        // スコアテキスト作成
        GameObject scoreTextObj = CreateSafeText(uiResources);
        scoreTextObj.transform.SetParent(canvasObj.transform, false);
        scoreTextObj.name = "ScoreText";
        Text scoreText = scoreTextObj.GetComponent<Text>();
        scoreText.text = "SCORE: 0";
        scoreText.fontSize = 55;
        scoreText.alignment = TextAnchor.MiddleRight;
        scoreText.color = Color.white;
        RectTransform scoreRect = scoreTextObj.GetComponent<RectTransform>();
        scoreRect.anchorMin = new Vector2(1, 1);
        scoreRect.anchorMax = new Vector2(1, 1);
        scoreRect.pivot = new Vector2(1, 1);
        scoreRect.anchoredPosition = new Vector2(-85, -85);
        scoreRect.sizeDelta = new Vector2(507, 101);

        // ターゲットボタン作成
        GameObject targetBtnObj = CreateSafeButton(uiResources);
        targetBtnObj.transform.SetParent(canvasObj.transform, false);
        targetBtnObj.name = "TargetButton";
        Button targetButton = targetBtnObj.GetComponent<Button>();
        RectTransform targetRect = targetBtnObj.GetComponent<RectTransform>();
        targetRect.anchoredPosition = Vector2.zero; // 画面中央
        targetRect.sizeDelta = new Vector2(338, 338); // 338x338の大きさ
        
        // ボタン画像を円形(Knob)に変更し、見やすい赤色に設定
        Image targetImage = targetBtnObj.GetComponent<Image>();
        targetImage.sprite = uiResources.knob;
        targetImage.color = new Color(0.9f, 0.25f, 0.25f, 1f);

        // ボタン初期テキスト(TEXT)は不要なため削除
        Text btnText = targetBtnObj.GetComponentInChildren<Text>();
        if (btnText != null)
        {
            DestroyImmediate(btnText.gameObject);
        }

        // TargetController と CanvasGroup のアタッチ
        CanvasGroup targetCanvasGroup = targetBtnObj.AddComponent<CanvasGroup>();
        TargetController targetController = targetBtnObj.AddComponent<TargetController>();

        // ボタンのOnClickイベントを TargetController.OnTap に接続
        UnityEventTools.AddVoidPersistentListener(targetButton.onClick, targetController.OnTap);

        // GameManager オブジェクトの作成
        GameObject gameManagerObj = new GameObject("GameManager", typeof(GameManager));
        GameManager gameManager = gameManagerObj.GetComponent<GameManager>();

        // GameManager にターゲットやUI背景タイマー、スコアテキストの参照を紐付け
        var serializedGM = new SerializedObject(gameManager);
        serializedGM.FindProperty("targetController").objectReferenceValue = targetController;
        serializedGM.FindProperty("baseBackground").objectReferenceValue = bgImage;
        serializedGM.FindProperty("timerBackground").objectReferenceValue = timerBackground;
        serializedGM.FindProperty("scoreText").objectReferenceValue = scoreText;
        serializedGM.ApplyModifiedProperties();

        // TapEffectManager オブジェクトの作成
        GameObject effectManagerObj = new GameObject("TapEffectManager", typeof(TapEffectManager));
        TapEffectManager effectManager = effectManagerObj.GetComponent<TapEffectManager>();

        // TapEffectManager に Canvas の Transform とパーティクル用スプライトを紐付け
        var serializedEM = new SerializedObject(effectManager);
        serializedEM.FindProperty("canvasTransform").objectReferenceValue = canvasObj.transform;
        serializedEM.FindProperty("particleSprite").objectReferenceValue = uiResources.knob;
        serializedEM.ApplyModifiedProperties();

        // シーン保存
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Game.unity");
    }

    private static void CreateResultScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Canvasの作成
        GameObject canvasObj = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        // CanvasScalerのスケール設定 (画面解像度に合わせてUIサイズを自動拡大縮小)
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        // EventSystemの作成
        CreateEventSystem();

        // 背景オブジェクトの作成 (ネオン背景エフェクトをアタッチ)
        GameObject bgObj = CreateSafeImage(uiResources);
        bgObj.transform.SetParent(canvasObj.transform, false);
        bgObj.name = "NeonBackground";
        bgObj.transform.SetAsFirstSibling(); // 最背面に設定
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        bgRect.anchoredPosition = Vector2.zero;
        
        Image bgImg = bgObj.GetComponent<Image>();
        if (bgImg != null)
        {
            bgImg.color = new Color(0.08f, 0.08f, 0.16f, 1f); // ディープネイビーで統一
        }
        
        var bgEffect = bgObj.AddComponent<Antigravity.UIEffects.NeonBackgroundEffect>();
        bgEffect.particleSprite = uiResources.knob;
        bgEffect.particleCount = 20;

        // 結果タイトルテキスト
        GameObject resultTitleTextObj = CreateSafeText(uiResources);
        resultTitleTextObj.transform.SetParent(canvasObj.transform, false);
        resultTitleTextObj.name = "ResultTitleText";
        Text resultTitleText = resultTitleTextObj.GetComponent<Text>();
        resultTitleText.text = "GAME OVER";
        resultTitleText.fontSize = 85;
        resultTitleText.alignment = TextAnchor.MiddleCenter;
        resultTitleText.color = new Color(1f, 0.2f, 0.2f, 1f); // レッドネオン
        RectTransform titleRect = resultTitleTextObj.GetComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0, 422);
        titleRect.sizeDelta = new Vector2(845, 169);

        // タイトルテキストに豪華浮遊＆ネオンカラー回転を追加
        var titleJuice = resultTitleTextObj.AddComponent<Antigravity.UIEffects.TextJuiceEffect>();
        titleJuice.floatAmplitude = 10f;
        titleJuice.floatSpeed = 1.8f;
        titleJuice.pulseAmplitude = 0.05f;
        titleJuice.pulseSpeed = 1.4f;
        titleJuice.enableRainbow = true;

        // スコア表示テキスト作成
        GameObject scoreTextObj = CreateSafeText(uiResources);
        scoreTextObj.transform.SetParent(canvasObj.transform, false);
        scoreTextObj.name = "FinalScoreText";
        Text scoreText = scoreTextObj.GetComponent<Text>();
        scoreText.text = "FINAL SCORE: 0";
        scoreText.fontSize = 64;
        scoreText.alignment = TextAnchor.MiddleCenter;
        scoreText.color = Color.white;
        RectTransform scoreRect = scoreTextObj.GetComponent<RectTransform>();
        scoreRect.anchoredPosition = new Vector2(0, 186);
        scoreRect.sizeDelta = new Vector2(845, 101);

        // スコア表示に優雅な浮遊を追加
        var scoreJuice = scoreTextObj.AddComponent<Antigravity.UIEffects.TextJuiceEffect>();
        scoreJuice.floatAmplitude = 5f;
        scoreJuice.floatSpeed = 2.0f;
        scoreJuice.pulseAmplitude = 0.02f;
        scoreJuice.pulseSpeed = 2.5f;
        scoreJuice.enableRainbow = false; // 白ベースで視認性を確保

        // ハイスコア表示テキスト作成
        GameObject highScoreTextObj = CreateSafeText(uiResources);
        highScoreTextObj.transform.SetParent(canvasObj.transform, false);
        highScoreTextObj.name = "HighScoreText";
        Text highScoreText = highScoreTextObj.GetComponent<Text>();
        highScoreText.text = "HIGH SCORE: 0";
        highScoreText.fontSize = 51;
        highScoreText.alignment = TextAnchor.MiddleCenter;
        highScoreText.color = new Color(1f, 0.85f, 0.1f, 1f); // ゴールドネオン
        RectTransform highScoreRect = highScoreTextObj.GetComponent<RectTransform>();
        highScoreRect.anchoredPosition = new Vector2(0, 43);
        highScoreRect.sizeDelta = new Vector2(845, 101);

        // ハイスコア表示に浮遊と僅かなパルスを追加
        var highScoreJuice = highScoreTextObj.AddComponent<Antigravity.UIEffects.TextJuiceEffect>();
        highScoreJuice.floatAmplitude = 6f;
        highScoreJuice.floatSpeed = 2.2f;
        highScoreJuice.pulseAmplitude = 0.04f;
        highScoreJuice.pulseSpeed = 1.7f;
        highScoreJuice.enableRainbow = false;

        // RETRY ボタン作成
        GameObject retryBtnObj = CreateSafeButton(uiResources);
        retryBtnObj.transform.SetParent(canvasObj.transform, false);
        retryBtnObj.name = "RetryButton";
        Button retryButton = retryBtnObj.GetComponent<Button>();
        RectTransform retryRect = retryBtnObj.GetComponent<RectTransform>();
        retryRect.anchoredPosition = new Vector2(0, -152);
        retryRect.sizeDelta = new Vector2(439, 101);
        
        Image retryBtnImg = retryBtnObj.GetComponent<Image>();
        if (retryBtnImg != null) retryBtnImg.color = new Color(0f, 0.8f, 0.4f, 1f); // ネオングリーン

        Text retryBtnText = retryBtnObj.GetComponentInChildren<Text>();
        retryBtnText.text = "RETRY";
        retryBtnText.fontSize = 40;
        retryBtnText.color = Color.white;

        // ボタンのパルスエフェクト
        retryBtnObj.AddComponent<Antigravity.UIEffects.ButtonJuiceEffect>();

        // BACK TO TITLE ボタン作成
        GameObject titleBtnObj = CreateSafeButton(uiResources);
        titleBtnObj.transform.SetParent(canvasObj.transform, false);
        titleBtnObj.name = "TitleButton";
        Button titleButton = titleBtnObj.GetComponent<Button>();
        RectTransform titleRectTrans = titleBtnObj.GetComponent<RectTransform>();
        titleRectTrans.anchoredPosition = new Vector2(0, -287);
        titleRectTrans.sizeDelta = new Vector2(439, 101);
        
        Image titleBtnImg = titleBtnObj.GetComponent<Image>();
        if (titleBtnImg != null) titleBtnImg.color = new Color(0.7f, 0f, 1f, 1f); // ネオンパープル

        Text titleBtnText = titleBtnObj.GetComponentInChildren<Text>();
        titleBtnText.text = "BACK TO TITLE";
        titleBtnText.fontSize = 40;
        titleBtnText.color = Color.white;

        // ボタンのパルスエフェクト
        titleBtnObj.AddComponent<Antigravity.UIEffects.ButtonJuiceEffect>();

        // デバッグ用ハイスコアリセットボタン作成 (追加)
        GameObject resetBtnObj = CreateSafeButton(uiResources);
        resetBtnObj.transform.SetParent(canvasObj.transform, false);
        resetBtnObj.name = "ResetHighScoreButton";
        Button resetButton = resetBtnObj.GetComponent<Button>();
        RectTransform resetRect = resetBtnObj.GetComponent<RectTransform>();
        // 画面の右下に配置 (AnchorBottomRight, PivotRightBottom)
        resetRect.anchorMin = new Vector2(1, 0);
        resetRect.anchorMax = new Vector2(1, 0);
        resetRect.pivot = new Vector2(1, 0);
        resetRect.anchoredPosition = new Vector2(-26, 26);
        resetRect.sizeDelta = new Vector2(253, 55);

        Image resetImg = resetBtnObj.GetComponent<Image>();
        if (resetImg != null) resetImg.color = new Color(0.85f, 0.25f, 0.25f, 0.75f); // 薄赤

        Text resetTxt = resetBtnObj.GetComponentInChildren<Text>();
        resetTxt.text = "RESET SCORE (DEBUG)";
        resetTxt.fontSize = 18;
        resetTxt.color = Color.white;

        // ResultUIController のアタッチ
        ResultUIController resultUI = canvasObj.AddComponent<ResultUIController>();

        // ResultUIController の変数紐付け
        var serializedResult = new SerializedObject(resultUI);
        serializedResult.FindProperty("resultScoreText").objectReferenceValue = scoreText;
        serializedResult.FindProperty("highScoreText").objectReferenceValue = highScoreText;
        serializedResult.ApplyModifiedProperties();

        // 各ボタンのOnClickイベント登録
        UnityEventTools.AddVoidPersistentListener(retryButton.onClick, resultUI.RetryGame);
        UnityEventTools.AddVoidPersistentListener(titleButton.onClick, resultUI.BackToTitle);
        UnityEventTools.AddVoidPersistentListener(resetButton.onClick, resultUI.ResetHighScore);

        // シーン保存
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Result.unity");
    }

    private static void RegisterScenesInBuildSettings()
    {
        // 作成した3つのシーンをBuild Settingsに自動登録
        var buildScenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/Title.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Game.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Result.unity", true),
        };
        EditorBuildSettings.scenes = buildScenes;
    }

    private static void CreateEventSystem()
    {
        if (GameObject.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            new GameObject("EventSystem", 
                typeof(UnityEngine.EventSystems.EventSystem), 
                typeof(UnityEngine.EventSystems.StandaloneInputModule));
        }
    }

    /// <summary>
    /// 各シーンに存在する「Missing Script (抜け殻コンポーネント)」を自動検知して一括で削除します。
    /// </summary>
    [MenuItem("Tools/Cleanup Missing Scripts")]
    public static void CleanupMissingScriptsInAllScenes()
    {
        string[] scenePaths = new string[] {
            "Assets/Scenes/Title.unity",
            "Assets/Scenes/Game.unity",
            "Assets/Scenes/Result.unity"
        };

        foreach (var path in scenePaths)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int removedCount = 0;

            // シーンのルートオブジェクトから再帰的にすべての子GameObjectを確実に取得 (非アクティブ含む)
            GameObject[] rootObjects = scene.GetRootGameObjects();
            foreach (var root in rootObjects)
            {
                Transform[] allTransforms = root.GetComponentsInChildren<Transform>(true);
                foreach (var t in allTransforms)
                {
                    GameObject go = t.gameObject;
                    int count = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
                    if (count > 0)
                    {
                        removedCount += count;
                        Debug.Log($"Removed {count} missing scripts from GameObject '{go.name}' in scene '{scene.name}'");
                    }
                }
            }

            if (removedCount > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[CLEANUP] Successfully cleaned up {removedCount} missing scripts in scene '{path}'");
            }
        }
    }

    // --- 安全なUIオブジェクト生成メソッド (Unity標準のDefaultControlsバグ回避用) ---

    private static GameObject CreateSafeImage(DefaultControls.Resources resources)
    {
        GameObject go = new GameObject("Image", typeof(RectTransform), typeof(Image));
        Image img = go.GetComponent<Image>();
        img.sprite = resources.background;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        return go;
    }

    private static GameObject CreateSafeText(DefaultControls.Resources resources)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        Text txt = go.GetComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = 23;
        txt.color = Color.black;
        txt.alignment = TextAnchor.MiddleCenter;
        return go;
    }

    private static GameObject CreateSafeButton(DefaultControls.Resources resources)
    {
        GameObject go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
        
        Image img = go.GetComponent<Image>();
        img.sprite = resources.standard;
        img.type = Image.Type.Sliced;
        img.color = Color.white;

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        
        Navigation nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;

        // テキスト子オブジェクトの追加
        GameObject textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
        textGo.transform.SetParent(go.transform, false);
        
        Text txt = textGo.GetComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.text = "Button";
        txt.fontSize = 23;
        txt.color = Color.black;
        txt.alignment = TextAnchor.MiddleCenter;

        RectTransform textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;
        textRect.anchoredPosition = Vector2.zero;

        return go;
    }
}
