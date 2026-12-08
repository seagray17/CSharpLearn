using System;
using System.Collections.Generic;

namespace IcarusPlatformer
{
    public class Platform
    {
        public float X;
        public float Y;
        public float Width;
        public float Height;
        public ConsoleColor Color;
        public bool IsGate;

        public Platform(float x, float y, float width, float height, ConsoleColor color = ConsoleColor.DarkYellow, bool isGate = false)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Color = color;
            IsGate = isGate;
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

        public Enemy(EnemyType type, Vector2 pos, int waveIndex = 0, float homeMinX = -9999f, float homeMaxX = 9999f)
        {
            Type = type;
            Position = pos;
            WaveIndex = waveIndex;
            HomeMinX = homeMinX;
            HomeMaxX = homeMaxX;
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
        TelegraphSlam,
        GroundSlam,
        TelegraphCharge,
        Charge,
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
