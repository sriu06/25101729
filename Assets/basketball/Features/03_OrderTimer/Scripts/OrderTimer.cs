using TMPro;
using UnityEngine;

namespace BurgerKitchen.Features
{
    /// <summary>
    /// [2교시 ③ 제한시간] 주문마다 제한시간을 건다.
    /// - 시간 안에 서빙하면 남은 시간에 비례해 팁을 준다.
    /// - 시간이 다 되면 주문 실패 처리하고 다음 주문으로 넘어간다.
    /// OrderManager를 고치지 않고 이벤트(OnOrderStarted / OnServeSucceeded)만 구독해서 붙인다.
    /// </summary>
    public class OrderTimer : MonoBehaviour
    {
        [SerializeField] OrderManager m_Orders;

        [SerializeField, Tooltip("남은 시간을 표시할 텍스트 (비워도 됨)")]
        TMP_Text m_Text;

        [SerializeField, Min(1f), Tooltip("주문 하나의 제한시간(초)")]
        float m_TimeLimit = 45f;

        [SerializeField, Min(0), Tooltip("바로 서빙했을 때의 최대 팁. 남은 시간 비율만큼 준다.")]
        int m_MaxTip = 100;

        [SerializeField, Min(0f), Tooltip("남은 시간이 이 값(초) 이하면 빨간색으로 표시")]
        float m_WarningTime = 10f;

        float m_Remaining;
        bool m_Running;

        public float Remaining => m_Remaining;

        void Awake()
        {
            if (m_Orders == null)
                m_Orders = FindAnyObjectByType<OrderManager>();
        }

        void OnEnable()
        {
            if (m_Orders == null)
                return;
            m_Orders.OnOrderStarted.AddListener(OnOrderStarted);
            m_Orders.OnServeSucceeded.AddListener(OnServed);
        }

        void OnDisable()
        {
            if (m_Orders == null)
                return;
            m_Orders.OnOrderStarted.RemoveListener(OnOrderStarted);
            m_Orders.OnServeSucceeded.RemoveListener(OnServed);
        }

        void OnOrderStarted(RecipeData recipe)
        {
            m_Remaining = m_TimeLimit;
            m_Running = true;
            KitchenLog.Info(KitchenLog.Timer, $"{recipe.MenuName} 제한시간 {m_TimeLimit:F0}초 시작", this);
        }

        void OnServed(RecipeData recipe, int earned)
        {
            m_Running = false;
            var tip = Mathf.RoundToInt(m_MaxTip * m_Remaining / m_TimeLimit);
            KitchenLog.Success(KitchenLog.Timer, $"{m_Remaining:F1}초 남기고 완성 → 팁 {tip}점", this);
            if (tip > 0)
                m_Orders.AddScore(tip, "빠른 서빙 팁");
        }

        void Update()
        {
            if (!m_Running)
                return;

            m_Remaining = Mathf.Max(0f, m_Remaining - Time.deltaTime);
            UpdateText();

            if (m_Remaining <= 0f)
            {
                m_Running = false;
                KitchenLog.Fail(KitchenLog.Timer, $"시간 초과 ({m_TimeLimit:F0}초 안에 서빙하지 못함)", this);
                // 다음 주문이 바로 시작되며 타이머도 다시 돈다. (접시의 버거는 그대로 남는다)
                m_Orders.FailCurrentOrder("시간 초과");
            }
        }

        void UpdateText()
        {
            if (m_Text == null)
                return;
            var color = m_Remaining <= m_WarningTime ? "#F44336" : "#FFFFFF";
            m_Text.text = $"<color={color}>TIME {Mathf.CeilToInt(m_Remaining)}</color>";
        }
    }
}
