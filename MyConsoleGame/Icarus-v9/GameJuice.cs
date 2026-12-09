using System;
using System.Collections.Generic;

namespace IcarusPlatformer
{
    public class Particle
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Life;
        public float MaxLife;
        public string Glyph;
        public ConsoleColor Color;
    }

    public class FloatingText
    {
        public Vector2 Position;
        public string Text;
        public float Life;
        public ConsoleColor Color;
    }

    public class GameJuiceManager
    {
        private readonly List<Particle> _particles = new();
        private readonly List<FloatingText> _floatingTexts = new();
        private readonly Random _rng = new();

        public float HitstopTimer { get; private set; }
        private float _shakeTimer;
        private float _shakeIntensity;

        public Vector2 CurrentShakeOffset { get; private set; }

        public void TriggerHitstop(float duration)
        {
            HitstopTimer = MathF.Max(HitstopTimer, duration);
        }

        public void TriggerShake(float intensity, float duration)
        {
            _shakeIntensity = MathF.Max(_shakeIntensity, intensity);
            _shakeTimer = MathF.Max(_shakeTimer, duration);
        }

        public void SpawnParticles(Vector2 pos, int count, ConsoleColor color, string[] glyphs, float speed = 12f, float life = 0.4f)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (float)(_rng.NextDouble() * Math.PI * 2.0);
                float spd = speed * (0.4f + (float)_rng.NextDouble() * 0.8f);
                _particles.Add(new Particle
                {
                    Position = pos,
                    Velocity = new Vector2(MathF.Cos(angle) * spd, MathF.Sin(angle) * spd),
                    Life = life * (0.7f + (float)_rng.NextDouble() * 0.5f),
                    MaxLife = life,
                    Glyph = glyphs[_rng.Next(glyphs.Length)],
                    Color = color
                });
            }
        }

        public void SpawnFloatingText(Vector2 pos, string text, ConsoleColor color)
        {
            _floatingTexts.Add(new FloatingText
            {
                Position = pos,
                Text = text,
                Life = 0.85f,
                Color = color
            });
        }

        public bool Update(float rawDeltaTime)
        {
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= rawDeltaTime;
                float ox = ((float)_rng.NextDouble() * 2f - 1f) * _shakeIntensity;
                float oy = ((float)_rng.NextDouble() * 2f - 1f) * _shakeIntensity * 0.6f;
                CurrentShakeOffset = new Vector2(ox, oy);
                if (_shakeTimer <= 0f)
                {
                    _shakeIntensity = 0f;
                    CurrentShakeOffset = Vector2.Zero;
                }
            }

            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.Position += p.Velocity * rawDeltaTime;
                p.Velocity.Y += 18f * rawDeltaTime;
                p.Life -= rawDeltaTime;
                if (p.Life <= 0f) _particles.RemoveAt(i);
            }

            for (int i = _floatingTexts.Count - 1; i >= 0; i--)
            {
                var ft = _floatingTexts[i];
                ft.Position.Y -= 4.5f * rawDeltaTime;
                ft.Life -= rawDeltaTime;
                if (ft.Life <= 0f) _floatingTexts.RemoveAt(i);
            }

            if (HitstopTimer > 0f)
            {
                HitstopTimer -= rawDeltaTime;
                return true;
            }
            return false;
        }

        public void Render(ConsoleRenderer renderer, float cameraX)
        {
            foreach (var p in _particles)
            {
                int lx = (int)MathF.Round(p.Position.X - cameraX);
                int ly = (int)MathF.Round(p.Position.Y);
                renderer.DrawLogicalCell(lx, ly, p.Glyph, p.Color);
            }

            foreach (var ft in _floatingTexts)
            {
                int cx = (int)MathF.Round((ft.Position.X - cameraX) * 2f);
                int cy = (int)MathF.Round(ft.Position.Y);
                renderer.DrawText(cx, cy, ft.Text, ft.Color, true);
            }
        }

        public void Clear()
        {
            _particles.Clear();
            _floatingTexts.Clear();
            HitstopTimer = 0f;
            _shakeTimer = 0f;
            CurrentShakeOffset = Vector2.Zero;
        }
    }
}
