using UnityEngine;

namespace Specimen07
{
    // 웹 빌드에서 게임 화면을 창에 맞춰 16:9로 꽉 채운다 (Assets/Plugins/WebGL/FitCanvas.jslib)
    static class WebFit
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void FitCanvas16x9();
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            FitCanvas16x9();
#endif
        }
    }
}
