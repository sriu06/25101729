using System.Collections.Generic;
using UnityEngine;

namespace BurgerKitchen.Features
{
    /// <summary>
    /// [2교시 ① 굽기] 그릴. 트리거 안에 있는 <see cref="Cookable"/> 재료를 익힌다.
    /// 들어온 재료를 목록에 넣고(Enter) 나가면 빼서(Exit), 목록에 있는 동안 매 프레임 열을 준다.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Grill : MonoBehaviour
    {
        [SerializeField, Min(0f), Tooltip("굽는 속도 배율 (2면 두 배 빠르게)")]
        float m_HeatMultiplier = 1f;

        readonly HashSet<Cookable> m_OnGrill = new HashSet<Cookable>();
        readonly List<Cookable> m_Removed = new List<Cookable>();

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            var body = other.attachedRigidbody;
            if (body == null || !body.TryGetComponent(out Ingredient ingredient))
                return;

            if (!body.TryGetComponent(out Cookable cookable))
            {
                KitchenLog.Fail(KitchenLog.Grill, $"{ingredient.DisplayName}은(는) 구울 수 없는 재료 (Cookable 없음)", this);
                return;
            }

            if (m_OnGrill.Add(cookable))
                KitchenLog.Info(KitchenLog.Grill,
                    $"{ingredient.DisplayName} 그릴에 올림 ({cookable.CookedSeconds:F1}/{cookable.CookTime:F0}초, 현재 {Ingredient.Describe(ingredient.State)})", this);
        }

        void OnTriggerExit(Collider other)
        {
            var body = other.attachedRigidbody;
            if (body == null || !body.TryGetComponent(out Cookable cookable))
                return;

            if (m_OnGrill.Remove(cookable))
                KitchenLog.Info(KitchenLog.Grill,
                    $"{cookable.Ingredient.DisplayName} 그릴에서 내림 ({cookable.CookedSeconds:F1}초 구움, {Ingredient.Describe(cookable.Ingredient.State)})", this);
        }

        void Update()
        {
            foreach (var cookable in m_OnGrill)
            {
                // 쓰레기통에 버려져 사라진 재료는 목록에서 뺀다.
                if (cookable == null)
                {
                    m_Removed.Add(cookable);
                    continue;
                }
                cookable.AddHeat(Time.deltaTime * m_HeatMultiplier);
            }

            foreach (var removed in m_Removed)
                m_OnGrill.Remove(removed);
            m_Removed.Clear();
        }
    }
}
