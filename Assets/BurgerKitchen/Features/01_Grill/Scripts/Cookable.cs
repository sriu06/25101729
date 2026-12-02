using UnityEngine;

namespace BurgerKitchen.Features
{
    /// <summary>
    /// [2교시 ① 굽기] 구울 수 있는 재료. 그릴 위에 있는 시간만큼 익는다.
    /// 날것(Raw) → 익음(Ready) → 탐(Burnt). 색도 함께 바뀐다.
    /// </summary>
    [RequireComponent(typeof(Ingredient))]
    public class Cookable : MonoBehaviour
    {
        [SerializeField, Min(0.1f), Tooltip("익을 때까지 걸리는 시간(초)")]
        float m_CookTime = 5f;

        [SerializeField, Min(0.1f), Tooltip("이 시간(초)이 지나면 탄다 (CookTime보다 커야 함)")]
        float m_BurnTime = 12f;

        [SerializeField] Color m_RawColor = new Color(0.85f, 0.45f, 0.45f);
        [SerializeField] Color m_CookedColor = new Color(0.45f, 0.25f, 0.12f);
        [SerializeField] Color m_BurntColor = new Color(0.12f, 0.1f, 0.08f);

        [SerializeField, Tooltip("색을 바꿀 렌더러. 비우면 자식에서 찾는다.")]
        Renderer m_Renderer;

        Ingredient m_Ingredient;
        MaterialPropertyBlock m_Block;
        float m_CookedSeconds;

        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");

        public float CookedSeconds => m_CookedSeconds;
        public float CookTime => m_CookTime;
        public float BurnTime => m_BurnTime;
        public Ingredient Ingredient => m_Ingredient;

        void Awake()
        {
            m_Ingredient = GetComponent<Ingredient>();
            if (m_Renderer == null)
                m_Renderer = GetComponentInChildren<Renderer>();
            m_Block = new MaterialPropertyBlock();
            // 새로 나온 패티는 날것에서 시작한다.
            m_Ingredient.SetState(IngredientState.Raw);
            ApplyColor();
        }

        /// <summary>그릴이 매 프레임 호출한다. 상태가 바뀌는 순간 로그를 남긴다.</summary>
        public void AddHeat(float seconds)
        {
            m_CookedSeconds += seconds;
            var before = m_Ingredient.State;

            var next = m_CookedSeconds >= m_BurnTime ? IngredientState.Burnt :
                m_CookedSeconds >= m_CookTime ? IngredientState.Ready : IngredientState.Raw;
            m_Ingredient.SetState(next);
            ApplyColor();

            if (before == next)
                return;
            if (next == IngredientState.Ready)
                KitchenLog.Success(KitchenLog.Grill,
                    $"{m_Ingredient.DisplayName} 익음 ({m_CookedSeconds:F1}초) - {m_BurnTime - m_CookTime:F0}초 안에 꺼내야 함", this);
            else if (next == IngredientState.Burnt)
                KitchenLog.Fail(KitchenLog.Grill,
                    $"{m_Ingredient.DisplayName}이(가) 탐 ({m_CookedSeconds:F1}초 > {m_BurnTime:F0}초) - 버리고 새로 구워야 함", this);
        }

        void ApplyColor()
        {
            if (m_Renderer == null)
                return;

            // 날것 → 익음 → 탐 사이를 부드럽게 섞는다.
            Color color;
            if (m_CookedSeconds < m_CookTime)
                color = Color.Lerp(m_RawColor, m_CookedColor, m_CookedSeconds / m_CookTime);
            else
                color = Color.Lerp(m_CookedColor, m_BurntColor, (m_CookedSeconds - m_CookTime) / (m_BurnTime - m_CookTime));

            m_Renderer.GetPropertyBlock(m_Block);
            m_Block.SetColor(k_BaseColor, color);
            m_Renderer.SetPropertyBlock(m_Block);
        }
    }
}
