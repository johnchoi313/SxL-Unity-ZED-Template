// SPDX-License-Identifier: MIT
using System;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;

namespace SxL.EditorTools
{
    [InitializeOnLoad]
    internal static class FullScreenF11
    {
        static EditorWindow popup;
        static EditorWindow previous;

        static FullScreenF11()
        {
            if (Application.isBatchMode) return;
#if UNITY_EDITOR_WIN
            EditorApplication.update += CheckKey;
#endif
            AssemblyReloadEvents.beforeAssemblyReload += Close;
            EditorApplication.quitting += Close;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingPlayMode ||
                    state == PlayModeStateChange.ExitingEditMode) Close();
            };
        }

#if UNITY_EDITOR_WIN
        // Game input can consume editor shortcuts in Play mode. Read the editor
        // thread's key state once per update, with one toggle per press.
        static bool held;
        static bool Down(int key) => GetKeyState(key) < 0;
        static void CheckKey()
        {
            bool down = Down(0x7A); // VK_F11
            bool pressed = down && !held;
            held = down;
            if (pressed && GetActiveWindow() != IntPtr.Zero && !Down(16) && !Down(17) && !Down(18))
                Toggle();
        }

        [MenuItem("Tools/FullScreenF11/Toggle Game View (F11)")]
#else
        [MenuItem("Tools/FullScreenF11/Toggle Game View _F11")]
#endif
        internal static void Toggle()
        {
            if (popup) { Close(); return; }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

            previous = EditorWindow.focusedWindow;
            try
            {
                // Unity exposes no public GameView constructor or toolbar switch.
                var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView", true);
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                var toolbar = type.GetProperty("showToolbar", flags);
                if (toolbar?.CanWrite != true) throw new MissingMemberException(type.FullName, "showToolbar");

                popup = (EditorWindow)ScriptableObject.CreateInstance(type);
                popup.titleContent = new GUIContent("FullScreenF11");
                toolbar.SetValue(popup, false);
                var display = type.GetProperty("targetDisplay", flags);
                if (type.IsInstanceOfType(previous) && display?.CanWrite == true)
                    display.SetValue(popup, display.GetValue(previous));

#if UNITY_EDITOR_WIN
                var owner = GetActiveWindow();
                var monitor = MonitorFromWindow(owner, 2); // nearest monitor
                var info = new MonitorInfo { size = Marshal.SizeOf<MonitorInfo>() };
                if (!GetMonitorInfo(monitor, ref info)) throw new InvalidOperationException("No monitor found.");
                var rect = info.bounds;
                float scale = EditorGUIUtility.pixelsPerPoint;
                popup.position = new Rect(rect.left / scale, rect.top / scale,
                    (rect.right - rect.left) / scale, (rect.bottom - rect.top) / scale);
#else
                popup.position = new Rect(0, 0, Screen.currentResolution.width / EditorGUIUtility.pixelsPerPoint,
                    Screen.currentResolution.height / EditorGUIUtility.pixelsPerPoint);
#endif
                popup.ShowPopup();
                popup.Focus();
#if UNITY_EDITOR_WIN
                // ShowPopup can clamp to the desktop work area. Cover the full
                // physical monitor, including the taskbar, without staying topmost.
                var handle = GetActiveWindow();
                if (handle == IntPtr.Zero || handle == owner || EditorWindow.focusedWindow != popup ||
                    !SetWindowPos(handle, IntPtr.Zero, rect.left, rect.top,
                        rect.right - rect.left, rect.bottom - rect.top, 0x0040))
                    throw new InvalidOperationException("Could not position the Game view popup.");
#endif
                popup.Repaint();
            }
            catch (Exception error)
            {
                Close();
                Debug.LogError($"FullScreenF11: {error.Message}");
            }
        }

        static void Close()
        {
            if (!popup) return;
            var window = popup;
            popup = null;
            window.Close();
            if (previous) previous.Focus();
            previous = null;
        }

#if UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential)]
        struct Bounds { public int left, top, right, bottom; }
        [StructLayout(LayoutKind.Sequential)]
        struct MonitorInfo { public int size; public Bounds bounds, workArea; public int flags; }

        [DllImport("user32.dll")] static extern short GetKeyState(int key);
        [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr window, int flags);
        [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after,
            int x, int y, int width, int height, int flags);
#endif
    }
}
