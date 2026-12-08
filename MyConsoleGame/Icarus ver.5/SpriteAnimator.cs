using System;
using System.Collections.Generic;

namespace IcarusPlatformer
{
    public class SpriteAnimation
    {
        public string Name { get; }
        public List<string[]> Frames { get; }
        public float FrameDuration { get; }
        public bool Loop { get; }

        public SpriteAnimation(string name, List<string[]> frames, float frameDuration, bool loop = true)
        {
            Name = name;
            Frames = frames;
            FrameDuration = frameDuration;
            Loop = loop;
        }
    }

    public class SpriteAnimator
    {
        private readonly Dictionary<string, SpriteAnimation> _animations = new();
        private SpriteAnimation? _current;
        private float _timer;
        private int _frameIndex;

        public string CurrentName => _current?.Name ?? string.Empty;
        public bool IsFinished { get; private set; }

        public void AddAnimation(SpriteAnimation anim)
        {
            _animations[anim.Name] = anim;
            if (_current == null)
            {
                _current = anim;
            }
        }

        public void Play(string name, bool restart = false)
        {
            if (!_animations.TryGetValue(name, out var anim)) return;
            if (_current == anim && !restart) return;

            _current = anim;
            _timer = 0f;
            _frameIndex = 0;
            IsFinished = false;
        }

        public void Update(float deltaTime)
        {
            if (_current == null || _current.Frames.Count <= 1) return;

            _timer += deltaTime;
            while (_timer >= _current.FrameDuration)
            {
                _timer -= _current.FrameDuration;
                _frameIndex++;

                if (_frameIndex >= _current.Frames.Count)
                {
                    if (_current.Loop)
                    {
                        _frameIndex = 0;
                    }
                    else
                    {
                        _frameIndex = _current.Frames.Count - 1;
                        IsFinished = true;
                        break;
                    }
                }
            }
        }

        public string[] GetCurrentFrame()
        {
            if (_current == null || _current.Frames.Count == 0)
                return Array.Empty<string>();
            return _current.Frames[_frameIndex];
        }
    }

    public static class SpriteLibrary
    {
        public static SpriteAnimator CreatePlayerAnimator()
        {
            var anim = new SpriteAnimator();

            anim.AddAnimation(new SpriteAnimation("Idle", new List<string[]>
            {
                new[]
                {
                    @"  (o_o) ",
                    @" /|[=]|",
                    @"  /   \ "
                },
                new[]
                {
                    @"  (o_o) ",
                    @" \|[=]|/",
                    @"  /   \ "
                }
            }, 0.35f));

            anim.AddAnimation(new SpriteAnimation("Run", new List<string[]>
            {
                new[]
                {
                    @"  (o_o) ",
                    @" /|[=]|>",
                    @"  /  /  "
                },
                new[]
                {
                    @"  (o_o) ",
                    @" <|[=]|",
                    @"  \  \  "
                }
            }, 0.14f));

            anim.AddAnimation(new SpriteAnimation("Jump", new List<string[]>
            {
                new[]
                {
                    @" \(o_o)/",
                    @"  |[=]| ",
                    @"  /   \ "
                }
            }, 0.2f));

            anim.AddAnimation(new SpriteAnimation("Glide", new List<string[]>
            {
                new[]
                {
                    @"===(o_o)===",
                    @" \|[=]|// ",
                    @"   /   \   "
                },
                new[]
                {
                    @"--=(o_o)=--",
                    @" \|[=]|// ",
                    @"   /   \   "
                }
            }, 0.15f));

            anim.AddAnimation(new SpriteAnimation("Dash", new List<string[]>
            {
                new[]
                {
                    @"===>(o_o)==>",
                    @"====|[=]|==>"
                }
            }, 0.1f));

            anim.AddAnimation(new SpriteAnimation("Attack", new List<string[]>
            {
                new[]
                {
                    @"  (>_<) //",
                    @" /|[=]|==>",
                    @"  /   \   "
                },
                new[]
                {
                    @"  (>_<)\  ",
                    @" /|[=]|==>",
                    @"  /   \   "
                }
            }, 0.1f, false));

            anim.AddAnimation(new SpriteAnimation("Dead", new List<string[]>
            {
                new[]
                {
                    @"          ",
                    @"          ",
                    @"__(x_x)==="
                }
            }, 0.5f, false));

            return anim;
        }

        public static SpriteAnimator CreateGuardianAnimator()
        {
            var anim = new SpriteAnimator();
            anim.AddAnimation(new SpriteAnimation("Idle", new List<string[]>
            {
                new[]
                {
                    @"  [M_M]  ",
                    @" [|###|]/",
                    @"  |   |  "
                },
                new[]
                {
                    @"  [M_M]  ",
                    @" [|###|]|",
                    @"  |   |  "
                }
            }, 0.3f));

            anim.AddAnimation(new SpriteAnimation("Telegraph", new List<string[]>
            {
                new[]
                {
                    @"  [!_!]  ",
                    @" [|###|]^",
                    @"  |   |  "
                }
            }, 0.15f));

            anim.AddAnimation(new SpriteAnimation("Attack", new List<string[]>
            {
                new[]
                {
                    @"  [>_<]   ",
                    @"<==|###|] ",
                    @"  /   \   "
                }
            }, 0.25f, false));

            return anim;
        }

        public static SpriteAnimator CreateHarpyAnimator()
        {
            var anim = new SpriteAnimator();
            anim.AddAnimation(new SpriteAnimation("Fly", new List<string[]>
            {
                new[]
                {
                    @"\\(v_v)//",
                    @"  / | \  "
                },
                new[]
                {
                    @"//(v_v)\",
                    @"  / | \  "
                }
            }, 0.18f));

            anim.AddAnimation(new SpriteAnimation("Dive", new List<string[]>
            {
                new[]
                {
                    @" \(>_<)/ ",
                    @"   \V/   "
                }
            }, 0.15f));

            return anim;
        }

        public static SpriteAnimator CreateTalosAnimator()
        {
            var anim = new SpriteAnimator();
            anim.AddAnimation(new SpriteAnimation("Idle", new List<string[]>
            {
                new[]
                {
                    @"   _[===]_   ",
                    @"  /[O]_[O]\  ",
                    @" ||| [ ] ||| ",
                    @" |||=====||| ",
                    @"  ||     ||  ",
                    @" _||_   _||_ "
                },
                new[]
                {
                    @"   _[===]_   ",
                    @"  /[O]_[O]\  ",
                    @" ||| [=] ||| ",
                    @" |||=====||| ",
                    @"  ||     ||  ",
                    @" _||_   _||_ "
                }
            }, 0.35f));

            anim.AddAnimation(new SpriteAnimation("Exposed", new List<string[]>
            {
                new[]
                {
                    @"   _[===]_   ",
                    @"  /[x]_[x]\  ",
                    @" |||<(*)>||| ",
                    @" |||=====||| ",
                    @"  ||     ||  ",
                    @" _||_   _||_ "
                },
                new[]
                {
                    @"   _[===]_   ",
                    @"  /[x]_[x]\  ",
                    @" |||>((*))<||",
                    @" |||=====||| ",
                    @"  ||     ||  ",
                    @" _||_   _||_ "
                }
            }, 0.14f));

            anim.AddAnimation(new SpriteAnimation("Attack", new List<string[]>
            {
                new[]
                {
                    @"\\ _[===]_ //",
                    @" \/[O]_[O]\/ ",
                    @"  || [ ] ||  ",
                    @"  ||=====||  ",
                    @"  ||     ||  ",
                    @" _||_   _||_ "
                }
            }, 0.25f));

            anim.AddAnimation(new SpriteAnimation("Dead", new List<string[]>
            {
                new[]
                {
                    @"             ",
                    @"   _....._   ",
                    @"  /[x]_[x]\  ",
                    @" ||| ... ||| ",
                    @"============= "
                }
            }, 0.5f, false));

            return anim;
        }
    }
}
