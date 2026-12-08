using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace IcarusPlatformer
{
    public enum GameState
    {
        Title,
        Playing,
        Paused,
        StageClear,
        GameOver
    }

    public class GameEngine
    {
        private readonly ConsoleRenderer _renderer;
        private readonly GameJuiceManager _juice = new();

        private GameState _state = GameState.Title;
        private int _menuIndex = 0;

        private Player _player = new();
        private readonly List<Platform> _platforms = new();
        private readonly List<Platform> _waveGates = new();
        private readonly List<Enemy> _enemies = new();
        private readonly List<Projectile> _projectiles = new();
        private readonly List<ActiveHitbox> _hitboxes = new();
        private TalosBoss _boss = new(new Vector2(392f, 22f));

        private readonly Vector2 _startSpawn = new(8f, 22f);
        private readonly Vector2 _midPlatformCheckpoint = new(134f, 16f);
        private readonly Vector2 _bossCheckpoint = new(338f, 22f);

        private Vector2 _activeCheckpointPos;
        private bool _hasCheckpoint = false;
        private string _checkpointLabel = "NONE";
        private bool _midCheckpointSaved = false;
        private bool _bossCheckpointSaved = false;
        private bool _bossEncounterStarted = false;

        private int _currentWave = 0;

        private float _cameraX = 0f;
        private float _playTime = 0f;
        private int _comboDisplayCount = 0;
        private float _comboDisplayTimer = 0f;

        private const float Gravity = 46f;
        private const float MoveSpeed = 20f;
        private const float JumpForce = -22.5f;
        private const float WingJumpForce = -20.5f;
        private const float GlideMaxFallSpeed = 6.5f;
        private const float AscendSpeed = -15f;
        private const float DashSpeed = 44f;

        // 비전투 상태에서 바닥에 붙어 있을 때 EN 게이지 회복 속도 (초당)
        private const float OutOfCombatGroundedEnergyRegen = 22f;

        // HP 바(콘솔 Y=1) 아래 천장 한계선 (스프라이트 상단 기준 Y=4)
        private const float CeilingMinY = 4.0f;

        public GameEngine()
        {
            _renderer = new ConsoleRenderer(70, 32);
            _activeCheckpointPos = _startSpawn;
            BuildExpandedStage();
        }

        private void BuildExpandedStage()
        {
            _platforms.Clear();
            _waveGates.Clear();

            // ==================== 1구간: 시작 및 기본 이동 (X: 0 ~ 82) ====================
            _platforms.Add(new Platform(0, 26, 36, 6, ConsoleColor.DarkYellow));
            _platforms.Add(new Platform(16, 22, 8, 1, ConsoleColor.Yellow));
            _platforms.Add(new Platform(40, 26, 24, 6, ConsoleColor.DarkYellow));
            _platforms.Add(new Platform(46, 21, 9, 1, ConsoleColor.Yellow));
            _platforms.Add(new Platform(66, 26, 16, 6, ConsoleColor.DarkYellow));
            _platforms.Add(new Platform(70, 20, 8, 1, ConsoleColor.Yellow));

            // ==================== 2구간: 플랫폼 및 날개 능력 활용 (X: 82 ~ 196) ====================
            _platforms.Add(new Platform(88, 22, 9, 1, ConsoleColor.Cyan));
            _platforms.Add(new Platform(103, 17, 9, 1, ConsoleColor.Cyan));
            _platforms.Add(new Platform(128, 20, 14, 1, ConsoleColor.Green));
            _platforms.Add(new Platform(152, 16, 10, 1, ConsoleColor.Cyan));
            _platforms.Add(new Platform(172, 21, 10, 1, ConsoleColor.Cyan));
            _platforms.Add(new Platform(186, 26, 10, 6, ConsoleColor.DarkYellow));

            // ==================== 3구간: 일반 적 전투 (X: 196 ~ 332) ====================
            _platforms.Add(new Platform(196, 26, 40, 6, ConsoleColor.DarkYellow));
            _platforms.Add(new Platform(206, 20, 9, 1, ConsoleColor.Yellow));
            _platforms.Add(new Platform(220, 20, 9, 1, ConsoleColor.Yellow));

            _platforms.Add(new Platform(236, 26, 46, 6, ConsoleColor.DarkYellow));
            _platforms.Add(new Platform(248, 19, 10, 1, ConsoleColor.Yellow));
            _platforms.Add(new Platform(265, 17, 10, 1, ConsoleColor.Yellow));

            _platforms.Add(new Platform(282, 26, 50, 6, ConsoleColor.DarkYellow));
            _platforms.Add(new Platform(294, 18, 10, 1, ConsoleColor.Yellow));
            _platforms.Add(new Platform(312, 16, 10, 1, ConsoleColor.Yellow));

            _waveGates.Add(new Platform(235, 12, 2, 14, ConsoleColor.Red, true));
            _waveGates.Add(new Platform(281, 12, 2, 14, ConsoleColor.Red, true));
            _waveGates.Add(new Platform(331, 12, 2, 14, ConsoleColor.Red, true));

            // ==================== 체크포인트 2 & 4구간: 보스전 아레나 (X: 332 ~ 424) ====================
            _platforms.Add(new Platform(332, 26, 14, 6, ConsoleColor.Green));
            _platforms.Add(new Platform(346, 26, 78, 6, ConsoleColor.DarkRed));
            _platforms.Add(new Platform(358, 19, 10, 1, ConsoleColor.DarkGray));
            _platforms.Add(new Platform(398, 19, 10, 1, ConsoleColor.DarkGray));

            _platforms.Add(new Platform(-2, 0, 2, 32, ConsoleColor.DarkGray));
            _platforms.Add(new Platform(424, 0, 2, 32, ConsoleColor.DarkGray));
        }

        private void SpawnStageEnemies()
        {
            _enemies.Clear();

            _enemies.Add(new Enemy(EnemyType.Guardian, new Vector2(54f, 23f), waveIndex: 0, homeMinX: 43f, homeMaxX: 61f));

            SpawnWaveEnemies(1);
            SpawnWaveEnemies(2);
            SpawnWaveEnemies(3);
        }

        private void SpawnWaveEnemies(int wave)
        {
            _enemies.RemoveAll(e => e.WaveIndex == wave);

            if (wave == 1)
            {
                _enemies.Add(new Enemy(EnemyType.Guardian, new Vector2(212f, 23f), 1, homeMinX: 199f, homeMaxX: 232f));
                _enemies.Add(new Enemy(EnemyType.Guardian, new Vector2(226f, 23f), 1, homeMinX: 199f, homeMaxX: 232f));
            }
            else if (wave == 2)
            {
                _enemies.Add(new Enemy(EnemyType.Guardian, new Vector2(256f, 23f), 2, homeMinX: 239f, homeMaxX: 278f));
                _enemies.Add(new Enemy(EnemyType.Harpy, new Vector2(266f, 15f), 2, homeMinX: 242f, homeMaxX: 276f));
            }
            else if (wave == 3)
            {
                _enemies.Add(new Enemy(EnemyType.Harpy, new Vector2(298f, 15f), 3, homeMinX: 286f, homeMaxX: 326f));
                _enemies.Add(new Enemy(EnemyType.Harpy, new Vector2(316f, 14f), 3, homeMinX: 286f, homeMaxX: 326f));
            }
        }

        private void StartNewGame(bool fromCheckpoint)
        {
            _projectiles.Clear();
            _hitboxes.Clear();
            _juice.Clear();
            _comboDisplayCount = 0;

            if (!fromCheckpoint || !_hasCheckpoint)
            {
                _hasCheckpoint = false;
                _checkpointLabel = "NONE";
                _midCheckpointSaved = false;
                _bossCheckpointSaved = false;
                _bossEncounterStarted = false;
                _currentWave = 0;
                _activeCheckpointPos = _startSpawn;
                _playTime = 0f;
                _player.ResetToCheckpoint(_startSpawn);
                SpawnStageEnemies();
                _boss.Reset(new Vector2(404f, 22f));
            }
            else
            {
                _bossEncounterStarted = false;
                _player.ResetToCheckpoint(_activeCheckpointPos);
                _boss.Reset(new Vector2(404f, 22f));

                if (_currentWave >= 1 && _currentWave <= 3)
                {
                    SpawnWaveEnemies(_currentWave);
                }

                _juice.SpawnFloatingText(_player.Position + new Vector2(-4f, -3f), $"RESPAWNED ({_checkpointLabel})", ConsoleColor.Green);
            }

            _state = GameState.Playing;
        }

        public void Run()
        {
            var stopwatch = Stopwatch.StartNew();
            double lastTime = stopwatch.Elapsed.TotalSeconds;
            const double targetFrameTime = 1.0 / 60.0;

            while (true)
            {
                double now = stopwatch.Elapsed.TotalSeconds;
                float rawDt = (float)(now - lastTime);
                lastTime = now;

                float dt = MathF.Min(rawDt, 0.05f);

                InputManager.Update(dt);

                if (_state == GameState.Title)
                {
                    UpdateTitle();
                    RenderTitle();
                }
                else if (_state == GameState.Playing)
                {
                    if (InputManager.IsKeyPressed(ConsoleKey.Escape))
                    {
                        _menuIndex = 0;
                        _state = GameState.Paused;
                    }
                    else
                    {
                        UpdatePlaying(dt);
                        RenderPlaying();
                    }
                }
                else if (_state == GameState.Paused)
                {
                    if (UpdateMenu(3, out int selected))
                    {
                        if (selected == 0) _state = GameState.Playing;
                        else if (selected == 1) StartNewGame(false);
                        else if (selected == 2) return;
                    }
                    RenderPlaying();
                    RenderOverlayMenu("PAUSED", new[] { "계속하기 (Resume)", "스테이지 재시작 (Restart)", "종료 (Exit)" }, false);
                }
                else if (_state == GameState.StageClear)
                {
                    if (UpdateMenu(2, out int selected))
                    {
                        if (selected == 0) StartNewGame(false);
                        else return;
                    }
                    RenderPlaying();
                    RenderOverlayMenu("STAGE CLEAR!", new[] { "재시작 (Restart)", "종료 (Exit)" }, true);
                }
                else if (_state == GameState.GameOver)
                {
                    if (UpdateMenu(2, out int selected))
                    {
                        if (selected == 0) StartNewGame(_hasCheckpoint);
                        else return;
                    }
                    RenderPlaying();
                    RenderOverlayMenu("GAME OVER", new[] { "재시작 (Restart)", "종료 (Exit)" }, false);
                }

                _renderer.ShakeOffset = _juice.CurrentShakeOffset;
                _renderer.SwapBuffers();

                double elapsed = stopwatch.Elapsed.TotalSeconds - now;
                if (elapsed < targetFrameTime)
                {
                    int sleepMs = (int)((targetFrameTime - elapsed) * 1000.0);
                    if (sleepMs > 0) Thread.Sleep(sleepMs);
                }
            }
        }

        private void UpdateTitle()
        {
            if (UpdateMenu(2, out int selected))
            {
                if (selected == 0)
                {
                    StartNewGame(false);
                }
                else
                {
                    Environment.Exit(0);
                }
            }
        }

        private bool UpdateMenu(int optionCount, out int confirmedIndex)
        {
            confirmedIndex = -1;
            if (InputManager.IsKeyPressed(ConsoleKey.W) || InputManager.IsKeyPressed(ConsoleKey.UpArrow))
            {
                _menuIndex = (_menuIndex - 1 + optionCount) % optionCount;
            }
            if (InputManager.IsKeyPressed(ConsoleKey.S) || InputManager.IsKeyPressed(ConsoleKey.DownArrow))
            {
                _menuIndex = (_menuIndex + 1) % optionCount;
            }
            if (InputManager.IsKeyPressed(ConsoleKey.Enter) || InputManager.IsKeyPressed(ConsoleKey.Spacebar) || InputManager.IsKeyPressed(ConsoleKey.J))
            {
                confirmedIndex = _menuIndex;
                return true;
            }
            return false;
        }

        private void UpdatePlaying(float dt)
        {
            if (_juice.Update(dt)) return;

            _playTime += dt;
            if (_comboDisplayTimer > 0f)
            {
                _comboDisplayTimer -= dt;
                if (_comboDisplayTimer <= 0f) _comboDisplayCount = 0;
            }

            UpdateWaveProgression();
            UpdatePlayer(dt);
            UpdateEnemies(dt);
            UpdateBoss(dt);
            UpdateCombat(dt);

            if (!_midCheckpointSaved && _player.Position.X >= 132f)
            {
                _midCheckpointSaved = true;
                _hasCheckpoint = true;
                _activeCheckpointPos = _midPlatformCheckpoint;
                _checkpointLabel = "CP-A (2구간)";
                _player.Hp = _player.MaxHp;
                _player.Energy = _player.MaxEnergy;
                _juice.SpawnParticles(_player.Position, 12, ConsoleColor.Green, new[] { "**", "++" }, 12f, 0.5f);
                _juice.SpawnFloatingText(_player.Position + new Vector2(-4f, -3f), "CHECKPOINT SAVED!", ConsoleColor.Green);
            }

            if (!_bossCheckpointSaved && _player.Position.X >= 336f)
            {
                _bossCheckpointSaved = true;
                _hasCheckpoint = true;
                _activeCheckpointPos = _bossCheckpoint;
                _checkpointLabel = "CP-B (보스 직전)";
                _player.Hp = _player.MaxHp;
                _player.Energy = _player.MaxEnergy;
                _juice.SpawnParticles(_player.Position, 16, ConsoleColor.Green, new[] { "**", "++" }, 14f, 0.6f);
                _juice.SpawnFloatingText(_player.Position + new Vector2(-4f, -4f), "BOSS CHECKPOINT SAVED!", ConsoleColor.Green);
            }

            if (!_bossEncounterStarted && _player.Position.X >= 348f)
            {
                _bossEncounterStarted = true;
                _juice.TriggerShake(0.6f, 0.35f);
                _juice.SpawnFloatingText(new Vector2(382f, 12f), "WARNING: TALOS AWAKENS!", ConsoleColor.Red);
            }

            if (_player.Position.Y > 33f)
            {
                if (_hasCheckpoint && !_bossEncounterStarted)
                {
                    _player.ResetToCheckpoint(_activeCheckpointPos);
                    _juice.SpawnFloatingText(_player.Position + new Vector2(-4f, -3f), "WING RESCUE! (-15 HP)", ConsoleColor.Yellow);
                    _player.Hp = Math.Max(1, _player.Hp - 15);
                }
                else
                {
                    _player.Hp = 0;
                }
            }

            if (_player.Hp <= 0)
            {
                _player.Animator.Play("Dead");
                _juice.TriggerShake(0.8f, 0.4f);
                _menuIndex = 0;
                _state = GameState.GameOver;
                return;
            }

            float targetCamX = _bossEncounterStarted
                ? 344f
                : Math.Clamp(_player.Position.X - 24f, 0f, 354f);
            _cameraX += (targetCamX - _cameraX) * MathF.Min(1f, dt * 8f);
        }

        private void UpdateWaveProgression()
        {
            if (_currentWave == 0 && _player.Position.X >= 198f)
            {
                _currentWave = 1;
                _juice.SpawnFloatingText(new Vector2(210f, 12f), "WAVE 1: GUARDIANS x2", ConsoleColor.Red);
            }
            else if (_currentWave == 1 && CountAliveInWave(1) == 0)
            {
                _currentWave = 2;
                _juice.SpawnFloatingText(new Vector2(245f, 12f), "WAVE 2: GUARDIAN + HARPY", ConsoleColor.Red);
            }
            else if (_currentWave == 2 && CountAliveInWave(2) == 0)
            {
                _currentWave = 3;
                _juice.SpawnFloatingText(new Vector2(290f, 12f), "WAVE 3: HARPIES x2", ConsoleColor.Red);
            }
            else if (_currentWave == 3 && CountAliveInWave(3) == 0)
            {
                _currentWave = 4;
                _juice.SpawnFloatingText(new Vector2(315f, 13f), "ALL WAVES CLEARED! GATE OPEN", ConsoleColor.Green);
            }
        }

        private int CountAliveInWave(int wave)
        {
            int count = 0;
            foreach (var e in _enemies)
            {
                if (!e.IsDead && e.WaveIndex == wave) count++;
            }
            return count;
        }

        private IEnumerable<Platform> GetActiveSolidPlatforms()
        {
            foreach (var p in _platforms) yield return p;

            if (_currentWave == 1 && CountAliveInWave(1) > 0) yield return _waveGates[0];
            if (_currentWave == 2 && CountAliveInWave(2) > 0) yield return _waveGates[1];
            if (_currentWave == 3 && CountAliveInWave(3) > 0) yield return _waveGates[2];
        }

        private bool HasFloorAhead(float x, float footY)
        {
            var probe = SATPolygon.CreateBox(new Vector2(x, footY + 0.8f), 1.4f, 1.2f);
            foreach (var plat in GetActiveSolidPlatforms())
            {
                if (plat.IsGate) continue;
                if (SATPolygon.CheckCollision(probe, plat.GetCollider(), out _))
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsInCombatState()
        {
            if (_player.CombatCooldownTimer > 0f) return true;
            if (_bossEncounterStarted && _boss.State != TalosState.Dead) return true;

            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead) continue;
                if (MathF.Abs(enemy.Position.X - _player.Position.X) <= 32f)
                {
                    return true;
                }
            }

            return false;
        }

        private void UpdatePlayer(float dt)
        {
            if (_player.InvincibleTimer > 0f) _player.InvincibleTimer -= dt;
            if (_player.DodgeTimer > 0f) _player.DodgeTimer -= dt;
            if (_player.DashTimer > 0f) _player.DashTimer -= dt;
            if (_player.AttackCooldown > 0f) _player.AttackCooldown -= dt;
            if (_player.CombatCooldownTimer > 0f) _player.CombatCooldownTimer -= dt;

            if (_player.ComboResetTimer > 0f)
            {
                _player.ComboResetTimer -= dt;
                if (_player.ComboResetTimer <= 0f)
                {
                    _player.GroundComboStep = 0;
                    _player.AirComboStep = 0;
                }
            }

            float moveDir = 0f;
            if (InputManager.IsKeyDown(ConsoleKey.A) || InputManager.IsKeyDown(ConsoleKey.LeftArrow)) moveDir -= 1f;
            if (InputManager.IsKeyDown(ConsoleKey.D) || InputManager.IsKeyDown(ConsoleKey.RightArrow)) moveDir += 1f;

            if (moveDir != 0f && _player.DashTimer <= 0f && _player.DodgeTimer <= 0f)
            {
                _player.FacingRight = moveDir > 0f;
            }

            if (InputManager.IsKeyPressed(ConsoleKey.L) && _player.DodgeTimer <= 0f && _player.DashTimer <= 0f)
            {
                _player.DodgeTimer = 0.22f;
                _player.InvincibleTimer = MathF.Max(_player.InvincibleTimer, 0.2f);
                float dir = moveDir != 0f ? moveDir : (_player.FacingRight ? 1f : -1f);
                _player.Velocity.X = dir * 34f;
                _juice.SpawnParticles(_player.Position, 6, ConsoleColor.White, new[] { "::", ".." }, 8f, 0.25f);
            }

            if (InputManager.IsKeyPressed(ConsoleKey.F) && !_player.IsGrounded && _player.DashTimer <= 0f && _player.Energy >= 15f)
            {
                _player.Energy -= 15f;
                _player.DashTimer = 0.18f;
                float dir = moveDir != 0f ? moveDir : (_player.FacingRight ? 1f : -1f);
                _player.FacingRight = dir > 0f;
                _player.Velocity = new Vector2(dir * DashSpeed, 0f);
                _juice.TriggerShake(0.3f, 0.12f);
                _juice.SpawnParticles(_player.Position, 10, ConsoleColor.Cyan, new[] { "==", ">>" }, 14f, 0.3f);
            }

            if (InputManager.IsKeyPressed(ConsoleKey.Spacebar))
            {
                if (_player.IsGrounded)
                {
                    _player.Velocity.Y = JumpForce;
                    _player.IsGrounded = false;
                    _juice.SpawnParticles(_player.Position + new Vector2(0, 1.5f), 5, ConsoleColor.Gray, new[] { "..", "''" }, 7f, 0.25f);
                }
                else if (_player.HasAirJump)
                {
                    _player.HasAirJump = false;
                    _player.Velocity.Y = WingJumpForce;
                    _juice.SpawnParticles(_player.Position + new Vector2(0, 1f), 10, ConsoleColor.White, new[] { "\\", "//", "**" }, 12f, 0.35f);
                }
            }

            bool isAscending = false;
            if (InputManager.IsKeyDown(ConsoleKey.W) && _player.Energy > 0f && _player.DashTimer <= 0f)
            {
                float cost = 10f * dt;
                if (_player.Energy >= cost)
                {
                    _player.Energy -= cost;
                    _player.Velocity.Y = AscendSpeed;
                    _player.IsGrounded = false;
                    isAscending = true;
                    if (Random.Shared.NextDouble() < 0.35)
                        _juice.SpawnParticles(_player.Position + new Vector2(0, 1.5f), 1, ConsoleColor.Yellow, new[] { "^^", "''" }, 6f, 0.25f);
                }
            }

            _player.IsGliding = !_player.IsGrounded && InputManager.IsKeyDown(ConsoleKey.Spacebar) && _player.Velocity.Y > 0f && !isAscending;

            if (_player.DashTimer <= 0f && _player.DodgeTimer <= 0f)
            {
                _player.Velocity.X = moveDir * MoveSpeed;

                if (!isAscending)
                {
                    _player.Velocity.Y += Gravity * dt;
                    if (_player.IsGliding && _player.Velocity.Y > GlideMaxFallSpeed)
                    {
                        _player.Velocity.Y = GlideMaxFallSpeed;
                    }
                }
            }

            HandlePlayerAttacks();
            MoveAndCollidePlayer(dt);

            // 비전투 상태 + 바닥에 붙어 있을 때만 EN 게이지 빠르게 회복 (공중이나 가만히 떠 있을 땐 회복 안 함)
            if (_player.IsGrounded && !IsInCombatState())
            {
                _player.Energy = MathF.Min(_player.MaxEnergy, _player.Energy + OutOfCombatGroundedEnergyRegen * dt);
            }

            float playerMinCenterY = CeilingMinY + _player.Height * 0.5f;
            if (_player.Position.Y < playerMinCenterY)
            {
                _player.Position.Y = playerMinCenterY;
                if (_player.Velocity.Y < 0f) _player.Velocity.Y = 0f;
            }

            UpdatePlayerAnimation();
            _player.Animator.Update(dt);
        }

        private void HandlePlayerAttacks()
        {
            if (_player.AttackCooldown > 0f) return;

            float dir = _player.FacingRight ? 1f : -1f;
            bool downHeld = InputManager.IsKeyDown(ConsoleKey.S) || InputManager.IsKeyDown(ConsoleKey.DownArrow);

            if (InputManager.IsKeyPressed(ConsoleKey.Q) && _player.Energy >= 25f)
            {
                _player.Energy -= 25f;
                _player.AttackCooldown = 0.32f;
                _player.CombatCooldownTimer = 2.0f;
                _player.Animator.Play("Attack", true);

                var box = SATPolygon.CreateBox(_player.Position, 11f, 6f);
                _hitboxes.Add(new ActiveHitbox(box, 15, new Vector2(dir * 14f, -8f), true, 0.16f));
                _juice.TriggerShake(0.45f, 0.18f);
                _juice.SpawnParticles(_player.Position, 16, ConsoleColor.Cyan, new[] { "((", "))", "**" }, 18f, 0.35f);
                return;
            }

            if (InputManager.IsKeyPressed(ConsoleKey.E) && _player.Energy >= 10f)
            {
                _player.Energy -= 10f;
                _player.AttackCooldown = 0.25f;
                _player.CombatCooldownTimer = 2.0f;
                _player.Animator.Play("Attack", true);

                _projectiles.Add(new Projectile
                {
                    Position = _player.Position + new Vector2(dir * 2.2f, -0.2f),
                    Velocity = new Vector2(dir * 42f, 0f),
                    Damage = 12,
                    FromPlayer = true,
                    Glyph = dir > 0 ? "=>" : "<=",
                    Color = ConsoleColor.Yellow
                });
                _juice.SpawnParticles(_player.Position + new Vector2(dir * 2f, 0), 4, ConsoleColor.Yellow, new[] { "--", "''" }, 8f, 0.2f);
                return;
            }

            if (InputManager.IsKeyPressed(ConsoleKey.J))
            {
                _player.CombatCooldownTimer = 2.0f;
                _player.ComboResetTimer = 0.9f;
                _player.Animator.Play("Attack", true);

                if (_player.IsGrounded)
                {
                    _player.GroundComboStep = (_player.GroundComboStep % 3) + 1;
                    int dmg = _player.GroundComboStep switch { 1 => 10, 2 => 12, _ => 15 };
                    _player.AttackCooldown = 0.18f;

                    var box = SATPolygon.CreateBox(_player.Position + new Vector2(dir * 2.6f, 0f), 4.4f, 3.0f);
                    _hitboxes.Add(new ActiveHitbox(box, dmg, new Vector2(dir * 6f, 0f), true, 0.12f));
                }
                else
                {
                    _player.AirComboStep = Math.Min(2, _player.AirComboStep + 1);
                    _player.AttackCooldown = 0.18f;
                    _player.Velocity.Y = MathF.Min(_player.Velocity.Y, -3f);

                    var box = SATPolygon.CreateBox(_player.Position + new Vector2(dir * 2.6f, 0f), 4.6f, 3.2f);
                    _hitboxes.Add(new ActiveHitbox(box, 10, new Vector2(dir * 5f, -5f), true, 0.12f));
                }
                return;
            }

            if (InputManager.IsKeyPressed(ConsoleKey.K))
            {
                _player.CombatCooldownTimer = 2.0f;
                _player.Animator.Play("Attack", true);

                if (!_player.IsGrounded && downHeld)
                {
                    _player.AttackCooldown = 0.35f;
                    _player.Velocity = new Vector2(0f, 36f);
                    var box = SATPolygon.CreateBox(_player.Position + new Vector2(0f, 1.8f), 5.0f, 4.0f);
                    _hitboxes.Add(new ActiveHitbox(box, 30, new Vector2(dir * 10f, 8f), true, 0.25f));
                    _juice.TriggerShake(0.4f, 0.15f);
                }
                else if (_player.IsGrounded)
                {
                    bool launch = _player.GroundComboStep >= 2;
                    _player.GroundComboStep = 0;
                    _player.AttackCooldown = 0.32f;

                    var box = SATPolygon.CreateBox(_player.Position + new Vector2(dir * 3.0f, -0.3f), 5.0f, 3.6f);
                    _hitboxes.Add(new ActiveHitbox(box, 25, new Vector2(dir * 8f, launch ? -18f : -4f), true, 0.16f, launch));
                }
                else
                {
                    _player.AirComboStep = 0;
                    _player.AttackCooldown = 0.30f;

                    var box = SATPolygon.CreateBox(_player.Position + new Vector2(dir * 3.0f, 0.2f), 5.2f, 3.6f);
                    _hitboxes.Add(new ActiveHitbox(box, 22, new Vector2(dir * 14f, 10f), true, 0.16f));
                }
            }
        }

        private void MoveAndCollidePlayer(float dt)
        {
            _player.Position.X += _player.Velocity.X * dt;
            var pCol = _player.GetCollider();
            foreach (var plat in GetActiveSolidPlatforms())
            {
                if (SATPolygon.CheckCollision(pCol, plat.GetCollider(), out Vector2 mtv))
                {
                    _player.Position += mtv;
                    if (MathF.Abs(mtv.X) > 0.001f) _player.Velocity.X = 0f;
                    pCol = _player.GetCollider();
                }
            }

            _player.IsGrounded = false;
            _player.Position.Y += _player.Velocity.Y * dt;
            pCol = _player.GetCollider();
            foreach (var plat in GetActiveSolidPlatforms())
            {
                if (SATPolygon.CheckCollision(pCol, plat.GetCollider(), out Vector2 mtv))
                {
                    _player.Position += mtv;
                    if (mtv.Y < -0.001f)
                    {
                        _player.IsGrounded = true;
                        _player.HasAirJump = true;
                        _player.AirComboStep = 0;
                        _player.Velocity.Y = 0f;
                    }
                    else if (mtv.Y > 0.001f)
                    {
                        _player.Velocity.Y = 0f;
                    }
                    pCol = _player.GetCollider();
                }
            }
        }

        private void UpdatePlayerAnimation()
        {
            if (_player.AttackCooldown > 0.05f) return;

            if (_player.DashTimer > 0f || _player.DodgeTimer > 0f)
                _player.Animator.Play("Dash");
            else if (_player.IsGliding)
                _player.Animator.Play("Glide");
            else if (!_player.IsGrounded)
                _player.Animator.Play("Jump");
            else if (MathF.Abs(_player.Velocity.X) > 0.5f)
                _player.Animator.Play("Run");
            else
                _player.Animator.Play("Idle");
        }

        private void UpdateEnemies(float dt)
        {
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                var e = _enemies[i];
                if (e.IsDead)
                {
                    _juice.SpawnParticles(e.Position, 14, ConsoleColor.Red, new[] { "**", "##", "//" }, 15f, 0.45f);
                    _enemies.RemoveAt(i);
                    continue;
                }

                if (e.HurtFlashTimer > 0f) e.HurtFlashTimer -= dt;
                if (e.AttackCooldown > 0f) e.AttackCooldown -= dt;

                float distX = _player.Position.X - e.Position.X;
                float distY = _player.Position.Y - e.Position.Y;
                float absX = MathF.Abs(distX);

                if (e.Type == EnemyType.Guardian)
                {
                    if (e.ActionState == EnemyActionState.Chase)
                    {
                        e.Animator.Play("Idle");
                        if (absX < 26f)
                        {
                            e.FacingRight = distX > 0f;
                            if (absX > 4.2f)
                            {
                                float dir = e.FacingRight ? 1f : -1f;
                                float nextX = e.Position.X + dir * 7.5f * dt;
                                float footY = e.Position.Y + e.Height * 0.5f;

                                if (nextX < e.HomeMinX || nextX > e.HomeMaxX || !HasFloorAhead(nextX + dir * 1.4f, footY))
                                {
                                    e.Velocity.X = 0f;
                                }
                                else
                                {
                                    e.Velocity.X = dir * 7.5f;
                                }
                            }
                            else if (e.AttackCooldown <= 0f)
                            {
                                e.Velocity.X = 0f;
                                e.ActionState = EnemyActionState.Telegraph;
                                e.StateTimer = 0.60f;
                                e.Animator.Play("Telegraph", true);
                                _juice.SpawnFloatingText(e.Position + new Vector2(-1.5f, -2.5f), "!", ConsoleColor.Yellow);
                            }
                            else
                            {
                                e.Velocity.X = 0f;
                            }
                        }
                        else
                        {
                            e.Velocity.X = 0f;
                        }
                    }
                    else if (e.ActionState == EnemyActionState.Telegraph)
                    {
                        e.Velocity.X = 0f;
                        e.StateTimer -= dt;
                        if (e.StateTimer <= 0f)
                        {
                            e.Animator.Play("Attack", true);
                            float dir = e.FacingRight ? 1f : -1f;
                            var atkBox = SATPolygon.CreateBox(e.Position + new Vector2(dir * 2.8f, 0f), 4.2f, 2.4f);
                            _hitboxes.Add(new ActiveHitbox(atkBox, 12, new Vector2(dir * 8f, -4f), false, 0.18f));
                            e.ActionState = EnemyActionState.Recover;
                            e.StateTimer = 0.85f;
                        }
                    }
                    else if (e.ActionState == EnemyActionState.Recover)
                    {
                        e.Velocity.X = 0f;
                        e.Animator.Play("Idle");
                        e.StateTimer -= dt;
                        if (e.StateTimer <= 0f)
                        {
                            e.AttackCooldown = 1.35f;
                            e.ActionState = EnemyActionState.Chase;
                        }
                    }

                    e.Velocity.Y += Gravity * dt;
                    e.Position += e.Velocity * dt;
                    e.Position.X = Math.Clamp(e.Position.X, e.HomeMinX, e.HomeMaxX);

                    var eCol = e.GetCollider();
                    foreach (var plat in GetActiveSolidPlatforms())
                    {
                        if (SATPolygon.CheckCollision(eCol, plat.GetCollider(), out Vector2 mtv))
                        {
                            e.Position += mtv;
                            if (mtv.Y < 0) e.Velocity.Y = 0f;
                            eCol = e.GetCollider();
                        }
                    }

                    if (e.Position.Y > 25.5f)
                    {
                        e.Position = new Vector2(Math.Clamp(e.Position.X, e.HomeMinX, e.HomeMaxX), 23f);
                        e.Velocity = Vector2.Zero;
                    }
                }
                else
                {
                    if (absX < 30f)
                    {
                        e.FacingRight = distX > 0f;
                        float targetY = _player.Position.Y - 2.2f;
                        e.Velocity.X = MathF.Sign(distX) * 7.5f;
                        e.Velocity.Y = Math.Clamp((targetY - e.Position.Y) * 2.2f, -6.5f, 6.5f);

                        if (e.AttackCooldown <= 0f)
                        {
                            e.AttackCooldown = 2.6f;
                            if (absX < 7.5f && MathF.Abs(distY) < 7.5f)
                            {
                                e.Animator.Play("Dive", true);
                                e.Velocity.Y = 14f;
                                var diveBox = SATPolygon.CreateBox(e.Position + new Vector2(0, 1.0f), 3.4f, 2.4f);
                                _hitboxes.Add(new ActiveHitbox(diveBox, 10, new Vector2(MathF.Sign(distX) * 7f, -3f), false, 0.22f));
                            }
                            else
                            {
                                Vector2 aim = (_player.Position - e.Position).Normalized;
                                _projectiles.Add(new Projectile
                                {
                                    Position = e.Position,
                                    Velocity = aim * 17f,
                                    Damage = 9,
                                    FromPlayer = false,
                                    Glyph = "**",
                                    Color = ConsoleColor.Magenta
                                });
                            }
                        }
                    }
                    else
                    {
                        e.Velocity = Vector2.Zero;
                    }

                    e.Position += e.Velocity * dt;
                    e.Position.X = Math.Clamp(e.Position.X, e.HomeMinX, e.HomeMaxX);

                    float harpyMinCenterY = CeilingMinY + e.Height * 0.5f;
                    e.Position.Y = Math.Clamp(e.Position.Y, harpyMinCenterY, 23.5f);
                    if (e.Position.Y <= harpyMinCenterY && e.Velocity.Y < 0f) e.Velocity.Y = 0f;
                }

                e.Animator.Update(dt);
            }
        }

        private void UpdateBoss(float dt)
        {
            if (!_bossEncounterStarted) return;

            if (_boss.HurtFlashTimer > 0f) _boss.HurtFlashTimer -= dt;

            if (_boss.Hp <= 0 && _boss.State != TalosState.Dead)
            {
                _boss.Hp = 0;
                _boss.State = TalosState.Dead;
                _boss.DeathAnimTimer = 1.6f;
                _boss.Animator.Play("Dead", true);
                _juice.TriggerHitstop(0.15f);
                _juice.TriggerShake(1.2f, 0.9f);
                _juice.SpawnParticles(_boss.Position, 35, ConsoleColor.Yellow, new[] { "**", "##", "++" }, 22f, 1.1f);
            }

            if (_boss.State == TalosState.Dead)
            {
                _boss.DeathAnimTimer -= dt;
                if (_boss.DeathAnimTimer <= 0f)
                {
                    _menuIndex = 0;
                    _state = GameState.StageClear;
                }
                return;
            }

            float speedMult = _boss.IsPhase2 ? 1.4f : 1.0f;
            _boss.StateTimer -= dt * speedMult;

            float distX = _player.Position.X - _boss.Position.X;

            switch (_boss.State)
            {
                case TalosState.Idle:
                    _boss.FacingRight = distX > 0f;
                    _boss.Velocity.X = MathF.Sign(distX) * 7.0f * speedMult;
                    _boss.Animator.Play("Idle");

                    if (_boss.StateTimer <= 0f)
                    {
                        _boss.Velocity.X = 0f;
                        int next = _boss.IsPhase2
                            ? ((_boss.PatternIndex * 2 + 1) % 3)
                            : (_boss.PatternIndex % 3);
                        _boss.PatternIndex++;

                        if (next == 0)
                        {
                            _boss.State = TalosState.TelegraphSwing;
                            _boss.StateTimer = 0.65f;
                            _juice.SpawnFloatingText(_boss.Position + new Vector2(-3f, -5f), "! ARM SWING !", ConsoleColor.Red);
                        }
                        else if (next == 1)
                        {
                            _boss.State = TalosState.TelegraphSlam;
                            _boss.StateTimer = 0.70f;
                            _juice.SpawnFloatingText(_boss.Position + new Vector2(-3f, -5f), "! GROUND SLAM !", ConsoleColor.Red);
                        }
                        else
                        {
                            _boss.State = TalosState.TelegraphCharge;
                            _boss.StateTimer = 0.65f;
                            _juice.SpawnFloatingText(_boss.Position + new Vector2(-3f, -5f), "! CHARGE !", ConsoleColor.Red);
                        }
                    }
                    break;

                case TalosState.TelegraphSwing:
                    _boss.Animator.Play("Attack");
                    if (_boss.StateTimer <= 0f)
                    {
                        _boss.State = TalosState.ArmSwing;
                        _boss.StateTimer = 0.35f;
                        float dir = _boss.FacingRight ? 1f : -1f;
                        var swingBox = SATPolygon.CreateBox(_boss.Position + new Vector2(dir * 4.5f, 0f), 7.5f, 5.2f);
                        _hitboxes.Add(new ActiveHitbox(swingBox, 20, new Vector2(dir * 18f, -7f), false, 0.25f));
                        _juice.TriggerShake(0.6f, 0.25f);
                    }
                    break;

                case TalosState.ArmSwing:
                    if (_boss.StateTimer <= 0f)
                    {
                        EnterCoreExposed();
                    }
                    break;

                case TalosState.TelegraphSlam:
                    _boss.Animator.Play("Attack");
                    if (_boss.StateTimer <= 0f)
                    {
                        _boss.State = TalosState.GroundSlam;
                        _boss.StateTimer = 0.4f;
                        _juice.TriggerShake(0.9f, 0.35f);
                        _projectiles.Add(new Projectile
                        {
                            Position = new Vector2(_boss.Position.X - 3f, 24.8f),
                            Velocity = new Vector2(-28f * speedMult, 0f),
                            Width = 2.4f,
                            Height = 1.6f,
                            Damage = 18,
                            FromPlayer = false,
                            Glyph = "^^",
                            Color = ConsoleColor.Red,
                            Life = 2.5f
                        });
                        _projectiles.Add(new Projectile
                        {
                            Position = new Vector2(_boss.Position.X + 3f, 24.8f),
                            Velocity = new Vector2(28f * speedMult, 0f),
                            Width = 2.4f,
                            Height = 1.6f,
                            Damage = 18,
                            FromPlayer = false,
                            Glyph = "^^",
                            Color = ConsoleColor.Red,
                            Life = 2.5f
                        });
                    }
                    break;

                case TalosState.GroundSlam:
                    if (_boss.StateTimer <= 0f)
                    {
                        EnterCoreExposed();
                    }
                    break;

                case TalosState.TelegraphCharge:
                    _boss.FacingRight = distX > 0f;
                    _boss.Animator.Play("Attack");
                    if (_boss.StateTimer <= 0f)
                    {
                        _boss.State = TalosState.Charge;
                        _boss.StateTimer = 0.70f;
                        float dir = _boss.FacingRight ? 1f : -1f;
                        _boss.Velocity.X = dir * 34f * speedMult;
                        var chargeBox = SATPolygon.CreateBox(_boss.Position, 6.4f, 5.6f);
                        _hitboxes.Add(new ActiveHitbox(chargeBox, 22, new Vector2(dir * 20f, -8f), false, 0.6f));
                        _juice.TriggerShake(0.5f, 0.3f);
                    }
                    break;

                case TalosState.Charge:
                    if (_boss.StateTimer <= 0f)
                    {
                        _boss.Velocity.X = 0f;
                        EnterCoreExposed();
                    }
                    break;

                case TalosState.StunnedWall:
                    _boss.Velocity.X = 0f;
                    _boss.Animator.Play("Exposed");
                    if (_boss.StateTimer <= 0f)
                    {
                        EnterCoreExposed();
                    }
                    break;

                case TalosState.CoreExposed:
                    _boss.Velocity.X = 0f;
                    _boss.Animator.Play("Exposed");
                    if (_boss.StateTimer <= 0f)
                    {
                        _boss.State = TalosState.Idle;
                        _boss.StateTimer = _boss.IsPhase2 ? 0.75f : 1.25f;
                    }
                    break;
            }

            _boss.Velocity.Y += Gravity * dt;
            _boss.Position += _boss.Velocity * dt;

            var bCol = _boss.GetBodyCollider();
            foreach (var plat in GetActiveSolidPlatforms())
            {
                if (SATPolygon.CheckCollision(bCol, plat.GetCollider(), out Vector2 mtv))
                {
                    _boss.Position += mtv;
                    if (mtv.Y < 0) _boss.Velocity.Y = 0f;
                    if (MathF.Abs(mtv.X) > 0.001f)
                    {
                        if (_boss.State == TalosState.Charge)
                        {
                            _boss.State = TalosState.StunnedWall;
                            _boss.StateTimer = 0.85f;
                            _juice.TriggerShake(0.85f, 0.35f);
                            _juice.SpawnFloatingText(_boss.Position + new Vector2(-4f, -5f), "WALL STUN!", ConsoleColor.Yellow);
                        }
                        _boss.Velocity.X = 0f;
                    }
                    bCol = _boss.GetBodyCollider();
                }
            }

            _boss.Animator.Update(dt);
        }

        private void EnterCoreExposed()
        {
            _boss.State = TalosState.CoreExposed;
            _boss.StateTimer = _boss.IsPhase2 ? 1.7f : 2.3f;
            _juice.SpawnFloatingText(_boss.Position + new Vector2(-4f, -5f), "CORE EXPOSED! ATTACK!", ConsoleColor.Cyan);
        }

        private void UpdateCombat(float dt)
        {
            for (int i = _hitboxes.Count - 1; i >= 0; i--)
            {
                var hb = _hitboxes[i];
                hb.Life -= dt;
                if (hb.Life <= 0f)
                {
                    _hitboxes.RemoveAt(i);
                    continue;
                }

                if (hb.FromPlayer)
                {
                    foreach (var enemy in _enemies)
                    {
                        if (enemy.IsDead || hb.HitTargets.Contains(enemy)) continue;
                        if (SATPolygon.CheckCollision(hb.Polygon, enemy.GetCollider(), out _))
                        {
                            hb.HitTargets.Add(enemy);
                            ApplyDamageToEnemy(enemy, hb.Damage, hb.Knockback, hb.LaunchUp);
                        }
                    }

                    if (_bossEncounterStarted && _boss.State != TalosState.Dead && !hb.HitTargets.Contains(_boss))
                    {
                        bool hitCore = SATPolygon.CheckCollision(hb.Polygon, _boss.GetCoreCollider(), out _);
                        bool hitBody = SATPolygon.CheckCollision(hb.Polygon, _boss.GetBodyCollider(), out _);
                        if (hitCore || hitBody)
                        {
                            hb.HitTargets.Add(_boss);
                            ApplyDamageToBoss(hb.Damage, hitCore);
                        }
                    }
                }
                else
                {
                    if (!hb.HitTargets.Contains(_player) && SATPolygon.CheckCollision(hb.Polygon, _player.GetCollider(), out _))
                    {
                        hb.HitTargets.Add(_player);
                        DamagePlayer(hb.Damage, hb.Knockback);
                    }
                }
            }

            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var proj = _projectiles[i];
                proj.Position += proj.Velocity * dt;
                proj.Life -= dt;

                if (proj.Life <= 0f)
                {
                    _projectiles.RemoveAt(i);
                    continue;
                }

                var projCol = proj.GetCollider();
                bool destroyed = false;

                if (proj.FromPlayer)
                {
                    foreach (var enemy in _enemies)
                    {
                        if (enemy.IsDead) continue;
                        if (SATPolygon.CheckCollision(projCol, enemy.GetCollider(), out _))
                        {
                            ApplyDamageToEnemy(enemy, proj.Damage, new Vector2(MathF.Sign(proj.Velocity.X) * 5f, -2f), false);
                            destroyed = true;
                            break;
                        }
                    }

                    if (!destroyed && _bossEncounterStarted && _boss.State != TalosState.Dead)
                    {
                        bool hitCore = SATPolygon.CheckCollision(projCol, _boss.GetCoreCollider(), out _);
                        bool hitBody = SATPolygon.CheckCollision(projCol, _boss.GetBodyCollider(), out _);
                        if (hitCore || hitBody)
                        {
                            ApplyDamageToBoss(proj.Damage, hitCore);
                            destroyed = true;
                        }
                    }
                }
                else
                {
                    if (SATPolygon.CheckCollision(projCol, _player.GetCollider(), out _))
                    {
                        DamagePlayer(proj.Damage, new Vector2(MathF.Sign(proj.Velocity.X) * 10f, -5f));
                        destroyed = true;
                    }
                }

                if (destroyed) _projectiles.RemoveAt(i);
            }
        }

        private void ApplyDamageToEnemy(Enemy enemy, int damage, Vector2 knockback, bool launchUp)
        {
            enemy.Hp -= damage;
            enemy.HurtFlashTimer = 0.14f;
            enemy.Velocity = knockback;
            if (launchUp) enemy.Velocity.Y = -20f;

            _comboDisplayCount++;
            _comboDisplayTimer = 2.0f;

            _juice.TriggerHitstop(0.035f);
            _juice.TriggerShake(0.35f, 0.12f);
            _juice.SpawnParticles(enemy.Position, 7, ConsoleColor.Yellow, new[] { "**", "++" }, 12f, 0.3f);
            _juice.SpawnFloatingText(enemy.Position + new Vector2(0, -2.5f), $"-{damage}", ConsoleColor.Yellow);
        }

        private void ApplyDamageToBoss(int baseDamage, bool hitCore)
        {
            bool vulnerable = _boss.State == TalosState.CoreExposed || _boss.State == TalosState.StunnedWall;
            int finalDmg = vulnerable
                ? (int)MathF.Round(baseDamage * (hitCore ? 1.65f : 1.3f))
                : Math.Max(3, (int)MathF.Round(baseDamage * 0.5f));

            _boss.Hp -= finalDmg;
            _boss.HurtFlashTimer = 0.14f;

            _comboDisplayCount++;
            _comboDisplayTimer = 2.0f;

            _juice.TriggerHitstop(0.04f);
            _juice.TriggerShake(vulnerable ? 0.5f : 0.25f, 0.14f);
            _juice.SpawnParticles(_boss.Position, 8,
                vulnerable ? ConsoleColor.Cyan : ConsoleColor.DarkYellow,
                new[] { "**", "##" }, 14f, 0.32f);

            string label = vulnerable ? $"-{finalDmg} CRIT!" : $"-{finalDmg}";
            _juice.SpawnFloatingText(_boss.Position + new Vector2(0, -4f), label,
                vulnerable ? ConsoleColor.Cyan : ConsoleColor.Gray);
        }

        private void DamagePlayer(int damage, Vector2 knockback)
        {
            if (_player.InvincibleTimer > 0f || _player.DodgeTimer > 0f) return;

            _player.Hp = Math.Max(0, _player.Hp - damage);
            _player.InvincibleTimer = 0.6f;
            _player.CombatCooldownTimer = 2.5f;
            _player.Velocity = knockback;
            _comboDisplayCount = 0;

            _juice.TriggerHitstop(0.06f);
            _juice.TriggerShake(0.75f, 0.25f);
            _juice.SpawnParticles(_player.Position, 12, ConsoleColor.Red, new[] { "XX", "**" }, 15f, 0.35f);
            _juice.SpawnFloatingText(_player.Position + new Vector2(0, -3f), $"-{damage}", ConsoleColor.Red);
        }

        private void RenderTitle()
        {
            _renderer.Clear(' ', ConsoleColor.Black);

            for (int x = 0; x < _renderer.LogicalWidth; x++)
            {
                _renderer.DrawLogicalCell(x, 0, "==", ConsoleColor.DarkYellow, false);
                _renderer.DrawLogicalCell(x, _renderer.LogicalHeight - 1, "==", ConsoleColor.DarkYellow, false);
            }

            string[] logo = new[]
            {
                @"  ___ ____    _    ____  _   _ ____  ",
                @" |_ _/ ___|  / \  |  _ \| | | / ___| ",
                @"  | | |     / _ \ | |_) | | | \___ \ ",
                @"  | | |___ / ___ \|  _ <| |_| |___) |",
                @" |___\____/_/   \_\_| \_\____/|____/ "
            };

            for (int i = 0; i < logo.Length; i++)
            {
                _renderer.DrawText(48, 4 + i, logo[i], ConsoleColor.Yellow);
            }

            _renderer.DrawText(44, 10, "이카로스 — 2D 액션 플랫포머 (5구간 확장판)", ConsoleColor.Cyan);

            string[] items = { "▶ 게임 시작 (START GAME)", "▶ 종료 (EXIT)" };
            for (int i = 0; i < items.Length; i++)
            {
                bool sel = i == _menuIndex;
                _renderer.DrawText(54, 14 + i * 2, sel ? $"> {items[i]} <" : $"  {items[i]}  ",
                    sel ? ConsoleColor.Green : ConsoleColor.Gray);
            }

            _renderer.DrawText(22, 19, "────────────────────────── [ 조작법 안내 ] ──────────────────────────", ConsoleColor.DarkCyan);
            _renderer.DrawText(24, 21, "이동: A / D  | 점프/날개도약/활공(홀드): Space | 상승비행: W | 회피: L", ConsoleColor.White);
            _renderer.DrawText(24, 23, "공중대시: F | 약공격: J (3단) | 강공격: K | 낙하공격: S+K", ConsoleColor.White);
            _renderer.DrawText(24, 25, "날개충격파: Q (-25 EN) | 깃털사출: E (-10 EN) | 일시정지: ESC", ConsoleColor.White);
            _renderer.DrawText(24, 28, "[W/S 또는 방향키로 선택, Enter/Space로 확인]", ConsoleColor.DarkGray);
        }

        private void RenderPlaying()
        {
            _renderer.Clear(' ', ConsoleColor.Black);

            for (int px = 10; px < 420; px += 28)
            {
                int sx = (int)MathF.Round(px - _cameraX * 0.5f);
                for (int py = 6; py < 26; py++)
                {
                    _renderer.DrawLogicalCell(sx, py, "||", ConsoleColor.DarkGray);
                }
            }

            RenderContextualPrompt();

            foreach (var plat in GetActiveSolidPlatforms())
            {
                int startX = (int)MathF.Floor(plat.X - _cameraX);
                int endX = (int)MathF.Ceiling(plat.X + plat.Width - _cameraX);
                int startY = (int)MathF.Floor(plat.Y);
                int endY = (int)MathF.Ceiling(plat.Y + plat.Height);

                for (int y = startY; y < endY; y++)
                {
                    for (int x = startX; x < endX; x++)
                    {
                        string glyph = plat.IsGate ? "[]" : ((y == startY) ? "==" : "##");
                        _renderer.DrawLogicalCell(x, y, glyph, plat.Color);
                    }
                }
            }

            if (_hasCheckpoint)
            {
                int cpLx = (int)MathF.Round(_activeCheckpointPos.X - _cameraX);
                int cpLy = (int)MathF.Round(_activeCheckpointPos.Y);
                _renderer.DrawLogicalCell(cpLx, cpLy - 2, "|>", ConsoleColor.Green);
                _renderer.DrawLogicalCell(cpLx, cpLy - 1, "| ", ConsoleColor.Gray);
            }

            if (_bossEncounterStarted)
            {
                ConsoleColor bossColor = _boss.HurtFlashTimer > 0f ? ConsoleColor.White
                    : ((_boss.State == TalosState.CoreExposed || _boss.State == TalosState.StunnedWall) ? ConsoleColor.Cyan
                    : (_boss.IsPhase2 ? ConsoleColor.Red : ConsoleColor.DarkYellow));

                _renderer.DrawSprite(_boss.Position.X - _cameraX - 3.2f, _boss.Position.Y - 3.0f,
                    _boss.Animator.GetCurrentFrame(), bossColor, _boss.FacingRight);
            }

            foreach (var enemy in _enemies)
            {
                ConsoleColor eColor = enemy.HurtFlashTimer > 0f ? ConsoleColor.White
                    : (enemy.ActionState == EnemyActionState.Telegraph ? ConsoleColor.Yellow
                    : (enemy.Type == EnemyType.Guardian ? ConsoleColor.Red : ConsoleColor.Magenta));

                _renderer.DrawSprite(enemy.Position.X - _cameraX - 2.2f, enemy.Position.Y - 1.5f,
                    enemy.Animator.GetCurrentFrame(), eColor, enemy.FacingRight);
            }

            foreach (var proj in _projectiles)
            {
                int lx = (int)MathF.Round(proj.Position.X - _cameraX);
                int ly = (int)MathF.Round(proj.Position.Y);
                _renderer.DrawLogicalCell(lx, ly, proj.Glyph, proj.Color);
            }

            bool blinkHide = _player.InvincibleTimer > 0f && ((int)(_player.InvincibleTimer * 20f) % 2 == 0);
            if (!blinkHide)
            {
                ConsoleColor pColor = _player.DodgeTimer > 0f ? ConsoleColor.DarkCyan
                    : (_player.DashTimer > 0f ? ConsoleColor.Cyan : ConsoleColor.White);

                _renderer.DrawSprite(_player.Position.X - _cameraX - 2.0f, _player.Position.Y - 1.5f,
                    _player.Animator.GetCurrentFrame(), pColor, !_player.FacingRight);
            }

            _juice.Render(_renderer, _cameraX);
            RenderHUD();
        }

        private void RenderContextualPrompt()
        {
            float px = _player.Position.X;
            if (px < 28f)
            {
                _renderer.DrawText(32, 8, "[A/D] 이동  |  [Space] 점프  |  [J/K] 공격", ConsoleColor.DarkCyan);
            }
            else if (px >= 82f && px < 155f)
            {
                _renderer.DrawText(28, 8, "[Space x2] 날개 도약  |  [Space 길게] 활공  |  [F] 공중 대시", ConsoleColor.Cyan);
            }
            else if (px >= 332f && px < 346f)
            {
                _renderer.DrawText(34, 8, "체크포인트 구역 — 보스 '탈로스' 전방 대기 중", ConsoleColor.Green);
            }
        }

        private void RenderHUD()
        {
            string hpBar = BuildGauge(_player.Hp, _player.MaxHp, 16);
            string enBar = BuildGauge((int)_player.Energy, (int)_player.MaxEnergy, 16);

            _renderer.DrawText(2, 1, $"HP [{hpBar}] {_player.Hp,3}/{_player.MaxHp}", ConsoleColor.Red);
            _renderer.DrawText(2, 2, $"EN [{enBar}] {(int)_player.Energy,3}/{(int)_player.MaxEnergy}", ConsoleColor.Cyan);

            string sectionName = _player.Position.X < 82f ? "1구간: 시작 및 기본 이동"
                : (_player.Position.X < 196f ? "2구간: 플랫폼 및 날개 능력"
                : (_player.Position.X < 332f ? $"3구간: 일반 전투 (W{_currentWave}/3)"
                : "4구간: 보스전 — 탈로스"));

            _renderer.DrawText(48, 1, $"STAGE: {sectionName}", ConsoleColor.Yellow);
            _renderer.DrawText(48, 2, $"TIME: {_playTime:F1}s  |  CP: {_checkpointLabel}", ConsoleColor.Gray);

            if (_comboDisplayCount > 1)
            {
                _renderer.DrawText(112, 4, $"{_comboDisplayCount} HITS COMBO!", ConsoleColor.Yellow);
            }

            if (_bossEncounterStarted && _boss.State != TalosState.Dead)
            {
                string bossBar = BuildGauge(_boss.Hp, _boss.MaxHp, 36);
                string phaseTag = _boss.IsPhase2 ? " [PHASE 2]" : "";
                bool vulnerable = _boss.State == TalosState.CoreExposed || _boss.State == TalosState.StunnedWall;
                string stateTag = vulnerable ? " << CORE EXPOSED >>" : "";
                _renderer.DrawText(32, 4, $"TALOS — 고대 병기{phaseTag}{stateTag}", ConsoleColor.Red);
                _renderer.DrawText(32, 5, $"[{bossBar}] {_boss.Hp}/{_boss.MaxHp}",
                    vulnerable ? ConsoleColor.Cyan : ConsoleColor.DarkYellow);
            }
        }

        private void RenderOverlayMenu(string title, string[] options, bool showPlayTime)
        {
            int boxW = 48;
            int boxH = showPlayTime ? 13 : 11;
            int startX = (_renderer.ConsoleWidth - boxW) / 2;
            int startY = (_renderer.ConsoleHeight - boxH) / 2;

            for (int y = startY; y < startY + boxH; y++)
            {
                _renderer.DrawText(startX, y, new string(' ', boxW), ConsoleColor.White);
            }

            _renderer.DrawText(startX, startY, "+" + new string('-', boxW - 2) + "+", ConsoleColor.Yellow);
            _renderer.DrawText(startX, startY + boxH - 1, "+" + new string('-', boxW - 2) + "+", ConsoleColor.Yellow);
            for (int y = startY + 1; y < startY + boxH - 1; y++)
            {
                _renderer.DrawText(startX, y, "|", ConsoleColor.Yellow);
                _renderer.DrawText(startX + boxW - 1, y, "|", ConsoleColor.Yellow);
            }

            _renderer.DrawText(startX + (boxW - title.Length) / 2, startY + 2, title,
                title.Contains("CLEAR") ? ConsoleColor.Green : ConsoleColor.Red);

            int optStartY = startY + 4;
            if (showPlayTime)
            {
                string timeText = $"플레이 시간 (Play Time): {_playTime:F2} 초";
                _renderer.DrawText(startX + (boxW - timeText.Length) / 2, startY + 4, timeText, ConsoleColor.Cyan);
                optStartY += 2;
            }

            for (int i = 0; i < options.Length; i++)
            {
                bool sel = i == _menuIndex;
                string line = sel ? $"> {options[i]} <" : $"  {options[i]}  ";
                _renderer.DrawText(startX + (boxW - line.Length) / 2, optStartY + i * 2, line,
                    sel ? ConsoleColor.Green : ConsoleColor.Gray);
            }
        }

        private static string BuildGauge(int current, int max, int width)
        {
            int filled = max > 0 ? (int)MathF.Round((float)Math.Clamp(current, 0, max) / max * width) : 0;
            return new string('#', filled) + new string('-', Math.Max(0, width - filled));
        }
    }
}
