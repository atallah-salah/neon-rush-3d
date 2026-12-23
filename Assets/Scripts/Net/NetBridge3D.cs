using System.Runtime.InteropServices;
using UnityEngine;

namespace NeonRush3D
{
    public static class NetBridge3D
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void NR3D_Net_Load(string baseUrl);
        [DllImport("__Internal")] private static extern int NR3D_Net_Ready();
        [DllImport("__Internal")] private static extern int NR3D_Net_Pending();
        [DllImport("__Internal")] private static extern void NR3D_Net_Call(string json);
        [DllImport("__Internal")] private static extern string NR3D_Net_Poll();
        [DllImport("__Internal")] private static extern void NR3D_CopyText(string txt);

        public static bool Supported => true;
        public static void Init() => NR3D_Net_Load(Application.streamingAssetsPath);
        public static int Ready => NR3D_Net_Ready();
        public static int Pending => NR3D_Net_Pending();
        public static void Call(string json) => NR3D_Net_Call(json);
        public static string Poll() => NR3D_Net_Poll();
        public static void CopyText(string txt) => NR3D_CopyText(txt);
#else
        public static bool Supported => false;
        public static void Init() { }
        public static int Ready => -1;
        public static int Pending => 0;
        public static void Call(string json) { }
        public static string Poll() => "{\"t\":0,\"list\":[]}";
        public static void CopyText(string txt) { GUIUtility.systemCopyBuffer = txt; }
#endif
    }
}
