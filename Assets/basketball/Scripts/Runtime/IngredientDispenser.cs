using TMPro;
using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// 재료 공급대. 항상 재료 하나를 올려 두고, 플레이어가 꺼내 가면 잠시 뒤 새로 채운다.
    /// </summary>
    public class IngredientDispenser : MonoBehaviour
    {
        [SerializeField, Tooltip("채워 넣을 재료 프리팹")]
        Ingredient m_Prefab;

        [SerializeField, Tooltip("재료가 생성될 위치. 비우면 이 오브젝트 위치.")]
        Transform m_SpawnPoint;

        [SerializeField, Min(0f), Tooltip("꺼낸 뒤 새로 채우기까지 걸리는 시간(초)")]
        float m_RefillDelay = 0.5f;

        [SerializeField, Tooltip("공급대 이름표 (비워도 됨)")]
        TMP_Text m_Label;

        const float k_BlockCheckRadius = 0.05f;
        const float k_BlockedRetryDelay = 1f;

        Ingredient m_Current;
        float m_RefillAt = -1f;

        public Ingredient Prefab => m_Prefab;
        public Ingredient Current => m_Current;
        Transform SpawnPoint => m_SpawnPoint != null ? m_SpawnPoint : transform;

        void Start()
        {
            UpdateLabel();
            Spawn();
        }

        void OnValidate() => UpdateLabel();

        void Update()
        {
            if (m_RefillAt >= 0f && Time.time >= m_RefillAt)
            {
                m_RefillAt = -1f;
                Spawn();
            }
        }

        void UpdateLabel()
        {
            if (m_Label != null && m_Prefab != null && m_Prefab.Data != null)
                m_Label.text = m_Prefab.Data.BoardLabel;
        }

        void Spawn()
        {
            if (m_Prefab == null)
            {
                KitchenLog.Fail(KitchenLog.Dispenser, $"{name}: 재료 프리팹(Prefab)이 비어 있어 채울 수 없음", this);
                return;
            }

            // 다른 재료가 생성 위치를 막고 있으면 겹쳐서 튕겨 나가므로, 치울 때까지 기다린다.
            var blocker = FindBlocker();
            if (blocker != null)
            {
                KitchenLog.Fail(KitchenLog.Dispenser,
                    $"{m_Prefab.DisplayName} 채우기 보류: 생성 위치를 {blocker.DisplayName}이(가) 막고 있음 ({k_BlockedRetryDelay}초 후 다시 시도)", this);
                m_RefillAt = Time.time + k_BlockedRetryDelay;
                return;
            }

            var point = SpawnPoint;
            m_Current = Instantiate(m_Prefab, point.position, point.rotation);
            m_Current.name = m_Prefab.name;
            m_Current.Grabbed += OnTaken;
            KitchenLog.Info(KitchenLog.Dispenser, $"{m_Current.DisplayName} 채움", this);
        }

        Ingredient FindBlocker()
        {
            foreach (var col in Physics.OverlapSphere(SpawnPoint.position, k_BlockCheckRadius))
            {
                var body = col.attachedRigidbody;
                if (body != null && body.TryGetComponent(out Ingredient other) && !other.IsHeld)
                    return other;
            }
            return null;
        }

        void OnTaken(Ingredient taken)
        {
            taken.Grabbed -= OnTaken;
            if (taken != m_Current)
                return;

            m_Current = null;
            m_RefillAt = Time.time + m_RefillDelay;
            KitchenLog.Success(KitchenLog.Dispenser, $"{taken.DisplayName} 꺼냄 → {m_RefillDelay:0.#}초 후 새로 채움", this);
        }
    }
}
