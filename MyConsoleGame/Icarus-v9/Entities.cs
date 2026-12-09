using System;
using System.Collections.Generic;

namespace IcarusPlatformer
{
    public enum PlatformKind
    {
        Solid,
        Crumbling,
        MovingHorizontal,
        MovingVertical,
        Gate
    }

    public class Platform
    {
        public float X;
        public float Y;
        public float BaseX;
        public float BaseY;
        public float Width;
        public float Height;
        public ConsoleColor Color;
        public PlatformKind Kind;

        // 이동 발판용
        public float MoveRangeX;
        public float MoveRangeY;
        public float MoveSpeed;
        public float MovePhase;
        public Vector2 DeltaMove;

        // 붕괴 발판용
        public float CrumbleDelay = 1.15f;
        public float RespawnDelay = 3.2f;
        public float CrumbleTimer;
        public float RespawnTimer;
        public bool IsTriggered;
        public bool IsCollapsed;

        public bool IsGate => Kind == PlatformKind.Gate;

        public Platform(
            float x,
            float y,
            float width,
            float height,
            ConsoleColor color = ConsoleColor.DarkYellow,
            PlatformKind kind = PlatformKind.Solid,
            float moveRangeX = 0f,
            float moveRangeY = 0f,
            float moveSpeed = 2.0f,
            float crumbleDelay = 1.15f,
            float respawnDelay = 3.2f)
        {
            X = BaseX = x;
            Y = BaseY = y;
            Width = width;
            Height = height;
            Color = color;
            Kind = kind;
            MoveRangeX = moveRangeX;
            MoveRangeY = moveRangeY;
            MoveSpeed = moveSpeed;
            CrumbleDelay = crumbleDelay;
            RespawnDelay = respawnDelay;
        }

        public void Reset()
        {
            X = BaseX;
            Y = BaseY;
            MovePhase = 0f;
            DeltaMove = Vector2.Zero;
            CrumbleTimer = 0f;
            RespawnTimer = 0f;
            IsTriggered = false;
            IsCollapsed = false;
        }

        public void Update(float dt)
        {
            float prevX = X;
            float prevY = Y;

            if (Kind == PlatformKind.MovingHorizontal || Kind == PlatformKind.MovingVertical)
            {
                MovePhase += dt * MoveSpeed;
                float s = MathF.Sin(MovePhase);
                X = BaseX + MoveRangeX * s;
                Y = BaseY + MoveRangeY * s;
            }
            else if (Kind == PlatformKind.Crumbling)
            {
                if (IsCollapsed)
                {
                    RespawnTimer -= dt;
                    if (RespawnTimer <= 0f)
                    {
                        IsCollapsed = false;
                        IsTriggered = false;
                        CrumbleTimer = 0f;
                    }
                }
                else if (IsTriggered)
                {
                    CrumbleTimer -= dt;
                    if (CrumbleTimer <= 0f)
                    {
                        IsCollapsed = true;
                        RespawnTimer = RespawnDelay;
                    }
                }
            }

            DeltaMove = new Vector2(X - prevX, Y - prevY);
        }

        public void TriggerCrumble()
        {
            if (Kind == PlatformKind.Crumbling && !IsTriggered && !IsCollapsed)
            {
                IsTriggered = true;
                CrumbleTimer = CrumbleDelay;
            }
        }

        public SATPolygon GetCollider()
        {
            return SATPolygon.CreateBox(new Vector2(X + Width * 0.5f, Y + Height * 0.5f), Width, Height);
        }
    }

    public class Projectile
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Width = 1.6f;
        public float Height = 0.8f;
        public int Damage;
        public bool FromPlayer;
        public float Life = 2.2f;
        public string Glyph;
        public ConsoleColor Color;

        public SATPolygon GetCollider()
        {
            float angle = MathF.Atan2(Velocity.Y, Velocity.X);
            return SATPolygon.CreateBox(Position, Width, Height, angle);
        }
    }

    public class ActiveHitbox
    {
        public SATPolygon Polygon;
        public int Damage;
        public Vector2 Knockback;
        public bool LaunchUp;
        public bool FromPlayer;
        public float Life;
        public HashSet<object> HitTargets = new();

        public ActiveHitbox(SATPolygon polygon, int damage, Vector2 knockback, bool fromPlayer, float life = 0.14f, bool launchUp = false)
        {
            Polygon = polygon;
            Damage = damage;
            Knockback = knockback;
            FromPlayer = fromPlayer;
            Life = life;
            LaunchUp = launchUp;
        }
    }

    public class Player
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Width = 3.2f;
        public float Height = 3.0f;
        public bool FacingRight = true;

        public int MaxHp = 100;
        public int Hp = 100;
        public float MaxEnergy = 100f;
        public float Energy = 100f;

        public bool IsGrounded;
        public bool HasAirJump = true;
        public bool IsGliding;
        public float DashTimer;
        public float DodgeTimer;
        public float InvincibleTimer;
        public float CombatCooldownTimer;

        public int GroundComboStep;
        public int AirComboStep;
        public float ComboResetTimer;
        public float AttackCooldown;

        public SpriteAnimator Animator = SpriteLibrary.CreatePlayerAnimator();

        public SATPolygon GetCollider()
        {
            return SATPolygon.CreateBox(Position, Width, Height);
        }

        public void ResetToCheckpoint(Vector2 spawnPos)
        {
            Position = spawnPos;
            Velocity = Vector2.Zero;
            Hp = MaxHp;
            Energy = MaxEnergy;
            IsGrounded = false;
            HasAirJump = true;
            IsGliding = false;
            DashTimer = 0f;
            DodgeTimer = 0f;
            InvincibleTimer = 0.6f;
            GroundComboStep = 0;
            AirComboStep = 0;
            Animator.Play("Idle", true);
        }
    }

    public enum EnemyType
    {
        Guardian,
        Harpy
    }

    public enum EnemyActionState
    {
        Chase,
        Telegraph,
        Recover
    }

    public class Enemy
    {
        public int WaveIndex;
        public float HomeMinX;
        public float HomeMaxX;
        public float PreferredOffsetY;
        public EnemyType Type;
        public Vector2 Position;
        public Vector2 Velocity;
        public float Width;
        public float Height;
        public int Hp;
        public int MaxHp;
        public bool FacingRight;
        public EnemyActionState ActionState = EnemyActionState.Chase;
        public float StateTimer;
        public float AttackCooldown;
        public float HurtFlashTimer;
        public bool IsDead => Hp <= 0;
        public SpriteAnimator Animator;

        public Enemy(
            EnemyType type,
            Vector2 pos,
            int waveIndex = 0,
            float homeMinX = -9999f,
            float homeMaxX = 9999f,
            float preferredOffsetY = -2.2f)
        {
            Type = type;
            Position = pos;
            WaveIndex = waveIndex;
            HomeMinX = homeMinX;
            HomeMaxX = homeMaxX;
            PreferredOffsetY = preferredOffsetY;

            if (type == EnemyType.Guardian)
            {
                MaxHp = Hp = 60;
                Width = 3.6f;
                Height = 3.0f;
                Animator = SpriteLibrary.CreateGuardianAnimator();
            }
            else
            {
                MaxHp = Hp = 45;
                Width = 4.2f;
                Height = 2.4f;
                Animator = SpriteLibrary.CreateHarpyAnimator();
            }
        }

        public SATPolygon GetCollider()
        {
            return SATPolygon.CreateBox(Position, Width, Height);
        }
    }

    public enum TalosState
    {
        Idle,
        TelegraphSwing,
        ArmSwing,
        FollowupSlam,
        TelegraphSlam,
        GroundSlam,
        TelegraphCharge,
        Charge,
        TurnaroundStrike,
        StunnedWall,
        CoreExposed,
        Dead
    }

    public class TalosBoss
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Width = 5.6f;
        public float Height = 6.0f;

        public int MaxHp = 500;
        public int Hp = 500;
        public bool FacingRight = false;
        public bool IsPhase2 => Hp <= MaxHp / 2;

        public TalosState State = TalosState.Idle;
        public float StateTimer = 1.4f;
        public float HurtFlashTimer;
        public float DeathAnimTimer;
        public int PatternIndex;
        public bool TurnaroundTriggered;

        public SpriteAnimator Animator = SpriteLibrary.CreateTalosAnimator();

        public TalosBoss(Vector2 pos)
        {
            Position = pos;
        }

        public void Reset(Vector2 pos)
        {
            Position = pos;
            Velocity = Vector2.Zero;
            Hp = MaxHp;
            State = TalosState.Idle;
            StateTimer = 1.4f;
            PatternIndex = 0;
            TurnaroundTriggered = false;
            DeathAnimTimer = 0f;
            Animator.Play("Idle", true);
        }

        public SATPolygon GetBodyCollider()
        {
            return SATPolygon.CreateBox(Position, Width, Height);
        }

        public SATPolygon GetCoreCollider()
        {
            float size = State == TalosState.CoreExposed ? 2.8f : 1.4f;
            return SATPolygon.CreateBox(new Vector2(Position.X, Position.Y - 0.3f), size, size);
        }
    }
}
