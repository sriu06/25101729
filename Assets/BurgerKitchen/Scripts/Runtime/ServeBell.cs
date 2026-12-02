using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace BurgerKitchen
{
    /// <summary>
    /// 서빙 벨. 레이로 가리키고 Select(그랩 버튼)하면 <see cref="OrderManager.Serve"/>를 호출한다.
    /// 잡을 필요 없이 "누르기"만 하는 물체는 XRSimpleInteractable을 쓴다.
    /// </summary>
    public class ServeBell : MonoBehaviour
    {
        [SerializeField] OrderManager m_Orders;

        [SerializeField, Tooltip("비우면 이 오브젝트나 자식에서 찾는다")]
        XRBaseInteractable m_Interactable;

        [SerializeField, Tooltip("눌릴 때 살짝 내려가는 버튼 부분 (비워도 됨)")]
        Transform m_Button;

        [SerializeField, Min(0f), Tooltip("연속으로 누르는 것을 막는 시간(초)")]
        float m_Cooldown = 0.5f;

        float m_NextPressTime;
        Vector3 m_ButtonRestPosition;

        void Awake()
        {
            if (m_Orders == null)
                m_Orders = FindAnyObjectByType<OrderManager>();
            if (m_Interactable == null)
                m_Interactable = GetComponentInChildren<XRBaseInteractable>();
            if (m_Button != null)
                m_ButtonRestPosition = m_Button.localPosition;
        }

        void OnEnable()
        {
            if (m_Interactable != null)
                m_Interactable.selectEntered.AddListener(OnPressed);
        }

        void OnDisable()
        {
            if (m_Interactable != null)
                m_Interactable.selectEntered.RemoveListener(OnPressed);
        }

        void OnPressed(SelectEnterEventArgs args) => Press();

        /// <summary>벨을 누른다. (테스트나 다른 스크립트에서도 호출 가능)</summary>
        public void Press()
        {
            if (Time.time < m_NextPressTime)
            {
                KitchenLog.Fail(KitchenLog.Bell, $"너무 빨리 다시 누름 ({m_NextPressTime - Time.time:F1}초 후 가능)", this);
                return;
            }
            m_NextPressTime = Time.time + m_Cooldown;

            if (m_Orders == null)
            {
                KitchenLog.Fail(KitchenLog.Bell, "벨에 OrderManager가 연결되지 않음", this);
                return;
            }

            KitchenLog.Success(KitchenLog.Bell, "딩! 서빙 요청", this);
            if (m_Button != null)
                StartCoroutine(PressAnimation());
            m_Orders.Serve();
        }

        IEnumerator PressAnimation()
        {
            m_Button.localPosition = m_ButtonRestPosition + Vector3.down * 0.01f;
            yield return new WaitForSeconds(0.15f);
            m_Button.localPosition = m_ButtonRestPosition;
        }
    }
}
