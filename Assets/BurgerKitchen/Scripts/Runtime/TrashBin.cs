using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// 쓰레기통. 트리거 안에 들어온 재료를 없앤다. 재료가 아닌 물건(칼 등)은 버리지 않는다.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class TrashBin : MonoBehaviour
    {
        Rigidbody m_LastRejected;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            var body = other.attachedRigidbody;
            if (body == null)
                return;

            if (!body.TryGetComponent(out Ingredient ingredient))
            {
                // 콜라이더가 여러 개인 물건은 같은 로그가 반복되지 않게 한 번만 남긴다.
                if (body != m_LastRejected)
                    KitchenLog.Fail(KitchenLog.Trash, $"{body.name}은(는) 재료가 아니라서 버리지 않음", this);
                m_LastRejected = body;
                return;
            }

            if (ingredient.Stack != null)
                return;

            KitchenLog.Success(KitchenLog.Trash, $"{ingredient.DisplayName} 버림", this);
            // 손에 들고 있던 재료여도 파괴하면 XRI가 선택을 자동으로 해제한다.
            Destroy(ingredient.gameObject);
        }

        void OnTriggerExit(Collider other)
        {
            if (other.attachedRigidbody == m_LastRejected)
                m_LastRejected = null;
        }
    }
}
