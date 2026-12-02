using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace BurgerKitchen
{
    /// <summary>재료의 상태. 2교시 기능(굽기)에서 사용한다.</summary>
    public enum IngredientState
    {
        /// <summary>바로 쓸 수 있음 (기본값)</summary>
        Ready,
        /// <summary>덜 익음 (구워야 함)</summary>
        Raw,
        /// <summary>탐 (못 씀)</summary>
        Burnt,
    }

    /// <summary>
    /// 손으로 집을 수 있는 재료 하나. 재료 프리팹의 루트에 붙는다.
    /// 무엇인지(<see cref="IngredientData"/>)와 상태(<see cref="IngredientState"/>)를 가지고,
    /// 집거나 놓을 때 이벤트를 알린다. 쌓기 판정은 접시(<see cref="BurgerStack"/>)가 한다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(XRGrabInteractable))]
    public class Ingredient : MonoBehaviour
    {
        [SerializeField] IngredientData m_Data;
        [SerializeField] IngredientState m_State = IngredientState.Ready;

        /// <summary>어떤 재료든 손에서 놓이면 호출된다. 접시가 구독해서 "내 위에 놓였나?"를 판정한다.</summary>
        public static event Action<Ingredient> AnyReleased;

        /// <summary>이 재료가 손에 잡혔을 때.</summary>
        public event Action<Ingredient> Grabbed;

        /// <summary>상태가 바뀌었을 때 (예: 날것 → 익음).</summary>
        public event Action<Ingredient> StateChanged;

        Rigidbody m_Body;
        XRGrabInteractable m_Grab;
        RigidbodyInterpolation m_Interpolation = RigidbodyInterpolation.Interpolate;

        public IngredientData Data => m_Data;
        public IngredientState State => m_State;
        public string DisplayName => m_Data != null ? m_Data.DisplayName : name;
        public Rigidbody Body => m_Body != null ? m_Body : (m_Body = GetComponent<Rigidbody>());
        public XRGrabInteractable GrabInteractable => m_Grab != null ? m_Grab : (m_Grab = GetComponent<XRGrabInteractable>());
        public bool IsHeld => GrabInteractable.isSelected;

        /// <summary>쌓여 있는 접시. 쌓여 있지 않으면 null.</summary>
        public BurgerStack Stack { get; private set; }

        /// <summary>마지막으로 이 재료를 잡았던 컨트롤러 (진동 피드백 등에 사용).</summary>
        public IXRSelectInteractor LastInteractor { get; private set; }

        void Awake()
        {
            m_Body = GetComponent<Rigidbody>();
            m_Grab = GetComponent<XRGrabInteractable>();

            // 놓는 순간 접시에 붙여 고정(Kinematic)하므로, 던지기 속도를 넣으면 경고가 난다.
            m_Grab.throwOnDetach = false;
            // 접시에 쌓였던 재료를 다시 집었다 놓을 때, 접시 밑으로 되돌아가지 않게 한다.
            m_Grab.retainTransformParent = false;
        }

        void OnEnable()
        {
            m_Grab.selectEntered.AddListener(OnGrabbed);
            m_Grab.selectExited.AddListener(OnReleased);
        }

        void OnDisable()
        {
            m_Grab.selectEntered.RemoveListener(OnGrabbed);
            m_Grab.selectExited.RemoveListener(OnReleased);
        }

        void OnGrabbed(SelectEnterEventArgs args)
        {
            LastInteractor = args.interactorObject;
            KitchenLog.Success(KitchenLog.Grab, $"{DisplayName} 집음", this);
            Grabbed?.Invoke(this);
        }

        void OnReleased(SelectExitEventArgs args)
        {
            // 쓰레기통에 버려져 파괴되는 등 "취소된" 놓기는 무시한다.
            if (args.isCanceled)
                return;

            // XRGrabInteractable은 놓을 때 "잡기 전" Kinematic 값으로 되돌린다.
            // 접시에서 빼 온 재료는 잡기 전에 Kinematic이었으므로 여기서 다시 물리를 켠다.
            Body.isKinematic = false;

            KitchenLog.Info(KitchenLog.Grab, $"{DisplayName} 내려놓음", this);
            AnyReleased?.Invoke(this);
        }

        /// <summary>상태를 바꾼다. (예: 그릴이 Raw → Ready → Burnt 로 바꾼다)</summary>
        public void SetState(IngredientState state)
        {
            if (m_State == state)
                return;
            m_State = state;
            StateChanged?.Invoke(this);
        }

        /// <summary>접시에 쌓기: 물리를 멈추고 접시의 자식으로 고정한다.</summary>
        public void AttachToStack(BurgerStack stack, Transform parent, Vector3 localPosition)
        {
            Stack = stack;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.isKinematic = true;
            // 보간(Interpolate)이 켜져 있으면 위치를 직접 옮겨도 이전 위치로 그려질 수 있어서, 쌓여 있는 동안은 끈다.
            m_Interpolation = Body.interpolation;
            Body.interpolation = RigidbodyInterpolation.None;
            transform.SetParent(parent, false);
            transform.localPosition = localPosition;
            transform.localRotation = Quaternion.identity;
        }

        /// <summary>접시에서 빼기: 다시 씬 루트로 옮긴다. (물리는 손에서 놓을 때 켜진다)</summary>
        public void DetachFromStack()
        {
            Stack = null;
            transform.SetParent(null, true);
            Body.interpolation = m_Interpolation;
        }

        /// <summary>손으로 집을 수 있는지 켜고 끈다. (쌓인 재료는 맨 위만 집을 수 있다)</summary>
        public void SetGrabbable(bool grabbable) => GrabInteractable.enabled = grabbable;

        /// <summary>로그용 상태 설명.</summary>
        public static string Describe(IngredientState state)
        {
            switch (state)
            {
                case IngredientState.Raw: return "덜 익음";
                case IngredientState.Burnt: return "탐";
                default: return "사용 가능";
            }
        }
    }
}
