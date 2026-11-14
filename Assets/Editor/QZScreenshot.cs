#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace QuarantineZone.EditorTools
{
    /// <summary>Saves the Game view (1920x1080) to the Screenshots folder next to Assets. Use while in Play mode.</summary>
    public static class QZScreenshot
    {
        [MenuItem("Quarantine Zone/Capture Game View %#k")]
        public static void Capture()
        {
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Screenshots");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "qz_" + DateTime.Now.ToString("HHmmss") + ".png");
            ScreenCapture.CaptureScreenshot(file);
            Debug.Log("[QZ] Screenshot saved: " + file);
        }
    }
}
#endif
