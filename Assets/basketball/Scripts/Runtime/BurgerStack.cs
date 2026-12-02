using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace BurgerKitchen
{
    /// <summary>
    /// 조립 접시. 재료를 접시 위에서 놓으면 맨 위에 자동으로 붙여(스냅) 쌓는다.
    ///
    /// 동작 순서
    /// 1. 어떤 재료든 손에서 놓이면 <see cref="Ingredient.AnyReleased"/>가 호출된다.
    /// 2. 놓인 위치가 접시 위(반지름, 높이 범위 안)인지 검사한다.
    /// 3. 통과하면 지금까지 쌓은 높이(<see cref="TopHeight"/>) 위에 재료 두께의 절반만큼 올려 고정한다.
    /// 4. 쌓은 높이를 재료 두께만큼 올린다. (재료마다 두께가 달라도 자연스럽게 쌓인다)
    ///
    /// 잘못 쌓았으면 맨 위 재료를 집어서 빼면 된다. (맨 위 재료만 집을 수 있다)
    /// </summary>
    public class BurgerStack : MonoBehaviour
    {
        [SerializeField, Tooltip("접시 윗면 중심. 첫 재료가 이 높이부터 쌓인다. (스케일 1 유지)")]
        Transform m_StackRoot;

        [SerializeField, Min(0.01f), Tooltip("접시 중심에서 이 거리(m) 안에서 놓아야 쌓인다.")]
        float m_CatchRadius = 0.12f;

        [SerializeField, Min(0.01f), Tooltip("현재 맨 위에서 이 높이(m) 이내에서 놓아야 쌓인다.")]
        float m_MaxDropHeight = 0.35f;

        [SerializeField, Min(1)]
        int m_MaxLayers = 10;

        [SerializeField] UnityEvent<Ingredient> m_OnStacked = new UnityEvent<Ingredient>();
        [SerializeField] UnityEvent<Ingredient> m_OnRemoved = new UnityEvent<Ingredient>();

        readonly List<Ingredient> m_Layers = new List<Ingredient>();
        float m_TopHeight;

        /// <summary>쌓인 재료 (0 = 맨 아래).</summary>
        public IReadOnlyList<Ingredient> Layers => m_Layers;
        public float TopHeight => m_TopHeight;
        public Transform StackRoot => m_StackRoot != null ? m_StackRoot : transform;
        public UnityEvent<Ingredient> OnStacked => m_OnStacked;
        public UnityEvent<Ingredient> OnRemoved => m_OnRemoved;

        /// <summary>쌓인 재료가 바뀔 때마다 (주문판 갱신용).</summary>
        public event Action Changed;

        void OnEnable() => Ingredient.AnyReleased += OnIngredientReleased;
        void OnDisable() => Ingredient.AnyReleased -= OnIngredientReleased;

        void OnIngredientReleased(Ingredient ingredient)
        {
            // 접시 기준 좌표로 바꿔서 "접시에서 얼마나 떨어져 있는지"를 잰다.
            var local = StackRoot.InverseTransformPoint(ingredient.transform.position);
            var horizontal = new Vector2(local.x, local.z).magnitude;

            if (horizontal > m_CatchRadius)
            {
                // 접시 근처에서 놓았을 때만 실패 이유를 알려준다. (멀리 아무 데나 놓은 건 로그 생략)
                if (horizontal < m_CatchRadius * 2.5f)
                    KitchenLog.Fail(KitchenLog.Stack,
                        $"{ingredient.DisplayName}: 접시 밖에 놓음 (중심에서 {horizontal:F2}m, 허용 {m_CatchRadius:F2}m)", this);
                return;
            }

            var aboveTop = local.y - m_TopHeight;
            if (aboveTop > m_MaxDropHeight)
            {
                KitchenLog.Fail(KitchenLog.Stack,
                    $"{ingredient.DisplayName}: 너무 높은 곳에서 놓음 (맨 위에서 {aboveTop:F2}m, 허용 {m_MaxDropHeight:F2}m)", this);
                return;
            }

            TryAdd(ingredient);
        }

        /// <summary>재료를 맨 위에 쌓는다. 쌓을 수 없으면 이유를 로그로 남기고 false.</summary>
        public bool TryAdd(Ingredient ingredient)
        {
            if (ingredient.Data == null)
            {
                KitchenLog.Fail(KitchenLog.Stack, $"{ingredient.name}: IngredientData가 비어 있어 쌓을 수 없음", ingredient);
                return false;
            }

            if (!ingredient.Data.CanStack)
            {
                KitchenLog.Fail(KitchenLog.Stack,
                    $"{ingredient.DisplayName}은(는) 그대로 쌓을 수 없음: {ingredient.Data.CannotStackReason}", ingredient);
                return false;
            }

            if (m_Layers.Count >= m_MaxLayers)
            {
                KitchenLog.Fail(KitchenLog.Stack, $"{ingredient.DisplayName}: 최대 {m_MaxLayers}층까지만 쌓을 수 있음", this);
                return false;
            }

            // 지금까지의 맨 위 재료는 더 이상 집을 수 없게 한다. (중간 재료를 빼면 버거가 무너지므로)
            if (m_Layers.Count > 0)
                m_Layers[m_Layers.Count - 1].SetGrabbable(false);

            var height = ingredient.Data.Height;
            ingredient.AttachToStack(this, StackRoot, Vector3.up * (m_TopHeight + height * 0.5f));
            m_TopHeight += height;
            m_Layers.Add(ingredient);
            ingredient.Grabbed += OnLayerGrabbed;

            KitchenLog.Success(KitchenLog.Stack, $"{ingredient.DisplayName}을(를) {m_Layers.Count}층에 쌓음", ingredient);
            m_OnStacked.Invoke(ingredient);
            Changed?.Invoke();
            return true;
        }

        void OnLayerGrabbed(Ingredient ingredient)
        {
            if (m_Layers.Count == 0 || m_Layers[m_Layers.Count - 1] != ingredient)
                return;

            m_Layers.RemoveAt(m_Layers.Count - 1);
            ingredient.Grabbed -= OnLayerGrabbed;
            m_TopHeight -= ingredient.Data.Height;
            ingredient.DetachFromStack();

            if (m_Layers.Count > 0)
                m_Layers[m_Layers.Count - 1].SetGrabbable(true);

            KitchenLog.Info(KitchenLog.Stack, $"맨 위 {ingredient.DisplayName}을(를) 뺌 (남은 {m_Layers.Count}층)", this);
            m_OnRemoved.Invoke(ingredient);
            Changed?.Invoke();
        }

        /// <summary>쌓인 재료를 모두 없앤다. (서빙 성공 시)</summary>
        public void Clear()
        {
            foreach (var layer in m_Layers)
            {
                if (layer != null)
                    Destroy(layer.gameObject);
            }
            m_Layers.Clear();
            m_TopHeight = 0f;
            Changed?.Invoke();
        }

        void OnDrawGizmosSelected()
        {
            // 씬 뷰에서 "여기서 놓으면 쌓인다" 범위를 보여준다.
            var root = StackRoot;
            Gizmos.color = new Color(0.2f, 0.9f, 0.3f, 0.6f);
            Gizmos.matrix = Matrix4x4.TRS(root.position + root.up * (m_TopHeight + m_MaxDropHeight * 0.5f), root.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(m_CatchRadius * 2f, m_MaxDropHeight, m_CatchRadius * 2f));
        }
    }
}
