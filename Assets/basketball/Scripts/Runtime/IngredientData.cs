using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// 재료 한 종류의 정보 (빵, 패티, 치즈...).
    /// 프로젝트 창에서 우클릭 ▸ Create ▸ BurgerKitchen ▸ Ingredient 로 새 재료를 만든다.
    /// 같은 종류의 재료는 모두 이 에셋 하나를 함께 참조하므로, "같은 재료인가?"는 에셋이 같은지로 비교한다.
    /// </summary>
    [CreateAssetMenu(menuName = "BurgerKitchen/Ingredient", fileName = "Ingredient")]
    public class IngredientData : ScriptableObject
    {
        [SerializeField, Tooltip("로그에 표시할 이름 (한글 가능)")]
        string m_DisplayName = "재료";

        [SerializeField, Tooltip("주문판(TMP)에 표시할 영문 이름. 기본 TMP 폰트에는 한글이 없다.")]
        string m_BoardLabel = "Ingredient";

        [SerializeField, Min(0.001f), Tooltip("쌓았을 때 차지하는 두께(m). 다음 재료가 이만큼 위에 놓인다.")]
        float m_Height = 0.02f;

        [SerializeField, Tooltip("접시에 쌓을 수 있는 재료인가? (예: 통토마토는 썰어야 쌓을 수 있다)")]
        bool m_CanStack = true;

        [SerializeField, Tooltip("쌓을 수 없을 때 로그에 남길 이유")]
        string m_CannotStackReason = "";

        public string DisplayName => m_DisplayName;
        public string BoardLabel => m_BoardLabel;
        public float Height => m_Height;
        public bool CanStack => m_CanStack;
        public string CannotStackReason => m_CannotStackReason;
    }
}
