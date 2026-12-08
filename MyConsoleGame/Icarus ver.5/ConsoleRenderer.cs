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
        private readonly char[,] _frontChars;
        private readonly ConsoleColor[,] _frontColors;
        private readonly StringBuilder _lineBuilder;

        public Vector2 ShakeOffset { get; set; } = Vector2.Zero;

        public ConsoleRenderer(int logicalWidth = 70, int logicalHeight = 32)
        {
            LogicalWidth = logicalWidth;
            LogicalHeight = logicalHeight;
            ConsoleWidth = logicalWidth * 2;
            ConsoleHeight = logicalHeight;

            _backChars = new char[ConsoleHeight, ConsoleWidth];
            _backColors = new ConsoleColor[ConsoleHeight, ConsoleWidth];
            _frontChars = new char[ConsoleHeight, ConsoleWidth];
            _frontColors = new ConsoleColor[ConsoleHeight, ConsoleWidth];
            _lineBuilder = new StringBuilder(ConsoleWidth + 32);

            try
            {
                Console.CursorVisible = false;
                if (OperatingSystem.IsWindows())
                {
                    int targetW = Math.Min(ConsoleWidth + 2, Console.LargestWindowWidth);
                    int targetH = Math.Min(ConsoleHeight + 2, Console.LargestWindowHeight);
                    if (Console.WindowWidth < targetW) Console.WindowWidth = targetW;
                    if (Console.WindowHeight < targetH) Console.WindowHeight = targetH;
                    Console.SetBufferSize(Math.Max(Console.BufferWidth, targetW), Math.Max(Console.BufferHeight, targetH));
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
                }
            }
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

            _backChars[ly, cx] = c0;
            _backColors[ly, cx] = color;
            _backChars[ly, cx + 1] = c1;
            _backColors[ly, cx + 1] = color;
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
                    if (cx < 0 || cx >= ConsoleWidth) continue;

                    _backChars[cy, cx] = ch;
                    _backColors[cy, cx] = color;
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

            for (int i = 0; i < text.Length; i++)
            {
                int cx = consoleX + i;
                if (cx < 0 || cx >= ConsoleWidth) continue;
                _backChars[consoleY, cx] = text[i];
                _backColors[consoleY, cx] = color;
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
            ConsoleColor currentColor = Console.ForegroundColor;

            for (int y = 0; y < ConsoleHeight; y++)
            {
                bool rowDirty = false;
                for (int x = 0; x < ConsoleWidth; x++)
                {
                    if (_backChars[y, x] != _frontChars[y, x] || _backColors[y, x] != _frontColors[y, x])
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
                while (xIdx < ConsoleWidth)
                {
                    ConsoleColor runColor = _backColors[y, xIdx];
                    _lineBuilder.Clear();

                    while (xIdx < ConsoleWidth && _backColors[y, xIdx] == runColor)
                    {
                        char ch = _backChars[y, xIdx];
                        _frontChars[y, xIdx] = ch;
                        _frontColors[y, xIdx] = runColor;
                        _lineBuilder.Append(ch);
                        xIdx++;
                    }

                    if (currentColor != runColor)
                    {
                        Console.ForegroundColor = runColor;
                        currentColor = runColor;
                    }

                    Console.Write(_lineBuilder.ToString());
                }
            }

            Console.ResetColor();
        }
    }
}
