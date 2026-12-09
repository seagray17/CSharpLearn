using System;
using System.Text;

namespace IcarusPlatformer
{
    public class ConsoleRenderer
    {
        public readonly int LogicalWidth;
        public readonly int LogicalHeight;
        public readonly int ConsoleWidth;
        public readonly int ConsoleHeight;

        private readonly char[,] _backChars;
        private readonly ConsoleColor[,] _backColors;
        private readonly bool[,] _backWideTrail;

        private readonly char[,] _frontChars;
        private readonly ConsoleColor[,] _frontColors;
        private readonly bool[,] _frontWideTrail;

        private readonly StringBuilder _lineBuilder;
        private int _lastWindowWidth = -1;
        private int _lastWindowHeight = -1;

        public Vector2 ShakeOffset { get; set; } = Vector2.Zero;

        public ConsoleRenderer(int logicalWidth = 58, int logicalHeight = 28)
        {
            LogicalWidth = logicalWidth;
            LogicalHeight = logicalHeight;
            ConsoleWidth = logicalWidth * 2;
            ConsoleHeight = logicalHeight;

            _backChars = new char[ConsoleHeight, ConsoleWidth];
            _backColors = new ConsoleColor[ConsoleHeight, ConsoleWidth];
            _backWideTrail = new bool[ConsoleHeight, ConsoleWidth];

            _frontChars = new char[ConsoleHeight, ConsoleWidth];
            _frontColors = new ConsoleColor[ConsoleHeight, ConsoleWidth];
            _frontWideTrail = new bool[ConsoleHeight, ConsoleWidth];

            _lineBuilder = new StringBuilder(ConsoleWidth + 32);

            try
            {
                Console.CursorVisible = false;
                if (OperatingSystem.IsWindows())
                {
                    int targetW = Math.Min(ConsoleWidth + 2, Console.LargestWindowWidth);
                    int targetH = Math.Min(ConsoleHeight + 2, Console.LargestWindowHeight);
                    if (Console.WindowWidth < targetW || Console.WindowHeight < targetH)
                    {
                        Console.SetBufferSize(Math.Max(Console.BufferWidth, targetW), Math.Max(Console.BufferHeight, targetH));
                        Console.SetWindowSize(Math.Max(Console.WindowWidth, targetW), Math.Max(Console.WindowHeight, targetH));
                    }
                }
            }
            catch
            {
            }

            InvalidateFrontBuffer();
        }

        public void InvalidateFrontBuffer()
        {
            for (int y = 0; y < ConsoleHeight; y++)
            {
                for (int x = 0; x < ConsoleWidth; x++)
                {
                    _frontChars[y, x] = '\0';
                    _frontColors[y, x] = ConsoleColor.Black;
                    _frontWideTrail[y, x] = false;
                }
            }
        }

        public void Clear(char fillChar = ' ', ConsoleColor color = ConsoleColor.Gray)
        {
            for (int y = 0; y < ConsoleHeight; y++)
            {
                for (int x = 0; x < ConsoleWidth; x++)
                {
                    _backChars[y, x] = fillChar;
                    _backColors[y, x] = color;
                    _backWideTrail[y, x] = false;
                }
            }
        }

        private void SetHalfWidthCell(int cx, int cy, char ch, ConsoleColor color)
        {
            if (cx < 0 || cx >= ConsoleWidth || cy < 0 || cy >= ConsoleHeight) return;

            // If overwriting the trailing cell of a wide char, clear its leading half
            if (_backWideTrail[cy, cx] && cx > 0)
            {
                _backChars[cy, cx - 1] = ' ';
                _backWideTrail[cy, cx] = false;
            }
            // If overwriting the leading cell of a wide char, clear its trailing marker
            if (cx + 1 < ConsoleWidth && _backWideTrail[cy, cx + 1])
            {
                _backChars[cy, cx + 1] = ' ';
                _backWideTrail[cy, cx + 1] = false;
            }

            _backChars[cy, cx] = ch;
            _backColors[cy, cx] = color;
            _backWideTrail[cy, cx] = false;
        }

        private void SetWideCell(int cx, int cy, char ch, ConsoleColor color)
        {
            if (cx < 0 || cx + 1 >= ConsoleWidth || cy < 0 || cy >= ConsoleHeight) return;

            if (_backWideTrail[cy, cx] && cx > 0)
            {
                _backChars[cy, cx - 1] = ' ';
                _backWideTrail[cy, cx] = false;
            }
            if (cx + 2 < ConsoleWidth && _backWideTrail[cy, cx + 2])
            {
                _backChars[cy, cx + 2] = ' ';
                _backWideTrail[cy, cx + 2] = false;
            }

            _backChars[cy, cx] = ch;
            _backColors[cy, cx] = color;
            _backWideTrail[cy, cx] = false;

            _backChars[cy, cx + 1] = '\0';
            _backColors[cy, cx + 1] = color;
            _backWideTrail[cy, cx + 1] = true;
        }

        public static bool IsWideChar(char c)
        {
            // Hangul Jamo, Compatibility Jamo, Syllables, CJK, Fullwidth forms
            return (c >= 0x1100 && c <= 0x11FF) ||
                   (c >= 0x2E80 && c <= 0x9FFF) ||
                   (c >= 0xAC00 && c <= 0xD7AF) ||
                   (c >= 0xF900 && c <= 0xFAFF) ||
                   (c >= 0xFE10 && c <= 0xFE6F) ||
                   (c >= 0xFF01 && c <= 0xFF60) ||
                   (c >= 0xFFE0 && c <= 0xFFE6);
        }

        public static int MeasureDisplayWidth(string text)
        {
            int w = 0;
            foreach (char c in text)
            {
                w += IsWideChar(c) ? 2 : 1;
            }
            return w;
        }

        public void DrawLogicalCell(int lx, int ly, string twoCharGlyph, ConsoleColor color, bool applyShake = true)
        {
            if (applyShake)
            {
                lx += (int)MathF.Round(ShakeOffset.X);
                ly += (int)MathF.Round(ShakeOffset.Y);
            }

            if (lx < 0 || lx >= LogicalWidth || ly < 0 || ly >= LogicalHeight) return;

            int cx = lx * 2;
            char c0 = twoCharGlyph.Length > 0 ? twoCharGlyph[0] : ' ';
            char c1 = twoCharGlyph.Length > 1 ? twoCharGlyph[1] : ' ';

            SetHalfWidthCell(cx, ly, c0, color);
            SetHalfWidthCell(cx + 1, ly, c1, color);
        }

        public void DrawSprite(float logicalX, float logicalY, string[] spriteLines, ConsoleColor color, bool flipX = false, bool applyShake = true)
        {
            int startCx = (int)MathF.Round(logicalX * 2f);
            int startCy = (int)MathF.Round(logicalY);

            if (applyShake)
            {
                startCx += (int)MathF.Round(ShakeOffset.X * 2f);
                startCy += (int)MathF.Round(ShakeOffset.Y);
            }

            for (int row = 0; row < spriteLines.Length; row++)
            {
                int cy = startCy + row;
                if (cy < 0 || cy >= ConsoleHeight) continue;

                string line = spriteLines[row];
                int len = line.Length;

                for (int col = 0; col < len; col++)
                {
                    int srcIdx = flipX ? (len - 1 - col) : col;
                    char ch = line[srcIdx];
                    if (ch == ' ') continue;

                    if (flipX)
                    {
                        ch = MirrorChar(ch);
                    }

                    int cx = startCx + col;
                    SetHalfWidthCell(cx, cy, ch, color);
                }
            }
        }

        public void DrawText(int consoleX, int consoleY, string text, ConsoleColor color, bool applyShake = false)
        {
            if (applyShake)
            {
                consoleX += (int)MathF.Round(ShakeOffset.X * 2f);
                consoleY += (int)MathF.Round(ShakeOffset.Y);
            }

            if (consoleY < 0 || consoleY >= ConsoleHeight) return;

            int cx = consoleX;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                // Normalize ambiguous-width symbols to 1-column ASCII equivalents so terminal width is exact
                if (ch == '—' || ch == '─') ch = '-';
                else if (ch == '▶') ch = '>';

                if (IsWideChar(ch))
                {
                    if (cx + 1 >= ConsoleWidth) break;
                    SetWideCell(cx, consoleY, ch, color);
                    cx += 2;
                }
                else
                {
                    if (cx >= ConsoleWidth) break;
                    SetHalfWidthCell(cx, consoleY, ch, color);
                    cx += 1;
                }
            }
        }

        private static char MirrorChar(char c)
        {
            return c switch
            {
                '/' => '\\',
                '\\' => '/',
                '<' => '>',
                '>' => '<',
                '(' => ')',
                ')' => '(',
                '[' => ']',
                ']' => '[',
                '{' => '}',
                '}' => '{',
                _ => c
            };
        }

        public void SwapBuffers()
        {
            int maxCols = ConsoleWidth;
            int maxRows = ConsoleHeight;
            try
            {
                int winW = Console.WindowWidth;
                int winH = Console.WindowHeight;
                if (winW != _lastWindowWidth || winH != _lastWindowHeight)
                {
                    _lastWindowWidth = winW;
                    _lastWindowHeight = winH;
                    Console.Clear();
                    InvalidateFrontBuffer();
                }

                if (winW > 1) maxCols = Math.Min(ConsoleWidth, winW - 1);
                // Keep 1 row margin at bottom if window height equals ConsoleHeight so terminal never auto-scrolls
                if (winH > 1) maxRows = Math.Min(ConsoleHeight, winH - 1);
            }
            catch
            {
            }

            ConsoleColor currentColor = Console.ForegroundColor;

            for (int y = 0; y < maxRows; y++)
            {
                bool rowDirty = false;
                for (int x = 0; x < maxCols; x++)
                {
                    if (_backChars[y, x] != _frontChars[y, x] ||
                        _backColors[y, x] != _frontColors[y, x] ||
                        _backWideTrail[y, x] != _frontWideTrail[y, x])
                    {
                        rowDirty = true;
                        break;
                    }
                }

                if (!rowDirty) continue;

                try
                {
                    Console.SetCursorPosition(0, y);
                }
                catch
                {
                    return;
                }

                int xIdx = 0;
                while (xIdx < maxCols)
                {
                    // Prevent a 2-column wide character from spilling past maxCols at the right edge
                    if (xIdx + 1 < maxCols && _backWideTrail[y, xIdx + 1] && xIdx + 2 > maxCols)
                    {
                        _frontChars[y, xIdx] = ' ';
                        _frontColors[y, xIdx] = _backColors[y, xIdx];
                        _frontWideTrail[y, xIdx] = false;
                        Console.Write(' ');
                        break;
                    }
                    if (xIdx == maxCols - 1 && xIdx + 1 < ConsoleWidth && _backWideTrail[y, xIdx + 1])
                    {
                        _frontChars[y, xIdx] = ' ';
                        _frontColors[y, xIdx] = _backColors[y, xIdx];
                        _frontWideTrail[y, xIdx] = false;
                        Console.Write(' ');
                        break;
                    }

                    ConsoleColor runColor = _backColors[y, xIdx];
                    _lineBuilder.Clear();

                    while (xIdx < maxCols && _backColors[y, xIdx] == runColor)
                    {
                        if (_backWideTrail[y, xIdx])
                        {
                            _frontChars[y, xIdx] = _backChars[y, xIdx];
                            _frontColors[y, xIdx] = runColor;
                            _frontWideTrail[y, xIdx] = true;
                            xIdx++;
                            continue;
                        }

                        // Check if this is a wide char whose 2nd column would exceed maxCols
                        if (xIdx + 1 < ConsoleWidth && _backWideTrail[y, xIdx + 1] && xIdx + 2 > maxCols)
                        {
                            _frontChars[y, xIdx] = ' ';
                            _frontColors[y, xIdx] = runColor;
                            _frontWideTrail[y, xIdx] = false;
                            _lineBuilder.Append(' ');
                            xIdx++;
                            break;
                        }

                        char ch = _backChars[y, xIdx];
                        _frontChars[y, xIdx] = ch;
                        _frontColors[y, xIdx] = runColor;
                        _frontWideTrail[y, xIdx] = false;
                        _lineBuilder.Append(ch);
                        xIdx++;
                    }

                    if (_lineBuilder.Length > 0)
                    {
                        if (currentColor != runColor)
                        {
                            Console.ForegroundColor = runColor;
                            currentColor = runColor;
                        }

                        Console.Write(_lineBuilder.ToString());
                    }
                }
            }

            Console.ResetColor();
        }
    }
}
