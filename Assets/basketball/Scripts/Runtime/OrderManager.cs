using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace BurgerKitchen
{
    /// <summary>
    /// 게임 진행 담당: 주문 내기 → 서빙 판정 → 점수 → 다음 주문.
    /// 서빙은 벨(<see cref="ServeBell"/>)이 <see cref="Serve"/>를 호출해서 시작된다.
    /// </summary>
    public class OrderManager : MonoBehaviour
    {
        [SerializeField, Tooltip("판정할 조립 접시")]
        BurgerStack m_Stack;

        [SerializeField, Tooltip("주문으로 나올 메뉴 목록")]
        List<RecipeData> m_Menu = new List<RecipeData>();

        [SerializeField, Tooltip("체크하면 무작위 순서, 끄면 목록 순서대로 주문한다.")]
        bool m_RandomOrder = true;

        [SerializeField] UnityEvent<RecipeData> m_OnOrderStarted = new UnityEvent<RecipeData>();
        [SerializeField] UnityEvent<RecipeData, int> m_OnServeSucceeded = new UnityEvent<RecipeData, int>();
        [SerializeField] UnityEvent<string> m_OnServeFailed = new UnityEvent<string>();

        int m_NextIndex;

        public BurgerStack Stack => m_Stack;
        public RecipeData CurrentOrder { get; private set; }
        public int OrderNumber { get; private set; }
        public int Score { get; private set; }
        public int ServedCount { get; private set; }

        /// <summary>마지막 서빙 결과 (주문판 표시용). true = 성공</summary>
        public bool? LastServeSucceeded { get; private set; }

        /// <summary>새 주문이 시작될 때 (메뉴)</summary>
        public UnityEvent<RecipeData> OnOrderStarted => m_OnOrderStarted;
        /// <summary>서빙 성공 (메뉴, 얻은 점수). 다음 주문이 시작되기 전에 호출된다.</summary>
        public UnityEvent<RecipeData, int> OnServeSucceeded => m_OnServeSucceeded;
        /// <summary>서빙 실패 (실패 이유)</summary>
        public UnityEvent<string> OnServeFailed => m_OnServeFailed;

        /// <summary>주문, 점수 등 화면에 보일 내용이 바뀔 때.</summary>
        public event Action Changed;

        void Awake()
        {
            if (m_Stack == null)
                m_Stack = FindAnyObjectByType<BurgerStack>();
        }

        void Start() => NextOrder();

        /// <summary>다음 주문을 낸다.</summary>
        public void NextOrder()
        {
            if (m_Menu.Count == 0)
            {
                CurrentOrder = null;
                KitchenLog.Fail(KitchenLog.Order, "메뉴(Menu) 목록이 비어 있어 주문을 낼 수 없음", this);
                Changed?.Invoke();
                return;
            }

            if (m_RandomOrder)
            {
                // 같은 메뉴가 연달아 나오지 않게 한다.
                var index = UnityEngine.Random.Range(0, m_Menu.Count);
                if (m_Menu.Count > 1 && m_Menu[index] == CurrentOrder)
                    index = (index + 1) % m_Menu.Count;
                CurrentOrder = m_Menu[index];
            }
            else
            {
                CurrentOrder = m_Menu[m_NextIndex];
                m_NextIndex = (m_NextIndex + 1) % m_Menu.Count;
            }

            OrderNumber++;
            KitchenLog.Info(KitchenLog.Order, $"주문 #{OrderNumber}: {CurrentOrder.MenuName} ({DescribeLayers(CurrentOrder)})", this);
            m_OnOrderStarted.Invoke(CurrentOrder);
            Changed?.Invoke();
        }

        /// <summary>접시의 버거를 서빙한다. 레시피와 같으면 점수를 얻고 다음 주문으로 넘어간다.</summary>
        public bool Serve()
        {
            if (CurrentOrder == null)
            {
                KitchenLog.Fail(KitchenLog.Serve, "진행 중인 주문이 없음", this);
                return false;
            }

            if (m_Stack == null)
            {
                KitchenLog.Fail(KitchenLog.Serve, "OrderManager에 접시(Stack)가 연결되지 않음", this);
                return false;
            }

            if (!CurrentOrder.Check(m_Stack.Layers, out var reason))
            {
                // 실패하면 버거를 그대로 둔다. 맨 위 재료를 빼서 고친 뒤 다시 벨을 누르면 된다.
                LastServeSucceeded = false;
                KitchenLog.Fail(KitchenLog.Serve, $"{CurrentOrder.MenuName} 반려 - {reason}", this);
                m_OnServeFailed.Invoke(reason);
                Changed?.Invoke();
                return false;
            }

            var served = CurrentOrder;
            var earned = served.Price;
            Score += earned;
            ServedCount++;
            LastServeSucceeded = true;
            KitchenLog.Success(KitchenLog.Serve, $"{served.MenuName} 완성! +{earned}점 (총 {Score}점)", this);

            m_Stack.Clear();
            m_OnServeSucceeded.Invoke(served, earned);
            NextOrder();
            return true;
        }

        /// <summary>점수를 더하거나 뺀다. (예: 2교시 타이머의 팁)</summary>
        public void AddScore(int amount, string reason)
        {
            Score += amount;
            KitchenLog.Info(KitchenLog.Order, $"{reason}: {amount:+#;-#;0}점 (총 {Score}점)", this);
            Changed?.Invoke();
        }

        /// <summary>현재 주문을 실패 처리하고 다음 주문으로 넘어간다. (예: 시간 초과)</summary>
        public void FailCurrentOrder(string reason)
        {
            if (CurrentOrder == null)
                return;

            LastServeSucceeded = false;
            KitchenLog.Fail(KitchenLog.Order, $"주문 #{OrderNumber} {CurrentOrder.MenuName} 실패 - {reason}", this);
            m_OnServeFailed.Invoke(reason);
            NextOrder();
        }

        static string DescribeLayers(RecipeData recipe)
        {
            var names = new List<string>();
            foreach (var layer in recipe.Layers)
                names.Add(layer != null ? layer.DisplayName : "?");
            return string.Join(" → ", names);
        }
    }
}
