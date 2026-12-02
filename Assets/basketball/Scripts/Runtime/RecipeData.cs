using System.Collections.Generic;
using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// 메뉴 한 개의 레시피: 아래에서 위로 쌓아야 하는 재료 순서와 가격.
    /// 프로젝트 창에서 우클릭 ▸ Create ▸ BurgerKitchen ▸ Recipe 로 새 메뉴를 만든다.
    /// 메뉴를 바꿀 때는 코드를 고치지 않고 이 에셋만 새로 만들면 된다.
    /// </summary>
    [CreateAssetMenu(menuName = "BurgerKitchen/Recipe", fileName = "Recipe")]
    public class RecipeData : ScriptableObject
    {
        [SerializeField, Tooltip("로그에 표시할 메뉴 이름 (한글 가능)")]
        string m_MenuName = "햄버거";

        [SerializeField, Tooltip("주문판(TMP)에 표시할 영문 이름")]
        string m_BoardLabel = "Burger";

        [SerializeField, Tooltip("아래(0번)에서 위로 쌓는 순서")]
        List<IngredientData> m_Layers = new List<IngredientData>();

        [SerializeField, Min(0)]
        int m_Price = 100;

        public string MenuName => m_MenuName;
        public string BoardLabel => m_BoardLabel;
        public IReadOnlyList<IngredientData> Layers => m_Layers;
        public int Price => m_Price;

        /// <summary>
        /// 쌓은 버거가 레시피와 같은지 검사한다. 다르면 "몇 층이 왜 틀렸는지"를 reason에 담는다.
        /// 판정 규칙을 바꾸고 싶으면 (예: 순서 무시, 부분 점수) 이 함수만 고치면 된다.
        /// </summary>
        public bool Check(IReadOnlyList<Ingredient> stack, out string reason)
        {
            if (stack == null || stack.Count == 0)
            {
                reason = "접시가 비어 있음";
                return false;
            }

            var count = Mathf.Min(stack.Count, m_Layers.Count);
            for (var i = 0; i < count; i++)
            {
                var need = m_Layers[i];
                var got = stack[i];
                if (got.Data != need)
                {
                    reason = $"{i + 1}층: {Name(need)} 필요, {got.DisplayName} 놓임";
                    return false;
                }

                if (got.State != IngredientState.Ready)
                {
                    reason = $"{i + 1}층 {got.DisplayName}: {Ingredient.Describe(got.State)}";
                    return false;
                }
            }

            if (stack.Count < m_Layers.Count)
            {
                reason = $"재료 부족: {m_Layers.Count}층 필요, {stack.Count}층 쌓음 (다음 필요: {Name(m_Layers[stack.Count])})";
                return false;
            }

            if (stack.Count > m_Layers.Count)
            {
                reason = $"재료 초과: {m_Layers.Count}층이면 되는데 {stack.Count}층 쌓음 ({m_Layers.Count + 1}층 {stack[m_Layers.Count].DisplayName}부터 필요 없음)";
                return false;
            }

            reason = null;
            return true;
        }

        static string Name(IngredientData data) => data != null ? data.DisplayName : "(비어 있음)";
    }
}
