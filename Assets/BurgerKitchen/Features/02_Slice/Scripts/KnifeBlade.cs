using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace BurgerKitchen.Features
{
    /// <summary>
    /// [2교시 ② 썰기] 칼날. 칼날(트리거)이 <see cref="Sliceable"/>에 닿는 순간
    /// "충분히 빠르게, 칼날이 아래를 향한 채로 내려쳤는가?"를 검사해서 썰지 말지 정한다.
    ///
    /// 잡고 있는 칼은 Rigidbody 속도가 0으로 나올 수 있으므로,
    /// 칼날 위치가 최근 0.1초 동안 얼마나 움직였는지로 속도를 직접 계산한다.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class KnifeBlade : MonoBehaviour
    {
        [SerializeField, Tooltip("칼 전체의 Grab Interactable. 비우면 부모에서 찾는다.")]
        XRGrabInteractable m_Knife;

        [SerializeField, Min(0f), Tooltip("퀘스트 3: 이 속도(m/s) 이상으로 내려쳐야 썰린다.")]
        float m_MinSliceSpeed = 1.5f;

        [SerializeField, Min(0f), Tooltip("XR 시뮬레이터: Q 키로 내리면 1.0 m/s 이므로 그보다 낮게 둔다.")]
        float m_SimulatorMinSliceSpeed = 0.6f;

        [SerializeField, Range(0f, 90f), Tooltip("칼날 방향이 수직 아래에서 이 각도 이내여야 한다. (칼등/옆면으로 치면 안 썰림)")]
        float m_MaxEdgeAngle = 35f;

        [SerializeField, Min(0f), Tooltip("한 번 썬 뒤 다음 판정까지 기다리는 시간(초). 한 번 내려칠 때 여러 번 썰리는 것을 막는다.")]
        float m_Cooldown = 0.3f;

        const float k_VelocityWindow = 0.1f;

        readonly Queue<(Vector3 position, float time)> m_Samples = new Queue<(Vector3, float)>();
        Vector3 m_Velocity;
        float m_NextSliceTime;

        /// <summary>칼날의 현재 속도 (최근 0.1초 평균).</summary>
        public Vector3 Velocity => m_Velocity;

        /// <summary>칼날이 향하는 방향 = 칼날 오브젝트의 아래쪽(-Y).</summary>
        Vector3 EdgeDirection => -transform.up;

        bool UsingSimulator => FindAnyObjectByType<XRInteractionSimulator>() != null;
        float RequiredSpeed => UsingSimulator ? m_SimulatorMinSliceSpeed : m_MinSliceSpeed;

        void Awake()
        {
            if (m_Knife == null)
                m_Knife = GetComponentInParent<XRGrabInteractable>();
        }

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void Update()
        {
            var now = Time.time;
            m_Samples.Enqueue((transform.position, now));
            while (m_Samples.Count > 2 && now - m_Samples.Peek().time > k_VelocityWindow)
                m_Samples.Dequeue();

            var oldest = m_Samples.Peek();
            var dt = now - oldest.time;
            m_Velocity = dt > 0f ? (transform.position - oldest.position) / dt : Vector3.zero;
        }

        void OnTriggerEnter(Collider other)
        {
            var target = other.attachedRigidbody != null
                ? other.attachedRigidbody.GetComponent<Sliceable>()
                : other.GetComponentInParent<Sliceable>();
            if (target != null)
                TrySlice(target, m_Velocity);
        }

        /// <summary>썰기 판정. 조건을 하나라도 못 맞추면 이유를 로그로 남기고 false.</summary>
        public bool TrySlice(Sliceable target, Vector3 velocity)
        {
            var targetName = target.DisplayName;

            if (m_Knife != null && !m_Knife.isSelected)
            {
                KitchenLog.Fail(KitchenLog.Slice, $"{targetName}: 칼을 손에 들고 있지 않음", this);
                return false;
            }

            if (Time.time < m_NextSliceTime)
                return false; // 방금 썬 동작의 연속 접촉이므로 로그 없이 무시

            var downSpeed = -velocity.y;
            var required = RequiredSpeed;
            if (downSpeed < required)
            {
                var mode = UsingSimulator ? "시뮬레이터 기준" : "퀘스트 기준";
                var hint = downSpeed <= 0f ? " - 아래로 내려치지 않음" : " - 더 빠르게 내려치기";
                KitchenLog.Fail(KitchenLog.Slice,
                    $"{targetName}: 속도 부족 {Mathf.Max(downSpeed, 0f):F2} m/s < 필요 {required:F2} m/s ({mode}){hint}", this);
                return false;
            }

            var angle = Vector3.Angle(EdgeDirection, Vector3.down);
            if (angle > m_MaxEdgeAngle)
            {
                KitchenLog.Fail(KitchenLog.Slice,
                    $"{targetName}: 칼날 각도 {angle:F0}° > 허용 {m_MaxEdgeAngle:F0}° - 칼등이나 옆면으로 친 것 같음", this);
                return false;
            }

            m_NextSliceTime = Time.time + m_Cooldown;
            if (!target.Slice())
                return false;

            // 퀘스트 3에서는 썰리는 순간 컨트롤러가 짧게 진동한다. (시뮬레이터에서는 느낄 수 없음)
            if (m_Knife != null && m_Knife.firstInteractorSelecting is XRBaseInputInteractor hand)
                hand.SendHapticImpulse(0.6f, 0.08f);
            return true;
        }
    }
}
