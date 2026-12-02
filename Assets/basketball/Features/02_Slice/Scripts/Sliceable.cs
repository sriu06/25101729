using UnityEngine;
using UnityEngine.Events;

namespace BurgerKitchen.Features
{
    /// <summary>
    /// [2교시 ② 썰기] 썰 수 있는 재료 (예: 통토마토).
    /// 칼(<see cref="KnifeBlade"/>)에 맞을 때마다 슬라이스를 1장씩 내보내고 조금씩 작아진다.
    /// 정해진 횟수만큼 썰리면 원본은 사라진다.
    /// </summary>
    public class Sliceable : MonoBehaviour
    {
        [SerializeField, Tooltip("썰 때마다 나오는 재료 (예: 토마토 슬라이스)")]
        Ingredient m_SlicePrefab;

        [SerializeField, Min(1), Tooltip("몇 번 썰면 다 썰리는가")]
        int m_SliceCount = 3;

        [SerializeField, Tooltip("썰릴 때마다 작아질 겉모양. 비우면 첫 번째 자식.")]
        Transform m_Visual;

        [SerializeField] UnityEvent<Sliceable> m_OnSliced = new UnityEvent<Sliceable>();

        int m_Remaining;
        Vector3 m_VisualScale;

        public int Remaining => m_Remaining;
        public UnityEvent<Sliceable> OnSliced => m_OnSliced;

        public string DisplayName =>
            TryGetComponent(out Ingredient ingredient) ? ingredient.DisplayName : name;

        void Awake()
        {
            m_Remaining = m_SliceCount;
            if (m_Visual == null && transform.childCount > 0)
                m_Visual = transform.GetChild(0);
            if (m_Visual != null)
                m_VisualScale = m_Visual.localScale;
        }

        /// <summary>한 번 썬다. 슬라이스 1장을 옆에 만들고, 남은 횟수가 0이면 원본을 없앤다.</summary>
        public bool Slice()
        {
            if (m_Remaining <= 0)
            {
                KitchenLog.Fail(KitchenLog.Slice, $"{DisplayName}: 이미 다 썰림", this);
                return false;
            }

            if (m_SlicePrefab == null)
            {
                KitchenLog.Fail(KitchenLog.Slice, $"{DisplayName}: 슬라이스 프리팹(Slice Prefab)이 비어 있음", this);
                return false;
            }

            m_Remaining--;

            // 썬 순서대로 왼쪽/오른쪽 번갈아 내놓는다.
            var side = (m_SliceCount - m_Remaining) % 2 == 0 ? 1f : -1f;
            var position = transform.position + Vector3.right * (0.1f * side) + Vector3.up * 0.03f;
            var slice = Instantiate(m_SlicePrefab, position, Quaternion.identity);
            slice.name = m_SlicePrefab.name;
            m_OnSliced.Invoke(this);

            if (m_Remaining > 0)
            {
                if (m_Visual != null)
                    m_Visual.localScale = m_VisualScale * (0.5f + 0.5f * m_Remaining / m_SliceCount);
                KitchenLog.Success(KitchenLog.Slice, $"{DisplayName} 슬라이스 1장 생성 (남은 횟수 {m_Remaining})", this);
            }
            else
            {
                KitchenLog.Success(KitchenLog.Slice, $"{DisplayName} 마지막 슬라이스 생성 - 다 썰림", this);
                Destroy(gameObject);
            }
            return true;
        }
    }
}
