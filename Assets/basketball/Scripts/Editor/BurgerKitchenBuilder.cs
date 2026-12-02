using System;
using System.Collections.Generic;
using System.IO;
using BurgerKitchen.Features;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

namespace BurgerKitchen.EditorTools
{
    /// <summary>
    /// 햄버거 주방 실습의 머티리얼 · 재료 데이터 · 프리팹 · 씬을 자동으로 만든다.
    /// 메뉴: BurgerKitchen ▸ Build All
    ///
    /// 1교시 기본 씬: Scenes/BurgerKitchen.unity
    /// 2교시 결과 씬: Features/0N_.../Scenes/*.unity (기본 씬을 복사한 뒤 기능만 추가)
    /// 각 단계는 수업에서 손으로 하는 작업(오브젝트 배치 → 컴포넌트 추가 → 인스펙터 연결)을 그대로 코드로 옮긴 것이다.
    /// 다시 실행하면 같은 경로의 에셋을 갱신한다. (GUID 유지)
    /// </summary>
    public static class BurgerKitchenBuilder
    {
        const string k_Root = "Assets/BurgerKitchen";
        const string k_Materials = k_Root + "/Materials";
        const string k_Data = k_Root + "/Data";
        const string k_Prefabs = k_Root + "/Prefabs";
        const string k_BaseScene = k_Root + "/Scenes/BurgerKitchen.unity";
        const string k_Features = k_Root + "/Features";

        const string k_XROrigin = "Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        const string k_Confetti = "Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/DemoAssets/Prefabs/Interactables/Confetti.prefab";

        // 재료는 실제보다 1.5배 정도 크게 만든다. (시뮬레이터에서 잡기 쉽도록)
        const float k_Diameter = 0.15f;
        const float k_CounterTop = 0.9f;

        [MenuItem("BurgerKitchen/Build All")]
        public static void BuildAll()
        {
            var assets = BuildBaseAssets();
            BuildBaseScene(assets);
            BuildGrill(assets);
            BuildSlice(assets);
            BuildOrderTimer();
            BuildFeedback();
            BuildMenuSwap(assets);
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(k_BaseScene);
            Debug.Log("[BurgerKitchenBuilder] 기본 씬 + 2교시 씬 5개 생성 완료");
        }

        /// <summary>커맨드라인(-batchmode -executeMethod)용.</summary>
        public static void BuildAllBatch()
        {
            try
            {
                BuildAll();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        // ═════════════════════════ 1교시: 기본 에셋 ═════════════════════════

        class BaseAssets
        {
            public readonly AssetMap<Ingredient> Ingredients = new AssetMap<Ingredient>();
            public readonly AssetMap<IngredientData> Data = new AssetMap<IngredientData>();
            public readonly List<string> MenuPaths = new List<string>();
            public GameObject Dispenser, Plate, Bell, TrashBin;
        }

        /// <summary>
        /// 에셋을 경로로 기억했다가 꺼낼 때마다 다시 불러온다.
        /// 씬을 복사/임포트하면 이전에 들고 있던 에셋 참조가 끊어질 수 있어서다.
        /// </summary>
        class AssetMap<T> where T : Object
        {
            readonly Dictionary<string, string> m_Paths = new Dictionary<string, string>();

            public T this[string key]
            {
                get => Reload<T>(m_Paths[key]);
                set => m_Paths[key] = AssetDatabase.GetAssetPath(value);
            }
        }

        /// <summary>경로의 에셋을 새로 불러온다. 컴포넌트 타입이면 프리팹에서 꺼낸다.</summary>
        static T Reload<T>(string path) where T : Object
        {
            if (typeof(Component).IsAssignableFrom(typeof(T)))
                return Load<GameObject>(path).GetComponent(typeof(T)) as T;
            return Load<T>(path);
        }

        static string PathOf(Object asset) => AssetDatabase.GetAssetPath(asset);

        static BaseAssets BuildBaseAssets()
        {
            var a = new BaseAssets();
            var bun = Mat("Bun", new Color(0.86f, 0.58f, 0.28f));

            // 재료 데이터 (이름, 주문판 이름, 두께)
            a.Data["BunBottom"] = Data(k_Data + "/Ingredients/BunBottom.asset", "아래빵", "Bottom Bun", 0.035f);
            a.Data["Patty"] = Data(k_Data + "/Ingredients/Patty.asset", "패티", "Patty", 0.025f);
            a.Data["Cheese"] = Data(k_Data + "/Ingredients/Cheese.asset", "치즈", "Cheese", 0.008f);
            a.Data["Lettuce"] = Data(k_Data + "/Ingredients/Lettuce.asset", "양상추", "Lettuce", 0.012f);
            a.Data["TomatoSlice"] = Data(k_Data + "/Ingredients/TomatoSlice.asset", "토마토 슬라이스", "Tomato", 0.015f);
            a.Data["BunTop"] = Data(k_Data + "/Ingredients/BunTop.asset", "위빵", "Top Bun", 0.06f);

            // 재료 프리팹 (겉모양 = 기본 도형)
            a.Ingredients["BunBottom"] = IngredientPrefab("BunBottom", a.Data["BunBottom"], PrimitiveType.Cylinder, k_Diameter, bun);
            a.Ingredients["Patty"] = IngredientPrefab("Patty", a.Data["Patty"], PrimitiveType.Cylinder, k_Diameter * 1.03f,
                Mat("Patty", new Color(0.45f, 0.25f, 0.12f)));
            a.Ingredients["Cheese"] = IngredientPrefab("Cheese", a.Data["Cheese"], PrimitiveType.Cube, k_Diameter,
                Mat("Cheese", new Color(1f, 0.8f, 0.1f)), Quaternion.Euler(0f, 45f, 0f));
            a.Ingredients["Lettuce"] = IngredientPrefab("Lettuce", a.Data["Lettuce"], PrimitiveType.Cylinder, k_Diameter * 1.1f,
                Mat("Lettuce", new Color(0.35f, 0.75f, 0.25f)));
            a.Ingredients["TomatoSlice"] = IngredientPrefab("TomatoSlice", a.Data["TomatoSlice"], PrimitiveType.Cylinder, k_Diameter * 0.8f,
                Mat("Tomato", new Color(0.9f, 0.15f, 0.1f)));
            a.Ingredients["BunTop"] = IngredientPrefab("BunTop", a.Data["BunTop"], PrimitiveType.Sphere, k_Diameter, bun);

            // 메뉴 (아래 → 위)
            var d = a.Data;
            a.MenuPaths.Add(PathOf(Recipe(k_Data + "/Recipes/Hamburger.asset", "햄버거", "Hamburger", 100,
                d["BunBottom"], d["Patty"], d["BunTop"])));
            a.MenuPaths.Add(PathOf(Recipe(k_Data + "/Recipes/Cheeseburger.asset", "치즈버거", "Cheeseburger", 150,
                d["BunBottom"], d["Patty"], d["Cheese"], d["BunTop"])));
            a.MenuPaths.Add(PathOf(Recipe(k_Data + "/Recipes/DeluxeBurger.asset", "디럭스버거", "Deluxe Burger", 250,
                d["BunBottom"], d["Lettuce"], d["Patty"], d["Cheese"], d["TomatoSlice"], d["BunTop"])));

            a.Dispenser = DispenserPrefab();
            a.Plate = PlatePrefab();
            a.Bell = BellPrefab();
            a.TrashBin = TrashBinPrefab();
            return a;
        }

        static GameObject DispenserPrefab()
        {
            var root = new GameObject("Dispenser");
            var tray = Box("Tray", root.transform, new Vector3(0f, 0.01f, 0f), new Vector3(0.2f, 0.02f, 0.2f), Mat("Tray", new Color(0.3f, 0.32f, 0.35f)));
            tray.isStatic = true;
            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root.transform, false);
            spawn.localPosition = new Vector3(0f, 0.07f, 0f);
            var label = Label3D("Label", root.transform, new Vector3(0f, 0.035f, -0.105f), new Vector2(0.2f, 0.04f), "Ingredient");

            var dispenser = root.AddComponent<IngredientDispenser>();
            Set(dispenser, "m_SpawnPoint", spawn);
            Set(dispenser, "m_Label", label);
            return SavePrefab(root, k_Prefabs + "/Kitchen/Dispenser.prefab");
        }

        static GameObject PlatePrefab()
        {
            var root = new GameObject("Plate");
            var visual = Primitive(PrimitiveType.Cylinder, "Visual", root.transform, Mat("Plate", new Color(0.95f, 0.95f, 0.95f)));
            visual.transform.localPosition = new Vector3(0f, 0.0075f, 0f);
            visual.transform.localScale = new Vector3(0.3f, 0.0075f, 0.3f);
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.0075f, 0f);
            col.size = new Vector3(0.28f, 0.015f, 0.28f);

            var stackRoot = new GameObject("StackRoot").transform;
            stackRoot.SetParent(root.transform, false);
            stackRoot.localPosition = new Vector3(0f, 0.015f, 0f);

            var stack = root.AddComponent<BurgerStack>();
            Set(stack, "m_StackRoot", stackRoot);
            return SavePrefab(root, k_Prefabs + "/Kitchen/Plate.prefab");
        }

        static GameObject BellPrefab()
        {
            var gold = Mat("Bell", new Color(0.95f, 0.75f, 0.2f));
            var root = new GameObject("Serve Bell");
            var baseObj = Primitive(PrimitiveType.Cylinder, "Base", root.transform, Mat("BellBase", new Color(0.2f, 0.2f, 0.22f)));
            baseObj.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            baseObj.transform.localScale = new Vector3(0.14f, 0.01f, 0.14f);
            var dome = Primitive(PrimitiveType.Sphere, "Button", root.transform, gold);
            dome.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            dome.transform.localScale = new Vector3(0.11f, 0.07f, 0.11f);
            Label3D("Label", root.transform, new Vector3(0f, 0.03f, -0.09f), new Vector2(0.16f, 0.035f), "SERVE");

            // 누르기만 하는 물체: 콜라이더 + XRSimpleInteractable
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.04f, 0f);
            col.size = new Vector3(0.14f, 0.08f, 0.14f);
            var interactable = root.AddComponent<XRSimpleInteractable>();
            var bell = root.AddComponent<ServeBell>();
            Set(bell, "m_Interactable", interactable);
            Set(bell, "m_Button", dome.transform);
            return SavePrefab(root, k_Prefabs + "/Kitchen/Serve Bell.prefab");
        }

        static GameObject TrashBinPrefab()
        {
            var root = new GameObject("Trash Bin");
            var body = Primitive(PrimitiveType.Cylinder, "Visual", root.transform, Mat("TrashBin", new Color(0.25f, 0.4f, 0.3f)));
            body.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            body.transform.localScale = new Vector3(0.36f, 0.3f, 0.36f);
            Label3D("Label", root.transform, new Vector3(0f, 0.45f, -0.185f), new Vector2(0.3f, 0.06f), "TRASH");

            // 버리는 영역 = 통 윗부분 트리거
            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.55f, 0f);
            trigger.size = new Vector3(0.36f, 0.3f, 0.36f);
            root.AddComponent<TrashBin>();
            return SavePrefab(root, k_Prefabs + "/Kitchen/Trash Bin.prefab");
        }

        // ═════════════════════════ 1교시: 기본 씬 ═════════════════════════

        static readonly string[] k_DispenserOrder = { "BunBottom", "Lettuce", "Patty", "Cheese", "TomatoSlice", "BunTop" };

        static void BuildBaseScene(BaseAssets a)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var floor = Primitive(PrimitiveType.Plane, "Floor", null, Mat("Floor", new Color(0.55f, 0.55f, 0.58f)), keepCollider: true);
            floor.transform.localScale = new Vector3(2f, 1f, 2f);
            floor.isStatic = true;

            PrefabUtility.InstantiatePrefab(Load<GameObject>(k_XROrigin));
            new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();

            // 카운터: 플레이어(원점) 앞 0.55m, 높이 0.9m
            var counter = Primitive(PrimitiveType.Cube, "Counter", null, Mat("Counter", new Color(0.82f, 0.74f, 0.62f)), keepCollider: true);
            counter.transform.position = new Vector3(0f, k_CounterTop * 0.5f, 0.55f);
            counter.transform.localScale = new Vector3(1.7f, k_CounterTop, 0.6f);
            counter.isStatic = true;

            var kitchen = new GameObject("Kitchen").transform;

            var plate = Place(a.Plate, kitchen, new Vector3(0f, k_CounterTop, 0.42f));
            var stack = plate.GetComponent<BurgerStack>();

            var dispensers = new GameObject("Dispensers").transform;
            dispensers.SetParent(kitchen, false);
            for (var i = 0; i < k_DispenserOrder.Length; i++)
            {
                var key = k_DispenserOrder[i];
                var x = -0.625f + i * 0.25f;
                var dispenser = Place(a.Dispenser, dispensers, new Vector3(x, k_CounterTop, 0.71f));
                dispenser.name = $"Dispenser - {key}";
                var comp = dispenser.GetComponent<IngredientDispenser>();
                Set(comp, "m_Prefab", a.Ingredients[key]);
                comp.GetComponentInChildren<TMP_Text>().text = a.Data[key].BoardLabel;
            }

            Place(a.Bell, kitchen, new Vector3(0.45f, k_CounterTop, 0.4f));
            Place(a.TrashBin, kitchen, new Vector3(-1.1f, 0f, 0.45f));

            // 게임 진행
            var orders = new GameObject("Order Manager").AddComponent<OrderManager>();
            Set(orders, "m_Stack", stack);
            SetList(orders, "m_Menu", a.MenuPaths.ConvertAll(Load<RecipeData>));

            // 주문판 (World Space Canvas + TMP)
            var board = WorldCanvas("Order Board", new Vector3(0f, 1.62f, 1.05f), Quaternion.identity, new Vector2(900f, 720f));
            Panel(board.transform, new Color(0.08f, 0.08f, 0.1f, 0.88f));
            var boardText = UIText(board.transform, "Text", 52f, TextAlignmentOptions.TopLeft, new Vector2(40f, 30f));
            var boardUI = board.AddComponent<OrderBoardUI>();
            Set(boardUI, "m_Orders", orders);
            Set(boardUI, "m_Text", boardText);

            // 로그 패널 (기본 꺼짐. 헤드셋 테스트 때 Show Panel 체크)
            var logCanvas = WorldCanvas("Kitchen Log Panel", new Vector3(1.05f, 1.35f, 0.85f), Quaternion.Euler(0f, 40f, 0f), new Vector2(900f, 420f));
            var logPanel = Panel(logCanvas.transform, new Color(0f, 0f, 0f, 0.75f));
            var logText = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            logText.transform.SetParent(logPanel.transform, false);
            Stretch(logText.rectTransform, new Vector2(20f, 16f));
            logText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            logText.fontSize = 30;
            logText.supportRichText = true;
            logText.color = Color.white;
            logText.horizontalOverflow = HorizontalWrapMode.Wrap;
            logText.verticalOverflow = VerticalWrapMode.Truncate;
            var log = logCanvas.AddComponent<KitchenLogPanel>();
            Set(log, "m_Panel", logPanel);
            Set(log, "m_Text", logText);

            Save(scene, k_BaseScene);
            AddToBuildSettings(k_BaseScene);
        }

        // ═════════════════════════ 2교시 ① 굽기 ═════════════════════════

        static void BuildGrill(BaseAssets a)
        {
            const string dir = k_Features + "/01_Grill";

            // 날 패티: 기본 패티와 같은 데이터 + Cookable
            var rawPattyPath = PathOf(IngredientPrefab("Patty_Raw", a.Data["Patty"], PrimitiveType.Cylinder, k_Diameter * 1.03f,
                Mat("Patty", new Color(0.45f, 0.25f, 0.12f)), Quaternion.identity, dir + "/Prefabs/Patty_Raw.prefab",
                go => go.AddComponent<Cookable>()));

            // 그릴: 단단한 몸체(올려놓을 수 있음) + 윗면 트리거(굽는 영역)
            var root = new GameObject("Grill");
            Box("Body", root.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.32f, 0.04f, 0.26f), Mat("GrillBody", new Color(0.15f, 0.15f, 0.17f)));
            var hot = Primitive(PrimitiveType.Cube, "HotPlate", root.transform, Mat("GrillHot", new Color(0.9f, 0.35f, 0.1f)));
            hot.transform.localPosition = new Vector3(0f, 0.041f, 0f);
            hot.transform.localScale = new Vector3(0.28f, 0.002f, 0.22f);
            Label3D("Label", root.transform, new Vector3(0f, 0.02f, -0.132f), new Vector2(0.25f, 0.035f), "GRILL");
            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.08f, 0f);
            trigger.size = new Vector3(0.3f, 0.08f, 0.24f);
            root.AddComponent<Grill>();
            var grillPath = PathOf(SavePrefab(root, dir + "/Prefabs/Grill.prefab"));

            var scene = OpenCopy(dir, "Grill");
            Place(Load<GameObject>(grillPath), FindRoot("Kitchen"), new Vector3(-0.45f, k_CounterTop, 0.4f));
            ReplaceDispenser(a.Ingredients["Patty"], Reload<Ingredient>(rawPattyPath));
            Save(scene);
        }

        // ═════════════════════════ 2교시 ② 썰기 ═════════════════════════

        static void BuildSlice(BaseAssets a)
        {
            const string dir = k_Features + "/02_Slice";

            var wholeData = Data(dir + "/Data/TomatoWhole.asset", "통토마토", "Whole Tomato", 0.08f,
                canStack: false, cannotStackReason: "칼로 썰어서 슬라이스로 만들어야 함");

            // 통토마토: 재료(쌓을 수 없음) + Sliceable(썰면 토마토 슬라이스가 나옴)
            var wholePath = PathOf(IngredientPrefab("TomatoWhole", wholeData, PrimitiveType.Sphere, 0.1f,
                Mat("Tomato", new Color(0.9f, 0.15f, 0.1f)), Quaternion.identity, dir + "/Prefabs/TomatoWhole.prefab",
                go =>
                {
                    var sliceable = go.AddComponent<Sliceable>();
                    Set(sliceable, "m_SlicePrefab", a.Ingredients["TomatoSlice"]);
                    Set(sliceable, "m_Visual", go.transform.Find("Visual"));
                }));

            // 칼: 손잡이(단단한 콜라이더) + 칼날(트리거 + KnifeBlade). 칼날의 아래쪽(-Y)이 날.
            var knife = new GameObject("Knife");
            var body = knife.AddComponent<Rigidbody>();
            body.mass = 0.2f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            Box("Handle", knife.transform, Vector3.zero, new Vector3(0.03f, 0.03f, 0.12f), Mat("KnifeHandle", new Color(0.35f, 0.2f, 0.1f)));
            var blade = Primitive(PrimitiveType.Cube, "Blade", knife.transform, Mat("KnifeBlade", new Color(0.85f, 0.87f, 0.9f)));
            blade.transform.localPosition = new Vector3(0f, 0.01f, 0.15f);
            blade.transform.localScale = new Vector3(0.004f, 0.05f, 0.18f);
            var bladeTrigger = blade.AddComponent<BoxCollider>();
            bladeTrigger.isTrigger = true;
            bladeTrigger.size = new Vector3(5f, 1f, 1f); // 칼날이 얇아서 판정 폭만 넓힌다 (0.004 × 5 = 2cm)
            var attach = new GameObject("Attach").transform;
            attach.SetParent(knife.transform, false);
            var grab = knife.AddComponent<XRGrabInteractable>();
            grab.attachTransform = attach;
            grab.useDynamicAttach = false; // 항상 손잡이를 같은 방향으로 잡는다 (칼날 = 컨트롤러 앞쪽)
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            var knifeBlade = blade.AddComponent<KnifeBlade>();
            Set(knifeBlade, "m_Knife", grab);
            var knifePath = PathOf(SavePrefab(knife, dir + "/Prefabs/Knife.prefab"));

            var board = new GameObject("Cutting Board");
            Box("Board", board.transform, new Vector3(0f, 0.01f, 0f), new Vector3(0.32f, 0.02f, 0.24f), Mat("CuttingBoard", new Color(0.75f, 0.58f, 0.38f)));
            var boardPath = PathOf(SavePrefab(board, dir + "/Prefabs/Cutting Board.prefab"));

            var scene = OpenCopy(dir, "Slice");
            var kitchen = FindRoot("Kitchen");
            Place(Load<GameObject>(boardPath), kitchen, new Vector3(-0.45f, k_CounterTop, 0.4f));
            Place(Load<GameObject>(knifePath), kitchen, new Vector3(-0.72f, k_CounterTop + 0.016f, 0.33f));
            ReplaceDispenser(a.Ingredients["TomatoSlice"], Reload<Ingredient>(wholePath));
            Save(scene);
        }

        // ═════════════════════════ 2교시 ③ 제한시간 ═════════════════════════

        static void BuildOrderTimer()
        {
            const string dir = k_Features + "/03_OrderTimer";
            var scene = OpenCopy(dir, "OrderTimer");

            var orders = Object.FindAnyObjectByType<OrderManager>();
            var board = Object.FindAnyObjectByType<OrderBoardUI>();
            var timerText = UIText(board.transform, "Timer Text", 56f, TextAlignmentOptions.TopRight, new Vector2(40f, 30f));

            var timer = orders.gameObject.AddComponent<OrderTimer>();
            Set(timer, "m_Orders", orders);
            Set(timer, "m_Text", timerText);
            Save(scene);
        }

        // ═════════════════════════ 2교시 ④ 피드백 ═════════════════════════

        static void BuildFeedback()
        {
            const string dir = k_Features + "/04_Feedback";
            var stackClip = PathOf(Tone(dir + "/Audio/stack_pop.wav", new[] { 880f }, 0.07f, square: false));
            var successClip = PathOf(Tone(dir + "/Audio/serve_success.wav", new[] { 523f, 659f, 784f, 1047f }, 0.11f, square: false));
            var failClip = PathOf(Tone(dir + "/Audio/serve_fail.wav", new[] { 220f, 175f }, 0.18f, square: true));

            var scene = OpenCopy(dir, "Feedback");
            var stack = Object.FindAnyObjectByType<BurgerStack>();
            var feedback = new GameObject("Kitchen Feedback").AddComponent<KitchenFeedback>();
            Set(feedback, "m_Stack", stack);
            Set(feedback, "m_Orders", Object.FindAnyObjectByType<OrderManager>());
            Set(feedback, "m_StackClip", Load<AudioClip>(stackClip));
            Set(feedback, "m_SuccessClip", Load<AudioClip>(successClip));
            Set(feedback, "m_FailClip", Load<AudioClip>(failClip));
            Set(feedback, "m_SuccessEffect", Load<GameObject>(k_Confetti));
            Set(feedback, "m_FlashRenderer", stack.transform.Find("Visual").GetComponent<Renderer>());
            Save(scene);
        }

        // ═════════════════════════ 2교시 ⑤ 메뉴 교체 ═════════════════════════

        static void BuildMenuSwap(BaseAssets a)
        {
            const string dir = k_Features + "/05_MenuSwap";

            // 코드는 그대로, 데이터(재료/레시피)와 프리팹만 새로 만든다.
            var bread = Data(dir + "/Data/Bread.asset", "식빵", "Bread", 0.02f);
            var ham = Data(dir + "/Data/Ham.asset", "햄", "Ham", 0.012f);
            var breadPrefab = PathOf(IngredientPrefab("Bread", bread, PrimitiveType.Cube, 0.14f,
                Mat("Bread", new Color(0.96f, 0.87f, 0.65f)), Quaternion.identity, dir + "/Prefabs/Bread.prefab"));
            var hamPrefab = PathOf(IngredientPrefab("Ham", ham, PrimitiveType.Cylinder, 0.14f,
                Mat("Ham", new Color(0.95f, 0.6f, 0.6f)), Quaternion.identity, dir + "/Prefabs/Ham.prefab"));

            var d = a.Data;
            var menuPaths = new List<string>
            {
                PathOf(Recipe(dir + "/Data/HamSandwich.asset", "햄 샌드위치", "Ham Sandwich", 150,
                    bread, d["Lettuce"], ham, d["Cheese"], bread)),
                PathOf(Recipe(dir + "/Data/BLTSandwich.asset", "BLT 샌드위치", "BLT Sandwich", 200,
                    bread, ham, d["Lettuce"], d["TomatoSlice"], bread)),
                PathOf(Recipe(dir + "/Data/CheeseToast.asset", "치즈 토스트", "Cheese Toast", 100,
                    bread, d["Cheese"], bread)),
            };

            var scene = OpenCopy(dir, "MenuSwap");
            ReplaceDispenser(a.Ingredients["BunBottom"], Reload<Ingredient>(breadPrefab));
            ReplaceDispenser(a.Ingredients["Patty"], Reload<Ingredient>(hamPrefab));
            // 위빵 공급대는 필요 없으므로 끈다 (식빵 하나로 위/아래 모두 사용)
            FindDispenser(a.Ingredients["BunTop"]).gameObject.SetActive(false);
            SetList(Object.FindAnyObjectByType<OrderManager>(), "m_Menu", menuPaths.ConvertAll(Load<RecipeData>));
            Save(scene);
        }

        // ═════════════════════════ 도우미 ═════════════════════════

        /// <summary>
        /// 재료 프리팹: 루트(Rigidbody + BoxCollider + XRGrabInteractable + Ingredient) + 자식 Visual(도형).
        /// 겉모양 높이 = 데이터의 두께. 피벗은 가운데.
        /// </summary>
        static Ingredient IngredientPrefab(string name, IngredientData data, PrimitiveType shape, float width, Material material,
            Quaternion? visualRotation = null, string path = null, Action<GameObject> extra = null)
        {
            var height = data.Height;
            var root = new GameObject(name);
            var body = root.AddComponent<Rigidbody>();
            body.mass = 0.1f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.angularDamping = 2f;

            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(width, Mathf.Max(height, 0.012f), width);

            var visual = Primitive(shape, "Visual", root.transform, material);
            visual.transform.localRotation = visualRotation ?? Quaternion.identity;
            // 원기둥 기본 도형은 높이가 2라서 Y 스케일을 절반으로 넣는다.
            var yScale = shape == PrimitiveType.Cylinder ? height * 0.5f : height;
            visual.transform.localScale = new Vector3(width, yScale, width);

            var grab = root.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.useDynamicAttach = true; // 잡은 지점 그대로 들기
            grab.throwOnDetach = false;
            grab.retainTransformParent = false;

            var ingredient = root.AddComponent<Ingredient>();
            Set(ingredient, "m_Data", data);
            extra?.Invoke(root);

            return SavePrefab(root, path ?? $"{k_Prefabs}/Ingredients/{name}.prefab").GetComponent<Ingredient>();
        }

        static IngredientData Data(string path, string displayName, string boardLabel, float height,
            bool canStack = true, string cannotStackReason = "")
        {
            var data = LoadOrCreate<IngredientData>(path);
            var so = new SerializedObject(data);
            so.FindProperty("m_DisplayName").stringValue = displayName;
            so.FindProperty("m_BoardLabel").stringValue = boardLabel;
            so.FindProperty("m_Height").floatValue = height;
            so.FindProperty("m_CanStack").boolValue = canStack;
            so.FindProperty("m_CannotStackReason").stringValue = cannotStackReason;
            so.ApplyModifiedPropertiesWithoutUndo();
            return data;
        }

        static RecipeData Recipe(string path, string menuName, string boardLabel, int price, params IngredientData[] layers)
        {
            var recipe = LoadOrCreate<RecipeData>(path);
            var so = new SerializedObject(recipe);
            so.FindProperty("m_MenuName").stringValue = menuName;
            so.FindProperty("m_BoardLabel").stringValue = boardLabel;
            so.FindProperty("m_Price").intValue = price;
            var list = so.FindProperty("m_Layers");
            list.arraySize = layers.Length;
            for (var i = 0; i < layers.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = layers[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return recipe;
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;
            EnsureFolder(Path.GetDirectoryName(path));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Material Mat(string name, Color color)
        {
            var path = $"{k_Materials}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                EnsureFolder(k_Materials);
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static GameObject Primitive(PrimitiveType type, string name, Transform parent, Material material, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!keepCollider)
                Object.DestroyImmediate(go.GetComponent<Collider>());
            if (parent != null)
                go.transform.SetParent(parent, false);
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>단단한(콜라이더 있는) 상자.</summary>
        static GameObject Box(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material)
        {
            var go = Primitive(PrimitiveType.Cube, name, parent, material, keepCollider: true);
            go.transform.localPosition = localPosition;
            go.transform.localScale = size;
            return go;
        }

        /// <summary>공간에 떠 있는 3D 글자 (TextMeshPro).</summary>
        static TMP_Text Label3D(string name, Transform parent, Vector3 localPosition, Vector2 size, string text)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = TMP_Settings.defaultFontAsset;
            tmp.rectTransform.sizeDelta = size;
            tmp.text = text;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.05f;
            tmp.fontSizeMax = 0.35f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.fontStyle = FontStyles.Bold;
            return tmp;
        }

        static GameObject WorldCanvas(string name, Vector3 position, Quaternion rotation, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = size;
            rect.SetPositionAndRotation(position, rotation);
            rect.localScale = Vector3.one * 0.001f; // 1000 픽셀 = 1m
            return go;
        }

        static GameObject Panel(Transform parent, Color color)
        {
            var go = new GameObject("Panel", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Stretch((RectTransform)go.transform, Vector2.zero);
            go.AddComponent<Image>().color = color;
            return go;
        }

        static TMP_Text UIText(Transform parent, string name, float fontSize, TextAlignmentOptions alignment, Vector2 padding)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = TMP_Settings.defaultFontAsset;
            Stretch(tmp.rectTransform, padding);
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = Color.white;
            tmp.richText = true;
            tmp.text = "";
            return tmp;
        }

        static void Stretch(RectTransform rect, Vector2 padding)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = padding;
            rect.offsetMax = -padding;
        }

        static GameObject SavePrefab(GameObject root, string path)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject Place(GameObject prefab, Transform parent, Vector3 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = position;
            return go;
        }

        static Transform FindRoot(string name)
        {
            foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (go.name == name)
                    return go.transform;
            }
            throw new InvalidOperationException($"씬에서 {name}을(를) 찾을 수 없음");
        }

        static IngredientDispenser FindDispenser(Ingredient prefab)
        {
            foreach (var dispenser in Object.FindObjectsByType<IngredientDispenser>(FindObjectsInactive.Include))
            {
                if (dispenser.Prefab == prefab)
                    return dispenser;
            }
            throw new InvalidOperationException($"{prefab.name} 공급대를 찾을 수 없음");
        }

        /// <summary>공급대의 재료만 바꾼다. (인스펙터에서 Prefab 칸에 새 프리팹을 끌어다 놓는 것과 같다)</summary>
        static void ReplaceDispenser(Ingredient from, Ingredient to)
        {
            var dispenser = FindDispenser(from);
            Set(dispenser, "m_Prefab", to);
            dispenser.GetComponentInChildren<TMP_Text>().text = to.Data.BoardLabel;
            dispenser.name = $"Dispenser - {to.name}";
        }

        /// <summary>기본 씬을 Features/폴더/Scenes/이름.unity 로 복사해서 연다. (이미 있으면 내용만 덮어써서 GUID 유지)</summary>
        static Scene OpenCopy(string featureDir, string sceneName)
        {
            var path = $"{featureDir}/Scenes/{sceneName}.unity";
            EnsureFolder(Path.GetDirectoryName(path));
            File.Copy(k_BaseScene, path, true);
            AssetDatabase.ImportAsset(path);
            return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }

        static void Save(Scene scene, string path = null)
        {
            if (path != null)
                EnsureFolder(Path.GetDirectoryName(path));
            EditorSceneManager.MarkSceneDirty(scene);
            if (path != null)
                EditorSceneManager.SaveScene(scene, path);
            else
                EditorSceneManager.SaveScene(scene);
        }

        static void AddToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path))
                return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void Set(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(property);
            if (prop == null)
                throw new InvalidOperationException($"{target.GetType().Name}에 {property} 필드가 없음");
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetList<T>(Object target, string property, IList<T> values) where T : Object
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(property);
            prop.arraySize = values.Count;
            for (var i = 0; i < values.Count; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
                throw new FileNotFoundException($"에셋을 찾을 수 없음: {path}");
            return asset;
        }

        static void EnsureFolder(string folder)
        {
            folder = folder.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(folder))
                return;
            var parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        /// <summary>간단한 효과음 WAV를 만든다. (음 높이 목록을 차례로 재생)</summary>
        static AudioClip Tone(string path, float[] notes, float noteLength, bool square)
        {
            const int rate = 44100;
            var samplesPerNote = (int)(rate * noteLength);
            var samples = new short[samplesPerNote * notes.Length];
            for (var n = 0; n < notes.Length; n++)
            {
                for (var i = 0; i < samplesPerNote; i++)
                {
                    var t = (float)i / rate;
                    var wave = Mathf.Sin(2f * Mathf.PI * notes[n] * t);
                    if (square)
                        wave = Mathf.Sign(wave) * 0.5f;
                    var envelope = Mathf.Clamp01(i / 200f) * (1f - (float)i / samplesPerNote);
                    samples[n * samplesPerNote + i] = (short)(wave * envelope * 0.5f * short.MaxValue);
                }
            }

            EnsureFolder(Path.GetDirectoryName(path));
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(new[] { 'R', 'I', 'F', 'F' });
                writer.Write(36 + samples.Length * 2);
                writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(rate);
                writer.Write(rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(new[] { 'd', 'a', 't', 'a' });
                writer.Write(samples.Length * 2);
                foreach (var s in samples)
                    writer.Write(s);
            }
            AssetDatabase.ImportAsset(path);
            return Load<AudioClip>(path);
        }
    }
}
