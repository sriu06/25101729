using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BurgerKitchen
{
    /// <summary>
    /// <see cref="KitchenLog"/>의 설정 창 겸 월드 스페이스 디버그 패널.
    /// - 카테고리별 로그 끄기(Muted Categories)
    /// - 헤드셋을 쓰면 콘솔을 볼 수 없으므로, 최근 로그 몇 줄을 공간에 띄울 수 있다. (기본: 꺼짐)
    /// 기본 TMP 폰트에는 한글이 없어서 이 패널만 UGUI Text(OS 폰트로 한글 대체 표시)를 쓴다.
    /// </summary>
    public class KitchenLogPanel : MonoBehaviour
    {
        [SerializeField, Tooltip("체크하면 최근 로그를 공간에 띄운다. 퀘스트 3에서 테스트할 때 켠다.")]
        bool m_ShowPanel;

        [SerializeField, Tooltip("켜고 끌 패널 (배경 포함). 비우면 Text 오브젝트.")]
        GameObject m_Panel;

        [SerializeField, Tooltip("로그를 표시할 Text. 비우면 자식에서 찾는다.")]
        Text m_Text;

        [SerializeField, Range(1, 15)]
        int m_MaxLines = 6;

        [SerializeField, Tooltip("로그를 끌 카테고리 이름. 예: Grab, Dispenser")]
        string[] m_MutedCategories = { };

        readonly Queue<string> m_Lines = new Queue<string>();

        void Awake()
        {
            if (m_Text == null)
                m_Text = GetComponentInChildren<Text>(true);
            ApplyMuted();
        }

        void OnEnable() => KitchenLog.Logged += OnLogged;
        void OnDisable() => KitchenLog.Logged -= OnLogged;

        void Start()
        {
            var panel = m_Panel != null ? m_Panel : (m_Text != null ? m_Text.gameObject : null);
            if (panel != null)
                panel.SetActive(m_ShowPanel);
            if (m_Text != null)
                m_Text.text = "Kitchen Log";
        }

        void OnValidate()
        {
            if (Application.isPlaying)
                ApplyMuted();
        }

        void ApplyMuted()
        {
            foreach (var category in m_MutedCategories)
                KitchenLog.SetMuted(category, true);
        }

        void OnLogged(KitchenLog.Result result, string category, string message)
        {
            if (!m_ShowPanel || m_Text == null)
                return;

            var color = result == KitchenLog.Result.Success ? "#7CFC7C" :
                result == KitchenLog.Result.Fail ? "#FF7070" : "#CCCCCC";
            var mark = result == KitchenLog.Result.Success ? "성공" :
                result == KitchenLog.Result.Fail ? "실패" : "정보";
            m_Lines.Enqueue($"<color={color}>[{category}] {mark}</color> {message}");
            while (m_Lines.Count > m_MaxLines)
                m_Lines.Dequeue();
            m_Text.text = string.Join("\n", m_Lines);
        }
    }
}
