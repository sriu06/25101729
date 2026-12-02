using System.Text;
using TMPro;
using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// 주문판 (World Space Canvas + TMP).
    /// 현재 주문의 재료를 아래층부터 보여주고, 접시에 쌓은 것과 비교해 색으로 표시한다.
    /// 초록 = 맞게 쌓음, 빨강 = 틀림, 노랑 = 다음에 올릴 재료.
    /// (기본 TMP 폰트에 한글이 없어 영문 이름(BoardLabel)을 쓴다)
    /// </summary>
    public class OrderBoardUI : MonoBehaviour
    {
        [SerializeField] OrderManager m_Orders;
        [SerializeField] TMP_Text m_Text;

        BurgerStack m_Stack;

        void Awake()
        {
            if (m_Orders == null)
                m_Orders = FindAnyObjectByType<OrderManager>();
            if (m_Text == null)
                m_Text = GetComponentInChildren<TMP_Text>();
        }

        void OnEnable()
        {
            if (m_Orders == null)
                return;
            m_Orders.Changed += Refresh;
            m_Stack = m_Orders.Stack;
            if (m_Stack != null)
                m_Stack.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (m_Orders != null)
                m_Orders.Changed -= Refresh;
            if (m_Stack != null)
                m_Stack.Changed -= Refresh;
        }

        void Refresh()
        {
            if (m_Text == null || m_Orders == null)
                return;

            var sb = new StringBuilder();
            var order = m_Orders.CurrentOrder;
            if (order == null)
            {
                sb.AppendLine("NO ORDER");
            }
            else
            {
                sb.AppendLine($"<size=70%>ORDER #{m_Orders.OrderNumber}</size>");
                sb.AppendLine($"<b>{order.BoardLabel}</b>  <size=70%>${order.Price}</size>");

                var stack = m_Stack != null ? m_Stack.Layers : null;
                var stackCount = stack != null ? stack.Count : 0;
                // 실제 버거처럼 위층이 위에 오도록 거꾸로 출력한다.
                for (var i = order.Layers.Count - 1; i >= 0; i--)
                {
                    var need = order.Layers[i];
                    var label = need != null ? need.BoardLabel : "?";
                    string color;
                    if (i < stackCount)
                        color = stack[i].Data == need && stack[i].State == IngredientState.Ready ? "#4CAF50" : "#F44336";
                    else if (i == stackCount)
                        color = "#FFC107";
                    else
                        color = "#BBBBBB";
                    sb.AppendLine($"<size=80%><color={color}>{i + 1}. {label}</color></size>");
                }
            }

            sb.Append($"<size=70%>SCORE {m_Orders.Score}");
            if (m_Orders.LastServeSucceeded == true)
                sb.Append("   <color=#4CAF50>SERVED!</color>");
            else if (m_Orders.LastServeSucceeded == false)
                sb.Append("   <color=#F44336>REJECTED (see log)</color>");
            sb.Append("</size>");

            m_Text.text = sb.ToString();
        }
    }
}
