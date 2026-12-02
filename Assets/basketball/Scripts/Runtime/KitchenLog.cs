using System;
using System.Collections.Generic;
using UnityEngine;

namespace BurgerKitchen
{
    /// <summary>
    /// 모든 인터랙션의 결과를 같은 형식으로 콘솔에 남기는 로그 도우미.
    /// <code>
    /// KitchenLog.Success(KitchenLog.Slice, "토마토 슬라이스 1장 생성 (남은 횟수 2)", this);
    /// KitchenLog.Fail(KitchenLog.Slice, "속도 부족: 0.62 m/s < 필요 0.80 m/s", this);
    /// </code>
    /// 실패 로그에는 "왜 실패했는지"를 실제 값과 필요한 값을 함께 적는다.
    /// 새 인터랙션을 만들면 성공 로그 1개와 실패 이유 로그를 반드시 넣는다.
    /// </summary>
    public static class KitchenLog
    {
        // 카테고리 이름. 콘솔 검색창에 "[Slice]"처럼 입력하면 해당 기능 로그만 볼 수 있다.
        public const string Grab = "Grab";
        public const string Dispenser = "Dispenser";
        public const string Stack = "Stack";
        public const string Serve = "Serve";
        public const string Bell = "Bell";
        public const string Trash = "Trash";
        public const string Order = "Order";
        public const string Grill = "Grill";
        public const string Slice = "Slice";
        public const string Timer = "Timer";

        public enum Result
        {
            Success,
            Fail,
            Info,
        }

        /// <summary>로그 한 줄. 디버그 패널(<see cref="KitchenLogPanel"/>) 등이 구독해서 화면에 띄울 수 있다.</summary>
        public static event Action<Result, string, string> Logged;

        static readonly HashSet<string> s_Muted = new HashSet<string>();

        /// <summary>카테고리별로 로그를 끄고 켠다. (<see cref="KitchenLogPanel"/> 인스펙터에서 설정)</summary>
        public static void SetMuted(string category, bool muted)
        {
            if (muted)
                s_Muted.Add(category);
            else
                s_Muted.Remove(category);
        }

        public static void Success(string category, string message, UnityEngine.Object context = null) =>
            Write(Result.Success, category, message, context);

        public static void Fail(string category, string message, UnityEngine.Object context = null) =>
            Write(Result.Fail, category, message, context);

        public static void Info(string category, string message, UnityEngine.Object context = null) =>
            Write(Result.Info, category, message, context);

        static void Write(Result result, string category, string message, UnityEngine.Object context)
        {
            if (s_Muted.Contains(category))
                return;

            // 콘솔에서 한눈에 구분되도록 성공은 초록, 실패는 빨강으로 표시한다.
            string head;
            switch (result)
            {
                case Result.Success: head = $"<color=#4CAF50>[{category}] 성공</color>"; break;
                case Result.Fail: head = $"<color=#F44336>[{category}] 실패</color>"; break;
                default: head = $"<color=#90A4AE>[{category}]</color>"; break;
            }

            // 실패도 Warning이 아닌 일반 로그로 남긴다. (경고 아이콘이 쌓여 진짜 경고가 묻히지 않도록)
            Debug.Log($"{head} - {message}", context);
            Logged?.Invoke(result, category, message);
        }
    }
}
