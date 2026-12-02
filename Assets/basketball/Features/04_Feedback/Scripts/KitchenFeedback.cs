using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace BurgerKitchen.Features
{
    /// <summary>
    /// [2교시 ④ 피드백] 소리, 파티클, 진동으로 "잘 됐다 / 안 됐다"를 알려준다.
    /// - 재료를 쌓을 때: 효과음 + 짧은 진동
    /// - 서빙 성공: 효과음 + 축하 파티클
    /// - 서빙 실패: 효과음 + 접시가 빨갛게 깜빡임
    /// 기존 스크립트는 고치지 않고 UnityEvent만 구독한다.
    /// </summary>
    public class KitchenFeedback : MonoBehaviour
    {
        [SerializeField] BurgerStack m_Stack;
        [SerializeField] OrderManager m_Orders;

        [Header("소리")]
        [SerializeField] AudioClip m_StackClip;
        [SerializeField] AudioClip m_SuccessClip;
        [SerializeField] AudioClip m_FailClip;

        [Header("성공 파티클")]
        [SerializeField, Tooltip("서빙 성공 시 생성할 효과 프리팹 (예: Starter Assets의 Confetti)")]
        GameObject m_SuccessEffect;

        [Header("실패 표시")]
        [SerializeField, Tooltip("실패 시 빨갛게 깜빡일 렌더러 (예: 접시)")]
        Renderer m_FlashRenderer;
        [SerializeField] Color m_FailColor = new Color(1f, 0.25f, 0.25f);

        [Header("진동 (퀘스트 3)")]
        [SerializeField, Range(0f, 1f)] float m_HapticAmplitude = 0.3f;
        [SerializeField, Min(0f)] float m_HapticDuration = 0.05f;

        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock m_Block;

        void Awake()
        {
            if (m_Stack == null)
                m_Stack = FindAnyObjectByType<BurgerStack>();
            if (m_Orders == null)
                m_Orders = FindAnyObjectByType<OrderManager>();
            m_Block = new MaterialPropertyBlock();
        }

        void OnEnable()
        {
            if (m_Stack != null)
                m_Stack.OnStacked.AddListener(OnStacked);
            if (m_Orders != null)
            {
                m_Orders.OnServeSucceeded.AddListener(OnServeSucceeded);
                m_Orders.OnServeFailed.AddListener(OnServeFailed);
            }
        }

        void OnDisable()
        {
            if (m_Stack != null)
                m_Stack.OnStacked.RemoveListener(OnStacked);
            if (m_Orders != null)
            {
                m_Orders.OnServeSucceeded.RemoveListener(OnServeSucceeded);
                m_Orders.OnServeFailed.RemoveListener(OnServeFailed);
            }
        }

        void OnStacked(Ingredient ingredient)
        {
            Play(m_StackClip, ingredient.transform.position);
            // 마지막으로 이 재료를 잡았던 컨트롤러를 진동시킨다.
            if (ingredient.LastInteractor is XRBaseInputInteractor hand)
                hand.SendHapticImpulse(m_HapticAmplitude, m_HapticDuration);
        }

        void OnServeSucceeded(RecipeData recipe, int earned)
        {
            var point = m_Stack != null ? m_Stack.StackRoot.position : transform.position;
            Play(m_SuccessClip, point);
            if (m_SuccessEffect != null)
            {
                var effect = Instantiate(m_SuccessEffect, point + Vector3.up * 0.1f, Quaternion.identity);
                Destroy(effect, 3f);
            }
        }

        void OnServeFailed(string reason)
        {
            var point = m_Stack != null ? m_Stack.StackRoot.position : transform.position;
            Play(m_FailClip, point);
            if (m_FlashRenderer != null)
                StartCoroutine(FlashRoutine());
        }

        void Play(AudioClip clip, Vector3 position)
        {
            if (clip != null)
                AudioSource.PlayClipAtPoint(clip, position);
        }

        IEnumerator FlashRoutine()
        {
            for (var i = 0; i < 3; i++)
            {
                m_FlashRenderer.GetPropertyBlock(m_Block);
                m_Block.SetColor(k_BaseColor, m_FailColor);
                m_FlashRenderer.SetPropertyBlock(m_Block);
                yield return new WaitForSeconds(0.12f);
                // 블록을 비우면 머티리얼 원래 색으로 돌아간다.
                m_FlashRenderer.SetPropertyBlock(null);
                yield return new WaitForSeconds(0.12f);
            }
        }
    }
}
