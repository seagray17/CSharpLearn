<!--
  게임 분석 템플릿
  - ( ) 안의 안내 문장과 빈칸을 채우고, 다 쓰면 안내 문장은 지웁니다.
  - 그림은 images 폴더의 같은 이름 PNG를 바꿔 넣으면 그대로 보입니다.
  - 이런 주석은 미리보기에 보이지 않습니다. 다 쓴 뒤 지워도 됩니다.
  - 채운 예시: ../example-tetris/tetris-analysis.md
-->

# 게임 분석: (게임 제목)

| 항목 | 내용 |
| --- | --- |
| 게임 제목 | Icarus |
| 출시 연도 · 개발 | |
| 장르 | 2D 플렛포머 액션 |
| 분석한 판 (버전 · 플랫폼) | |
| 분석한 사람 | 김세연 |
| 분석 날짜 | 2026-12-DD |

> **한 줄 요약:** 플레이어는 발판과 공중을 넘나들며 좌우 이동, 점프, 공중 대시와 회피로 적·보스의 공격을 피하고 지상·공중 콤보와 스킬로 적들을 쓰러뜨리며 스테이지를 돌파해 나갑니다.

---

## 1. 실제 게임 분석

### 1-1. 게임 화면

![게임 화면](images/game-screen.png)

*그림 1. (어떤 장면인지 한 줄 설명) · 출처: (직접 캡처 / 가져온 곳)*

<!-- 분석할 요소가 한 화면에 다 보이는 장면을 고릅니다. 장면이 더 필요하면 game-screen-2.png처럼 파일을 추가하고 위 줄을 복사합니다. -->

### 1-2. 화면에서 찾은 요소

<!-- 화면에 보이는 것마다 한 줄씩. '바뀌는 값'은 게임이 기억해야 하는 상태입니다. 마지막 열은 2장의 클래스 이름과 맞춥니다. 화면 밖(키 입력 등)도 적어도 됩니다. -->

| 화면 요소 | 하는 일 | 바뀌는 값 (상태) | 맡을 클래스 |
| --- | --- | --- | --- |
| | | | |
| | | | |
| | | | |

### 1-3. 관찰한 규칙

<!-- 직접 플레이하며 확인한 규칙. 코드로 옮길 수 있게 "언제 → 무엇이 → 어떻게"로 씁니다. -->

- 
- 
- 

---

## 2. 클래스 설계

### 2-1. 클래스 다이어그램

![클래스 다이어그램](images/class-diagram.svg)

*그림 2. (게임 제목) 클래스 다이어그램 · 그린 도구: (draw.io / PowerPoint / 손그림 사진 등)*

<!--
  UML 표기법
  - 상자: 위 칸 = 클래스 이름, 가운데 칸 = 필드, 아래 칸 = 메서드
  - + public, - private, # protected
  - 추상 클래스: 이름을 기울여 쓰거나 «abstract», 인터페이스: «interface»
  - 실선 + 빈 삼각형 = 상속, 점선 + 빈 삼각형 = 인터페이스 구현
  - 검은 마름모 = 포함 (전체가 부분을 만들고 가진다)
  - 실선 화살표 = 연관 (필드로 가리킨다), 점선 화살표 = 사용 · 생성
-->

### 2-2. 클래스 설명

<!-- 종류: 클래스 / 추상 클래스 / 인터페이스 / 열거형. 상속·구현하면 "(부모 상속)"처럼 함께 씁니다. -->

| 클래스 | 종류 | 가진 것 (필드) | 하는 것 (메서드) | 이렇게 나눈 이유 |
| --- | --- | --- | --- | --- |
| `GameEngine` | 클래스 | `_renderer`, `_juice`, `_state`, `_player`, `_boss`, `_enemies`, `_platforms`, `_waveGates`, `_projectiles`, `_hitboxes`, 체크포인트/웨이브 상태, `_cameraX`, `_playTime` | `GameEngine()`, `Run()`, `BuildExpandedStage()`, `SpawnStageEnemies()`, `UpdatePlaying(dt)`, `UpdateWaveProgression()`, `UpdatePlayer(dt)`, `HandlePlayerAttacks()`, `UpdateEnemies(dt)`, `UpdateBoss(dt)`, `UpdateCombat(dt)`, `RenderPlaying()`, `RenderHUD()` | 게임 루프, 화면 전환(`Title` → `Playing` → `Result`), 스테이지/웨이브 진행, 전투 판정과 렌더링을 한곳에서 조율하기 위해 분리했습니다. |
| `InputManager` | 클래스 | `CurrentKeys`, `PreviousKeys`, `FallbackHoldTimers`, `TrackedKeys` | `Update(deltaTime)`, `IsKeyDown(key)`, `IsKeyPressed(key)`, `GetAsyncKeyState(vKey)`, `MapToVirtualKey(key)` | 콘솔 키 입력 폴링과 이전/현재 프레임 상태 비교, 홀드 타이머 처리를 엔진 루프와 떼어내 입력 판정을 일관되게 유지하려고 나눴습니다. |
| `ConsoleRenderer` | 클래스 | `LogicalWidth`, `LogicalHeight`, `ConsoleWidth`, `ConsoleHeight`, `ShakeOffset`, 전/후면 버퍼(`char[,]`, `ConsoleColor[,]`) | `ConsoleRenderer(logicalWidth=58, logicalHeight=28)`, `Clear()`, `DrawLogicalCell()`, `DrawSprite()`, `DrawText()`, `SwapBuffers()` | `58x28` 논리 좌표(`116x28` 콘솔 셀, 가로 2:1 비율 보정)와 더블 버퍼 출력을 캡슐화해 화면 깜빡임과 비율 문제를 독립적으로 관리하기 위함입니다. |
| `GameJuiceManager` | 클래스 | `HitstopTimer`, `CurrentShakeOffset`, `_particles`, `_floatingTexts` | `TriggerHitstop(duration)`, `TriggerShake(intensity, duration)`, `SpawnParticles(...)`, `SpawnFloatingText(...)`, `Update(rawDeltaTime)`, `Render(renderer, cameraX)` | 히트스톱, 화면 흔들림, 파티클, 데미지/상태 플로팅 텍스트 등 타격감 연출을 핵심 물리/전투 로직과 분리해 손쉽게 조절할 수 있게 했습니다. |
| `Player` | 클래스 | `Position`, `Velocity`, `Width` (`3.2f`), `Height` (`3.0f`), `Hp`, `MaxHp`, `FacingRight`, `Energy`, `MaxEnergy`, `IsGrounded`, `HasAirJump`, `IsGliding`, 이동/회피/무적/쿨다운 타이머, 지상·공중 콤보 상태, `Animator` | `ResetToCheckpoint(spawnPos)` (및 이동·점프·공중 좌우 이동·대시·회피·공격 상태 갱신 연동) | 플레이어의 이동, 공중 조작, 에너지 소모/회복, 콤보 및 무적 타이머 상태를 독립된 엔티티로 관리하기 위함입니다. |
| `Enemy` | 클래스 | `Type` (`Guardian`, `Harpy`), `ActionState` (`Chase`, `Windup`, `Attack`, `Recover`, `Staggered`), `WaveIndex`, `PreferredOffsetY`, `HomeMinX`, `HomeMaxX`, `Position`, `Velocity`, `Width`, `Height`, `FacingRight`, `Hp`, `MaxHp`, `IsDead`, `StateTimer`, `AttackCooldown`, `HurtFlashTimer`, `Animator` | `Enemy(type, pos, waveIndex, homeMinX, homeMaxX, offsetY)` (및 AI/행동 상태 갱신) | 일반 몬스터(수호병, 하피)의 웨이브 소속, 활동 범위, 행동 상태 머신과 피격 타이머를 한 구조로 묶어 다수의 적을 쉽게 다루기 위함입니다. |
| `TalosBoss` | 클래스 | `Position`, `Velocity`, `Width` (`5.6f`), `Height` (`6.0f`), `Hp`, `MaxHp`, `IsPhase2`, `State` (`TalosState`), `FacingRight`, `StateTimer`, `HurtFlashTimer`, `DeathAnimTimer`, `PatternIndex`, `TurnaroundTriggered`, `Animator` | `TalosBoss(pos)`, `Reset(pos)` (및 페이즈 전환·패턴 상태 갱신) | 일반 적보다 큰 크기, 체력, 2페이즈 전환 및 전용 패턴(`Slam`, `Dash`, `Shockwave`, `CoreExposed`)을 가지므로 별도 보스 클래스로 분리했습니다. |
| `Platform` | 클래스 | `X`, `Y`, `BaseX`, `BaseY`, `Width`, `Height`, `Kind` (`PlatformKind`), `IsGate`, `MoveRangeX`, `MoveRangeY`, `MoveSpeed`, `MovePhase`, `DeltaMove`, `CrumbleDelay`, `RespawnDelay`, `CrumbleTimer`, `RespawnTimer`, `IsTriggered`, `IsCollapsed` | `Platform(x, y, w, h, kind, moveRx, moveRy, speed, phase)`, `Reset()`, `Update(dt)`, `TriggerCrumble()` | 고정 발판, 원웨이 발판, 이동 발판, 붕괴 발판, 웨이브 게이트의 이동량(`DeltaMove`)과 붕괴/복구 타이머를 발판 단위로 관리하기 위함입니다. |
| `Projectile` | 클래스 | `Position`, `Velocity`, `Width` (`1.6f`), `Height` (`0.8f`), `Damage`, `FromPlayer`, `Life` (`2.2f`), `Glyph`, `Color` | 투사체 위치 이동 및 수명·충돌 대상(`FromPlayer`) 판별에 쓰이는 데이터/상태 구성 | 플레이어와 적·보스가 발사하는 투사체의 이동 속도, 수명, 피아 구분, 콘솔 문자/색상을 가볍게 표현하기 위해 분리했습니다. |
| `ActiveHitbox` | 클래스 | `Polygon` (`SATPolygon`), `Damage`, `Knockback`, `LaunchUp`, `FromPlayer`, `Life` | `ActiveHitbox(polygon, damage, knockback, fromPlayer, life=0.14f, launchUp=false)` | 공격 프레임 동안만 유지되는 판정 영역(`SATPolygon`)과 데미지·넉백·띄우기(`LaunchUp`) 속성을 별도 객체로 두어 다단/공중/강공격 판정을 통일했습니다. |
| `SpriteAnimator` & `SpriteAnimation` | 클래스 | `SpriteAnimator`: `CurrentName`, `IsFinished`, `_animations`, `_timer`, `_frameIndex` / `SpriteAnimation`: `Name`, `FrameDuration`, `Loop`, `Frames` | `SpriteAnimator`: `AddAnimation(anim)`, `Play(name, restart)`, `Update(deltaTime)`, `GetCurrentFrame()` / `SpriteAnimation`: `SpriteAnimation(name, frames, duration, loop)` | 애니메이션 클립 데이터(`SpriteAnimation`)와 재생 상태/프레임 타이머(`SpriteAnimator`)를 분리해 캐릭터·적·보스가 각자 독립된 클립 세트를 재생할 수 있게 했습니다. |
| `Particle` & `FloatingText` | 클래스 | `Particle`: `Position`, `Velocity`, `Life`, `MaxLife`, `Glyph`, `Color` / `FloatingText`: `Position`, `Text`, `Life`, `Color` | 수명(`Life`)과 위치 이동에 따른 소멸·렌더링 표현 | 타격 파편 파티클과 숫자/상태 플로팅 텍스트를 수명이 짧은 시각 효과 개체로 묶어 `GameJuiceManager`에서 일괄 갱신·출력하기 위함입니다. |
| `SATPolygon` | 클래스 | `Vertices` (`Vector2[]`) | `SATPolygon(vertices)`, `CreateBox(center, w, h, angleRad)`, `GetAxes()`, `Project(axis)`, `CheckCollision(a, b, out mtv)` | 분리축 정리(SAT) 기반 다각형 생성, 축 추출, 투영, 충돌 판정 및 최소 관통 벡터(MTV) 계산을 독립된 충돌 모듈로 분리했습니다. |
| `Vector2` | 구조체 | `X`, `Y`, `Zero`, `Length`, `Normalized` | `Vector2(x, y)`, `Dot(a, b)`, `Rotate(radians)`, 연산자(`+`, `-`, `*`) | 2D 좌표·속도·벡터 연산을 힙 할당 없이 값 타입(`struct`)으로 빠르게 계산하기 위해 구조체로 정의했습니다. |
| `Game Enums` (`GameState`, `PlatformKind`, `EnemyType`, `EnemyActionState`, `TalosState`) | 열거형 | `GameState`(`Title`, `Playing`, `Paused`, `GameOver`, `Victory`), `PlatformKind`(`Solid`, `OneWay`, `Moving`, `Crumbling`, `Gate`), `EnemyType`(`Guardian`, `Harpy`), `EnemyActionState`(`Chase`, `Windup`, `Attack`, `Recover`, `Staggered`), `TalosState`(`Idle`, `SlamWindup`, `SlamActive`, `SlamRecover`, `DashWindup`, `DashActive`, `DashRecover`, `ShockwaveWindup`, `ShockwaveActive`, `CoreExposed`, `Dead`) | 상태 값 및 유형 식별 | 문자열 비교나 매직 넘버 대신 상태와 종류를 명확한 열거형으로 표현해 오타와 상태 전이 실수를 줄이기 위함입니다. |

### 2-3. 관계 설명

| 관계 | 종류 | 설명 |
| --- | --- | --- |
| `Program` → `GameEngine` | 사용 | 진입점(`Main`)에서 `GameEngine` 인스턴스를 생성하고 `Run()`을 호출해 게임 루프를 실행합니다. |
| `GameEngine` → `ConsoleRenderer` | 포함 | `GameEngine`이 `58x28` 논리 해상도 기반의 `ConsoleRenderer`를 내부 필드로 소유하며 프레임 버퍼를 지우고 스왑합니다. |
| `GameEngine` → `GameJuiceManager` | 포함 | `GameEngine`이 `GameJuiceManager`를 소유하며 타격 시 히트스톱·화면 흔들림·파티클·플로팅 텍스트를 트리거하고 갱신·렌더링합니다. |
| `GameEngine` → `InputManager` | 사용 | 매 프레임 `InputManager.Update(dt)`를 호출하고 키 입력(`IsKeyDown`, `IsKeyPressed`)을 조회해 이동·점프·공중 좌우 이동·대시·회피·공격·메뉴 조작을 처리합니다. |
| `GameEngine` → `Player` | 포함 | `GameEngine`이 플레이어 개체 1개를 소유하며 이동, 공중 조작, 에너지/체력 관리, 체크포인트 복귀 및 렌더링을 담당합니다. |
| `GameEngine` → `TalosBoss` | 포함 | `GameEngine`이 보스 개체 `TalosBoss`를 소유하며 페이즈 및 패턴 상태에 따라 갱신하고 전투 판정과 렌더링을 수행합니다. |
| `GameEngine` → `Enemy` | 포함 | `GameEngine`이 `_enemies` 리스트로 다수의 적(`Guardian`, `Harpy`)을 보유하고 웨이브 진행과 AI·피격 처리를 수행합니다. |
| `GameEngine` → `Platform` | 포함 | `GameEngine`이 `_platforms` 및 `_waveGates` 리스트로 발판과 게이트를 보유하며 이동·붕괴 갱신 및 지형 충돌을 처리합니다. |
| `GameJuiceManager` → `Particle` | 포함 | `GameJuiceManager`가 `_particles` 리스트를 소유해 생성·이동·수명 감쇠·렌더링을 관리합니다. |
| `GameJuiceManager` → `FloatingText` | 포함 | `GameJuiceManager`가 `_floatingTexts` 리스트를 소유해 생성·상승 이동·수명 감쇠·렌더링을 관리합니다. |
| `Player` / `Enemy` / `TalosBoss` → `SpriteAnimator` | 포함 | 각 캐릭터/적/보스가 자체 `SpriteAnimator`를 소유해 현재 행동 상태에 맞는 애니메이션 클립을 재생하고 프레임을 갱신합니다. |
| `SpriteAnimator` → `SpriteAnimation` | 포함 | `SpriteAnimator`가 이름별 `SpriteAnimation` 클립 컬렉션을 보유하고 프레임 시간과 루프 여부에 따라 현재 프레임을 선택합니다. |
| `GameEngine` / `ActiveHitbox` → `SATPolygon` | 사용 | 히트박스 판정 및 다각형 충돌 검사 시 `SATPolygon`을 생성하고 `CheckCollision`으로 겹침 및 MTV를 계산합니다. |

### 2-4. 설계 판단

- **추상 클래스로 만든 것과 이유:** 별도의 추상 클래스(`abstract class`)는 두지 않았습니다. `Player`, `Enemy`, `TalosBoss`는 모두 위치/속도/애니메이터 같은 요소를 가지지만 체력·크기·행동 상태 머신·패턴 규칙이 서로 달라 공통 베이스를 억지로 두기보다 각 엔티티의 특성과 `GameEngine`의 갱신 로직을 명확히 유지하는 편이 단순했기 때문입니다.
- **인터페이스로 만든 것과 이유:** 별도의 인터페이스를 두지 않았습니다. 소규모 커스텀 콘솔 엔진 구조에서 구현체를 여럿 갈아 끼우는 플러그인/확장 지점보다 직관적인 상태 갱신과 버퍼 렌더링 파이프라인이 우선이었기 때문입니다.
- **고민했지만 따로 만들지 않은 클래스와 이유:**
  - **별도의 `Scene` / `Stage` 매니저 클래스:** 타이틀(`Title`), 진행(`Playing`), 일시정지(`Paused`), 결과(`GameOver`, `Victory`) 흐름과 6개 스테이지/웨이브 구성이 하나의 연속된 런(`Run`)과 체크포인트·게이트 구조로 이어지므로 별도 씬/스테이지 클래스로 쪼개기보다 `GameEngine` 내부 상태와 스테이지 빌더/웨이브 갱신 메서드로 통합했습니다.
  - **별도의 `PhysicsEngine` / `CollisionSystem` 클래스:** 2D 액션 플랫포머의 지형/발판(`OneWay`, `Moving`, `Crumbling`, `Gate`) 처리와 전투 히트박스 판정이 플레이어·적·보스·투사체 상태와 강하게 맞물려 있어, 다각형 충돌 수학은 `SATPolygon`에 두고 전체 물리/전투 오케스트레이션은 `GameEngine`에서 직접 제어하도록 구성했습니다.

---

## 3. 자료구조와 알고리즘

<!-- 항목이 더 있으면 ① 블록을 통째로 복사해 번호와 그림 파일 이름(ds-3.png, algo-3.png …)을 바꿉니다. -->

### 3-1. 자료구조

#### ① `List<T>` (동적 배열) — 웨이브 적, 지형 발판, 투사체, 히트박스 및 게임 쥬스 효과 관리

![자료구조 1](images/ds-1.svg)

*그림 3. (그림 설명)*

- **담는 것:** 적 개체(_enemies), 이동/붕괴/단방향/게이트 발판(_platforms, _waveGates), 투사체(_projectiles), 활성 타격 판정(_hitboxes), 파티클(_particles), 플로팅 텍스트(_floatingTexts)
- **쓰는 클래스:** GameEngine, GameJuiceManager
- **고른 이유:** 고정 크기 배열(T[])과 달리 스테이지 진행과 전투 중 적 처치, 투사체·히트박스 생성/만료, 게임 쥬스 파티클 생성에 따라 개체 수가 수시로 변하므로 크기 조정이 가능한 List<T>가 적합합니다. 또한 LinkedList<T>보다 메모리 연속성이 좋고 인덱스 순회가 빨라 델타 타임 기반 업데이트와 충돌/렌더링 루프에서 유리합니다.
- **주요 연산과 시간 복잡도:** 인덱스 조회(list[i]): $O(1)$끝 요소 추가(Add): 분할 상환 $O(1)$ (용량 확장 시 $O(n)$)만료/소멸 요소 제거(RemoveAll): $O(n)$전체 요소 순회(업데이트·충돌·렌더링): $O(n)$

```csharp
private readonly List<Enemy> _enemies = new();
private readonly List<Platform> _platforms = new();
private readonly List<Projectile> _projectiles = new();
private readonly List<ActiveHitbox> _hitboxes = new();

_hitboxes.RemoveAll(h => h.Life <= 0f);
_projectiles.RemoveAll(p => p.Life <= 0f);

```

#### ② Dictionary<string, SpriteAnimation> — 상태 문자열 키 기반 스프라이트 애니메이션 클립 관리

![자료구조 2](images/ds-2.svg)

*그림 4. (그림 설명)*

- **담는 것:** 애니메이션 상태 이름("idle", "run", "jump", "fall", "dash", "dodge", "attack1", "slam_windup", "core_exposed" 등)과 각 상태의 프레임 배열·프레임 간격·루프 여부를 담은 SpriteAnimation
- **쓰는 클래스:** SpriteAnimator (Player, Enemy, TalosBoss가 보유)
- **고른 이유:** 이동(A/D), 점프 중 좌우 이동(Space + A/D), 대시·회피, 공격, 보스 패턴 전환 시 현재 상태 이름으로 애니메이션 클립을 찾아야 하므로, 리스트를 순차 탐색(O(n))하는 것보다 해시 기반 조회(O(1))가 빠르고 코드도 간결합니다.
- **주요 연산과 시간 복잡도:** 클립 등록(AddAnimation): 평균 $O(1)$ (최악 $O(n)$)상태 클립 조회(Play / TryGetValue): 평균 $O(1)$ (최악 $O(n)$)

### 3-2. 알고리즘

#### ① SAT (분리축 정리, Separating Axis Theorem) 충돌 판정 — 두 다각형 충돌 영역의 겹침 여부 및 밀어낼 최소 관통 벡터(MTV) 계산

![알고리즘 1](images/algo-1.svg)

*그림 5. (그림 설명)*

- **문제:** 공격 히트박스(ActiveHitbox)와 적(Enemy), 보스(TalosBoss), 플레이어(Player) 영역이 서로 겹치는지 판정하고, 충돌 시 밀어낼 방향과 깊이(mtv)를 구해야 할 때 사용합니다.
- **단계:**
  1. 두 다각형(SATPolygon a, SATPolygon b)의 각 변에 수직인 단위 법선 축(GetAxes())을 구합니다.
  2. 각 축마다 두 다각형의 꼭짓점을 내적(Project(axis))해 [min, max] 투영 구간을 계산합니다.
  3. 한 축이라도 두 구간이 떨어져 있으면(maxA < minB 또는 maxB < minA) 충돌하지 않은 것으로 즉시 종료하고, 모든 축에서 겹치면 겹침 길이가 가장 짧은 축과 방향을 기준으로 최소 관통 벡터(mtv)를 구합니다.
- **쓰는 곳 (클래스 · 메서드):** SATPolygon (CreateBox, GetAxes, Project, CheckCollision), GameEngine (UpdateCombat)
- **시간 복잡도:** $O(V_a + V_b)$ — 꼭짓점 수에 비례하며, 4꼭짓점 박스 기준 검사 축 수가 적어 빠르게 동작합니다.

```csharp
public static bool CheckCollision(SATPolygon a, SATPolygon b, out Vector2 mtv)
{
    mtv = Vector2.Zero;
    float minOverlap = float.MaxValue;
    Vector2 smallestAxis = Vector2.Zero;

    foreach (Vector2 axis in GetCandidateAxes(a, b))
    {
        (float minA, float maxA) = a.Project(axis);
        (float minB, float maxB) = b.Project(axis);

        if (maxA < minB || maxB < minA)
            return false;

        float overlap = MathF.Min(maxA, maxB) - MathF.Max(minA, minB);
        if (overlap < minOverlap)
        {
            minOverlap = overlap;
            smallestAxis = axis;
        }
    }

    Vector2 dir = b.GetCenter() - a.GetCenter();
    if (Vector2.Dot(dir, smallestAxis) < 0f)
        smallestAxis = smallestAxis * -1f;

    mtv = smallestAxis * minOverlap;
    return true;
}
```

#### ② 델타 타임(Delta Time) 기반 반-오일러 적분 및 타이머·연출 갱신 — 프레임 속도와 무관한 일정한 물리 이동, 상태 타이머, 게임 쥬스 진행

![알고리즘 2](images/algo-2.svg)

*그림 6. (그림 설명)*

- **문제:** 콘솔 렌더링 프레임 속도가 달라지더라도 플레이어 점프·공중 좌우 이동·대시·활공, 적/보스 패턴 타이머, 스프라이트 프레임 전환, 게임 쥬스(Hitstop, 화면 흔들림, 파티클, 플로팅 텍스트)가 일정한 시간 기준으로 동작하게 만들어야 할 때 사용합니다.
- **단계:**
  1. 이전 프레임 이후 경과 시간(dt)을 계산하고, 비정상적인 튐 방지를 위해 최대값으로 제한(클램프)합니다.
  2. GameJuiceManager에서 히트스톱(HitstopTimer)과 화면 흔들림(_shakeTimer)을 갱신하며, 히트스톱 중에는 게임플레이 로직 진행을 일시 멈춥니다.
  3. 남은 시간(dt)을 곱해 중력·가속도로 속도를 갱신한 뒤 속도로 위치를 이동(pos += vel * dt)시키고, 각종 쿨다운·무적·콤보·애니메이션·파티클 타이머를 차감합니다.
- **쓰는 곳 (클래스 · 메서드):** GameEngine (Run, UpdatePlaying, UpdatePlayer, MoveAndCollidePlayer, UpdateEnemies, UpdateBoss), GameJuiceManager (Update), SpriteAnimator (Update)
- **시간 복잡도:** O(E+P+H+F) — 활성 적(E), 투사체(P), 히트박스(H), 파티클·플로팅 텍스트(F) 등 갱신 대상 개체 수에 선형 비례합니다.

### 3-3. 한눈에 정리

| 이름 | 구분 | 쓰는 곳 | 시간 복잡도 | 한 줄 이유 |
| --- | --- | --- | --- | --- |
| | 자료구조 | | | |
| | 알고리즘 | | | |

---

## 4. 참고 자료

- 그림 1: (캡처한 곳 / 이미지 출처)
- (참고한 글 · 영상 · 문서)
