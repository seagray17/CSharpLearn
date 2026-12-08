using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace IcarusPlatformer
{
    public static class InputManager
    {
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private static readonly bool IsWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

        private static readonly Dictionary<ConsoleKey, bool> CurrentKeys = new();
        private static readonly Dictionary<ConsoleKey, bool> PreviousKeys = new();
        private static readonly Dictionary<ConsoleKey, float> FallbackHoldTimers = new();

        private static readonly ConsoleKey[] TrackedKeys = new[]
        {
            ConsoleKey.A, ConsoleKey.D, ConsoleKey.W, ConsoleKey.S,
            ConsoleKey.Spacebar, ConsoleKey.F,
            ConsoleKey.J, ConsoleKey.K, ConsoleKey.L, ConsoleKey.Q, ConsoleKey.E,
            ConsoleKey.Escape, ConsoleKey.Enter, ConsoleKey.R,
            ConsoleKey.UpArrow, ConsoleKey.DownArrow, ConsoleKey.LeftArrow, ConsoleKey.RightArrow
        };

        public static void Update(float deltaTime)
        {
            foreach (var key in TrackedKeys)
            {
                PreviousKeys[key] = CurrentKeys.GetValueOrDefault(key, false);
            }

            if (IsWindows)
            {
                foreach (var key in TrackedKeys)
                {
                    int vk = MapToVirtualKey(key);
                    bool pressed = (GetAsyncKeyState(vk) & 0x8000) != 0;
                    CurrentKeys[key] = pressed;
                }
            }
            else
            {
                foreach (var key in TrackedKeys)
                {
                    float t = FallbackHoldTimers.GetValueOrDefault(key, 0f) - deltaTime;
                    FallbackHoldTimers[key] = MathF.Max(0f, t);
                    CurrentKeys[key] = t > 0f;
                }

                while (Console.KeyAvailable)
                {
                    var info = Console.ReadKey(true);
                    ConsoleKey k = info.Key;
                    FallbackHoldTimers[k] = 0.14f;
                    CurrentKeys[k] = true;
                }
            }
        }

        public static bool IsKeyDown(ConsoleKey key)
        {
            return CurrentKeys.GetValueOrDefault(key, false);
        }

        public static bool IsKeyPressed(ConsoleKey key)
        {
            return CurrentKeys.GetValueOrDefault(key, false) && !PreviousKeys.GetValueOrDefault(key, false);
        }

        private static int MapToVirtualKey(ConsoleKey key)
        {
            return key switch
            {
                ConsoleKey.F => 0x46,
                _ => (int)key
            };
        }
    }
}
