# Memory.md

프로젝트 작업 메모리. 현재 시스템 상태, 확정 규칙, 미해결 이슈, 작업 기록(최신순)을 담는다.
마지막 정리: 2026-12-09 (미해결 이슈를 실제 파일과 대조해 해결 표시, 보스 Floor_3 배치 반영)

---

## 미해결 이슈 (2026-11-16 재검토, 해결되면 이 목록에서 삭제)

### 건희
- [중간] 멀티 호스트에서 단검 장착 시 공격 불가 (12.11 QA). 에디터 싱글(Fusion 호스트) 단검으로는 재현 안 됨. 참가자가 들어온 뒤인지, 층 이동/사망/부활 직후인지 등 발생 조건 확인 필요
- [중간] (해결, 12.11: 나가는 문 도착 지점이 집 벽 콜라이더 안이었음, 아래 작업 기록 참고) 집에서 나온 뒤 이동 불가 (12.11 QA). 에디터 싱글에서 이어하기(집 안 시작) 후 나가는 문으로는 재현 안 됨(나가는 문 도착 지점은 NavMesh 에서 1.4m 떨어져 있지만 경로 계산 정상). 멀티 참가자인지 등 조건 확인 필요
- [중간] 2층 입구 단차에서 몬스터 공격 문제 (12.11 QA). 몬스터 사거리, 인식, 피해 판정은 이미 높이를 뺀 거리라 원인 미확정. 정확한 위치 확인 필요 (플레이어 쪽 판정은 12.11 수정)
- [낮음] Fire, Darkness, Earth 는 공격 사거리(1)가 짧아 콜라이더를 모델 크기만큼 키우면 몸이 먼저 부딪혀 공격 거리에 못 들어옴. 반지름을 키우려면 Monster 테이블 사거리 조정이 먼저 필요 (기획자 확인, 12.11 반지름은 그대로 두고 중심만 맞춤)
- [중간] (해결, 12.09 확인: Hit Interval 0.15, Player 와 PlayerAvatar 의 WeaponHolder_L 연결, 휘두르기 이펙트 3개 연결. 타격 이펙트 3칸만 비어 있음) 단검 3연타 프리팹 설정 필요 (12.08): Player 프리팹 HitboxSystem Dagger Hit Interval 0.08 에서 0.15 로, Player 와 PlayerAvatar 프리팹 LeftHand 아래 WeaponHolder_L 만들어 Weapon Holder Left 칸 연결. 공격 이펙트 프리팹 연결(타격 이펙트는 프리팹 받은 뒤)
- [중간] QA 1번: 스테이지에서 죽지 않고 마을 복귀 시 인벤토리 아이템 아이콘이 안 보임 (12.08). 에디터에서 1층, 2층 복귀와 상점 인벤토리로는 재현 안 됨. 빌드/멀티/복귀 방법 등 재현 조건 확인 필요
- [중간] (해결, 12.09 확인: 세 무기 오버라이드에 Run01_Forward 와 무기별 Idle, Attack 지정) 플레이어 Run, Attack 클립 교체 예정 (2026-11-16 결정)
  - Run: 골반이 평균 14도 틀어진 채(-32~0도) 뛰고 상체는 정면을 봐서, 사선으로 뛰고 상하체가 분리돼 보인다.
  - Attack: 휘두르는 동안 골반과 어깨가 반대로 돈다 (골반 -50도일 때 어깨 +31도).
  - 두 클립 모두 원본 뼈대(클립 FBX 자체)에서도 같은 값이라 모델, Avatar, 애니메이터 구성 문제가 아니다. Idle, Walk 는 정상 범위다.
  - 교체 전 임시 보정이 필요하면 Run 은 Root Transform Rotation Offset -15 로 다리를 정면에 맞출 수 있다 (상체는 18도 돌아감).
- [중간] (해결, 12.09 확인: 부착과 MT_Dissolve_Nomarl 연결) 사망 디졸브 설정: Player 프리팹에 PlayerDeathDissolve 부착과 디졸브 머티리얼 연결이 필요하다. 상대 화면의 분신은 기존대로 바로 숨겨진다.
- [낮음] G 드롭 제외 대상
  - Prefab3D 가 없는 아이템이 13종 있다: 열쇠 8종, 초기화 주문서, 기본 단검 W-001-1, 기본 창 W-003-1 등.
  - 이 아이템들과 퀘스트 아이템(열쇠)을 G 드롭에서 어떻게 처리할지 정한다.
- [낮음] 각인 결과 자동 저장 누락 (해결, 12.03 확인: InscriptionMasterSystem 각인/초기화 성공 시, BlacksmithSystem 강화 결과 후 SaveSystem.Save 호출)
  - SaveSystem 헤더에는 "강화/각인 결과" 라고 적혀 있지만, 각인 쪽(InscriptionMasterSystem, RuneInscriptionSystem)에서는 Save 를 호출하지 않는다.
  - InscriptionMasterSystem 은 김보민 파일이므로 전달이 필요하다.
- [높음] (해결, 12.09 확인: 연결됨) GameCore 프리팹 ItemDataRegistry 의 Localization Table Json 칸에 Assets/Planning/Localization.json 연결 필요 (11.30). 비어 있으면 빌드에서 아이템 이름이 영문으로 나온다.
- [중간] 11.30 작업 플레이 확인 필요: 땅 4세트 기절 이펙트(싱글, 2인), 몬스터 사망 시 정지와 콜라이더 해제, 열쇠 획득 문구와 줄기 열기(싱글, 2인), 던전 종료 후 이어하기 시 열쇠 유지, 툴팁 한글 이름
- [중간] (해결, 12.09 확인: 연결됨, 플레이에서 적 VFX_Head 에 생성 확인) Player 프리팹 SetEffectController 의 Prefab Stun VFX 칸에 VFX_StunStars 연결 필요 (11.30)
- [중간] (해결, 12.09 확인: Floor_3 보스 머리 3개 animator 연결, 좌우 머리 tongue.004/Mouth 를 trMouth 로 연결. 가운데 머리는 투사체가 없어 비워 둠) BossTest 씬 보스 머리 3개의 animator, trMouth 칸이 비어 있다 (11.30 새 모델 연결 후). Attack, Die 트리거와 투사체 시작 위치가 동작하지 않는다.
- [높음] (해결, 12.09 확인: 연결됨) GameCore 프리팹 ItemDataRegistry 의 Monster Table Json 칸에 Assets/Planning/Monster.json 연결 필요 (12.01). 비어 있으면 빌드에서 몬스터 AI 가 꺼진다.
- [높음] (해결, 12.09 확인: 연결됨) GameCore 프리팹 ItemDataRegistry 의 Drop Table Json 칸에 Assets/Planning/Drop.json 연결 필요 (12.03). 비어 있으면 빌드에서 몬스터가 아이템과 자원을 떨어뜨리지 않는다 (에디터는 파일에서 직접 읽음).
- [중간] (해결, 12.09 정건희 확인: 드롭 적용 완료) 12.03 드롭 테이블 전환 확인 필요: 컴파일, Tools/테이블 변환 실행 시 오류 없음, 1_1 처치 시 아이템과 달란, 자원 몬스터 처치 시 자원 1~2개, 보스 머리 처치 시 오류 로그 없음
- [낮음] EnemyFacePlayer 의 faceWhileAttacking 이 켜져 있으면 Attack 중 몸이 플레이어를 따라 돈다. 판정은 공격 준비 때 고정한 방향이라 끄는 것이 문서와 맞다 (김보민 확인).
- [중간] (해결, 12.09 확인: 세 오버라이드 지정, 걷기는 공통 Walk) 무기별 클립(Idle, Walk, Run, Attack)을 Unity 에 넣은 뒤 Player_Dagger, Player_Sword, Player_Spear 의 해당 칸에 지정 필요 (12.01).
- [높음] (해결, 12.09 확인: 연결됨) GameCore 프리팹 ItemDataRegistry 의 Boss Table Json 칸에 Assets/Planning/Boss.json 연결 필요 (12.07). 비어 있으면 빌드에서 보스가 테이블 대신 인스펙터 값을 쓴다 (에디터는 파일에서 직접 읽음).
- [중간] (해결, 12.09: Die 모션을 쓰지 않기로 해 BossHead 의 Die 트리거 호출 제거, startDelay 0) 보스 가운데 머리 Die 상태에 클립이 없고 머리 animator 칸도 비어 있어 BossHeadDeathEffect Start Delay 는 0 (12.01). Die 클립이 들어오면 그 길이로 설정, endingDelay(5초)도 다시 확인.
- [중간] (12.09 확인: Floor_3 가운데 머리는 석화 머티리얼을 MT_Petrification_Main_Tongue 하나로 지정, MT_Petrification_Main_Crown 짝은 미연결. 왕관 부분 석화 모습 확인 필요) 보스 가운데 머리 석화: 기본 MT_Petrification 의 Stone Texture 가 아직 비어 있고(돌 부분이 흰색), 만들어 둔 MT_Petrification_Main_Crown, Main_Tongue 이 BossTest 가운데 머리의 petrifyMaterialOverrides 에 연결되지 않았다. 좌우 머리는 MT_Petrification _Sub 로 정상 (배정우 전달, 12.01)
- [낮음] (해결, 12.09 확인: VFX_Head 있음) Enemy_Earth 프리팹에 VFX_Head 소켓이 없다 (기절 이펙트가 루트 위치에 붙음, VFX 담당 전달)
- [중간] 던전에서 게임을 나가면 열쇠가 유지되지 않는다 (12.09 정건희 플레이 중 발견). 에디터에서 Floor_3 열쇠 획득, GoToTitle, ContinueGame 순서로는 재현 안 됨(저장 파일 floorKeys 와 이어하기 후 목록 모두 유지). 나간 방법(타이틀로, 게임 종료, 강제 종료), 싱글/멀티, 열쇠를 얻은 방법(처치, 주운 아이템), 증상(줄기가 안 열림, 표시 없음) 확인 필요. 파티 열쇠 목록을 보여 주는 정식 UI 는 아직 없음
- [낮음] 3층 거미(Enemy_Normal(3_1)) VFX_Head 가 루트보다 약 0.3m 위라 기절 별이 몸에 가려 잘 안 보임 (12.09, VFX 또는 모델 담당 확인)
- [중간] 어둠 4세트 부활 이펙트 프리팹: SetEffectController 의 Prefab Revive VFX 칸이 비어 있음 (12.09, VFX 담당에게서 받으면 연결)

### 김보민 (2026-10-19 수정 요청 전달, 12.03 확인 결과 전부 해결)
- (해결) 모든 씬 InventorySystem 의 `droppedItemPrefab`: Town, Floor_1~3 모두 DroppedItem.prefab 연결됨
- (해결) 상점/학자/창고와 같이 열린 상태에서 G 드롭 차단 (11.16 main 병합분)
- (해결) 퀵슬롯: 초기화 주문서 등록 차단, 등급별 물약 구분(UseConsumableByData), 씬 이동 시 등록 유지, Floor_3 퀵슬롯 있음
- (해결) Title 씬 KeySettingUI 의 `Move` 슬롯: 메뉴 Yggdrasil/키 설정 이동키 칸 지우기 (12.01, 씬 저장 필요)
- (해결) [영혼] 스택 UI: HUDManager 체력 바 위 표시 (12.01)
- (해결) BlacksmithSystem 미리보기 배율: GameTables.AttackMultipliers, SpeedMultipliers 사용
- (해결) 멀티 안내(관전, 층 이동, 전원 사망) 정식 UI: KeyNoticeUI 카드로 표시 (12.03, NetworkPlayerAvatar.OnNotice)

### 씬 공통
- Floor_3 NavMesh: 11.04 에 재베이크했다(NavMesh 에셋 있음). 3층 맵 작업이 끝나면 다시 베이크한다.
- 11.25 에 모든 브랜치를 main 에 병합했다. multi 의 멀티/세트 효과/저장 작업도 main 에 있다.

---

## 프로젝트 환경
- 엔진: Unity 6000.3.10f1
- 렌더 파이프라인: URP 17.3 (GraphicsSettings 에 URP 에셋 지정)
  - 보스 연출 코드도 `_BaseColor` (URP Lit) 기준이다.
- 입력: New Input System (PlayerInputActions.inputactions, Assets/Programming/Input)
- 길찾기: AI Navigation (NavMeshSurface). 베이크된 씬: Town, Floor_1, Floor_2, BossTest
- 빌드 씬 순서: Title, Town, Floor_1, Floor_2, Floor_3, Ending (12.09 확인)
  - BossTest 는 보스 단독 테스트 씬 (Floor_4_Boss 에서 이름 변경)
- 레포: github.com/NeedhogProject/5G_Yggdrasil (옛 이름 Programming)
- 멀티: Photon Fusion 2.1.4
- 브랜치 (2026-11-25 재구성): main(통합, 파트 브랜치에서 병합만), Planning, Programming/GamePlay(건희), Programming/UI(김보민), Art/Modeling, Art/VFX
- 폴더 (2026-11-25 재배치)
  - Programming: Scripts, Editor, Input, Data(ScriptableObject 에셋), Prefabs(게임 프리팹), TestScenes(BossTest, SampleScene), UI(Images, Prefabs)
  - Art/ModelingRigging: Models, Animation, Materials, Textures, Prefabs(Tree, Rock, Items), Environment(루트에 흩어졌던 환경 에셋, SceneData)
  - Art/VFX: Fog Particles, Dissolve, Materials(보스 장판 표시)
  - Planning: JSON 수치 테이블 (예정, 폴더 바로 아래에 둔다)
  - 공용: Scenes(빌드 씬 5개와 씬별 베이크 데이터만). 그대로 둠: Resources, Settings, Photon, TextMesh Pro
  - 레포 루트 Build: 빌드 출력용. 안의 결과물은 gitignore 대상

## 담당
- 건희: 플레이어/전투, 인벤토리/아이템/장비, 유물, 세이브, 스테이지 전환, 적 AI, 보스(10.14부터 다시 담당), 멀티
- 김보민: UI/Canvas, 상점, 집/창고, 3스테이지 씬(임포트, 콜라이더), 퀵슬롯, 대장장이/강화 UI, 툴팁, 키 설정 UI
- 김보민 파일 수정은 직접 고치지 않고 전달한다. 대상: BlacksmithSystem, EnhancementSystem, UIItemTooltip, KeySettingUI 씬 오브젝트
- 사운드는 별도 팀원 담당
- Memory.md 는 건희와 김보민이 함께 갱신한다 (2026-12-01 결정). 작업 기록은 최신순으로 쓰고, 김보민 항목은 제목에 (김보민)을 붙인다.

---

## 현재 시스템 요약 (2026-10-18 코드 기준)

### 1. 핵심 인프라와 영속 단위
- DontDestroyOnLoad 대상
  - 상시 유지: GameManager(GameCore), AudioManager, InputReader, KeyBindingManager, PauseMenuManager, PersistentCanvas, ItemDataRegistry
  - 플레이어 단위: PlayerController(Player), InventorySystem(Inventory_Canvas), ResourceInventory
- HUD_Canvas(HUDManager, QuickSlotSystem)는 씬마다 따로 있다. HUDManager 는 PlayerStats 가 바뀌면 자동으로 다시 연결한다.
- 플레이어 단위 오브젝트는 씬마다 배치되어 있다.
  - 첫 씬의 것이 영속되고, 이후 씬의 것은 싱글턴 가드가 스스로 파괴한다.
  - 부모가 있으면 Awake 에서 루트로 분리한다(DDOL 은 루트에만 동작).
- GameManager.DestroyPersistentPlayerObjects (새 게임, 이어하기, 타이틀 복귀)는 반드시 DestroyImmediate 를 쓴다.
- GameManager 씬 로드 규칙
  - 로드 중에는 중복 로드 요청을 차단한다(마을 씬 중복 로드 시 NPC 싱글턴 자기 파괴 방지).
  - 빌드에 없는 씬은 먼저 확인한다.
  - EventSystem 이 없는 씬에는 자동으로 생성한다.
- 게임 흐름: 타이틀, 마을, 던전 1~3층(3층은 최하층 + 보스 구역), 엔딩. 4층은 제거됐다.
- 스폰/카메라 지점 오브젝트 이름: Spawn_TownCenter, Spawn_DungeonStart, Spawn_House, HouseCameraPoint
  - 영속 플레이어는 이전 씬 위치를 들고 오므로 씬마다 스폰 지점이 필요하다.

### 2. 플레이어
- 이동: 우클릭 탭이면 클릭 지점, 홀드면 커서 지점을 계속 갱신하며 NavMesh 경로로 이동한다.
  - NavMeshAgent 대신 NavMesh.CalculatePath 로 경로만 계산하고, 기존 Rigidbody 속도로 코너를 따라간다.
  - 텔레포트 감지: 한 프레임에 3m 이상 이동하면 경로를 폐기한다.
  - 막힘 감지: 거의 못 움직이면 경로를 폐기하고 같은 목적지를 재요청하지 않는다(제자리 걷기 방지).
  - 커서 근처에 NavMesh 가 없으면 커서 방향으로 갈 수 있는 끝 지점을 목적지로 쓴다.
- 회전: 이동 중에는 진행 방향, 공격 시작 순간에만 커서 방향, 공격 중에는 고정한다.
- 달리기: Shift 홀드, 정신력 소모
- 공격
  - 시작하면 이동을 정지한다.
  - 경직(WeaponData.AttackLockTime)이 끝난 뒤 이동 입력이 들어오면 공격 모션을 캔슬한다.
  - 단검은 다단히트가 끝나기 전에 캔슬되지 않게 최소 경직을 보장한다.
- 판정(HitboxSystem, Player/HitboxChild 자식 오브젝트)
  - 리치/너비는 장착 무기 WeaponData(Reach, AttackWidth) 값을 쓴다.
  - 장검은 Reach 를 부채꼴 반경으로 쓰고, 각도는 인스펙터 swordAngle 값이다.
  - 판정 대상은 적과 자원 노드만이다.
  - 높이 판정은 콜라이더에서 플레이어 높이에 가장 가까운 점을 기준으로 한다(큰 적 누락 방지).
- 공격속도: WeaponInstance.FinalAttackSpeed (무기 에셋 값에 강화 배율 반영)
- 외부 배율: PlayerController/PlayerCombat 의 외부 이동속도/공격속도 배율 (보스 장판에서 설정)
- 낭떠러지 차단과 낙하 복귀
  - 진행 방향 앞에 지면이 없으면 축별로 걸러 가장자리를 따라 미끄러진다.
  - Y < fallYThreshold 이면 마지막 안전 위치로 복귀한다.
  - groundLayer 를 Ground 로 좁혀야 한다. 기본값 Everything 이면 허공도 지면으로 잡힌다.
- 정신력 패널티
  - 공격력, 방어력, 이동속도만 감소한다(받는 피해 직접 증가는 없음).
  - 강도는 PlayerStats 인스펙터 3필드로 조정한다.
- 사망
  - 장착 장비, 인벤토리, 각인 재료를 전부 잃는다.
  - 다시하기를 누르면 집(Spawn_House)에서 부활하고, 기본 무기를 재지급하며, 카메라는 바로 추적한다.
  - 사망 연출은 PlayerDeathDissolve(몬스터 처치와 같은 디졸브)이고, 부활할 때 원래 머티리얼로 되돌린다.
- Animator 파라미터(코드 기준): Speed(Float), IsSprinting(Bool), Attack(Trigger)
  - 공격 모션은 Base Layer 의 Attack 스테이트다 (UpperBody 레이어와 아바타 마스크는 11.16 에 제거). Any State 에서 Attack 트리거로 들어가고, 끝나면 Idle 로, 캔슬되어 이동을 시작하면(Speed 0.1 초과) Walk 로 전환한다.
- UI 가 열린 동안 이동 잠금: PlayerInteractionLock(김보민)이 인스펙터 패널 목록을 보고 PlayerController.enabled 를 끈다.

### 3. 적과 던전
- EnemyAI
  - NavMeshAgent 로 이동한다. Rigidbody 는 실행 시 Kinematic 으로 바꿔 플레이어를 밀지 않는다.
  - 공격 범위 안쪽에서 정지하고, 공격 상태에 들어가면 velocity 를 0 으로 만든다.
- 적 공격: 공격 범위 안에서 쿨다운마다 즉시 피해를 준다. 공격 모션과 타이밍은 팀원 담당으로 미완이다.
- 방어 공식(플레이어와 적 동일): 방어력 1당 피해 0.05% 감소. 100 이면 5%, 상한 95%. 기본 방어력 100.
- 달란: 처치 즉시 지급(EnemyBase.GrantGold, 프리팹별 확률/범위)에 유물 달란 비율을 반영한다. 상한 999999.
- 스폰
  - SpawnPoint.spawnCount 로 포인트당 여러 마리를 스폰한다.
  - 층 필터(IsAvailableOnFloor)를 적용한다.
  - GameManager.HandleSceneLoaded 첫 줄에서 SyncFloor 를 호출한다.
- 열쇠 배정
  - 층에 들어오면 열쇠를 섞어 대기열에 넣는다.
  - 열쇠 스폰 포인트에서 처음 나온 1마리에게 AssignKey 로 배정한다.
  - 한 번 배정한 열쇠는 재배정하지 않는다.
- 줄기
  - 1층은 열쇠를 삽입해 2층으로 하강만 한다.
  - 2층은 E키로 위/아래 선택창을 열고, 아래를 선택할 때만 열쇠를 확인한다.
  - 3층은 UpOnly 이며 열쇠 없이 2층으로 올라간다.
- DungeonDifficultyScaler: 1~3층 일반 몬스터 표와 3층 보스 배율(bossHealthMult, bossAttackMult)을 따로 둔다.
- BossZoneBGM: 3층 보스 구역 트리거에 들어가면 보스 BGM, 나오면 층 BGM 으로 바꾼다.

### 4. 보스 (3층 보스 구역, 머리 3개)
- BossNidhogg 는 전투 단계와 모든 보스전 수치를 관리한다. 수치는 Boss 테이블(Tables/Boss.xlsx, Id/설명/값 형식)을 Awake 에서 적용하고, 행이 없으면 인스펙터 값을 쓴다. 비율은 % 로 입력하고 피해량, 체력은 3층 배율 적용 전 값이다.
  - 단계: 전투 시작, 한쪽 머리 파괴, 그로기, 중앙 최종전, 사망, 엔딩
- BossHead 는 머리마다 BossPlayerZone(트리거)에 플레이어가 있을 때 공격한다.
  - 공격 간격은 AttackReady 시작 간 최소 간격(왼 6초, 오 8초, 가운데 5초, 최종전 3초)이고, 후딜레이(Recovery)가 끝나야 다음 공격을 한다.
  - 왼쪽: AttackReady 때 고정한 대상 위치로 투사체(BossProjectile)를 쏘고, 첫 발 후 1회 판정(25%)으로 대상 주변에 0.8초 예고 후 한 발 더 쏜다. 착탄 자리에 위험 지대(3초, 초당 10)를 남긴다.
  - 오른쪽: 대상 주변과 보스 주변 두 지점에 1초 예고 후 투사체 2발을 쏘고, 착탄 자리에 이동속도 감소 장판과 공격속도 감소 장판(BossGroundField)을 설치한다. 최대 개수(이동 2, 공격 1)는 날아가는 투사체를 포함해 세고, 가득 차면 시전하지 않는다. 직접 적중 피해는 bRightProjectileHit 가 켜져 있을 때만 준다.
  - 가운데: 머리에서 AttackReady 때 고정한 대상 방향으로 호(띠) 모양 예고 후 휘두른다. 띠는 안쪽 반지름 b(5m), 바깥 반지름 a(20m), 각도 30도인 호이고, 안쪽 호가 공격 방향의 콜라이더 바깥면에 닿도록 원의 중심을 콜라이더 바깥면에서 b 만큼 뒤에 둔다 (정면 기준 콜라이더부터 a - b = 15m 적중). 예고는 Warning 프리팹 재질에 실행 중 만든 띠 메시를 씌운다. 원의 중심에서 a 보다 먼 대상은 공격하지 않는다. 좌우 머리가 모두 죽기 전까지 무적이다. 죽은 측면 머리의 구역도 담당한다.
- 머리가 죽으면 발사 전 공격(예고)만 취소하고, 이미 발사된 투사체와 설치된 장판은 지속 시간까지 남는다.
- 그로기에 들어가면 가운데 머리의 진행 중 공격을 취소한다. 머리 파괴 경직은 없다.
- 좌우 머리가 죽으면 회색으로 남고, 가운데 머리는 Die 애니메이션으로 사라진다.
- 보스가 죽으면 모든 공격과 장판을 즉시 제거한다.
- 멀티
  - 공격 결정과 체력 계산은 호스트만 한다. 참가자의 머리는 공격을 스스로 시작하지 않는다.
  - 호스트가 공격(대상 위치와 무작위로 정한 위치), 체력, 사망을 NetworkPlayerAvatar 의 RPC 로 전달하고 각 PC 가 재생한다.
  - 피해는 각 PC 가 자기 플레이어에게 적용한다. 전투 단계는 각 PC 가 머리 사망 알림을 받아 따라간다.
  - 대상은 머리 구역 안의 살아 있는 플레이어다. 호스트 캐릭터는 구역 트리거로, 상대 분신은 BossPlayerZone.Contains 로 확인한다.

### 5. 아이템과 인벤토리
- 그리드: 10x4 멀티셀(디아블로식). 씬 인스펙터 값 기준이며, 코드 기본값은 10x8 이다.
  - 보조 칸은 ownerSlot 으로 주인 칸을 가리킨다.
  - 드래그, 우클릭, 툴팁은 모두 주인 칸 기준으로 처리한다.
- 아이콘 오버레이(iconOverlay)
  - 아이콘을 오버레이 레이어로 옮겨 격자선 위에 그린다.
  - 인벤토리를 열 때마다 RefreshIconPositions 로 위치를 보정한다.
- 중첩
  - 관련 함수: AddItemStack, MergeIntoStacks, GetItemCount(ItemData), RemoveItemCount
  - 판매 마킹 칸은 집계에서 제외한다. 0개가 된 묶음은 칸까지 비운다.
- 제거와 이동은 아이템 종류가 아닌 칸의 인스턴스 기준이다(같은 아이템이 여러 칸일 수 있음).
- 우클릭 동작
  - 장비 장착, 물약 사용(초기화 주문서는 차단), 유물 장착
  - 상점 판매 모드면 판매창에 담기, 학자 감정창이 열려 있으면 감정할 유물 선택
- 창고와 인벤토리 사이 드래그: 빈자리면 배치, 아이템 1개면 교환, 둘 다 아니면 빈 공간, 그것도 없으면 변경 없음. 창고 총 용량을 먼저 확인한다.
- 창고 데이터는 HouseSystem 의 static 목록이다(마을 씬이 파괴돼도 유지).
- CreateInstanceFromData 는 데이터 타입별 전용 인스턴스를 만든다(Weapon/Armor/Consumable/Resource/Relic).
- 바닥 아이템
  - LootTable 의 드롭 횟수는 최소~최대 랜덤이고, 중첩 아이템만 수량을 적용한다.
  - DroppedItem 은 E키로 줍고, 중첩 아이템은 수량째로 획득한다.
- 10.18 (김보민): Ctrl+좌클릭으로 소모품을 퀵슬롯(1, 2키)에 등록, G키로 가리키는 칸의 아이템 드롭
- 가격: ItemData._price 단일 필드. 판매가 = 가격 x 0.3
- 물약
  - 체력: 최대 체력 대비 % 회복 (일반 15, 고급 30, 영웅 55)
  - 정신력: 절대값 회복 (일반 10, 희귀 20, 영웅 30)

### 6. 장비, 강화, 각인, 유물
- 무기 강화(WeaponData 표 단일 출처): 성공 확률, 공격 배율, 속도 배율 배열을 인스펙터에서 조정한다.
  - 0~3강 실패는 변동이 없고, 4강에서 5강 실패 시에만 1강으로 하락한다.
- 강화 결과가 나오면 자동 저장한다(BlacksmithSystem). 각인 결과 자동 저장은 호출이 없다(미해결 이슈 참고).
- 방어구 강화는 없다. 강화는 무기 전용, 방어구는 각인 전용이다(각인 1슬롯).
- 세트 효과 (2026-11-15 개편)
  - 누적 방식이다. N세트면 1~N단계 효과를 모두 적용한다(ArmorSetManager). SetEffectData 에셋의 Tier 값은 그 단계에서 새로 붙는 수치다.
  - 고정 수치는 SetEffectData 에셋 5개에서, 확률/지속/범위형 특수 효과는 SetEffectController(Player 에 부착) 인스펙터에서 조정한다. 효과 표는 두 스크립트 헤더가 정본이다.
  - 적 상태 이상(점화, 둔화, 기절)은 EnemyStatusEffect 가 처리한다(실행 중 자동 부착).
  - 세트_효과.docx 와 게임_구조.txt 는 옛 서술이다.
- 장비 교체 시 반환되는 기존 장비는 `AddItem(replaced)` 로 인스턴스째 반환한다(강화/각인 보존).
- 최대 체력 = (100 + 장비 + 유물 HP) x (1 + 세트%). 유물 HP 는 장비 최대 체력에 합산된다.
  - 마을에서 착용하면 회복되고, 던전에서는 만피일 때만 만피를 유지한다.
- 유물
  - RelicData 옵션: MaxHealth, MaxMental, Attack(고정값), DropGold(비율). None 이면 판매용이다.
  - RelicInstance 가 감정 여부를 유물마다 따로 보관한다.
  - 미감정 유물은 장착과 판매가 안 되고, 툴팁에서 효과와 희귀도가 숨겨진다.
  - 학자(ScholarSystem)에서 달란(기본 50)을 내고 감정한다. 감정창과 인벤토리를 같이 열고 유물을 우클릭으로 선택한다.
  - 유물 칸은 2개다(PlayerEquipment). 빈 칸에 먼저 넣고, 둘 다 차 있으면 0번 칸을 교체한다. 같은 유물 2개는 효과가 중첩된다.
- 대장장이 무기 선택: 대장간 목록 카드(BlacksmithItemUI)에서 고른다.

### 7. 저장
- 슬롯 없이 파일 1개: persistentDataPath/save.json
- 저장 시점
  - 자동: 마을 도착, 층 이동, 강화 결과
  - 나가기/종료: 타이틀로 나가기(GameManager.GoToTitle)와 게임 종료(OnApplicationQuit) 때 위치와 집 안 여부까지 저장한다. 죽은 상태에서는 저장하지 않는다.
  - SaveSystem 헤더에는 각인 결과도 적혀 있지만, 실제 호출하는 곳은 GameManager 와 BlacksmithSystem 뿐이다.
  - 새 게임은 설정창 저장 버튼(SaveGameButton)을 처음 누른 뒤부터 자동 저장한다. 그 전까지 기존 저장을 건드리지 않는다.
- 이어하기: 타이틀 버튼은 저장 파일이 있을 때만 보인다. 저장된 층으로 시작한다. 나가기/종료 저장이면 저장된 위치(2m 안의 NavMesh 로 보정)에서, 자동 저장이면 층 시작 지점에서 시작한다.
- 저장 항목: 인벤토리(칸 위치 포함), 장착 장비, 유물 칸, 창고, 달란, 체력/정신력, 각인 재료, 현재 층
  - 퀵슬롯 등록과 바닥 아이템은 저장하지 않는다.
- 아이템은 에셋 GUID 로 저장하고 ItemDataRegistry(GameCore 프리팹)에서 찾는다.
  - ItemData 에셋을 추가/삭제/이동하면 ItemDataRegistryAutoCollect 가 목록을 자동 갱신한다.
- 복원 순서
  - 창고는 씬 로드 전에 복원한다.
  - 플레이어는 씬 로드 후 인벤토리 칸이 생성될 때까지(최대 10프레임) 기다렸다가 복원한다. 장비를 먼저 복원해야 최대치가 맞는다.
- 사망 화면(체력 0)이나 레지스트리가 없을 때는 저장하지 않는다(기존 저장 덮어쓰기 방지).

### 8. 카메라와 연출
- CameraFollow
  - 씬 전환 시 target 을 재탐색한다.
  - SnapToTarget 은 텔레포트 직후 즉시 정착시킨다.
  - MoveToFixedPoint 와 SetFollowEnabled 로 고정/추적을 전환한다.
- Main Camera 는 GameCore 자식으로 영속된다.
  - 던전 씬에는 카메라를 두지 않는다.
  - 단독 테스트용 DevTestCamera 는 GameCore 카메라가 들어오면 자동으로 제거된다.
- 새 게임은 집 안에서 시작하고, 한 프레임 뒤 HouseCameraPoint 로 카메라를 고정한다.
- 집 출입: HouseDoorInteractable(bEntersHouse)이 ScreenFader 페이드를 거쳐 같은 씬 안에서 텔레포트한다. 들어가면 HouseCameraPoint 로 고정, 나오면 추적을 재개한다.

### 9. UI/NPC 연동 지점 (김보민 담당, 코드 연동만 기록)
- NPCInteractable 은 상인, 대장장이, 각인술사, 학자를 타입별로 라우팅한다. E 프롬프트는 InteractionHint 공용이다.
- InteractableHighlight: 상호작용 물체에 붙이면 범위 안에서 E 프롬프트와 외곽선을 표시한다(기존 트리거 공유).
- ConfirmDialogUI: 예/아니오 공용 팝업. 던전 입장 확인에 쓴다.
- 상점, 학자, 창고는 인벤토리를 옆에 같이 연다(InventoryUI._openedBeside).
- PlayerStatsPanelUI: 인벤토리 우측 상단 스탯 표시
- NPC 대사는 WaitForSecondsRealtime 기반 타이핑이다.

---

## 확정 규칙과 주의사항
- 플레이어에 NavMeshAgent 를 쓰지 않는다.
  - GameManager 스폰, 집 문 텔레포트, 낙하 복귀가 transform.position 을 직접 대입하기 때문이다.
- `.inputactions` 는 기존 파일에 덮어써서 GUID 를 유지한다. 새 파일을 만들면 PlayerInput 참조가 끊긴다.
- 프로젝트를 OneDrive 동기화 폴더 밖에 둔다(Burst 경로 잠금으로 빌드 실패).
- 받은 씬을 쓸 때는 중복 Audio Listener 와 Camera 를 제거한다.
- UI 설정
  - 툴팁(TooltipPanel)의 Image 와 자식은 Raycast Target 을 해제한다.
  - OutsideCloseButton 은 Hierarchy 에서 InventoryPanel 보다 위에 둔다.
  - 인벤토리 슬롯 배경 Image 는 Raycast Target 이 필요하다(아이콘이 입력을 받지 않음).
  - IconOverlay 는 ItemInventoryPanel 의 자식, SlotContainer 다음 형제로 두고 레이아웃 컴포넌트를 붙이지 않는다.
- 새 ItemData 에셋은 ItemDataRegistry 목록에 들어가야 불러오기가 된다(자동 갱신, 수동은 컴포넌트 우클릭).
- 유물과 장비는 인벤토리에서 빼기 전에 장착 가능 여부를 먼저 확인한다(빼고 실패하면 아이템이 사라짐).
- 기획 엑셀은 A열이 빈칸이고 데이터는 B열부터다.

## 예정 작업
- 멀티: Photon Fusion 2 Host 모드 (2026-11-05 기획 확정, multi 브랜치에서 구현 중)
  - 구현 현황 (2026-11-16, 12.07 2인 빌드 확인 반영)
    - 완료: 플레이어 분신 동기화, 파티 층 이동, 몬스터 동기화(피격, 사망, 막타 보상), 일시정지 대응, 사망/관전/부활, 플레이어 겹침 방지, 아이템 줍기 우선, 세트 둔화/기절 호스트 전달, G키 드롭 공유(테스트 전), 나가기/종료 저장과 호스트 종료 시 참가자 저장 후 타이틀 복귀(12.07 확인), 빌드 접속(방 코드, 12.07 확인), 참가 조건과 거절 안내(12.07 확인), 참가자 집 안 시작(12.07 확인), 저장 없는 참가자 새 캐릭터 자동 저장(12.07 확인), 보스 동기화(테스트 전)
    - 미구현: 달란 주머니(후순위), 인원별 몬스터 보정 (열쇠 파티 공유는 PartyKeyRing 으로 구현됨, 12.09 확인)
    - 대기: 갑옷 색 구분(모델 머티리얼 분리 필요), 안내 문구 정식 UI(김보민, 12.03 완료: KeyNoticeUI 카드)
    - 구현하지 않음: 자원 노드 동기화. 각 PC 에서 따로 동작하는 그대로 둔다 (2026-11-16 결정).
  - 기술
    - 분신 방식이다(2026-11-11 결정). 실제 캐릭터는 각자 PC 의 씬 Player 를 그대로 쓰고, 상대 화면용 분신(NetworkPlayerAvatar)만 네트워크로 생성한다. NetworkCharacterController 는 쓰지 않는다.
    - 혼자 플레이도 Fusion 을 거친다(Single 모드). 세션 없이 플레이하면 기존 싱글 동작 그대로다.
    - 몬스터는 호스트만 생성하고 움직인다. 피격은 공격한 플레이어 쪽에서 판정하고, 호스트에 피해량을 전달한다(공격력은 각자 PC 의 장비/강화/유물로 계산).
    - 씬에 배치된 Player 는 그대로 둔다.
    - 접속 방식(방 코드 생성 방식, 방을 여는 시점, 코드 표시 위치)은 미정.
  - 접속
    - 최대 2인. 방 코드 입력으로 접속한다. 호스트 혼자 시작하면 혼자 플레이다.
    - 참가는 호스트가 마을에 있고, 참가자 캐릭터가 마을에 저장된 상태일 때만 가능하다.
    - 호스트가 던전에 있으면 참가를 거절하고 "호스트가 마을에 있지 않음" 안내를 띄운다.
    - 참가자는 마을의 자기 집 안에서 시작한다.
    - 호스트가 게임을 종료하면 클라이언트도 자동 저장 후 타이틀로 돌아간다.
  - 진행
    - 층 이동은 파티 전원이 같이 한다.
    - 줄기는 누구나 상호작용할 수 있다(2026-11-05 투표 방식에서 변경). 상호작용한 사람에게 확인창(ConfirmDialogUI)을 1회 띄우고, 예를 누르면 파티 전원이 이동한다.
    - 2층 줄기는 위/아래 선택 후 확인창, 예를 누르면 이동한다. 혼자 플레이도 확인창을 띄운다.
    - 다른 플레이어에게는 "OO님이 다음 층으로 이동합니다" 안내를 띄우고 2~3초 뒤 이동한다(묻지 않음).
    - 열쇠는 파티 공유. 처치 순간 파티 열쇠 목록에 바로 추가한다(바닥 생성 없음).
    - 집과 창고는 각자 개인 데이터. NPC 는 동시 사용을 허용한다.
  - 보상과 경제
    - 몬스터 드롭(아이템, 자원 몬스터의 각인 재료)은 바닥에 생성하되 막타 친 플레이어에게만 보이고 그 플레이어만 주울 수 있다.
    - G키로 버린 아이템은 두 사람 모두 보이고 주울 수 있다(아이템 주고받기 방식).
    - 달란은 개인. 주고받을 때는 달란 주머니 아이템(금액 입력 후 생성, 사용 시 달란으로 전환)을 G키로 건넨다.
  - 전투
    - 아군 피격 없음. 몬스터는 가장 가까운 플레이어를 노린다.
    - 보스 패턴은 각 머리 구역에 있는 플레이어를 대상으로 한다.
    - 인원에 따른 몬스터 보정은 추후 결정(값만 바꿀 수 있게 두고 기본 1배).
  - 사망
    - 한 명이 죽으면 관전하다가 파티가 마을로 귀환할 때 같이 부활한다.
    - 사망 패널티는 싱글과 같다(아이템 전부 잃음). 전원 사망 시 각자 전부 잃고 마을로 귀환한다.
  - 저장
    - 각자 자기 PC 에 캐릭터를 저장한다. 다른 사람 방에서 얻은 아이템도 내 저장에 남는다.
    - 저장 시점에 게임 나가기/종료를 추가한다(마을 도착, 층 이동, 강화와 함께).
    - 나가기 저장 시 플레이어 위치와 집 안 여부도 저장하고, 이어하기는 그 위치에서 시작한다(NavMesh 위치 보정). 몬스터와 보스 상태는 저장하지 않는다.
    - 강제 종료(Alt+F4 등)로 종료 저장이 안 되면 마지막 자동 저장으로 돌아간다.
  - 표시
    - 다른 플레이어는 갑옷 머티리얼 색으로 구분한다. 소통 기능(채팅, 핑)은 제외한다.
- 몬스터 공격을 범위 감지 후 공격 모션, 그 다음 피해 순서로 바꾼다(모션과 타이밍은 팀원).
- 쉐이딩을 적용한다.
- VFX 연결: HitboxSystem.onHit 부터 시작한다(프리팹 전달 후).
- 세트 효과 이펙트 프리팹 4개(점화, 폭발, 회오리, 보호막) 연결: Player 프리팹의 SetEffectController 칸이 비어 있다(프리팹 전달 후).
- 플레이어 회피(구르기)는 구현하지 않기로 했다(10.14).

---

## 작업 기록 (최신순)

### 2026-12-14 (김보민) 사운드 다시 넣기, 사망 화면 타이틀로 버튼, 두 번째 타이틀 영상 (Claude 작업)
- 사운드 다시 넣기: 12.11 에 했지만 커밋 전에 지워진 작업을 현재 main 위에 다시 적용
  - 타이틀: 영상 3초 지점부터 소개 음악(TitleIntroSound.mp3) 반복 재생, 건너뛰면 그 시점부터, 볼륨은 배경음(BGM) 볼륨 (TitleVideoBackground.introSound)
  - 오프닝: 배경 음악(OpeningBGM.mp3) 반복, 끝날 때 줄이며 다음 씬으로 (OpeningUI.openingMusic, 배경음 볼륨)
  - 2층, 3층 배경음을 BGM_Floor_2_Epic.mp3, BGM_Floor_3_Epic.mp3 로 교체 (씬의 GameCore 덮어쓰기 값과 GameCore 프리팹 track 3, 4)
  - 보스: AudioManager.CheckBossMusic 이 니드호그 모델이 화면 안 90m 이내에 보이면 BGM_Boss.mp3 (track 5) 로 1.5초 전환
- 사망 화면 타이틀로 버튼 (PlayerDeath, 정건희 파일, "김보민 12.14" 표시): 게임 종료 대신 다시하기와 같은 부활 처리(체력 회복, 기본 무기) 후 GameManager.GoToTitleAfterDeath 로 이동
  - GoToTitleAfterDeath: 층 0, 열쇠 비움, GameOver 상태를 풀고 저장한 뒤 타이틀로. 이어하기는 마을에서 시작하고 잃은 아이템은 그대로
  - 위험: GameOver 상태에서는 저장이 막혀 있어, 상태를 풀지 않으면 죽기 전 저장으로 이어하기가 되어 아이템이 되살아남
- 인게임에서 타이틀로 갔을 때 영상이 안 나오던 문제: TitleVideoBG 가 Title 씬 PersistentCanvas 아래에 있었음. 두 번째 타이틀부터는 PersistentCanvas 가 중복이라 스스로 지워지면서 영상도 함께 사라짐. TitleVideoBG 를 Title 씬 루트로 옮김
- 죽는 순간 배경 음악 끄기: GameManager.OnPlayerDeath 에서 AudioManager.StopBGM 0.5초 (줄이는 처리가 unscaled 시간이라 timeScale 0 에서도 동작). 다시하기로 마을에 가면 PlayFloorBGM 이 마을 음악을 다시 틂. 멀티에서 동료가 있어 관전하는 경우는 게임이 계속되므로 끄지 않음
- 몬스터 방향 표시 키는 이미 F10 (12.13 main 반영). F8 은 CheatKeys 몬스터 처치 키
- 안 쓰는 에디터 도구 정리: 한 번 쓰고 끝난 도구와 임시 테스트 도구 48개를 지우는 메뉴(Yggdrasil/안 쓰는 에디터 도구 지우기 (12.14), EditorToolCleanup1214) 추가. 누르면 지우고 메뉴 파일도 스스로 지움. 남긴 것: 사운드 자동 연결, 애니메이션 연결, 아이템 드롭 모델 연결, 새 UI 이미지 적용(12.10), 화면 비율, 몬스터 방향, 크기, 층 맵 크기, 나무 교체 창, 길찾기 다시 굽기, 점검 도구 2개, 정건희 도구와 테이블 변환
- 미확인: 유니티에서 컴파일, 실제 플레이로 각 기능 확인

### 2026-12-14 (정건희) 치트 이동 후 카메라가 따라오지 않던 문제 수정 (Programming/GamePlay 브랜치, Claude 작업)
- 증상: 빌드에서 F6 이동(보스 구역 앞 포함) 뒤 캐릭터가 맵이 아닌 곳에 있는 것처럼 보이고, 게임을 껐다 켜면 정상
- 원인: 메인 카메라(CameraFollow)는 DontDestroyOnLoad 로 층을 넘어 유지되는데, 집 안에서는 고정 위치로 옮기고 추적을 끈다(MoveToFixedPoint). 집 안에서 치트로 바로 이동하면 문을 나서는 처리가 없어 추적이 꺼진 채 남아 빈 화면이 보임. 순간이동 좌표 자체는 빌드 Player.log 와 에디터가 같았고(360.18, 10.15, 463.03) NavMesh 위였음
- 수정 (CheatKeys): 치트로 이동한 층에 도착하고 0.5초 뒤, 그리고 보스 구역 앞 순간이동 직후 카메라 추적을 켜고 SnapToTarget (GameManager 복귀 처리와 같은 방식). 도착 대기 처리를 UpdatePendingArrival 로 합침. 순간이동 때 Transform 위치도 함께 옮겨 카메라 스냅이 바로 새 위치를 씀
- 확인 (에디터, 타이틀 싱글 플레이 Host 접속 흐름, 카메라를 고정 상태로 만든 뒤 메서드 직접 호출): 컴파일 에러 0, 마을에서 1층 이동 후 추적 켜짐과 카메라가 플레이어 기준 offset 위치, 1층에서 보스 구역 앞(3층 이동 후 순간이동) 추적 켜짐과 화면 확인, 3층 안에서 바로 보스 구역 앞 이동도 추적 켜짐. 테스트 후 마을에서 체력 최대로 저장
- 미확인: 빌드에서 재확인, 실제 F6 키 입력

### 2026-12-13 (정건희) 치트 키 F9 각인 방어구 지급 추가 (Programming/GamePlay 브랜치, Claude 작업)
- CheatKeys 에 F9 추가: 원소 선택창(불, 물, 바람, 땅, 어둠)에서 고르면 그 원소가 각인된 방어구 4부위(D-001-1, D-002-1, D-003-1, D-004-1) 지급. 기존 DebugGiveSetArmor 와 같은 방어구와 방식이며, 에셋은 ItemDataRegistry.FindByName 으로 찾아 빌드에서도 동작
- F6 이동 메뉴와 F9 각인 메뉴는 한쪽을 열면 다른 쪽이 닫힘. 메뉴 생성 코드는 CreateMenu 로 묶음
- 기존 DebugGiveSetArmor(Town 씬, 키 Q W E Tab T)는 그대로 둠 (씬 수정 회피, 일반 빌드에도 들어가 있음)
- 확인 (에디터 싱글, 메서드 직접 호출): 컴파일 에러 0, 메뉴 표시, 불 4부위 지급과 각인 Fire, 4부위 장착 시 ArmorSetManager Fire 세트 Tier2에서 Tier4 활성화 로그, 물 4부위 지급. 인벤토리가 가득 차면 지급 실패를 콘솔 경고로만 알림 (화면 안내 없음)
- 미확인: 실제 F9 키 입력, 바람, 땅, 어둠 지급(인벤토리가 가득 차 미확인, 원소 값은 RuneElement 순서와 같음)

### 2026-12-13 (정건희) 발표 시연용 치트 키 (Programming/GamePlay 브랜치, Claude 작업)
- CheatKeys 새 스크립트 (Scripts/Test, 스스로 생성, DontDestroyOnLoad). Debug.isDebugBuild 일 때만 생성되어 에디터와 Development Build 에서만 동작. 기존 디버그 도구(F1~F5)와 겹치지 않게 F6~F8
- F6: 이동 메뉴 (마을, 1층, 2층, 3층, 보스 구역 앞). 멀티 세션 중이면 RequestPartyMove 로 파티 이동, 아니면 GoToFloor. 보스 구역 앞은 3층이 아니면 3층으로 이동하고 도착 0.5초 뒤, BossArenaZone 경계에서 보스 머리 반대쪽으로 3m 바깥 NavMesh 위로 순간이동 (Floor_3 에서 (360.2, 11.0, 463.1), 구역 안까지 경로 연결 확인). 보스 루트(BossNidhogg)는 머리와 떨어져 있어 방향은 머리 평균 위치 기준
- F7: 무적 켜기/끄기 (PlayerStats.IsInvincible, 켜진 동안 매 프레임 유지). 켤 때 체력과 정신력 최대 회복, 오른쪽 아래 "무적" 표시
- F8: 20m 안 가장 가까운 처치 가능한 적(보스 머리 포함, 무적 상태 머리 제외) 하나에 큰 피해. 멀티는 기존 피해 전달 경로를 그대로 탐
- 확인 (에디터 싱글, 메서드 직접 호출): 컴파일 에러 0, 메뉴 표시와 한글 글꼴, 마을에서 보스 구역 앞(3층 이동 후 순간이동), 마을에서 2층, 2층에서 1층, 무적 중 피해 0과 회복(60/70 에서 100/100), 씬 이동 후 무적 유지, 1층 1_1 처치, 보스 오른쪽 머리 처치(가운데 무적 머리 제외)
- 미확인: 실제 키 입력(F6~F8, 도구의 가상 키 입력이 Keyboard.current 에 들어가지 않아 메서드 직접 호출로 확인), Development Build 에서 동작과 일반 빌드에서 생성 안 됨, 2인 플레이(파티 이동, 보스 앞 순간이동은 요청한 사람만 이동, 처치 전달)

### 2026-12-11 (정건희) QA 수정: 씬 이동 잠금, 판정 높이, 설정창, 퀵슬롯, 다중 감정과 각인, 열쇠 UI, 몬스터 콜라이더 (Programming/GamePlay 브랜치, Claude 작업)
- 스테이지 이동 후 이동 불가: Town 씬 InteractionLock 이 확인창이 열리면 PlayerController 를 끄는데, "예"로 씬이 바뀌면 잠근 채 파괴되어 다시 켜지지 않았음. PlayerInteractionLock.OnDisable 에서 잠금 해제
- 플레이어 공격 높이차: 단검과 창 OverlapBox 높이가 발끝부터 1m 라 단차가 1m 를 넘으면 빠졌음. 상자 반높이를 daggerMaxHeight, spearMaxHeight(2) 로, 중심을 발 높이로 맞춤 (GetBoxCenter 의 +0.5 제거, 기즈모 높이도 같이)
- 인벤토리 공간 부족: DroppedItem 줍기 실패 시 "인벤토리에 공간이 없습니다" 토스트 (NetworkPlayerAvatar.ShowNotice, KeyNoticeUI 카드). 아이템은 바닥에 남음
- 열쇠 보유 UI: KeyRingHUD 새 스크립트 (스스로 생성, DontDestroyOnLoad). 오른쪽 위에 현재 층 파티 열쇠를 방향 순서로 표시, PartyKeyRing.OnChanged 와 층 변경 때 갱신. 열쇠 에셋에 아이콘이 없어 방향 글자(북, 동, 남, 서)로 표시, FloorKey 에셋 _icon 에 그림을 넣으면 그 그림으로 바뀜
- 장착 무기 강화: BlacksmithSystem 무기 목록에 장착 무기 추가 (공격력은 강화 즉시 반영 확인)
- 설정창: 버튼 순서 게임 저장, 게임으로, 타이틀로, 게임 종료 (Title 씬 KeySettingPanel). 게임으로 = 적용 후 닫기, 타이틀로 = GameManager.GoToTitle (타이틀에서는 비활성). 어떤 방법으로 닫든(ESC 포함) KeySettingUI.OnDisable 에서 키와 소리 저장. closeButton 칸을 titleButton 으로 이름 변경(FormerlySerializedAs), KeySettingUI.audioSettingUI 연결(비어 있었음). 쓰지 않게 된 스냅샷 되돌리기(KeyBindingManager TakeSnapshot/RestoreSnapshot, SettingUI TakeAudioSnapshot/RestoreAudioSnapshot) 제거
  - 저장 버튼 검증 결과: 자동 저장은 씬 도착, 타이틀로, 게임 종료, 강화, 각인 때 실행되고 강제 종료만 빠짐. 버튼은 유지
- 퀵슬롯: 등록하면 그 포션이 인벤토리에서 빠져 슬롯이 수량을 보관, 같은 포션은 같은 칸에 쌓임. 슬롯 우클릭 해제 시 인벤토리로 돌려놓고 공간이 없으면 토스트 후 남은 수량은 슬롯에 둠. 저장 파일 quickSlots 추가, 사망과 타이틀 복귀 때 비움. 쓰지 않게 된 InventorySystem.GetConsumableCountByData, UseConsumableByData 제거
- 학자: 미감정 유물 여러 개 선택, 비용 합산 후 한 번에 감정. 감정된 유물은 정보 보기용으로 혼자 올림
- 각인술사: 각인하기 화면에서 방어구 여러 개 선택, 같은 원소로 한 번에 각인 (자원과 골드 합산, 부족하면 하나도 각인 안 함). 초기화 화면은 기존대로 하나씩
- 몬스터 콜라이더 (프리팹 직접 수정): 1_1 모델(Museroom) Animator 루트 모션이 켜져 있어 공격할 때마다 모델이 콜라이더에서 밀려나고 돌아갔음. 루트 모션 끔
  - 캡슐 반지름(로컬): 1_2 0.6, 2_1 0.75, 2_2 1.33, 3_1 1.83, 3_2 0.83, Water 0.65, Wind 0.85. 반지름 + 플레이어 반지름(0.5) 이 공격 사거리 x 0.8 을 넘지 않는 범위에서 모델 크기에 맞춤
  - 캡슐 중심(모델 중심에 맞춤, 로컬 z): 1_1 -0.10, 2_1 -0.38, 2_2 -0.35, Darkness -0.41, Fire -0.24, Wind 0.27
- 플레이 확인 (에디터 싱글): 마을 포탈 확인창 후 1층 이동 시 이동 가능, 단차 -1.5m 에서 수정 상자만 적중, 열쇠 2개 획득 시 오른쪽 위 동/서 표시, 공간 부족 토스트와 아이템 남음, 퀵슬롯 등록 2개 쌓임과 사용, 해제, 저장 데이터, 유물 2개 100 달란 일괄 감정, 투구와 장화 불 각인 자원 10 골드 합산 차감, 설정창 버튼 배치와 게임으로, 타이틀로 동작, ESC 닫기 때 키 설정 저장, 1_1 공격 후 모델 위치 유지
- 미확인: 2인 플레이(열쇠 UI 동기화 표시, 토스트), 몬스터 반지름 변경 후 실제 전투 느낌
- 집에서 나온 뒤 끼임 (추가 수정): 나가는 문(Plane.001 (1)) 도착 지점이 문 그림 자체(-18.33, 1.38, -0.12)라 집 전체 벽 콜라이더(HOUSE_1_q/AutoCollider/Cube, x -28.47 ~ -18.27) 안에 떨어짐. 물리 밀어내기 방향에 따라 밖으로 나가거나 벽 안 공중에 걸렸고, 걸리면 NavMesh 가 2m 밖이라 이동 경로가 안 만들어짐. Town 씬에 HouseExitPoint(-16.89, 0.06, -0.18, 집 밖 NavMesh 위) 추가하고 나가는 문 targetPoint 연결 (씬 저장). 에디터에서 들어가기와 나가기 5회 반복, 매번 NavMesh 위, 콜라이더 겹침 없음, 이동 경로 생성 확인
  - 참고: 도착 지점은 들어가는 문(TownDoor) 트리거 범위 안이라 나오자마자 E 를 누르면 다시 들어감 (기존 도착 지점도 같았음)
- 각인술사에서 장착 중인 방어구도 각인, 초기화 가능: InscriptionMasterSystem.RefreshArmorList 에 장착 방어구 4부위 추가 (세트 효과 재계산은 RuneInscriptionSystem 이 이미 처리). 에디터 확인: 장착 투구와 장화 불 일괄 각인 시 자원 10, 골드 4600 차감, 불 세트 0개에서 2개(Tier2), 투구 초기화 후 1개(None)
- 장착 표시: 대장장이 무기 카드(BlacksmithItemUI)와 각인술사 방어구 카드(InscriptionItemUI) 아이콘 우측 상단에 장착 중이면 E 표시 (어두운 16px 바탕 위 금색 E, 코드에서 생성, 카드 Setup 때마다 켜고 끔). 무기는 PlayerEquipment.EquippedWeapon 비교, 방어구는 ArmorInstance.IsEquipped. TMP outlineWidth 는 글자 준비 전에 예외가 나서 쓰지 않음. 에디터에서 장착 단검과 장착 방어구 4개만 E, 미장착 장검과 갑옷은 표시 없음, 카드 재설정 후에도 유지 확인
- 타이틀 데이터 초기화 (11.27 '진행 초기화 기능 없음' 결정을 변경): 버튼 순서 싱글 플레이, 멀티 플레이, 데이터 초기화, 설정, 종료 (y 40, -52, -144, -236, -328). 확인창에서 '예'면 SaveSystem.DeleteSave 로 저장 파일만 삭제, 키와 소리 설정(PlayerPrefs)은 유지, 저장이 없으면 버튼 비활성, 완료 안내 토스트. Title 씬에 마을 ConfirmDialog 를 복사해 둠 (가운데 고정 820x310). 에디터 확인: 아니오면 저장 유지, 예면 삭제와 버튼 비활성, 그 뒤 싱글 플레이가 새 캐릭터(1000 달란, 기본 장검)로 시작. 비활성 버튼은 모양 차이가 거의 없음 (같은 날 수정: 비활성이면 글자 알파 0.35, 마우스 올림 효과 HoverFadeImage 끔. 저장 없음/있음 두 경우 에디터 확인)
- 빌드와 에디터에서 Floor_1 캐릭터와 필드 일부가 사라지던 문제: 12.02 에 구운 Floor_1 오클루전 컬링 데이터가 이후 바뀐 맵과 맞지 않아 보여야 할 것을 가렸다고 판단함 (카메라 오클루전만 끄면 모두 보임으로 확인). 쿼터뷰라 이득이 작고 맵 수정 때마다 다시 구워야 해서 데이터 삭제로 결정 (StaticOcclusionCulling.Clear, Floor_1 씬 저장, OcclusionCullingData.asset 삭제). 카메라 설정은 그대로. 오클루전 데이터가 있던 게임 씬은 Floor_1 뿐 (Art 쪽 stage1, village_background 씬 데이터는 그대로). 에디터에서 같은 위치와 다른 1곳에서 캐릭터와 필드 표시 확인, 빌드 확인은 미확인

### 2026-12-09 (정건희) 보스 Floor_3 적용, 보스 구역 카메라, 어둠 4세트 부활 연출 (Programming/GamePlay 브랜치, Claude 작업)
- Floor_3 보스 배치 (정건희 직접, 413d64b 와 이번 커밋): 보스와 LeftZone, MiddleZone, RightZone 구역(크기 키움), 오른쪽 머리 tongue.004 아래 Mouth 를 trMouth 로 연결 (왼쪽과 같은 로컬 위치). Player 프리팹 PlayerDeathDissolve 부착과 MT_Dissolve_Nomarl 연결
- 보스 머리 사망: Die 모션 대신 바로 석화 후 디졸브. BossHead 의 Die 트리거 호출 제거 (애니메이션은 석화 시작 때 BossHeadDeathEffect 가 멈춤), 관련 주석 정리
- 보스 구역 카메라: BossZoneCamera 새 스크립트. Floor_3 에 구역 3개를 모두 덮는 BossArenaZone(Box 트리거, 여유 4m) 추가. 들어가면 CameraFollow Offset, 카메라 회전, 시야각을 보스전 값으로 1초 동안 바꾸고 나가면 원래 값으로, 씬이 끝나면 즉시 복구. 기본값 Offset (-12, 22.5, 0), 회전 (60, 90, 0), 시야각 60 (평소 Offset (-8, 15, 0)), 인스펙터에서 조절. CameraFollow 에 Offset 프로퍼티 추가. 멀티는 각자 카메라라 동기화 없음
- 어둠 4세트 부활 연출: 치명타 순간 디졸브로 사라짐, 부활 이펙트(Prefab Revive VFX, fReviveVFXTime 1.5초), 회복, 디졸브 역재생으로 다시 나타난 뒤 원래 머티리얼 복구. 연출 동안 PlayerStats.IsInvincible 로 피해 0, 이동과 공격 잠금. 흡혈 시간은 연출이 끝난 뒤 시작. PlayerDeathDissolve.PlayReverse, Duration 추가. 상대 화면에는 연출을 보내지 않음
- 플레이 확인 (Floor_3 에디터)
  - 카메라: 구역 안 Offset (-12, 22.5, 0), 밖으로 나가면 (-8, 15, 0) 복구
  - 부활: 사라짐, 연출 중 피해 10 무시, 회복 후 역재생, 끝나면 Lit 머티리얼 복구, 이동과 공격 복구, 무적 해제, 흡혈 시작, Idle 자세
  - 단검 3연타: 클릭 후 Attack 0.07초, Attack2 0.17초, Attack3 0.28초, 경직 해제 0.42초(3타 62%), 공격 종료 0.74초. 판정 3회는 0, 0.15, 0.30초라 각 찌르기 시작과 비슷한 시점
  - 땅 4세트 기절: 주변 적 4마리 VFX_Head 에 VFX_StunStars 생성, 화면에서 별 확인
  - 열쇠: 획득 문구(열쇠 획득, 1층 동쪽 줄기 열쇠) 표시, 타이틀로 나간 뒤 이어하기에도 목록 유지 (재현 안 됨, 미해결 이슈 참고)
- 미확인: 실제 적 대상 단검 3회 적중, 부활 연출의 화면 모습(이펙트 프리팹 없음), 2인 플레이에서 카메라와 부활, 보스전 카메라 값이 적당한지

### 2026-12-09 (정건희) 단검 3연타 수정, 경직 단축, 왼손 단검 연결 (Programming/GamePlay 브랜치, Claude 작업과 직접 작업)
- Player.controller: Any State 에서 Attack 전환 0.25초에서 0.05초로 (1타 진입 중 2타 전환을 놓쳐 1타만 나오던 문제), 공격 상태 3개 배속 2.5에서 3.5 (장검, 창 1타 포함)
- PlayerCombat: 단검은 3타가 fDaggerLockEndRatio(기본 0.6)까지 재생되거나 공격이 아닌 상태로 넘어가기 시작하면 경직 해제
- 정건희 직접: Player 프리팹 daggerHitInterval 0.15, WeaponHolder_L 생성과 연결(위치, 회전, Scale 13), 무기별 휘두르기 이펙트 3개 연결, Player_Dagger 오버라이드에 2타와 3타 추가, 빌드 아이콘, PlayerAvatar 프리팹 왼손 홀더 연결, 보스 머티리얼 수정(12.08)

### 2026-12-08 (정건희) 무기별 공격, 타격 이펙트와 단검 양손 3연타 (Programming/GamePlay 브랜치, Claude 작업)
- PlayerCombat: 무기 종류별 휘두르기 이펙트(클릭 순간, Attack VFX Point 위치, 비우면 플레이어 위치와 정면)와 타격 이펙트(적 콜라이더의 플레이어 쪽 표면, 단검은 히트마다) 칸 추가. 파티클 재생이 끝나면 자동 삭제(반복 재생은 최대 10초). 멀티 상대 화면에는 보내지 않음
- Player.controller: Attack2(HumanM@Attack1H01_L), Attack3(HumanM@Attack1H01_R) 상태 추가, Bool DaggerCombo 가 켜졌을 때만 Attack 에서 Attack2, Attack3 로 0.15초마다 이어짐(2.5배속, 세 번째 찌르기 약 0.45초). 세 상태에 Attack 태그
- PlayerCombat 공격 중 판정을 상태 이름에서 Attack 태그로 변경, 공격마다 단검이면 DaggerCombo 설정(부활 Rebind 대비). PlayerHitDeathAnimator(김보민 파일)에 태그 판정 추가
- PlayerEquipment, NetworkPlayerAvatar: Weapon Holder Left 칸 추가, 단검이면 같은 모델을 왼손에도 생성. 분신도 공격 시 DaggerCombo 설정
- 확인: 컴파일 에러 0, 세 무기 휘두르기 이펙트 생성과 타격 이펙트 위치(적 표면), 재생 후 삭제
- 미확인: 단검 R, L, R 재생과 판정 3회 시점, 장검과 창 영향 없음, 양손 모델 방향, 이펙트 실제 화면 모습

### 2026-12-08 (정건희) QA 수정 요청 반영: 몬스터 방향, 스폰 자리, Floor_1/Floor_2 콜라이더와 NavMesh (Programming/GamePlay 브랜치, Claude 작업)
- EnemyAI: 길찾기 자동 회전(updateRotation) 끄고 Chase, Patrol, Return 중 실제 이동 방향(velocity)을 봄 (MOVE_TURN_SPEED 10). 길찾기 회전이 초당 120도라 반대편 플레이어를 쫓을 때 뒷걸음질로 다가오던 문제
- EnemySpawner: ClampToReachable 추가. 플레이어 위치에서 경로가 끊긴 스폰 자리는 끊긴 경로의 마지막 지점(갈 수 있는 가장 가까운 자리)으로 옮김
- Floor_2: 나무 인스턴스 11개에 붙어 있던 NavMeshModifierVolume(나무 배율로 맵 전체를 덮어 다시 구우면 NavMesh 가 삼각형 15개로 망가짐) 삭제, brige_s2/brige2_s3 레이어 Ground(플레이어 낭떠러지 검사가 Ground 만 봐서 다리에서 막히던 문제)와 걷기 가능 표시, Map 걷기 불가, Terrain 걷기 가능 표시, NavMeshBaker 굽기 기준 PhysicsColliders
- Floor_2: 장식 요소 콜라이더 끔 (rock_3, mushroom, mushroom2, Plane.056, Plane.054, Cylinder.056, Plane.029, Cylinder.057, tree4_2_s3 총 451개, 씬 오버라이드), 다시 굽기
- Floor_1: 나무, 바위 67개의 BoxCollider(나뭇잎 전체 크기)를 모델 메시 MeshCollider(convex 끔)로 교체. 길은 있는데 콜라이더에 막히던 넓이 약 2000m2 에서 13m2
- Enemy_Normal(1_1) 프리팹 캡슐 반지름 0.85 (정건희 직접 적용)
- 확인: 컴파일 에러 0, Floor_2 다리와 스폰 지점 15개 모두 시작 지점과 경로 연결, 소품 윗면 NavMesh 0, 배회 몬스터 정면과 이동 방향 차이 5도, 마을 복귀 후 인벤토리 아이콘 정상(재현 안 됨)
- 참고: Floor_2 절벽 가장자리 작은 틈은 지형 높이 격자(0.66m)와 경사 41.9도 제한 때문. Voxel 0.1 시험 시 빈 곳이 오히려 늘어 0.167 유지
- 미확인: 반대편 플레이어 추적 시 몬스터 방향 전환 육안 확인, QA 1번(죽지 않고 복귀 시 인벤토리 아이콘 안 보임) 재현 조건

### 2026-12-07 (정건희) 멀티 참가자 갑옷 색 구분 (Programming/GamePlay 브랜치, Claude 작업)
- 플레이어 모델 머티리얼 분리 완료 상태(갑옷 Player Armor, 나머지 Player)에서 참가자만 갑옷 색 변경, 호스트는 기본색
- PlayerArmorTint (새 파일, Multi): 이름이 "Player Armor" 인 머티리얼 칸에만 MaterialPropertyBlock 으로 _BaseColor 적용. 머티리얼 파일은 바꾸지 않음. 머티리얼 이름을 바꾸면 ARMOR_MATERIAL_NAME 도 같이 바꿀 것
- NetworkPlayerAvatar: 참가자 색 CLIENT_ARMOR_COLOR (0.44, 0.11, 0.17) 코드 고정. 호스트 PC 는 상대 분신 생성(Spawned) 시, 참가자 PC 는 내 씬 Player 를 처음 연결할 때(FillInput) 한 번 적용
- 프리팹 수정 없음
- 확인: 컴파일 에러 0, BossTest 에서 Player 에 적용 시 갑옷 29칸만 색 변경(화면 캡처), Player Armor.mat 색은 흰색 그대로
- 미확인: 2인 플레이(양쪽 화면 참가자만 색 변경), 사망 디졸브 중과 부활 후 색 유지

### 2026-12-07 (정건희) 보스 테이블 전환 (Programming/GamePlay 브랜치, Claude 작업)
- Tables/Boss.xlsx 새로 작성 (Player 와 같은 Id/Description/fValue 형식, 40행, 현재 BossTest 값), 변환 결과 Assets/Planning/Boss.json
- 데이터: BossRow, BossTable (TableRows), BOSS_JSON_PATH, LoadBoss, GetBossValue(Id, 기본값) (GameTables). 에디터는 GameCore 연결이 없어도 파일에서 읽음. 행이 없으면 기본값(인스펙터)과 오류 로그 1회
- 변환: TableConverterMenu 에 Boss 등록. ItemDataRegistry 에 bossTableJson 칸 추가 (GameCore 프리팹 연결은 작업자 직접)
- 적용: BossNidhogg.ApplyBossTable 이 Awake 에서 체력, 그로기, 머리별 간격과 후딜레이, 투사체, 장판, 가운데 호 수치와 머리 공격력(LeftDamage, CenterDamage, RightProjectileDamage)을 넣음. % 항목은 100 으로 나눔, RightProjectileHit 는 0/1
- 오른쪽 직접 적중 피해를 머리 공격력으로 넣어 3층 공격 배율이 같이 적용되게 함 (BossHead.SetAttackPower 추가)
- 순서 수정: 머리 체력 초기화를 BossNidhogg.Start 에서 Awake 로 옮김. 3층 배율(DungeonDifficultyScaler.Start)이 항상 그 뒤에 적용되어 배율 체력이 기본값으로 덮이지 않음. 3층 배율도 Boss 테이블(BossHealthMult, BossAttackMult) 우선
- 확인: 컴파일 에러 0, 변환 함수로 전체 테이블 검사 오류 0(확인 창 없이 Boss.json 만 기록), Boss.json 값 변경(그로기 7, 왼쪽 피해 77) 플레이 반영, % 변환(0.25, 0.4), 3층 배율 두 번 호출 시 한 번만 적용(체력 1500 에서 5250, 피해 77 에서 192.5), 확인 후 값 원복
- 참고: 왼쪽 위험 지대 초당 피해는 머리 공격력이 아니라 3층 공격 배율이 적용되지 않음 (기존과 같음)
- 미확인: 빌드에서 GameCore 연결 후 테이블 적용, 2인 플레이

### 2026-12-07 (정건희) 보스 가운데 머리 호를 콜라이더에 붙임 (Programming/GamePlay 브랜치, Claude 작업)
- 호 모양(안쪽 반지름 b, 바깥 반지름 a, 각도 30도)은 이전과 같고, 원의 중심을 공격 방향의 콜라이더 바깥면에서 b 만큼 뒤(GetArcCenter)로 옮겨 안쪽 호가 콜라이더에 닿게 함
- 판정, 예고 메시, 대상 선정 모두 이 원의 중심 기준. 정면 기준 맞는 길이는 a - b
- 참고: 호 양 끝(15도)의 안쪽 호는 정면보다 약간 뒤(b = 5 일 때 약 0.2m)라 콜라이더 쪽으로 조금 들어감
- 확인: 컴파일 에러 0, 원의 중심 z 56.22(머리 51.5, 콜라이더 정면 0.28m), 머리 기준 18도/원 중심 기준 12도 위치 적중, 원 중심에서 20.7m 위치는 피해 없고 21초 동안 새 공격 없음, 호 예고 화면 캡처
- 미확인: 2인 플레이

### 2026-12-07 (정건희) 보스 가운데 머리 공격 범위 계산 변경 (Programming/GamePlay 브랜치, Claude 작업)
- 실제 공격 범위 = 공격 범위 a(fCenterSectorRadius 20) - 제외 범위 b(fCenterArcExclude 5). 띠는 항상 콜라이더 바깥면에서 시작해 실제 공격 범위만큼 (이전: 콜라이더에서 b 만큼 비우고 a 까지)
- 대상 선정도 콜라이더 바깥면부터 실제 공격 범위 안인 대상만. b 가 a 이상이면 경고 로그 1회
- 확인: 컴파일 에러 0, 띠 메시 0.27~15.28m, BossTest 플레이에서 띠 예고 표시(화면 캡처), 16m 위치는 피해 없고 새 공격 시작 안 함, 3.5m 위치 적중
- 미확인: 2인 플레이

### 2026-12-07 (정건희) 보스 가운데 머리 공격을 호(띠) 모양으로 변경 (Programming/GamePlay 브랜치, Claude 작업)
- BossNidhogg: fCenterArcExclude(제외 범위, 5m) 추가. fCenterSectorRadius(20m)는 콜라이더 바깥면 기준 공격 범위로 의미 변경. 각도 30도 유지. 모두 추후 테이블 조정
- BossHead: 공격 방향으로 자기 콜라이더 바깥면까지의 수평 거리(c)를 계산해 c + 제외 범위 ~ c + 공격 범위, 각도 안이면 적중. 콜라이더가 없으면 c = 0. 제외 범위가 공격 범위 이상이면 경고 로그 1회
- 예고 메시를 안쪽 호부터 바깥 호까지의 띠로 변경 (안쪽 0 이면 부채꼴)
- 참고: c 는 공격 방향 중심선 하나로 재서 각도 전체에 같은 값을 씀 (현재 캡슐이 작아 양 끝 오차 수십 cm 이하)
- 확인: 컴파일 에러 0, 정면 c = 0.28m, 띠 메시 5.1~20.3m, BossTest 플레이에서 띠 예고 표시(화면 캡처), 제외 범위 안(3.5m) 피해 없음, 띠 안(11.5m) 적중
- 미확인: 2인 플레이

### 2026-12-07 (정건희) 보스 가운데 머리 공격을 부채꼴로 변경 (Programming/GamePlay 브랜치, Claude 작업)
- BossNidhogg: meleeRange(원형 반경) 삭제, fCenterSectorRadius(20), fCenterSectorAngle(30) 추가 (추후 테이블 조정)
- BossHead: 가운데 공격을 머리 꼭짓점, 고정한 대상 방향의 부채꼴 판정으로 변경 (수평 거리 반경 이하, 좌우 각도 절반 이내). 반경보다 먼 대상은 공격 시작 안 함
- 예고: Warning 프리팹 재질에 부채꼴 메시(BossSector)를 실행 중 생성해 교체. 노란색에서 빨간색 연출은 BlinkZone 으로 원형 예고와 공유
- 멀티: RPC 변경 없음 (대상 위치와 예고 시간만 전달, 꼭짓점은 각 PC 의 머리 위치)
- 확인: 컴파일 에러 0, BossTest 플레이에서 부채꼴 예고 표시(화면 캡처), 예고 고정 후 각도 밖으로 이동 시 피해 없음, 부채꼴 안에서 적중
- 미확인: 2인 플레이

### 2026-12-07 (정건희) 보스 FSM/BT 기획(V0.3) 반영 (Programming/GamePlay 브랜치, Claude 작업)
- BossNidhogg: 머리 파괴 경직(useStaggerOnHeadDeath, staggerTime) 삭제, 그로기 진입 시 가운데 머리 공격 취소, 측면 사망 조회(IsLeftDead, IsRightDead) 추가
- BossHead: 공격 간격을 AttackReady 시작 기준으로 변경, 머리별 후딜레이 추가(왼 1초, 오 1초, 가운데 0.8초)
- 왼쪽: 추가 발사를 첫 발 후 1회 판정으로 변경(maxConsecutiveShots 삭제), 두 번째 착탄점 0.8초 예고
- 오른쪽: 장판을 바로 깔던 방식에서 1초 예고 후 투사체 2발 발사, 착탄 시 장판 설치로 변경. 상한 분리(이동 2, 공격 1, 날아가는 투사체 포함), 상한이면 시전 대기(오래된 장판 삭제 방식 폐기), 유지 시간 분리(10초, 6초). 직접 적중 판정 bRightProjectileHit, fRightProjectileDamage 추가 (기본 꺼짐, 0)
- 가운데: 죽은 측면 머리의 구역을 대상 탐색에 추가 (Phase 2 는 파괴된 구역 추가, Phase 3 는 전 구역)
- 머리 사망 시 발사 전 예고만 취소, 발사된 투사체와 장판은 유지. 보스 사망 후 착탄 효과 없음
- BossTest 씬 값: 투사체 속도 6, 착탄 반경 4, 추가 발사 25%, 공격속도 감소 0.4, 왼쪽 피해 80, 가운데 피해 150 (추후 테이블 조정)
- 확인: 컴파일 에러 0, BossTest 플레이에서 오른쪽 착탄 후 장판 생성(피해 0), 8초 뒤 이동 2 공격 1, 왼쪽 착탄 위험 지대, 왼쪽 처치 후 왼쪽 구역에서 가운데 공격, 예고 중 그로기 진입 시 피해 없음, 그로기 6초 후 최종전
- 미확인: 왼쪽 두 번째 발사(25%), 머리 사망 후 날아가던 투사체 착탄, 2인 플레이
- 참고: 좌우가 공격 중이면 가운데가 공격하지 않는 기존 규칙(반대도)은 유지. IsAttacking 에 후딜레이와 투사체 비행 시간은 포함하지 않음
- 보스 등장(Spawn) 단계는 등장 연출이 없어 미구현

### 2026-12-07 (정건희) 몬스터가 공격 사거리 앞에서 멈추는 문제 수정 (Programming/GamePlay 브랜치, Claude 작업)
- 문제: 몬스터가 추적하다 사거리 앞에서 멈추고 공격하지 않음
  - 원인: 에이전트는 바닥 거리(사거리 x 0.8)에서 멈추는데 EnemyAI.IsTargetInRange 는 높이를 포함한 3D 거리로 판정. 적 프리팹 10종 모두 NavMeshAgent Base Offset 1 이라 기준점이 1m 떠 있어 사거리 밖으로 판정되고 Chase 에 머묾 (불, 어둠은 사거리 1 이라 0.8 에서 3D 1.28 로 공격 불가)
- EnemyAI.FlatDistance 추가, 사거리 판정(IsTargetInRange)과 인식 판정(UpdateAwareness)을 높이를 뺀 바닥 거리로 변경. 피해 판정(IsInAttackShape), DistanceFromSpawn 과 같은 기준
- 확인: 컴파일 에러 0, Enemy_Fire 값으로 0.8 거리 판정이 3D 1.28(사거리 밖)에서 바닥 0.8(사거리 안)로 바뀌는 것 계산 확인
- 미확인: 싱글/2인에서 불, 어둠, 1층 몬스터가 다가와 공격하는지

### 2026-12-07 (정건희) 안 쓰는 코드 정리 (Programming/GamePlay 브랜치, Claude 작업)
- InventorySystem.DropItem(ItemData) 삭제 (호출하는 곳 없음, G키 드롭은 DropHoveredItem 사용)
- DropHoveredItem: 인벤토리 제거 분기를 RemoveItemAtSlot(owner) 한 줄로 정리 (동작 같음)
- UseItem: null 검사 뒤의 playerEquipment?. 4곳을 playerEquipment. 로 정리
- DropItem 을 가리키던 주석 수정: ItemData.itemPrefab, PlayerController 헤더
- 미해결 [정리] 항목 삭제. UseConsumableByType, GetConsumableCount 는 이미 삭제되어 있었고, 비전투 보호막 재충전은 11.27 에 제거, 세트 흡혈은 SetBonus 테이블 fLifeSteal 로 동작 중
- 확인: 컴파일 에러 0, DropItem 참조 0
- 미확인: G키 드롭(싱글, 2인), 우클릭 무기/방어구/유물 장착

### 2026-12-07 (정건희) 참가자 화면 몬스터 AI 상태 동기화 (Programming/GamePlay 브랜치, Claude 작업)
- 문제: 참가자 PC 는 EnemyAI 가 꺼져 있어 CurrentState 가 Idle 에 멈춤. 상태를 읽는 EnemyAttackAnimator, EnemyAttackModelSwap, EnemyFacePlayer(김보민)가 참가자 화면에서 공격 모션, 공격 모델 교체, 몸 돌리기를 하지 않음
- NetworkEnemy: [Networked] State 추가. 호스트가 FixedUpdateNetwork 에서 EnemyAI.CurrentState 를 기록하고, 참가자는 Render 에서 바뀌면 EnemyAI.ApplyNetworkState 로 반영
- EnemyAI.ApplyNetworkState: CurrentState 만 바꾸고 상태 진입 처리는 하지 않음 (참가자 PC 는 에이전트가 꺼져 있음). 사망 알림이 먼저 온 경우 Dead 를 유지
- 김보민 파일(상태를 읽는 컴포넌트 3개)은 수정하지 않음
- 참고: 참가자 화면의 EnemyFacePlayer 는 자기 화면 기준 가장 가까운 플레이어를 보고 돌아, 두 플레이어가 양쪽에 있으면 호스트 화면과 몸 방향이 다를 수 있음 (판정은 호스트 기준이라 결과에는 영향 없음)
- 확인: 컴파일 에러 0, ApplyNetworkState 와 State 반영 확인
- 미확인: 2인 플레이에서 참가자 화면 공격 모션, 불/물/바람 공격 모델 교체, 추적 시 몸 돌리기, Console 에러

### 2026-12-07 (김보민) 아트 반영 도구, 학자 판매, 몬스터 모델, 1층 맵 (Programming/UI 브랜치, Claude 작업)
- UI 화면 비율: UIScreenRatioFixer (Yggdrasil/UI 화면 비율 맞추기). 루트 캔버스 CanvasScaler 를 1920x1080 ScaleWithScreenSize(Match 0.5)로, 1920x1080 고정 크기 자식 패널은 화면 꽉 채우기로 바꿈 (Title 제외)
- 마을 콜라이더: TownColliderRebuilder (Yggdrasil/마을 콜라이더 다시 배치). Map 장애물 콜라이더를 지우고 모델 발밑 단면 기준 상자(AutoCollider)로 다시 만듦. 납작한 판, 15m 넘는 큰 덩어리, 풀/데칼/지형은 제외
- NPC 콜라이더: NPCColliderFitter (NPC 콜라이더 모델에 맞추기, 학자 크기 다른 NPC 에 맞추기)
- 학자 유물 판매: 판매 전용 유물 감정 없이 판매 허용을 넣었다가 요청으로 원래대로 되돌림 (모든 유물은 감정 후 판매). 테스트 메뉴 DebugGiveRelics 는 남김
- 학자 새 모델: Scholar_Idle.fbx(뼈대 + 대기), Scholar_Idle_Texture.png(fbx 안 텍스처 추출). ScholarRigInstaller (학자 새 모델 적용) 가 Generic 설정, Scholar_Idle.controller, Scholar_Idle.mat 생성 후 NPC/NPC_Scholar 아래 ScholarModel_Rig 로 넣고 예전 ScholarModel 은 끔. 가로 위치는 NPC_Scholar 중심
- 몬스터: MonsterAnimatorLinker (1_1 Museroom 컨트롤러), NormalMonsterInstaller (2층 공룡/거북이, 3층 거미/박쥐 새 모델과 Idle/Run/Attack 컨트롤러, Floor_3 프리팹 생성, 3층 스폰 교체 메뉴는 프리팹 없으면 설치부터 자동 실행)
- 나무 재질: tree_V_M(=b-s1.mat, 셰이더 b-s1-s 교체), tree2_V_M.mat + b-s1-s 1.shadergraph 추가. TreeMaterialApplier 가 tree/tree (n) 은 b-s1, tree2/tree2 (n) 과 b 는 tree2_V_M, b-s1 셰이더/부모 재질 복구
- 1층 맵 교체: 아트 stage1 패키지에서 없는 에셋만 추가(stage1.unity, Stage1 Terrain.asset 새 GUID, Global Volume Profile_V, 재질 2, Plane.001 프리팹, NewLayer 16 갱신). Floor1MapReplacer (1층 맵 교체) 가 Map 배경 교체, Terrain 오브젝트 유지하고 지형 설정 복사, 바위/나무/울타리는 Ground 레이어 + 걷기 금지 + 상자 콜라이더, 스폰/줄기/포탈 높이 맞춤
- 그 외: FloorMapScaler (층 맵 크기 조절 창), SpawnPointSpreader (스폰 포인트 NavMesh 위 고르게 배치), TitleCameraRotator (타이틀 대기 중 카메라 y축 회전, 타이틀 씬 오브젝트에 붙임, 씬 끝나면 카메라 원위치)
- 확인: 각 도구는 Unity 에서 실행 결과 확인 필요 (작성만 완료)
- (오후) 몬스터 스폰 안 되던 문제: DungeonCore 프리팹 EnemySpawner.spawnPoints 가 빈 칸 1개뿐이고 씬마다 등록이 없었음. EnemySpawner.CollectSceneSpawnPoints 추가 (빈 칸 제거, 비어 있으면 같은 씬 SpawnPoint 자동 등록). 정건희 파일, 김보민 수정 주석 표시
- (오후) CameraFollow 회전 칸 추가를 했다가 요청으로 원래 코드로 되돌림. 씬 전용 각도는 SceneCameraAngle (씬에 붙이면 그 씬에서만 메인 카메라 각도 변경, 나가면 복구)
- (오후) FloorMapScaler: 지형은 Transform 크기로 안 줄어서 TerrainData.size 도 배율 적용 (처음 한 번 "원래이름_씬이름" 복사본 생성, 2층은 New Terrain 4_Floor_2), 점/스팟 조명 범위도 배율 적용. 2층은 NavMeshBaker 와 Terrain 의 NavMeshSurface 가 겹쳐 있어 Terrain 쪽을 끄기로 함
- (오후) 몬스터: MonsterSizeWindow (몬스터 크기 조절 창, 프리팹 루트 크기), EnemySpawnAppear + EnemySpawnAppearAdder (등장 시 모델만 0 에서 커지며 튀어 오름, 이펙트 칸 선택)
- (오후) 새 UI 이미지: NewUIImageApplier (새 UI 이미지 적용 12.07). InventorySlot 에서 UI_슬롯칸, Close_ 에서 UI_X버튼, 타이틀 텍스트 에서 UI_ 타이틀로고, 인벤토리 에서 UI_인벤창, 확인 팝업 UI_상점창 에서 UI_ 구매,판매컨펌창, 공격 유물 4종 아이콘. UI_창 은 쓸 곳 미정
- (저녁) 타이틀 카메라 분리: GameCore(Main Camera)는 DontDestroyOnLoad 라 타이틀 씬에서 고친 카메라 값이 마을까지 남았음. TitleCamera(타이틀 씬 전용 카메라, 켜져 있는 동안 다른 카메라 끔, secondsPerTurn 회전) + TitleCameraSplitter (타이틀 카메라 따로 만들기) 로 분리. 타이틀 화면은 TitleCamera 만 수정. TitleCameraRotator 는 이전 방식(시야각 복구 추가)
- (저녁) 마우스 올리면 배경 페이드: HoverFadeImage (버튼에 붙임, 평소 투명, 올리면 페이드 인, 떼면 페이드 아웃). 타이틀 버튼 4개에 수동, NPC 대화 선택지 버튼은 HoverFadeAdder (NPC 대화 버튼에 마우스 페이드 붙이기)
- (저녁) Floor_1.unity 병합 충돌: 원격 Programming/UI 의 Floor_1 변경(테스트 Sphere, Map (1) 정리)보다 이 PC 의 새 1층 맵 쪽을 선택
- (밤) 플레이어 동작: 새 걷기(Walk.fbx), 달리기(Run.fbx) 내용 교체 + PlayerAnimRefresher (동작 구간을 새 파일 길이로). 데스모션, 달리기 2 는 기존 파일과 동일. MainCharacter rigging.fbx 새 버전은 원격에 이미 반영됨
- (밤) 무기별 동작 (정건희 요청: 걷기/뛰기/공격/대기 무기별, 피격과 죽음 공통): 에셋 Kevin Iglesias Human Melee Animations FREE 추가. WeaponAnimLinker (무기별 플레이어 동작 연결) 로 Player_Dagger(1H), Player_Sword(2H), Player_Spear(Polearm) 오버라이드의 Idle/Attack/Run 연결, 뛰기는 세 무기 공통 Run01_Forward, 걷기는 기본 Walk
- (밤) 용량 정리 도구 StorageCleanup (저장소 용량 정리 12.07 정건희 요청) 작성: UI 중복 이미지, 마을 지형 중복(Village Terrain 삭제, New Terrain 사용), stage2/SampleScene, TMP 예제 폴더(쓰는 폰트만 Programming/UI/Fonts 로 이동)
- (밤) 용량 정리 실행 결과: 대부분 원격에서 이미 정리됨(폰트는 Programming/UI/Fonts). Terrain (1) 프리팹 지형 충돌이 지워진 Village Terrain 을 가리키던 것을 New Terrain 으로 수정
- (밤) EnemyAI: NavMesh 밖 몬스터를 6m 안 NavMesh 로 Warp, 실패 시 매 프레임 AI 쉼 + 경고 1회 (정건희 파일, 김보민 12.07 표시)
- (밤) 2층 줄기 E 안내 안 뜨던 문제: 맵 축소 때 StemManager_Object 자식(StemConnector)이 SKIP 이름에 걸려 안 옮겨짐. FloorMapScaler 수정 + '줄기 상호작용 위치를 줄인 맵에 맞추기' 메뉴
- (밤) 3층 박쥐 임시 제외: BatSpawnRemover (3층 박쥐 스폰을 거미로)
- (밤) 게임 오버 화면이 Floor_1 에만 있어 2,3층 사망 시 안 뜸: GameOverPanelAdder (게임 오버 화면 모든 층에 넣기)
- (밤) 층 카메라: Floor_3 만 시야각 47, Offset 등이 달랐음. FloorCameraSync (모든 층 카메라 값을 마을과 같게)
- (밤) CoinFlipUI 연출 강화: 진짜 동전처럼 뒤집힘 + 튀어 오름(창 위쪽 넘지 않게, 기본 70), 뒤 빛, 성공 금빛 번쩍 + 금화 조각 터짐(창 안에서 튕김) + 펀치, 실패 붉은 번쩍 + 흔들림 + 회색 파편. 결과 글씨 '강화 성공!' 금색 / '강화 실패' 붉은 갈색, 테두리 없이 Bold + FaceDilate
- (밤) 층 이동 중 몬스터 공격 멈춤: EnemyAI 가 씬 로딩 중(GameManager.IsSceneLoading 추가)이거나 확인창이 열려 있으면 공격 흐름을 끊고 대기 상태로 쉼. 취소하면 대기에서 다시 판정 (정건희 파일, 김보민 12.07 표시)
- (밤) 3층 스폰 안 되던 문제: 3층 포인트 판정 거리가 6m 이고 일부는 바닥보다 10m 이상 높아 3D 거리로는 안 걸림. EnemySpawner 를 바닥 거리(높이 무시) + 최소 12m 로 판정, 생성 자리를 25m 안 NavMesh 바닥으로 내림 (정건희 파일, 김보민 12.07 표시)
- (밤) 정신력 0 화면: 일정한 깜빡임에서 여러 물결을 겹친 불규칙한 출렁임으로 변경. 비네트가 부풀고 기울며 흔들림, 실행 중 만드는 Volume 으로 렌즈 일그러짐(볼록오목 교차) + 색 번짐. 인스펙터 '정신력 0 울렁임' 에서 세기/속도/렌즈/색 번짐 조절 (HUDManager)
- (밤) 3층 몬스터가 생긴 직후 안 보이던 문제: 멀티 생성(Runner.Spawn)은 원점에서 먼저 만들어져 NavMeshAgent 가 원점에서 가장 가까운 NavMesh(3층은 맵 구석 약 53, 342)에 붙고 그쪽으로 끌려감. EnemySpawner 에서 생성 직후 agent.Warp(생성 자리) (정건희 파일, 김보민 12.07 표시)
- (밤) 몬스터 체력바: 몬스터 루트 크기를 줄여도 체력바는 원래 크기(루트 1 기준) 유지. HealthBarBillboard 가 시작할 때 부모 크기만큼 되돌려 키움 (keepOriginalSize)
- (밤) 3층 거미 아이템 안 떨어짐: 코드 문제 아님. Monster.json 의 Enemy_Normal(3_1) DropGroup 이 비었고 Drop.json 에 3층 그룹 없음. (달란은 정상 지급)
- (밤) 줄기 동서남북이 화면과 엇갈리던 문제: 게임 카메라가 +X(회전 Y 90)를 봐서 월드 동쪽이 화면 위로 보임. StemDirectionFixer (줄기 동서남북을 화면 기준으로 맞추기 1, 2층) 로 화면 위 북, 아래 남, 오른쪽 동, 왼쪽 서로 direction 과 이름 변경

### 12.08
- 몬스터 위로 플레이어가 올라타 떠 있거나 끼던 문제: 크기를 줄인 몬스터 캡슐이 낮고 절반이 땅에 묻혀 둥근 윗면을 타고 오름. EnemyAI.FitBodyCollider 로 몸 충돌체를 땅부터 2.6m 세운 기둥으로 맞춤, PlayerController 는 몬스터(Tag Enemy)와 닿은 동안 위로 밀리는 속도 제거 (둘 다 정건희 파일, 김보민 12.08 표시)
- PlayerAvatar_1 은 멀티용 분신(내 분신은 모델과 충돌체 꺼짐)이라 그대로 둠
- 확인창 위로 인벤토리 수량 글자(정렬 35)가 비쳐 보이던 문제: UIPopupLayer.BringToFront 추가, 상점 구매/판매 확인창과 ConfirmDialogUI 를 열 때 자체 Canvas 정렬 60 (수량 35 위, 툴팁 80 아래)
- 줄기 E 한 번에 줄기 위/아래 선택창과 포탈의 '마을로 돌아가시겠습니까?' 확인창이 같이 뜨던 문제: StemChoicePanelUI.IsOpen 추가, 선택창이 열리면 확인창을 닫고(ConfirmDialogUI.Cancel), 선택창이 떠 있는 동안 ConfirmDialogUI.Show 무시
- 3층 줄기(올라가기 전용)에 윗층으로/마을로 선택창: StemConnector 가 UpOnly 에서도 선택창이 연결돼 있으면 선택창 표시, OnChooseTown 추가(확인 후 마을로, 멀티면 파티 이동). StemChoicePanelUI 가 3층 줄기면 버튼 글자를 윗층으로/마을로 로 바꾸고 아래 버튼을 마을로 연결. Floor3StemPanelAdder 로 2층 선택창을 3층 Canvas 에 복사해 연결 (StemConnector 는 정건희 파일, 김보민 12.08 표시)
- 정신력 0 시야 좁아짐: 울렁임 Volume 에 Vignette 추가, 가장자리가 검붉은 보라로 조여 오고 숨 쉬듯 출렁임. 인스펙터 sanityTunnelAmount/Pulse/Color 로 조절 (HUDManager)
- 창 깊이감: PanelDepthFX 추가 (뒤 배경 어둡게, 창 그림자, 페이드 인 등장, 제목 글자 붉은 번짐(글자는 고정), 버튼 그림자, 시간 멈춰도 동작). GameOverPanel 프리팹에 부착(제목 DeathText), ConfirmDialogUI 는 Awake 에서 자동 부착
- 몬스터가 땅에서 떠 보이던 문제: 프리팹 NavMeshAgent baseOffset 이 모두 1. EnemyAI.GroundToVisual 로 모델 발밑을 재서 baseOffset 을 맞추고, 몸 기둥 아래끝도 발밑에 맞춤 (정건희 파일, 김보민 12.08 표시)
- 사망 화면 테스트 메뉴: DebugGameOver (Yggdrasil/테스트/사망 화면만 띄우기, 닫기, 진짜 사망 처리 없이 창만 표시)
- 쓴 열쇠 자동 소멸: 줄기를 열면 PartyKeyRing.ConsumeKeyItem 으로 인벤토리의 같은 열쇠 아이템 제거 (StemManager.TryInsertKey 에서 호출, 정건희 파일, 김보민 12.08 표시)
- 창고 아이콘이 창 왼쪽 아래에 몰려 그려지던 문제: 꺼진 창에서 아이콘을 놓아 칸 위치가 0. StorageUI.OpenStorage 에서 창을 켠 뒤 레이아웃 즉시 계산하고 RefreshAllIconPositions 로 다시 맞춤
- 학자 감정창 ESC 가 대화창으로 안 돌아가던 문제: InventoryUI 의 ESC 가 먼저 감정창을 닫아 복귀 연결이 지워짐. 감정창이 열려 있으면 InventoryUI 는 ESC 를 넘김
- 판매창에 같은 아이템이 여러 줄로 뜨던 문제(유물, 여러 묶음 포션): StageForSale 에서 같은 아이템은 한 줄로 합쳐 수량만 늘리고, 판매 시 SellStacksByCount 로 여러 묶음에서 차감, 칸 우클릭 해제 시 수량 1 감소, 판매/취소 후 남은 어두운 표시 전부 해제 (ShopSystem)
- 상점 구매가가 판매가보다 싸던 문제: 구매가를 표 기준 가격(nPrice) x buyPriceRatio(1) 로 자동 계산, 판매가(x0.3)보다 항상 비싸게 (ShopSystem.ApplyTableBuyPrices, useTableBuyPrice)
- 상호작용 범위와 아이템 줍기 범위가 겹칠 때 아이템 우선: InteractionHint 가 문구를 'E - 줍기' 로 바꿔 표시, NPCInteractable 과 HouseDoorInteractable 도 DroppedItem.AnyInRange 면 E 를 양보 (줄기, 포탈은 원래 양보)
- 주운 열쇠로도 줄기 열기: PartyKeyRing.Has 가 파티 열쇠 목록에 없으면 인벤토리의 같은 열쇠 아이템(에셋 이름 비교)도 인정, 열면 ConsumeKeyItem 으로 인벤토리 열쇠 제거 (정건희 파일, 김보민 12.08 표시)
- 줄기 상호작용 범위 확대: StemConnector.Awake 에서 트리거가 반경 4.5m 보다 작으면 기존 트리거를 끄고 같은 자리에 4.5m 구 트리거 하나로 교체 (E 문구, 선택창 모두 이 트리거 공유, 정건희 파일, 김보민 12.08 표시)
- 무기별 잡는 위치: WeaponGripOffset (무기 모델 프리팹 루트, 긴 방향으로 길이 비율만큼 미끄러뜨리기 + 추가 위치/회전, 플레이 중 값 바꾸면 바로 반영). WeaponGripSetup 메뉴로 단검/장검/창 프리팹에 부착, 창은 -0.3 (+ 는 창날 쪽으로 감)
- 단검 대기는 양손(CombatIdle2H01), 공격은 한손 단검(Attack1H01_R) 유지 (Player_Dagger 오버라이드 직접 수정 + WeaponAnimLinker MAP 동일하게)
- 창 잡는 위치 slideAlongLength 0.1 로 조정 (-0.3 은 자루 끝을 잡음)

### 12.09
- 집 PC 병합 충돌(Memory.md, StemDirectionFixer.cs.meta, Floor_1~3.unity) 은 모두 원격 쪽 사용. 집 PC 의 12.07 장면 변경(줄기 이름, 정신력 울렁임 값)은 원격에 이미 같은 내용이 있었음
- 위그드라실 포탈 (YggdrasilPortal, 정건희 파일, 김보민 12.09 표시)
  - 층에 도착했을 때 포탈 범위 안에 서 있으면 'E - 마을로' 가 바로 뜨던 문제: 시작 시 트리거와 E 안내를 꺼 두고, 플레이어가 범위 밖으로 한 번 나가면 다시 켬
  - 2층, 3층 포탈은 마을 대신 '윗층으로 올라가시겠습니까?' 확인 후 FloorManager.GoUpOneFloor. 1층 포탈은 그대로 마을로
  - 처음에 넣었던 '1층이 아니면 포탈 끄기' 는 취소 (2층 포탈도 쓰기로 함)
- 창고 그림이 던전 다녀온 뒤 흰 네모로 보이던 문제 (StorageUI): 창고를 열 때 칸마다 아이콘 다시 넣기, 빈 칸 아이콘 끄기, 남은 점유 표시 제거, HouseSystem 참조 다시 찾기
- 열쇠 정리
  - InventorySystem.AddItem: 같은 열쇠(FloorKeyData, 에셋 이름)를 이미 가지고 있으면 새로 넣지 않고 주운 것으로 처리
  - PartyKeyRing.Clear (마을 도착) 에서 인벤토리의 열쇠 아이템도 모두 제거 (정건희 파일, 김보민 12.09 표시)
- 장비칸 그림: EquipSlotFrameSetup 메뉴 (Yggdrasil/인벤토리 장비칸에 칸 그림 넣기 (마을, 1~3층)). 투구, 신발, 유물은 UI_슬롯칸, 무기, 갑옷, 바지는 UI_창, 실행 시 UI 그림 다시 불러오기
- UI_슬롯칸.png, UI_인벤창.png 를 UI 담당이 준 파일로 덮어씀 (기존과 픽셀 동일)
- 아이템 칸 배경 오로라 효과: RarityAuroraFX (진하기 0.26~0.42 숨쉬기, 색 살짝 흔들림, 비스듬한 빛 띠 흐름, 시간 멈춰도 동작). 인벤토리, 창고 점유 배경과 장착된 장비칸 등급 배경에 적용
- 장비칸 진하기 (EquipmentSlotUI): 장착 칸 그림 1, 빈 칸 0.55, 장착 등급 색 0.22 부터 일렁임
- 학자 유물 판매창 (ShopSystem)
  - 상인과 같은 '판매' 버튼 표시(담은 것 한꺼번에 판매), 구매 버튼 숨김, 구매 탭으로 못 넘어가게
  - 판매 버튼을 창 가운데로 옮기고 맨 앞에 그림(가려서 안 눌리는 것 방지), 상인 판매창 열 때 원래 자리로
  - 판매 버튼 누를 때 Console 확인 기록 (임시)
- 사운드 1차 (마을 묶음) 반영
  - mp3, wav 를 wav 44.1kHz 로 변환(효과음 모노, 배경음 스테레오), 작은 효과음은 최대 -1dB 까지 키움. Assets/Planning/SFX 에 SFX_, BGM_ 이름으로 넣음
  - 들어간 것: BGM_Town, SFX_CoinFlip, EnhanceSuccess, EnhanceFail, InscribeApply, InscribeReset, UIClick, UIOpen, DoorOpen, ItemDrop, DungeonPopup, StorageOpen, FootstepWalk, FootstepRun
  - AudioManager 이름 추가(맨 뒤에만): BGMTrack.Title, SFXClip.DungeonPopup, StorageOpen, FootstepWalk, FootstepRun
  - AudioAutoBinder 메뉴 (Yggdrasil/사운드 파일 자동 연결 (Planning/SFX)): 폴더의 SFX_이름, BGM_이름 파일을 GameCore 프리팹 AudioManager 목록에 자동 연결, 기존 볼륨 유지
  - 창고 열고 닫을 때 StorageOpen, 마을 포탈 던전 입장 확인창 뜰 때 DungeonPopup 재생
  - 벨라(상점) 대사 타이핑에도 글자마다 UIClick (ShopSystem.TypeDialogue)
  - 아이템 놓는 소리 ItemDrop: 인벤토리에서 칸 옮길 때(MoveItem 성공), G 로 바닥에 버릴 때
  - 발소리 PlayerFootstepAudio (새 파일): 움직이면 걷기, 달리기 소리 반복, 멈추거나 시간 정지면 끔. AudioManager 가 내 플레이어에 자동으로 붙임, AudioManager.GetSFXClip 추가
- 설정창 볼륨 슬라이더가 안 움직이던 문제 (SettingUI): Title 씬 슬라이더 배경, 채움, 손잡이 Raycast Target 이 꺼져 있었음. 시작 시 코드로 켬
- 소리가 하나도 안 나던 원인: Title, Town 씬의 GameCore 가 AudioManager 소리 목록을 빈 목록(크기 0~1)으로 덮어쓰고 있어서 프리팹에 연결한 소리가 무시됨. 두 씬의 덮어쓰기 줄 삭제, AudioAutoBinder 가 씬 덮어쓰기도 되돌리게 보강
- 던전 입장 팝업 소리(DungeonPopup) 추가 사용처: 열쇠 획득 안내 카드가 새로 뜰 때(KeyNoticeUI), 타이틀 메뉴 버튼 누를 때(TitleSceneUI, 같은 메뉴 줄 버튼 + 방 코드 창 버튼)
- 타이틀 버튼에 마우스 올려 진해질 때 UIOpen 소리 (HoverFadeImage, Title 씬에서만. 다른 씬은 hoverSoundEverywhere 켜면)
- 달리기 발소리: FootstepRun 대신 걷는 소리를 1.5배속(runPlaybackSpeed)으로 재생, 걷기와 달리기 전환 때 끊지 않고 속도만 바꿈 (PlayerFootstepAudio)
- 확인창(ConfirmDialogUI.Show)이 새로 뜰 때마다 DungeonPopup 소리. 포탈(마을로, 윗층으로, 던전 입장), 줄기 확인창 모두 해당. 포탈 쪽 개별 재생은 빼서 두 번 안 나게
- 줄기 선택창(StemChoicePanelUI)이 뜰 때도 DungeonPopup 소리
- 변경: 확인창은 뜰 때가 아니라 '예' 누를 때 DungeonPopup. 타이틀은 싱글, 멀티 플레이 버튼만 DungeonPopup (설정, 종료, 방 코드 창 버튼은 소리 없음)
- 줄기 선택창도 뜰 때가 아니라 위, 아래(마을로) 버튼 고를 때 DungeonPopup
- 공격 소리: PlayerCombat.TryAttack 에서 무기별 AttackDagger, AttackSword, AttackSpear 재생 (정건희 파일, 김보민 12.09 표시). 사운드 담당 파일이 오기 전까지 쓸 임시 휘두르는 소리(노이즈로 만든 짧은 바람 소리) 3개를 Planning/SFX 에 넣음. 진짜 파일이 오면 같은 이름으로 덮어쓰면 됨
- 창 임시 공격 소리를 더 묵직하게(0.55초, 낮은 바람 + 낮은 쿵 소리)
- 임시 공격 소리 3개 다시 만듦: 휘두르는 바람 소리 뒤에 '퍽' 타격음(짧은 노이즈 + 낮은 쿵). 단검 0.2초 가볍게, 장검 0.28초, 창 0.3초 가장 묵직하게
- 공격 타격음을 드럼 같은 쿵 대신 '철퍽' 하는 젖은 타격(짧은 노이즈 터짐 + 낮은 몸통 노이즈, 음높이 있는 소리 없음)으로 다시 만듦
- 열쇠 획득 안내 카드 소리를 DungeonPopup 에서 EnhanceSuccess 로 변경 (KeyNoticeUI)
- 단검 공격 소리를 3연타로: 짧은 휙+철퍽 3번, 0.15초 간격(Player 프리팹 daggerHitInterval 0.15 와 맞춤), 마지막 타가 가장 셈, 총 0.45초
- 공격 소리 둘로 나눔: 휘두를 때는 처음의 휙 소리(SFX_Attack*, 단검은 휙 3번 0.15초 간격), 몬스터를 맞혔을 때만 철퍽(SFX_Hit*, 새 이름 HitDagger, HitSword, HitSpear 를 SFXClip 맨 뒤에 추가). PlayerCombat.OnHit 에서 재생, 같은 순간 여러 마리를 맞혀도 한 번만 (정건희 파일, 김보민 12.09)
- 효과음이 가끔 안 나던 원인 (AudioManager 풀): 짧은 소리의 반납 예약(ReturnToPool)이 같은 소스로 새로 튼 다른 소리를 Stop 하고, Update 와 반납 예약이 같은 소스를 풀에 두 번 넣어 두 소리가 한 소스를 나눠 씀. 소스마다 재생 번호를 두고 번호가 같을 때만 반납, 풀 중복 넣기 막음
- GameCore 프리팹 sfxEntries 에 HitDagger, HitSword, HitSpear(26~28) 직접 추가
- 아이템 찹찹 소리: 새로 만든 SFX_ItemPlace(옮겨 놓기, 0.17초), SFX_ItemEquip(장착, 0.21초 조금 더 묵직). SFXClip.ItemPlace 맨 뒤 추가
  - ItemPlace: 인벤토리 칸 옮기기(MoveItem), 창고 안 옮기기와 회전, 장비 벗어서 인벤토리로
  - ItemEquip: 우클릭 장착(무기, 방어구, 유물)
  - G 로 바닥에 버리기는 원래 아이템 놓는 소리(ItemDrop) 그대로
  - wav.meta 직접 만들고 GameCore 프리팹 sfxEntries 에 ItemEquip(6), ItemPlace(29) 추가, 음높이 0.95~1.05 로 살짝 달라지게
- 타이핑 소리(SFX_UIClick)를 앞 무음 빼고 0.06초로 짧게 자른 소리를 만들어 UI 버튼(새 이름 UIButton, 공통 클릭음과 감정하기), 아이템 옮기기(ItemPlace), 장착(ItemEquip) 에 씀. 찹찹 소리 파일은 이 소리로 덮어씀. 대사 타이핑은 원래 길이 그대로
- 회전 소리와 장착 소리 맞바꿈: 인벤토리, 창고 회전은 ItemEquip(짧은 클릭), 우클릭 장착과 장비 벗기는 UIOpen(원래 회전 소리)
- 보스 체력바 (BossHealthBarUI 다시 만듦)
  - 게임 시작 시 스스로 만들어지는 화면 위쪽 체력바 (씬 배치, 보스 스크립트 수정 없음). 씬의 BossHead 를 역할(왼쪽, 오른쪽, 가운데)로 찾아 체력을 매 프레임 읽음
  - 플레이어가 가운데 머리에서 45m 안에 있을 때만 표시, 가운데 머리가 죽으면 사라짐
  - 서브 머리(왼쪽, 오른쪽) 중 하나라도 살아 있으면 서브 바 2개를 나란히, 둘 다 죽으면 메인 바(니드호그) 하나로 바뀜
  - 맞으면 흰 잔상이 천천히 따라 줄어듦, 바 안에 현재/최대 체력 숫자, 글꼴은 씬의 다른 글자에서 빌려 씀
- 찹찹 소리(ItemPlace) 더 넣은 곳: 인벤토리와 창고 사이 옮기기(드래그, 교환, Ctrl/우클릭 이동, InventorySlot.RemoveFromContainer), 학자 감정창 올리기와 내리기, 상점과 학자 판매창에 담기와 빼기(StageForSale, UnstageSlot), 사고팔기 확정(원래 파일 없던 ItemPickup 자리)
- UI 버튼 공통 클릭음: AudioManager.Update 에서 마우스 왼쪽 클릭 시 UI 레이캐스트로 버튼(눌림 가능)을 찾으면 UIClick. SkipClickSound 붙은 버튼은 제외(타이틀 싱글, 멀티). 같은 프레임 같은 효과음 중복 재생 막음
- 학자 감정창 상세 상자: 감정 비용 글과 버튼을 아래로 밀던 방식 취소. 상자는 비용 글이 실제로 그려지는 윗선까지만 쓰고, 글이 길면 글자 크기를 1씩 줄여(최소 12) 안에 맞춤
- 학자 감정창 (ScholarSystem): 이름만 등급 색으로 크게, 그 아래 툴팁 같은 상세 상자(효과, 판매가, 설명) 를 코드로 만들어 표시. 상자 바탕은 등급 색 섞임. 미감정이면 안내 문구. 크기, 간격, 글자 크기는 인스펙터에서 조절
  - 비율 수정: 상자 가로 540, 글자 18, 줄 간격 22, 안쪽 여백 22/14. 상자 세로는 글 길이에 맞춰 늘어나고, 감정 비용 글과 감정 버튼이 겹치면 그만큼 아래로 내림
  - 우클릭으로 감정창에 올리면 인벤토리 칸을 어둡게(SetSaleMarked) 표시, 같은 유물을 다시 우클릭하면 감정창에서 내림(창 비우고 칸 원래 색). 감정창 닫을 때도 칸 표시 해제
- 아이템 툴팁 바탕 (UIItemTooltip): 위 어두운 덮개에도 등급 색을 섞어(coverRarityTint 0.45) 등급별 바탕 색 차이가 보이게
- 집 문 소리 박자: 화면이 다 어두워진 뒤가 아니라 E 누른 순간 재생 (HouseDoorInteractable.Teleport), SFX_DoorOpen 앞쪽 무음 0.13초 잘라냄

### 2026-12-07 (정건희) 멀티 도착 위치 겹침과 검은 화면 수정 (Programming/GamePlay 브랜치, Claude 작업)
- 2인 빌드 접속 확인: 방 코드 생성과 접속, 호스트가 던전이면 참가 거절과 "호스트가 마을에 있지 않음" 안내, 참가자 집 안 시작, 저장 없는 참가자 새 캐릭터 자동 저장, 참가자 나가기 시 저장과 호스트 계속 플레이, 호스트 종료 시 참가자 타이틀 복귀
- 문제: 층 이동 때 안내 후 따라간 참가자가 호스트와 같은 시작 지점에 나와 서로 튕겨남. 가끔 참가자 화면에서 HUD 만 보이고 월드가 검게 보임 (기존 "참가자가 나간 뒤 화면이 안 보임" 이슈와 같은 문제)
  - 원인(추정): 호스트 분신의 충돌체 안에 참가자 Rigidbody 가 겹쳐 튕겨나고, 바닥 밖으로 떨어지면 낙하 복귀가 이전 씬(마을) 좌표로 되돌려 낙하와 복귀가 반복됨
- GameManager.ApplyPartySpawnOffset: 세션 참가자는 던전 도착(시작 지점, 도착 줄기, 이어하기 위치)과 마을 중앙 귀환 때 도착 위치에서 오른쪽 1.5m(없으면 왼쪽) NavMesh 위로 비켜 배치. 거리는 인스펙터 fPartySpawnOffset. 호스트와 혼자 플레이는 기존과 같음
- PlayerController.ResetSafePosition: GameManager.MovePlayerTo 에서 호출해 순간이동 때마다 낙하 복귀용 안전 위치를 지움
- 확인: 컴파일 에러 0, 2인 층 이동(마을에서 1층, 1층에서 2층, 던전에서 마을) 시 겹침과 튕김 없음, 낙하 감지 경고 반복 없음

### 2026-12-06 (정건희) 테이블 조회 정리 (Programming/GamePlay 브랜치, Claude 작업)
- 아이템 데이터 8종(WeaponData, ArmorData, ConsumableData, RelicData, ResourceData, FloorKeyData, EnhanceMaterialData, SellableData)이 테이블 행을 에셋마다 1번만 찾아 저장
  - 기존에는 프로퍼티를 읽을 때마다 name 문자열 생성과 딕셔너리 조회가 반복됨
  - GameTables.TableVersion 추가: Load, Unload 때 증가하고 값이 바뀌면 저장한 행을 다시 찾음 (엑셀 재변환 후에도 반영)
- GetWeapon 등 8개 조회 함수가 행이 없을 때 빈 행 대신 null 반환 (에러 로그는 기존처럼 ID 마다 1번)
  - 행이 없으면 ItemData 공통 값(이름, 설명, 등급, 크기, 가격, 스택)은 인스펙터 값 사용. 기존에는 빈 행이 반환돼 이름이 빈 칸, 가격과 크기가 0 이었음
  - 분류별 수치(공격력, 방어력 등)는 SO 에 필드가 없어 행이 없으면 기본값 (기존과 같음)
- GameTables.ToMonsterId 추가: 오브젝트 이름에서 (Clone) 과 씬 복제 번호 " (3)" 을 지워 Monster 행 조회 (EnemyBase.GrantGold, EnemyAI.Start)
  - 씬에서 Ctrl+D 로 복제한 몬스터가 행을 못 찾아 AI 가 꺼지던 문제 방지, 프리팹 수정 불필요
- 확인: 컴파일 에러 0, 이름 6종 Id 추출과 행 조회 정상, 무기 W-001-1-1 값과 캐시 재사용, Unload 후 재조회, 행 없는 임시 무기/방어구 에셋의 인스펙터 이름과 가격 사용, Title 씬 플레이 시 에러 0
- 미확인: 던전 씬 몬스터 스폰과 멀티 상황 플레이

### 2026-12-03 (정건희) 몬스터 드롭 테이블 전환 (Programming/GamePlay 브랜치, Claude 작업)
- 아이템 드롭(LootTable), 자원 드롭(ResourceDropEnemy), 달란(EnemyBase) 값을 프리팹에서 테이블로 옮김
  - Monster.xlsx 에 DropGroup, nMinDrop, nMaxDrop, nGoldMin, nGoldMax, fGoldChance(%) 열 추가
  - Drop.xlsx 새로 추가: 1행 1항목 (Id, DropGroup, ItemId, nWeight, nMinCount, nMaxCount). 같은 DropGroup 끼리 한 목록이고 여러 몬스터가 같은 그룹을 쓸 수 있음
  - 처음 값은 기존 프리팹 값 그대로 (그룹 Drop_1_1, Drop_1_2, Drop_2_1, Drop_2_2, Drop_Fire, Drop_Water, Drop_Wind, Drop_Earth, Drop_Darkness). 3_1 거미는 프리팹이 없어 비워 둠
  - 기존 프리팹의 수량 0~0 은 실제 동작대로 1~1 로 옮김
  - 프리팹이 가리키던 없는 에셋 8종(11.12 기획 커밋에서 삭제된 장검 W-002-1-3, 1-4, 2-3, 2-4, 3-3, 3-4, 4-3, 4-4)은 제외
- 테이블 변환기: Drop 등록, Drop 의 ItemId 와 Monster 의 DropGroup 이 실제로 있는지, 최소값이 최대값보다 크지 않은지 검사
- GameTables.LoadDrop, GetDropGroup 추가. ItemDataRegistry 에 Drop Table Json 칸과 FindByName(테이블 Id 로 조회) 추가
- LootTable.RollFromTable 로 뽑기를 한 곳에 모으고 ResourceDropEnemy 도 같은 함수 사용 (자원은 기존처럼 1개씩 바닥에 생성)
- 드롭 희귀도 보너스(RarityBonus) 제거: 층별 차이는 Drop 그룹으로 조정 (기존에는 Start 시점에 있던 LootTable 에만 들어가 스폰 몬스터에는 거의 적용되지 않았음)
- BossHead 는 GrantGold 를 비워 Monster 테이블 조회를 하지 않음 (보스 달란 없음, 기존과 같음)
- 프리팹 수정 불필요: LootTable, ResourceDropEnemy, EnemyBase 의 예전 값은 프리팹 저장 시 자동으로 빠짐
- 확인: 컴파일 에러 0, 변환기 결과가 커밋한 JSON 과 같음(참조 검사 오류 0), 에디터에서 RollFromTable 3000회 뽑기로 드롭 횟수와 비율이 테이블과 맞음
- 미확인: 실제 플레이에서 처치 시 바닥 드롭, 달란 지급, 보스 머리 처치

### 2026-12-03 (김보민) 마을 배경 교체 준비 (village_background 패키지, 집 PC)
- 패키지는 Unity 로 직접 Import 하지 않음: village_background.unity 의 GUID 가 Programming/TestScenes/SampleScene.unity 와 같아서 덮어쓰게 됨
- 이미 프로젝트에 있는 에셋(84개)은 GUID 가 같아 그대로 사용, 새 에셋 38개만 추가
  - 새 집 모델/머티리얼/텍스처: Art/ModelingRigging/Environment/Village/ (House, Materials, Textures)
  - NewLayer 18.terrainlayer: Environment/Terrain/
  - village_background.unity(새 GUID), Global Volume Profile_V: Environment/SceneData/village_background/
  - 새 지형: Environment/Village/Village Terrain.asset (새 GUID, 예전 Scenes/Town/Town/New Terrain.asset 은 그대로 둠)
- 패키지 쪽 rock6_s3.mat, DefaultMaterial_Base_color.mat, NewLayer 16 은 프로젝트 것과 달랐지만 덮어쓰지 않음 (차이: 머티리얼 Variant 부모, 지형 레이어 색)
- 에디터 도구 VillageMapReplacer (메뉴 Yggdrasil/마을 맵 교체 (village_background))
  - Town 씬 Map 아래 배경을 새 마을 것으로 교체, 집 문/창고가 달린 HOUSE_player, house-p (1) 은 남김
  - 같은 모델이면 예전 콜라이더, NavMeshModifier, Ground 레이어를 복사. 새 집(HOUSE_*_q, village_*, P_HOUSE*)은 박스 콜라이더 + 걷기 금지 + Ground
  - 지형 데이터 교체 후 NPC, Spawn_TownCenter, YggdrasilPortal, 남긴 집 높이를 새 지형에 맞춤
  - 방향광 설정과 Global Volume 프로필을 새 마을 것으로, 점/스팟 조명은 Map/VillageLights 로. 예전 방향광 아래 스팟 조명은 끔
  - 상인 모델(상인.fbx)은 NPC_Merchant 와 겹쳐 넣지 않음
  - 실행 완료. 지형 콜라이더가 예전 데이터로 남는 문제가 있어 Scenes/Town/Town/New Terrain.asset 내용을 패키지 새 지형으로 덮어씀 (GUID 유지, Village Terrain.asset 은 이제 불필요)
- 에디터 도구 PlayerHouseSwapper (메뉴 Yggdrasil/새 집 안 모델 예전 자리에 놓기)
  - 새 집 안 모델 P_HOUSE_q 를 예전 house-p (1) 자리(위치/회전/크기)에 놓음. Spawn_House, HouseCameraPoint 그대로 사용
  - 마을 교체 때 붙은 통째 박스 콜라이더와 NavMeshModifier 를 뗌
  - 예전 부품마다 같은 자리 새 부품을 찾아(거리+크기) 어긋난 만큼 따라 옮김. 메쉬 콜라이더는 새 부품에 새 메쉬로, 문/창고/트리거/NavMeshSurface 는 P_HOUSE_q/예전집_상호작용 아래 빈 오브젝트로
  - 씬 전체 참조 교체 후 예전 집은 끔. 상호작용 최종 조정은 김보민이 직접 수정
- 에디터 도구 VillageHouseColliderFixer (메뉴 Yggdrasil/새 집 콜라이더 모양대로 바꾸기)
  - 새 집의 통째 박스 콜라이더가 집보다 커서 길을 막아, 메쉬 자식마다 메쉬 콜라이더로 교체. village_* 는 걷기 금지도 뗌
- 에디터 도구 BrokenMeshNavExcluder (메뉴 Yggdrasil/깨진 메쉬 길찾기에서 빼기)
  - HOUSE_2_q, HOUSE_3_q 의 Cube.033 은 점 데이터가 깨져 NavMesh 굽기 때마다 경고. NavMeshModifier Ignore From Build 로 제외
- 점검용 메뉴: Yggdrasil/상호작용 점검, 플레이어 발밑 확인, 플레이어 주변 막힘 확인 (씬 변경 없음)
- 이동은 NavMesh 기반이라 지형/집 바꾸면 Terrain (1) NavMeshSurface 다시 Bake 필요
- 참고: MinimapUI, TownMapUI 는 코드만 있고 실제 씬(Town, Floor)에는 붙어 있지 않음 (TestScenes/SampleScene 에만 있음)

### 2026-12-03 (김보민) 멀티 안내 정식 UI, Memory 미해결 목록 정리 (Programming/UI 브랜치, 집 PC)
- 멀티 안내(층 이동, 관전 중, 전원 사망)를 열쇠 알림과 같은 카드(KeyNoticeUI)로 표시
  - NetworkPlayerAvatar(정건희 파일)에 OnNotice(문구, 시간) 이벤트 추가, 받는 곳이 있으면 임시 OnGUI 대신 넘김
  - "관전 중 - ..." 처럼 " - " 가 있으면 앞은 제목, 뒤는 본문
  - 같은 문구가 매 프레임 들어오면(관전 중) 다시 나타나지 않고 유지 시간만 늘림
- 미해결 이슈의 김보민 목록: 실제 씬과 코드를 확인해 전부 해결 표시

### 2026-12-01 (정건희) UI, VFX 브랜치 병합 정리와 점검 (PR #112, #113)
- UI(김보민 12.01 오후): 열쇠 알림 카드 KeyNoticeUI(PartyKeyRing.OnNotice 로 받음, 없으면 기존 임시 OnGUI), 퀵슬롯 단축키 표시, 부활 시 집 고정 카메라, 마을 모델 폴더를 Scenes/Town 으로 이동, 테스트 도구 DebugGiveSpear, DebugKeyNotice, StemRangeWidener
- EnemyAI 충돌: 김보민 수정(배회 중심을 Start 에서 다시 기록, 네트워크 생성 몬스터가 원점에서 옮겨져 1층 포탈 주변에 몰리던 문제)을 새 EnemyAI 에 옮기고 Awake 의 중복 기록 제거
- VFX(배정우 12.01): 석화 셰이더에 노멀/메탈릭, Cutoff 아래가 돌로 바뀌어 석화는 아래에서 위로 진행. 머리 부위별 석화 머티리얼(MT_Petrification _Sub, Main_Crown, Main_Tongue)과 돌 텍스처. BossHeadDeathEffect 에 원본 머티리얼별 석화 머티리얼(petrifyMaterialOverrides), 노멀/메탈릭 전달 추가
- BossHeadDeathEffect: 배정우 동작은 유지하고 코드 규칙에 맞게 정리. 점검에서 실행되지 않는 부분(복제 머티리얼 이름 대조, 렌더러/인스턴스 null 검사) 제거
- 삭제: Art/VFX/Petrification/PetrificationEffect.cs (석화 연출의 예전 시험용 스크립트, 씬/프리팹 어디에도 붙어 있지 않음, BossHeadDeathEffect 가 대신함)
- 병합 후 집 PC 컴파일과 Floor_1 플레이 확인 (몬스터가 각자 자리에서 배회)

### 2026-12-01 (정건희) 미사용 코드와 에셋 삭제
- 코드: PlayerStats 의 BaseDefense, EquipmentDefense, ModifyBaseDefense, SetEquipmentDefense / PlayerController 의 CurrentSpeed (호출하는 곳 없음)
- 에셋: Art/ModelingRigging/Models/Boss 폴더 전체(Boss.controller, snake_rigging.fbx, boss_attack.fbx, 참조 없음)와 BossModelLinker 도구 (보스는 BossTest 모델 유지 결정), Assets/_Recovery/0.unity, 레포 루트 Claude outputs 폴더

### 2026-12-01 (정건희) 일반 몬스터 FSM 재작성 (Programming/GamePlay 브랜치, 보스는 추후)
- 기준: 기획 몬스터 FSM/BT V1.0 + 12.01 결정 (복귀 중 공격당하면 바로 추적, 몬스터별 값이 있으면 공통 값 무시, 땅 속성 원형, 쿨타임은 실제 공격 시작부터, 기절 지속 갱신 불가)
- EnemyAI: Spawn, Idle, Patrol, Chase, AttackReady, Attack, Recovery, Hit, Stun, Return, Dead. 상태가 끝나면 우선순위(Return > AttackReady > Chase > Patrol > Idle)로 재판정.
  - AIState 기존 값(Idle, Patrol, Chase, Attack, Dead)은 유지하고 새 상태는 뒤에 추가 (EnemyAttackAnimator, EnemyAttackModelSwap, EnemyFacePlayer 호환).
  - 공격 준비 때 대상과 방향 고정, Attack 진입 시 판정 모양(부채꼴/원형/직선형) 안의 플레이어 전원에게 피해, 쿨타임 시작.
  - 경직은 플레이어 직접 공격(EnemyBase.TakeDirectHit)만. 점화, 폭발, 회오리는 경직 없음. Attack 중 슈퍼아머, 경직/기절 시간 연장 없음, 경직·기절 면역 시간.
  - 공통 값만 있는 항목은 코드 상수: 기절 종료 후 경직 면역 2초, 복귀 시작 후 인식 불가 2초.
- Monster 테이블: Tables/Monster.xlsx 에서 Assets/Planning/Monster.json. Id 는 프리팹 이름(Enemy_Normal(1_1) 등), 3_1 거미 행은 미리 넣어 둠. Define 에 MonsterAttackShape(1 부채꼴, 2 원형, 3 직선형) 추가.
  - 임시값: fAttackTime(공격 유지) 0.5초, fLineWidth(직선 판정 너비) 1칸. 문서에 없음, 기획 확인 필요.
- NetworkEnemy: 클라이언트 피해 RPC 에 직접 공격 여부 전달. EnemyStatusEffect: 일반 몬스터 기절은 EnemyAI.TryStun 으로 (거절되면 이펙트도 안 뜸).
- 확인: 집 PC 컴파일 에러 없음, 변환기 결과와 JSON 일치, Floor_1 플레이로 추적, 준비, 공격, 피해, 경직, 기절 갱신 불가, 면역 시간 확인.

### 2026-12-01 (정건희) 무기별 자세, 공격 모션 분기 (Programming/GamePlay 브랜치)
- PlayerWeaponAnimator (새 파일, Scripts/Player): 장착 무기 종류(단검/장검/창)에 맞는 Animator Override Controller 로 교체한다.
  - 무기별로 바뀌는 것은 Idle, Walk, Run, Attack. 피격(Attacked), 사망(Death)은 공통.
  - 상태 이름이 그대로라 PlayerCombat, PlayerHitDeathAnimator 의 Attack 상태 판정은 그대로 동작.
  - 플레이어는 PlayerEquipment.OnEquipmentChanged, 분신은 NetworkPlayerAvatar.RefreshWeaponModel(WeaponId)에서 교체.
  - 같은 컨트롤러면 교체하지 않고(방어구 교체 시 상태 초기화 방지), 무기를 벗은 순간(사망으로 아이템 잃음)도 교체하지 않음(사망 모션 유지).
- Override 에셋: Art/ModelingRigging/Animation/Player 의 Player_Dagger, Player_Sword, Player_Spear. 클립이 아직 없어 기존 클립 그대로(덮어쓰기 없음).
- 공격 속도에 맞춘 공격 모션 재생 속도 조절은 다음 주 진행 예정.

### 2026-12-01 (김보민) 정건희 요청 정리, 툴팁 개편, X 버튼, NPC 창 달란, 상점 쉼표 (Programming/UI 브랜치, 학교 PC)
- 정건희 요청 정리
  - InventorySlot: "스택표시 확인" 임시 로그 삭제
  - HouseSystem: 회복 비용 코드(sleepCost, restCost, GetRecoveryCost) 삭제. 회복은 무료
  - RuneInscriptionSystem: 각인 변경 후 세트 갱신을 해제/재장착 대신 ArmorSetManager.RefreshSetEffects() 로
  - KeySettingUI: 깨진 주석 재작성, $"" 와 ?. 디버그 로그 삭제. Title 씬 keySlots 의 Move 슬롯 제거는 씬 작업으로 남음
  - GameOverPanel: Title 의 PersistentCanvas 안에 있어 정상 흐름에서는 문제없음. 층 씬을 바로 열면 못 찾는 경고(테스트 전용)
  - 몬스터 시체 길막: 정건희 EnemyDeathDissolve 가 사망 시 콜라이더를 끔 (해결됨)
- UIItemTooltip (세로 카드)
  - 위에서부터 이름(윗띠 가운데, 굵게) / 구분선 / 왼쪽 아이콘 칸 + 오른쪽 수치 / 설명(왼쪽 위 정렬)
  - 씬에 없는 아이콘 칸(IconFrame, IconRarityBg, Icon), 구분선, 수치 글자(StatsText)는 실행 중 생성. 생성물은 글자와 같은 Canvas 정렬(111)을 써야 테두리에 안 가려짐
  - 바탕: RarityBorderBack 에 InventoryPanel 그림(등급 색 섞음), RarityBorder 는 그림 없이 검정 반투명 덮개(cardOverlayColor). 구분선은 배경 윗띠 비율(headerBandRatio 0.0816) 위치
  - 등급 색: 아이콘 칸 테두리, 칸 안쪽 바탕(iconRarityAlpha), 이름 글자, 카드 바탕(cardRarityTint)
  - 무기 수치: 강화 N강 / 기본 공격력 / 추가 공격력 (다음 강화 성공률 표시는 뺌)
  - 아이콘 칸 그림은 Resources/UI/TooltipIconFrame.png (InventorySlot 복사본)
  - EquipmentSlotUI: 툴팁에 장착 중인 인스턴스(WeaponInstance, ArmorInstance)를 넘김
- 창 X 버튼: CloseXButton(원래 closeButton 을 대신 누름) + 메뉴 Yggdrasil/창마다 X 버튼 넣기 (상점, 대장장이, 학자, 각인술사, 설정). 인벤토리와 창고는 원래 X 있음
- NPC 창 보유 달란: GoldDisplayUI + 메뉴 Yggdrasil/NPC 창에 보유 달란 넣기 (학자, 각인술사, 대장장이 창 왼쪽 위)
- 상점: 보유 골드, 총 가격, 거래 후 잔액 숫자에 세 자리 쉼표 (N0)
- LoadingScreen: 글자 글꼴을 Eulyoo1945-Regular SDF 로 (불러온 글꼴 중 이름으로 찾음), 덮기 0.15초 / 최소 1.4초 / 걷기 0.2초
- 불 자원 몬스터: FireCat.mat 텍스처를 prj_cat_UVmap.png 로, Enemy_Fire 모델 두 곳에 FireCat.mat 연결 (아트 파일, 전달 필요)
- 키 설정: 메뉴 Yggdrasil/키 설정 이동키 칸 지우기 (Title 씬 keySlots 의 Move 4줄과 Row_Move 오브젝트 삭제)
- 방 코드 입력창(TitleSceneUI, 정건희 파일): 영문과 숫자만, 입력 중 한글 입력(IME) 끔. 한글 조합 중 지우면 TMP_InputField 버그로 오류 나던 문제
- HUDManager: 어둠 세트 [영혼] 스택을 체력 바 위에 "영혼 N / 최대" 로 표시, 0 이면 숨김 (SetEffectController.OnSoulStacksChanged)
- 보스 애니메이션: 메뉴 Yggdrasil/보스 애니메이터 준비 (Boss, LeftHead, RightHead 컨트롤러에 Attack, Die 트리거와 상태, BossTest 머리 animator 칸 연결). 공격, 사망 클립은 아직 없어 Motion 칸 비움. 받은 BOSS.fbx, SUB_BOSS.fbx 는 기존과 동일 파일(대기 동작뿐)
  - 보스 가운데 머리 모델 연결(BossModelLinker) 메뉴는 정건희 새 모델을 덮어쓰므로 사용 금지
  - 보스 석화 그림(boss_stone, SubBoss_stone) 은 사용 방식 미정으로 보류
- 창 모델: Weapon/Spear 에 Spear.fbx, 재질 3개, Spear.prefab 추가. 메뉴 Yggdrasil/창 모델 연결 (WeaponSpear.prefab 을 만들어 Weapons/Spear 데이터의 손, 드롭 모델에 연결. 장검 기준 길이 1.6배, 굵은 쪽이 칼끝 방향)
- 학자: Scholar_Texture.png 추가, 메뉴 이름을 Yggdrasil/학자 재질 입히기 로 바꾸고 텍스처를 Base Map 에 넣음. 받은 학자_옷.fbx 는 기존 Scholar.fbx 와 동일
- 장검(longsword) 은 .blend 만 받아 FBX 내보내기 필요 (아트 전달)
- 주의: 커밋 전에 Pull 하면 작업이 Stashed Changes 로 빠진다. GitHub Desktop 에서 Restore 로 복구됨. Pull 전에 먼저 커밋

### 2026-12-01 (정건희) 브랜치 동기화, 플레이어 스탯 테이블, 보스 머리 석화 연출 (Programming/GamePlay 브랜치, 밖에서 작업 후 집 PC pull)
- 브랜치: main 을 5개 파트 브랜치(Art/Modeling, Art/VFX, Planning, Programming/GamePlay, Programming/UI)에 병합해 모두 main 과 같게 맞춤.
- 플레이어 스탯 테이블 (Tables/Player.xlsx 에서 Assets/Planning/Player.json 으로 변환)
  - 형식은 SetEffect 와 같은 Id, Description, fValue. 비율은 % 단위.
  - 항목: MaxHealth, MaxMental, MaxMentalCap, BaseDefense, 정신력 패널티 3종, DefenseReductionPerPoint, MaxDamageReduction, WalkSpeed, SprintSpeed, SprintMentalCostPerSec, StartGold, MaxGold.
  - 값은 Player 프리팹 값 기준 (Town 씬 오버라이드였던 달리기 소모 5 는 쓰지 않음. 달리기 소모 2, 시작 달란은 프리팹 값 1000 으로 12.01 정정).
  - PlayerStats, PlayerController 의 해당 인스펙터 필드를 없애고 Awake 에서 GameTables.GetPlayerValue 로 읽는다. 체력, 정신력은 최대치로 시작.
  - PlayerDeath 다시하기 회복을 100 고정에서 MaxHealth, MaxMental 로 변경.
  - GameTables.LoadPlayer 는 다른 테이블과 따로 불러서 연결이 비어도 다른 테이블은 정상 동작. 에디터는 연결 없이도 파일에서 읽는다.
  - PlayerStats.MAX_STAT(100) 은 HUD 막대 기준값으로만 남김 (HUDManager 참조).
- 에디터 작업: GameCore 에 Player.json 연결, BossTest 보스 머리 3개에 BossHeadDeathEffect 부착과 머티리얼 연결, endingDelay 5초. 테이블 변환기로 Player.xlsx 변환 결과가 커밋한 JSON 과 같은지 확인, 컴파일 에러 없음.
- 보스 머리 사망 연출 (BossHeadDeathEffect, 새 파일, Scripts/Boss)
  - 세 머리 모두 MT_Petrification 으로 위에서 아래로 돌이 된 뒤, 디졸브 머티리얼(돌 텍스처)로 위에서 아래로 사라진다. 돌이 되는 순간 애니메이션 정지.
  - Update 로 진행해 BossHead.StopAll 의 StopAllCoroutines 에 끊기지 않는다. 멀티는 ProcessDeath 가 모든 PC 에서 호출되므로 각 PC 에서 재생.
  - BossHead 의 회색 처리(deadTintRenderers, deadColor, ApplyDeadTint)는 제거.

### 2026-12-01 (김보민) 줄기 도착 위치, 줄기 선택창, 로딩 화면 (Programming/UI 브랜치, 집 PC)
- 줄기 도착 위치 (GameManager)
  - 위층으로 올라갈 때만 올라간 줄기와 같은 방향의 위층 줄기 앞에 도착한다. 내려갈 때는 기존 Spawn_DungeonStart (포탈 자리) 도착.
  - RememberUsedStem 이 열린 줄기(IsUnlocked)의 방향을 기억하고, MovePlayerToArrivalStem 이 줄기 트리거 바깥 + 1.5 지점을 NavMesh 로 찾아 옮긴다.
  - 시작 지점을 거쳐 옮기면 포탈 트리거 힌트가 남아서, 줄기 도착이 성공하면 시작 지점 이동을 건너뛴다.
- StemChoicePanelUI (줄기 위/아래 선택창)
  - 버튼 대상 줄기를 StemConnector 의 _playerInRange (리플렉션으로 읽기만) 기준으로 고른다. 없으면 트리거 모양 기준 가장 가까운 줄기.
  - 범위 안 줄기가 없으면 창을 닫는다. 씬에 켜진 채 저장돼 층 도착 직후 뜨던 문제 방지.
- LoadingScreen (새 파일, Scripts/Core)
  - 스스로 생성되는 DontDestroyOnLoad 캔버스(정렬 1000). 그림은 Resources/UI/LoadingImage.png, 글자 Loading 점 애니메이션.
  - GameManager.LoadScene 에서 0.3초 덮은 뒤 DoLoadScene(상태 변경, 몬스터 정리, 로드), HandleSceneLoaded 에서 Hide (최소 1초 표시 후 0.4초 걷어냄).
  - 타이틀로 갈 때는 플레이어 정리 직후라 기다리지 않고 바로 덮고 로드한다.
- Editor 도구: StemSetupTool (2층 줄기 다시 놓기), BossModelLinker (정건희 보스 푸시 전까지 실행 금지), DroppedItemModelFitter 등.
### 2026-11-30 19:00 작업 (Programming/GamePlay, Planning 브랜치)
- 브랜치: Planning 의 SetBonus.xlsx 에서 다시 들어온 fShield 열만 지우고 기획 수치(불, 물 조정)는 유지해 JSON 재생성, PR #92 로 main 병합 후 전 브랜치를 main 과 동기화. UI 브랜치는 김보민이 프리팹 충돌을 정리해 PR #91 로 병합(소모품 한 칸 하나씩, 저장 삭제 기능 수용).
- 땅 4세트 기절 이펙트: EnemyStatusEffect 가 몬스터의 VFX_Head 자식(없으면 루트)에 이펙트를 붙이고 기절 시간이 끝나거나 사망하면 지운다. 기절은 호스트가 적용하고 NetworkEnemy.RPC_StunVFX 로 모든 PC 에 표시한다. 프리팹은 각 PC 의 SetEffectController(prefabStunVFX)가 정적 필드로 등록한다.
- 일반 몬스터 사망: EnemyDeathDissolve 가 사망 순간 Animator 속도 0, 자식 포함 콜라이더 비활성 (보스 머리는 해당 컴포넌트가 없어 제외).
- 데이터 테이블 피드백
  - 아이템 테이블 8개에 nIndex 열 추가 (무기 1001~, 방어구 2001~, 소모품 3001~, 유물 4001~, 자원 5001~, 열쇠 6001~, 강화 재료 7001~, 판매 8001~). 변환기가 구간과 전체 중복을 검사한다.
  - enum, bool 열은 번호로 입력한다. 뜻은 Tables/Define.xlsx(Type, nValue, Name, Description). 일반 값은 1부터, 원소(RuneElement)와 유물 옵션은 None=0, bool 은 0/1. 코드 enum 값은 그대로이고 변환기가 Define 으로 이름을 찾아 바꾼다. Define 이 코드 enum 과 빠짐없이 맞는지도 검사한다.
  - 기본 테이블 Name, Description 은 영문(초안 번역), 한글은 Tables/Localization.xlsx(Id, Name, Description) 에서 Assets/Planning/Localization.json 으로 변환. ItemData 의 이름과 설명만 GameTables.GetLocalizedName/Description 을 거쳐 한글을 보여준다. 모든 아이템 ID 에 한글 행이 있는지 변환기가 검사한다.
  - 검증: 새 JSON 과 기존 JSON 비교 시 이름, 설명, nIndex 외 값 동일. 한글 표는 기존 한글 문구와 동일. 잘못된 번호, 구간 밖 nIndex, 중복 nIndex 오류 검출 확인. Unity 컴파일, 에디터 툴팁 이름 한글 확인.
- 열쇠 파티 공유 (11.27 확정 기획): PartyKeyRing 신규. 열쇠 몬스터 처치 시(호스트 판정) NetworkPlayerAvatar.RPC_KeyGained 로 모든 PC 목록에 추가, 바닥 드롭 없음. 줄기는 PartyKeyRing.Has 로 확인하고 소모하지 않는다. 마을 도착 시 비움, SaveData.floorKeys 로 저장. 획득과 부족 문구는 임시 OnGUI. 보유 열쇠 UI 용으로 OnChanged, GetCurrentFloorKeys 제공.
  - 줄기 방향과 열쇠 방향을 일치시켰다 (이전에는 방향을 섞어 두 PC 의 요구 열쇠가 달라질 수 있었고 열쇠 설명과도 맞지 않았다). 어느 몬스터가 갖는지만 랜덤.
- 보스 동기화 점검: 11.27 이후 보스 스크립트와 RPC 변경 없음. 새 모델 연결 후 BossTest 의 머리 animator, trMouth 가 비어 있다 (미해결 이슈).
- 기획 FSM/BT 검토 결과를 기획자에게 전달 (흐름도와 전환 표 불일치, 몬스터 수치, 미인식 피격, 복귀 악용, 쿨타임 시작, 멀티 대상, 경직 피해 종류 등 14개 항목).
- 예정: 보스 좌우 머리 처치 시 돌 머티리얼로 바뀐 뒤 디졸브 (머티리얼과 연출 방식 결정 대기).

### 2026-11-30 오전 작업
- 테스트용 각인 장비 지급 스크립트 DebugGiveSetArmor (F1~F5, 원소별 4부위)
- GamePlay(보스 모델, Idle)와 Art/VFX(각인 이펙트, 몬스터 머리 VFX 소켓, 세트 효과 VFX) main 병합, BossTest/Town 씬 충돌 정리

### 2026-11-27 테이블 2차, 타이틀 개편, 멀티 정리
- 자원, 열쇠, 강화 재료, 판매 아이템 테이블 전환 (EnhanceMaterialData, SellableData 신규), GameCore 에 JSON 연결
- 세트 효과 fShield 제거 (땅 보호막은 SetEffect 3세트만), PlayerStats 비전투 재충전 제거
- 타이틀 개편: 싱글(Host 자동 방 코드), 멀티(방 코드 입력 Client), kr 고정, 실패 시 오프라인. 호스트가 마을에 없으면 참가 거절. 새 캐릭터 처음부터 자동 저장, 참가자는 집 안 시작
- 인벤토리 회전 저장/복원과 회전 아이템 겹침 수정, AddItem 충돌 정리
- 멀티 안정성: 분신 재부착 처리, 세션 종료를 NetworkLauncher.Leave 로

### 2026-11-26 소모품, 유물 테이블 전환
- Consumable.xlsx, Relic.xlsx 추가. 유물 달란 획득량 % 단위, 유물 효과 문구 자동 생성
- 아이템 종류를 클래스에서 고정, 물약 우클릭 시 1개만 차감, 미감정/판매용 유물 장착 거부
- 쓰지 않는 소모품, 유물 함수 정리

### 2026-11-25 기획 테이블 1차: 무기, 방어구, 강화 (Programming/GamePlay, Planning 브랜치)
- 흐름: 레포 루트 Tables/*.xlsx(기획자 수정)를 Unity 메뉴 Tools > 테이블 변환으로 Assets/Planning/*.json 으로 바꾸고, GameTables 가 불러온다.
  - 엑셀 형식: A열 비움, 1행 키(행 클래스 필드 이름), 2행 한글 설명, 3행부터 데이터. 키가 빈 열과 키 열이 빈 행은 무시한다.
  - 변환기는 오류(모르는 열, 빠진 열, 중복 ID, 숫자/정수/TRUE FALSE/허용 값 오류, SO 에셋과 ID 불일치)가 하나라도 있으면 JSON 을 바꾸지 않고 팝업으로 보여준다. 문자열 앞뒤 공백은 지운다.
  - 분류별 파일: Weapon.xlsx, Armor.xlsx, Enhance.xlsx. ID 는 SO 에셋 파일 이름이다.
- 신규: TableRows(행 클래스), GameTables(로더, 에디터에서는 Assets/Planning 직접 읽기), XlsxReader(외부 라이브러리 없이 xlsx 읽기), TableJsonBuilder, TableConverterMenu
- ItemData: 공통 값(이름, 설명, 희귀도, 칸 크기, 가격, 버리기, 겹치기)을 테이블 행이 있으면 테이블에서, 없으면 인스펙터에서 읽는다(GetTableRow). 아직 옮기지 않은 분류는 그대로 인스펙터 값.
  - 무기/방어구 에셋의 인스펙터 공통 값은 이제 쓰이지 않는다. 모든 분류를 옮긴 뒤 ItemData 필드를 지운다.
- WeaponData, ArmorData: 수치 필드와 강화 배열(성공률, 공격력/공격속도 배율)을 지우고 테이블 조회로 바꿨다. 에셋 YAML 의 옛 값도 지웠다. 프로퍼티 이름은 그대로라 호출부 변경 없음.
- ItemDataRegistry: 테이블 JSON 3개 참조, Awake 에서 GameTables.Load. DefaultExecutionOrder(-1000) 로 다른 Awake 보다 먼저 실행. GameCore 프리팹에 연결했다.
- 검증: 엑셀 값과 기존 SO 값 656개 비교(차이는 문자열 끝 공백 4건), 프로퍼티 816개(강화 0~5단계 최종 공격력/공격속도/성공률 포함) 기존과 동일, 잘못된 엑셀 입력 오류 검출 확인. Unity 실행 확인은 전.
- JSON 은 Planning 브랜치, 코드는 Programming/GamePlay 브랜치. Planning 을 먼저 main 에 병합해야 GameCore 의 JSON 참조가 이어진다.
- 다음: 소모품, 자원, 유물, 재료, 열쇠, 세트 효과. 몬스터/보스 수치는 FSM 기반 AI 재설계 때 Monster 시트로 추가.

### 2026-11-25 브랜치 병합과 폴더 재배치
- multi(main 11.18, 11.24 병합분 포함)와 feature/enemy-death-vfx 를 main 에 병합했다. EnemyBase 충돌은 main 쪽(destroyDelay 포함)을 유지했다. art 는 이미 병합된 상태였다.
- 폴더를 파트별로 옮겼다(프로젝트 환경의 폴더 항목 참고). .meta 와 함께 git mv 로 옮겨 GUID 가 그대로라 씬/프리팹 연결은 유지된다.
  - 새 폴더의 .meta 는 직접 만들어 커밋했다(PC 마다 다른 GUID 가 생기는 것 방지).
  - 레거시 머티리얼 방식 FBX(Models/Item 의 Resource, Potion)는 옆 Materials 폴더와 같이 옮겼다.
  - PlayerInputActions.cs 의 경로 주석을 새 위치로 고쳤다.
  - 이동 전부터 있던 짝 없는 파일은 그대로 두었다: TMP 폰트 폴더의 macOS ._ 파일 8개, 빈 폴더용 .meta 11개(Models/Town 안 등).
- 레포 루트에 Build 폴더를 만들었다(.gitkeep 만 추적).
- 2차 정리(Programming/GamePlay 브랜치): Prefabs 를 Programming/Prefabs 로, ItemModeling 을 Art/ModelingRigging/Prefabs/Items 로, BossTest 와 SampleScene 을 Programming/TestScenes 로, Scenes 의 터레인 레이어와 stage1, stage3, village_background 데이터를 Art/ModelingRigging/Environment/SceneData 로 옮겼다. MultiTestLauncherMenu 의 아바타 프리팹 경로를 갱신했다.
- 불필요 파일 정리: 빈 폴더용 .meta 10개(적 프리팹 Floor_3, Floor_4, Models/Town 안 옛 뼈대 폴더 8개), _Recovery(씬 자동 백업), TutorialInfo 와 Models/Town/Readme.asset(템플릿)을 지웠다. 루트의 .slnx, .lscache, UpgradeLog 는 추적에서 빼고 gitignore 에 추가했다.

### 2026-11-16 애니메이션 문제 확인, 에디터 변경 커밋 (multi 브랜치)
- 달리기가 사선으로 보이고 상하체가 분리돼 보이는 문제를 측정했다. 원인은 Run, Attack 클립 자체이고 추후 클립을 교체하기로 했다 (미해결 이슈 참고).
- 에디터에서 한 변경을 커밋했다: PlayerUpperBody.mask 삭제, Player.controller 스테이트 배치 정리, Attack.fbx 의 Avatar 매핑 초기화(자동 매핑).

### 2026-11-16 UpperBody 레이어 제거, Attack 을 Base Layer 로 이동 (multi 브랜치)
- 상태: 컴파일 확인만 했다. 플레이 테스트 전.
- Player.controller: Attack 스테이트를 Base Layer 로 옮기고 UpperBody 레이어를 제거했다. 모션, 재생 속도(2.5), Any State 전이와 종료 전이 설정은 기존 값을 그대로 옮겼다.
- 추가한 전이: Attack 에서 Walk (Speed 0.1 초과, 전환 0.1초). 공격 캔슬 후 이동을 시작하면 공격 모션에서 빠져나온다. 캔슬 전에는 이동이 멈춰 Speed 가 0 이라 발동하지 않는다.
- PlayerCombat: 레이어 가중치 코드(UpdateUpperBodyLayer)와 인스펙터 필드 2개를 삭제했다. 공격 중 판정은 Base Layer 의 Attack 스테이트 기준(IsAttackStatePlaying)이다.
- NetworkPlayerAvatar: 같은 레이어 가중치 코드와 필드를 삭제했다. 분신은 같은 컨트롤러를 쓰므로 동작이 같다.
- 달라지는 점: 이전에는 캔슬해도 숨겨진 레이어에서 모션이 끝날 때까지 다음 공격을 막았다. 이제 캔슬하면 스테이트를 바로 벗어나므로, 다음 공격은 공격 쿨다운만 지나면 가능하다.
- PlayerUpperBody.mask 에셋은 쓰이지 않는 채로 남아 있다.

### 2026-11-16 보스 동기화, 아바타 마스크 제거 (multi 브랜치)
- 상태: 컴파일 확인만 했다. 보스전 플레이 테스트(싱글, 2인) 전.
- 보스 동기화
  - BossHead: 공격을 결정(AttackRoutine, 호스트 또는 싱글)과 재생(ExecuteAttack, 모든 PC)으로 나눴다. 대상은 FindTargetInZone 으로 고른다.
  - BossHead.TakeDamage: 참가자는 피해를 호스트로 보내고, 호스트는 계산한 체력을 참가자에게 알린다.
  - BossHead.Die: 세션 중이면 호스트가 막타 친 플레이어와 함께 모든 PC 에 알리고, 각 PC 가 ProcessDeath 로 처리한다.
  - BossNidhogg.GetHead, BossPlayerZone.Contains 추가. NetworkPlayerAvatar 에 보스용 RPC(RPC_BossDamage, RPC_BossHealth, RPC_BossDeath, RPC_BossAttack)를 추가했다.
  - 보스는 씬에 배치된 오브젝트라 NetworkObject 를 쓰지 않고 머리 역할(왼쪽, 오른쪽, 가운데)로 찾는다.
  - 세션 없이 플레이하면 기존 싱글 동작 그대로다 (IsPlayerInZone 은 FindTargetInZone 으로 대체).
- 아바타 마스크: Player.controller 의 UpperBody 레이어에서 PlayerUpperBody 마스크 연결을 해제했다. 공격 모션이 전신에 적용된다. 레이어와 PlayerCombat 의 가중치 코드는 그대로 두었고, PlayerUpperBody.mask 에셋은 쓰이지 않는 채로 남아 있다.
- 자원 노드 동기화는 구현하지 않기로 했다. 달란 주머니는 후순위로 미뤘다.

### 2026-11-16 main 병합, 사망 연출, 나가기 저장, G 드롭 공유 (multi 브랜치)
- 상태: 컴파일 확인만 했다. 플레이 테스트와 2인 테스트 전.
- main 병합: 팀원의 11.12~11.16 작업을 multi 로 가져왔다 (충돌 없음).
- 수정: 11.15 세트 효과 커밋에서 PlayerDeath.Die 의 멀티 분기(동료가 있으면 게임 오버 화면과 시간 정지 생략)가 빠져 있어 되살렸다.
- 드롭 위치: G 드롭은 플레이어가 서 있는 위치에 생성한다.
- 사망 연출: PlayerDeathDissolve 신규. PlayerDeath 가 사망 시 Play, 부활 시 Restore 를 호출한다. 사망 화면이 시간을 멈춰도 재생되도록 unscaled 시간을 쓴다. Player 프리팹에 부착하고 디졸브 머티리얼을 연결해야 동작한다.
- 저장
  - SaveSystem.SaveOnExit: 타이틀로 나가기와 게임 종료 때 저장한다. SaveData 에 hasPosition, position, inHouse 를 추가했다. 집 안 여부는 카메라 고정 상태(CameraFollow.IsFollowEnabled)로 판단한다.
  - GameManager.RestoreSavedPosition: 이어하기 때 저장된 위치를 2m 안의 NavMesh 로 보정해 이동한다. 실패하면 층 시작 지점이다.
  - 죽은 상태(멀티 관전 포함)에서는 저장하지 않는다.
  - 멀티: GoToTitle 이 세션에서 나간다(NetworkPlayerAvatar.LeaveSession). 호스트가 나가서 끊긴 참가자는 NetworkLauncher.OnShutdown 에서 저장 후 타이틀로 돌아간다.
- G 드롭 공유
  - 세션 중 G 로 버린 아이템은 NetworkPlayerAvatar.RPC_ShareDrop 으로 모든 PC 에 생성한다. 아이템 ID, 수량, 강화, 각인, 감정을 전달한다 (SaveSystem.ToSaved, FromSaved 를 public 으로 변경).
  - 줍기는 호스트가 먼저 온 요청만 승인한다 (RPC_RequestSharedPickup, RPC_SharedPickup). 주운 사람만 인벤토리에 넣고 다른 PC 에서는 바닥에서 제거한다.
  - 남은 점: 승인 후 인벤토리가 가득 차 못 넣으면 주운 사람 화면에만 남는다. 버린 뒤에 참가한 플레이어에게는 보이지 않는다.
- 달란 주머니는 미착수다 (생성 방법과 아이템 에셋 결정 필요).

### 2026-11-16 인벤토리 드롭/유물 버그 수정 (multi 브랜치)
- 상태: 컴파일 확인만 했다. 플레이 테스트 전.
- InventorySystem.UseItem: 유물 분기에도 PlayerEquipment 재확보 가드를 넣었다. 못 찾으면 유물을 빼지 않고 중단한다.
- InventorySystem.SpawnDroppedItem: 프리팹에 DroppedItem 이 없으면 생성하지 않고 false 를 반환한다 (인벤토리에서만 사라지던 문제).
- InventorySystem.DropHoveredItem: 판매창에 담긴 칸은 버리지 않는다.
- DroppedItem.TryPickup: 전용 인스턴스(무기, 방어구, 유물)는 인스턴스째 넣어 강화/각인/감정 정보를 유지한다. LootTable 드롭(기본 인스턴스)은 기존대로 데이터로 새로 만든다.
- InventorySlot.OnDisable: 인벤토리를 닫을 때 G키 드롭 대상 기록을 해제한다.
- 미해결 이슈 목록을 재검토했다. 빌드 실패(ItemDataRegistryAutoCollect)는 파일이 이미 Assets/Editor 에 있어 목록에서 뺐다.

### 2026-11-16 세트 효과 검토 수정 (multi 브랜치)
- 상태: 컴파일 확인만 했다. 2인 멀티의 둔화/기절 전달은 테스트 전.
- [영혼]: 스택 획득을 적 사망 알림 기준으로 바꿨다 (멀티는 막타 친 PC 만). 보스 적중은 공격 입력 1회당 1스택이다.
- 불 4세트 폭발: 공격 1회당 1번, 단검은 첫 타격에서만 판정한다.
- EnemyBase.IsDamageable 추가: 죽었거나 무적인 적(무적 상태의 보스 머리)은 피해와 적중 효과에서 제외한다.
- 땅 보호막 주기는 세트를 해제하거나 다시 착용해도 유지한다 (장비 교체로 재충전 방지).
- NetworkEnemy.RPC_Slow, RPC_Stun: 클라이언트가 건 둔화/기절을 호스트에서 적용한다.
- 남은 점
  - 이펙트 프리팹 4개(점화, 폭발, 회오리, 보호막)가 비어 있다. 폭발 이펙트는 재생 후 스스로 사라지는 프리팹이어야 한다.
  - [영혼] 스택 UI 는 김보민 담당이다.

### 2026-11-15 세트 효과 개편 (multi 브랜치)
- 기획 변경에 맞춰 세트 효과를 다시 만들었다. 효과 표는 SetEffectController 와 SetEffectData 헤더에 있다.
- 누적 방식: ArmorSetManager 가 1단계부터 현재 단계까지 효과를 모두 더한다. SetEffectData 에셋 5개의 Tier 값은 그 단계에서 새로 붙는 수치다.
- 신규: SetEffectController (Player 에 부착, 확률/지속/범위형 효과와 수치/쿨타임/이펙트 칸), EnemyStatusEffect (적 점화/둔화/기절, 실행 중 자동 부착)
- StatBonusType 에 DamageReduction 추가 (땅 2세트 받는 피해 감소)
- PlayerCombat: 적중/공격 알림, 조건부 공격력 반영, AttackPower 추가
- PlayerStats: 받는 피해 감소, 보호막 직접 설정, 마지막 전투 시각 조회 추가
- PlayerDeath: 사망 직전에 어둠 4세트 부활을 먼저 시도한다.
- 기획에 없어 정한 값(인스펙터 조정): 점화 쿨타임 3초, 물 3세트 회복 쿨타임 5초, 물 2세트 둔화 2초, 비전투 판정 5초
- SetEffectData 스크립트 파일명 대소문자를 고쳤다 (SeteffectData 에서 SetEffectData 로).

### 2026-11-11 아이템 줍기 우선 (multi 브랜치)
- 문제: 포털이나 줄기 근처에 떨어진 아이템 앞에서 상호작용 키를 누르면 이동 확인창이 떴다.
- DroppedItem: 플레이어가 줍기 범위 안에 있는 아이템 수를 세는 AnyInRange 를 추가했다 (주웠거나 씬이 바뀌면 해제).
- YggdrasilPortal, StemConnector, StemAscender: AnyInRange 가 true 면 상호작용하지 않는다. 아이템을 주운 뒤 다시 누르면 이동 확인창이 뜬다.
- 인벤토리가 가득 차 줍지 못해도 아이템이 범위 안에 있는 동안은 이동 확인창이 뜨지 않는다 (범위를 벗어나면 뜬다).
- 2인 테스트: 겹침 방지 통과 (막힘 확인, 층 이동 직후 튐 없음, 길막 불편 없음).
- 미해결: 참가자가 세션을 나간 뒤 화면이 보이지 않는 경우가 있다. 특정 상황에서만 발생하고 재현 조건을 모른다 (호스트 나가기는 정상).

### 2026-11-11 플레이어 겹침 방지 (multi 브랜치)
- PlayerAvatar.prefab: Player 원본의 CapsuleCollider 를 다시 살렸다 (Rigidbody 는 없음). 내 캐릭터의 Rigidbody 가 상대 분신에 막힌다.
- NetworkPlayerAvatar.SetModelVisible: 숨겨진 분신(내 분신, 죽은 플레이어, 다른 층)은 충돌체도 끈다.
- 분신은 태그가 Untagged 이고 EnemyBase/PlayerStats 가 없어 포털, 줄기, 드롭 줍기, 공격 판정에 걸리지 않는다.
- 주의: 좁은 길에서는 상대에게 길이 막힐 수 있다 (기획 선택, 2026-11-11).
- Esc 설정창(PauseMenuManager)은 Title 씬에만 있어 Town 에서 바로 플레이하면 동작하지 않는다. 빌드는 타이틀에서 시작하므로 그대로 두기로 했다.

### 2026-11-11 멀티 일시정지와 사망 처리 (multi 브랜치)
- 상태: 2인 테스트 통과 (2026-11-11, 3~4단계 포함).
- 일시정지
  - NetworkPlayerAvatar.Update: 세션에 동료가 있는 동안 Time.timeScale 이 0 이 되면 1 로 되돌린다. 인벤토리/창고/지도/설정 스크립트는 고치지 않았다. 혼자 있을 때(싱글, Fusion 혼자 세션)는 기존대로 멈춘다.
  - PlayerController: 우클릭을 누른 위치가 UI 위면 이동 목적지를 갱신하지 않는다 (시간이 멈추지 않아 인벤토리 우클릭 장착이 이동으로 이어지는 문제 방지).
- 사망
  - NetworkInputData.bDead, NetworkPlayerAvatar.IsDead 로 사망 여부를 공유한다. 죽은 플레이어의 분신은 상대 화면에서 숨긴다.
  - PlayerDeath.Die: 동료가 있으면 패널티(아이템 전부 잃음)까지만 적용하고, 게임 오버 화면과 시간 정지는 건너뛴다.
  - 관전: 살아 있는 동료가 있으면 카메라가 동료 분신을 따라간다 (CameraFollow.SetTarget 추가). 층 이동은 죽은 채로 함께 한다.
  - 부활: 파티가 마을로 이동하면 죽은 플레이어는 PlayerDeath.OnRetryClicked 로 집에서 부활한다 (회복, 기본 무기 지급).
  - 전원 사망: 3초 뒤 각자 OnRetryClicked 로 마을 집에서 부활한다. 동료가 세션을 나가 혼자 남은 경우도 같다.
  - 몬스터: FindNearestPlayer 가 죽은 플레이어를 제외한다. 살아 있는 플레이어가 없으면 EnemyAI 는 순찰로 돌아가고 EnemySpawner 는 생성하지 않는다.
- 남은 점
  - 죽은 내 캐릭터는 내 화면에서 그 자리에 서 있는 채로 남는다 (사망 모션 없음).
  - 관전/전원 사망 안내는 임시 OnGUI 표시다 (정식 UI 는 김보민 담당).

### 2026-11-11 멀티 2~4단계 (multi 브랜치)
- 방식 결정: 분신 방식. 실제 캐릭터는 각자 PC 의 씬 Player 를 그대로 쓰고, 상대 화면에 보일 분신만 네트워크로 생성한다. 기존 Player/UI 스크립트를 고치지 않기 위해 NetworkCharacterController 는 쓰지 않는다 (HUD, 인벤토리, 장비창 등 6개 스크립트가 씬 Player 를 직접 붙잡고 있음).
- 2단계 플레이어 분신
  - NetworkPlayerAvatar: 위치/회전/이동 상태/공격 횟수/층은 NetworkInputData 로, 장착 무기 ID 는 RPC 로 동기화한다. 내 분신은 숨기고, 3m 이상 이동은 순간이동으로 처리한다. 나와 다른 층의 분신은 숨긴다.
  - Prefabs/Multi/PlayerAvatar: Player 프리팹 변형 (게임플레이 컴포넌트 제거, NetworkObject/NetworkTransform 추가).
  - Editor/MultiTestLauncherMenu: Tools > Multi > 테스트 런처 자동 생성. 켜면 플레이 시 현재 씬에 NetworkLauncher 를 만든다 (씬 파일 수정 없음). Multiplayer Play Mode 로 2인 테스트.
  - 미적용: 갑옷 색 구분. 플레이어 모델이 머티리얼 1개를 공유해 갑옷만 분리할 수 없다 (모델링 쪽 머티리얼 분리 필요).
- 3단계 파티 층 이동
  - 줄기/포털 상호작용 시 확인창(ConfirmDialogUI) 1회 표시 후 이동. 혼자 플레이도 동일. 2층 줄기는 위/아래 선택 후 확인창 (StemConnector, StemAscender).
  - 세션 중에는 FloorManager, YggdrasilPortal 이 NetworkPlayerAvatar.RequestPartyMove 로 요청한다. 호스트가 먼저 온 요청만 승인(승인 후 5초 잠금)하고, 모든 PC 가 각자 GameManager.GoToFloor 로 이동한다. 요청한 사람은 바로, 다른 플레이어는 안내 후 2.5초 뒤 이동한다.
  - 안내 문구는 임시 표시(OnGUI). 정식 UI 연결 필요.
  - GameManager.MAX_FLOOR 를 public 으로 변경.
- 4단계 몬스터
  - NetworkEnemy 신규, 적 프리팹 9종에 NetworkObject/NetworkTransform/NetworkEnemy 추가.
  - 몬스터는 호스트만 생성하고 움직인다 (EnemySpawner 는 NetworkEnemy.CanSpawn 통과 시에만 생성, 생성은 NetworkEnemy.SpawnEnemyObject). 클라이언트에서는 EnemyAI 와 NavMeshAgent 를 끈다.
  - 피격: EnemyBase.TakeDamage 가 클라이언트에서는 피해량을 호스트로 보낸다. 체력은 호스트가 계산해 Health/MaxHealth 로 전달한다.
  - 대상: EnemyAI 와 EnemySpawner 가 NetworkPlayerAvatar.FindNearestPlayer 로 가장 가까운 플레이어(같은 층의 상대 분신 포함)를 고른다. 분신이 맞으면 RPC_TakeDamage 로 그 플레이어 PC 에서 피해를 적용한다.
  - 사망: EnemyBase.Die 를 Die 와 DieLocal 로 나눴다. 호스트가 막타 친 플레이어와 함께 모든 PC 에 알리고, 드롭/달란/각인 재료(ResourceDropEnemy)는 막타 친 PC 에서만 생성한다 (다른 플레이어에게 보이지 않고 주울 수 없음). 디졸브는 모든 PC 에서 재생.
  - 층 이동: 승인 시점과 GameManager.LoadScene 직전에 호스트가 몬스터를 모두 제거한다. 새 층에서는 모든 플레이어가 도착한 뒤에 생성한다.
  - EnemyWalkAnimator: 에이전트가 꺼져 있으면 실제 이동량으로 걷기 판정 (클라이언트용).
  - 세션 없이 플레이하면 기존 싱글 동작 그대로.
  - 미적용: 열쇠(인벤토리 연동 자체가 없음), 보스, 죽은 플레이어 관전/부활, G키 드롭 공유, 달란 주머니.
- 정리 (구조 점검 후)
  - 1단계 접속 확인용이던 TestNetworkPlayer(스크립트/프리팹), MultiTest 씬, NetworkLauncher 의 WASD 입력, NetworkInputData.vDirection 을 삭제했다. 접속 테스트는 Tools > Multi > 테스트 런처 자동 생성으로 한다.
  - EnemySpawner: 가장 가까운 플레이어를 매개변수로 넘기지 않고 기존 _player 를 갱신한다.
  - EnemyBase/NetworkEnemy: 사망 후 제거 분기를 NetworkEnemy.ScheduleDespawn 하나로 줄였다.
  - YggdrasilPortal: 마을 포털이 이동 요청 직후 층 번호를 미리 1로 바꾸던 호출을 제거했다 (요청이 거절되면 마을에서 층 번호만 바뀌는 문제). 층 번호는 GameManager.GoToFloor 가 이동 시점에 설정한다.
- 알려진 구조 문제 (다음 작업)
  - 인벤토리/창고/지도/일시정지/사망이 Time.timeScale = 0 을 쓴다. 호스트가 멈추면 몬스터가 모두 멈추고, 참가자가 멈추면 자기 캐릭터만 멈춘 채 맞는다. (11-11 일시정지와 사망 처리에서 대응)
  - 사망 시 혼자 마을로 이동한다 (관전/부활 미구현). 호스트가 죽으면 몬스터가 사라지고, 참가자가 죽으면 새 몬스터가 생성되지 않는다. (11-11 일시정지와 사망 처리에서 대응)
  - 접속 수단이 에디터 전용 테스트 런처뿐이라 빌드에서는 멀티에 접속할 수 없다. 참가 조건(호스트가 마을일 때만)도 없다.
  - 보스와 자원 노드는 동기화되지 않는다 (각 PC 에서 따로 동작).

### 2026-11-05 플레이어 신규 모델 애니메이션 연결
- MainCharacter rigging.fbx 를 Humanoid 로 설정(뼈대에 Hips 가 없어 Hips 는 mixamorig:Spine, Spine 은 Spine1, Chest 는 Spine2 로 매핑)하고 Animator Avatar 를 새 모델 Avatar 로 교체했다. 레거시 Animation 컴포넌트는 제거했다.
- WeaponHolder 를 mixamorig:RightHand 아래에 다시 만들고 PlayerEquipment.weaponHolder 에 연결했다(이전 버전은 손뼈가 아닌 모델 루트 아래에 있었음).
- 빌드 목록에서 Floor_.unity 를 비활성화했다.
- 멀티 기획을 확정했다(예정 작업 참고).

### 2026-11-04 몬스터 처치 디졸브 연출
- 신규: EnemyDeathDissolve (적 프리팹 루트에 부착, EnemyBase.OnDied 구독)
  - 사망 시 모든 메쉬 렌더러 머티리얼을 디졸브 인스턴스로 교체한다. 원본 _BaseMap, _BaseColor 를 _Base_Texture, _Albedo 로 복사하고, 텍스처가 없으면 흰색을 쓴다.
  - Cutoff Height 를 렌더러 월드 bounds 위에서 아래로 duration(1.5초) 동안 내린다. 여유값은 Noise Strength + Edge Width.
- Dissolve.shadergraph: Position 노드를 Object 에서 World 로 변경 (몬스터마다 메쉬 스케일이 달라 Object 기준 고정값이 맞지 않음)
- EnemyBase: destroyDelay 필드 추가 (기존 0.5초 고정). 적 프리팹 9종은 1.6초로 설정
- 적 프리팹 9종(Floor_1, Floor_2, Resource)에 EnemyDeathDissolve 추가, Shader Graphs_Dissolve 머티리얼 연결
- 보스 머리(BossHead)는 미적용 (사망 연출이 따로 있음)
- DissolvePreview.cs 는 이펙트 미리보기용이라 게임에서 쓰지 않는다.
- 3층 계단(stone5_s3_): 투명 경사로 콜라이더(Ground) 배치, Floor_3 NavMeshSurface 를 Physics Colliders 로 재베이크

### 2026-10-18 (김보민) 인벤토리 G 드롭과 퀵슬롯 등록
- 퀵슬롯: 인벤토리 소모품을 Ctrl+좌클릭으로 빈 칸에 선착순 등록하고 1, 2키로 사용한다.
- G키: 인벤토리를 연 상태에서 가리키는 칸의 아이템을 DroppedItem 으로 바닥에 생성한다.
- 인벤토리를 열 때 멀티셀 아이콘 위치를 보정한다. 빈 칸은 아이콘이 꺼진 채로 시작한다.
- 우클릭 장착 직전에 PlayerEquipment 를 다시 찾는다(장비 분기만 적용).
- 남은 작업(김보민): 슬롯 수량 텍스트 프리팹 추가, 학자 감정창 패널, 보스 체력바
- 검토 결과는 위 미해결 이슈를 참고한다.

### 2026-10-14 보스 패턴 구현과 히트박스 높이 판정
- 신규: BossGroundField, BossPlayerZone, BossProjectile
- BossHead 와 BossNidhogg 를 재작성했다(위 시스템 요약 4 참고).
- PlayerController 와 PlayerCombat 에 외부 이동속도/공격속도 배율을 추가했다(장판 감속).
- HitboxSystem: 높이 판정을 콜라이더 최근접점 기준으로 바꿨다.
- Floor_4_Boss 씬을 BossTest 로 이름 변경하고 테스트 프리팹을 추가했다.

### 2026-10-13 세이브 재작성, 유물 시스템, 인벤토리 중첩
- SaveSystem 재작성(파일 1개, 자동 저장, GUID), SaveGameButton, ItemDataRegistry 와 AutoCollect, 타이틀 이어하기
- 유물: RelicOptionType, RelicData 옵션, RelicInstance 감정, ScholarSystem 감정, PlayerEquipment 유물 효과, PlayerStats 유물 보너스, 툴팁 미감정 처리, 미감정 판매 차단
- 인벤토리: 중첩 추가/병합/수량 제거, 인스턴스 기준 제거, 창고와 인벤토리 교환 배치
- LootTable: 드롭 횟수 최소~최대, 중첩 아이템 수량. DroppedItem: 중첩 수량째 획득
- 이동: 막힘 감지와 경로 폐기, NavMesh 밖 커서 처리
- (김보민) 퀵슬롯 1차(인스펙터 지정 방식), PlayerStatsPanelUI, 각인 방어구 목록 정렬(10.12)

### 2026-10-12 (김보민) 유물 칸과 상호작용 표시
- PlayerEquipment 에 유물 칸 2개를 추가하고, 우클릭으로 장착한다.
- InteractableHighlight, InteractionHint(E 프롬프트와 외곽선)를 추가했다.

### 2026-10-09 4층 제거 반영, 열쇠 배정 변경, 적 밀림 수정
- 4층을 제거하고 3층을 최하층으로 반영했다. 대상: GameManager, AudioManager, DungeonDifficultyScaler(보스 배율), StemConnector/StemManager, EnemySpawner. BossZoneBGM 을 추가했다.
- 열쇠: 층 입장 시 1회 셔플, 스폰 시 AssignKey, 재배정 없음. 2층은 아래로 갈 때만 열쇠, 3층은 열쇠 불필요.
- EnemyAI: Rigidbody Kinematic, 공격 범위 안쪽 정지, 공격 진입 시 velocity 0 (플레이어 밀림 해결)
- HitboxSystem: 적과 자원 노드만 판정한다.
- (김보민) 대장장이 X/ESC 시 NPC 메뉴로 복귀, 상점 개선, 부활 시 카메라 즉시 추적

### 2026-10-08 공격 경직 후 이동 캔슬
- WeaponData.attackLockTime 을 추가했다. 경직 이후 이동 입력으로 공격 모션을 캔슬한다(상체 레이어도 끔).
- 공격 중 회전을 고정한다(시작 순간에만 커서 방향).

### 2026-10-07 무기 공격범위/공격속도 적용, 씬 로드 안정화
- 공격범위 미적용 수정: HitboxSystem 이 무기 에셋 리치/너비를 쓴다.
- 공격속도도 무기 에셋 값에 강화 배율을 반영한다(PlayerCombat 하드코딩 표 삭제).
- GameManager: 씬 로드 중복 차단, EventSystem 자동 생성
- 부활 시 기본 무기 재지급(StartingEquipment.GrantOnRespawn)
- (김보민) 보스 초안, HUD 재연결, NPC 대사 타이핑

### 2026-09-03 (김보민) 던전 입장 확인창
- ConfirmDialogUI 를 추가했다. YggdrasilPortal 은 E키를 누르면 확인 후 입장한다.
- 상점 대사에 타이핑 효과를 넣었다.

### 2026-08-08 (김보민) UI 열림 시 이동 잠금
- PlayerInteractionLock: PlayerController 를 수정하지 않고 외부에서 enabled 와 애니메이터를 제어한다.
- 디버그용 스크립트 3개를 삭제했다.

### 2026-07-11 (김보민) 기존 슬롯 세이브 제거
- SaveSystem(3슬롯), SaveSlotPanelUI, SaveSlotCardUI 를 삭제했다.
- 10.13 에 파일 1개 방식으로 재작성했다.

### 2026-07-07 이동 방식 B 확정 (우클릭 NavMesh 경로 이동)
- WASD 를 제거하고 MoveHold(Button, 우클릭)를 추가했다. InputReader.MoveHeld 를 쓴다.
- Rigidbody 와 CalculatePath 방식을 선택한 이유는 확정 규칙 첫 항목에 있다.
- 공격 시작 순간 커서 방향 스냅(SnapRotationToCursor)
  - 장검/창 판정은 PerformAttack 호출 프레임의 transform.forward 기준이다.
  - 스냅이 없으면 이동 중 옆의 적을 클릭했을 때 빗나간다.

### 2026-06 이전 (요약)
- 플레이어/인벤토리/자원 영속 단위와 DestroyImmediate 규칙
- 멀티셀 인벤토리와 아이콘 오버레이
- 방어 공식 통일, 달란 처치 지급
- 강화 표를 WeaponData 단일 출처로 정리
- 정신력 패널티, 사망 패널티
- 가격 단일화, 물약 % 회복
- Floor_2 섬 지형의 낭떠러지 차단과 낙하 복귀
- 집 출입 페이드, 새 게임 집 시작
- 자원 몬스터 층 필터
- 세부 내용은 위 시스템 요약으로 통합했다.

### 12.10
- 화염 고양이(Enemy_Fire) 걷기 모델 Firecat_idle 각도 조정 시도 (-90 에서 +90, 공격 모델과 같은 값). 몬스터 전체 방향이 틀어져 있어 아래 도구로 맞추기로 함
- 몬스터 방향 맞추기 창 (EnemyFacingTool, 메뉴 Yggdrasil/몬스터 방향 맞추기)
  - 줄 세우기: 새 빈 장면에 Dungeon/Enemy 폴더의 몬스터 프리팹을 한 줄로 세우고 각 몬스터 위에 앞쪽(+Z, 이동 방향) 파란 화살표
  - 모델(몸통 바로 아래 자식 중 그림이 있는 것)마다 -90, +90, 180 버튼: 몸통 기준으로 돌리고 프리팹에 바로 저장
  - 공격 모델 보기 토글: 줄 세운 장면에서 공격 모델(이름에 Attack)만 보이게
- 인벤토리 단축키를 설정창에서 바꿔도 적용 안 되던 문제: InventoryUI 가 I 키로 고정돼 있었음. 키 설정의 Inventory 동작(KeyBindingManager)을 읽게 바꿈, 매니저가 없으면 I
- 몬스터 방향 맞추기 창 보완
  - 줄 세울 때 플레이어도 세우고, 몬스터 몸통이 게임처럼 플레이어 쪽을 봄 (플레이어 쪽 보기 토글, 장면에서 플레이어를 옮기면 따라 돎)
  - 가운데로 버튼: 모델 원점이 비껴 있으면 보이는 몸통을 몬스터 중심으로 옮김
  - 버튼으로 장면이나 프리팹이 바뀐 뒤 그리기를 멈춰 EndLayoutGroup 오류 방지 (GUIUtility.ExitGUI)
- 땅 몬스터(Enemy_Earth): Ground_Idle_anim.fbx 몸통이 파일 원점에서 6.47m 떨어져 있어 모델 위치를 반대로 옮겨 몸통을 중심에 맞춤
- 바람 몬스터(Enemy_Wind) 공격 모델이 뒤를 보고 있어 180도 돌림 (-90 에서 +90)
- 몬스터 모델 전체를 FBX 에서 직접 그려 앞쪽 확인: 버섯, 드래곤, 거북, 거미, 박쥐, 화염 고양이(걷기, 공격), 물 걷기, 바람 걷기, 어둠, 땅은 앞쪽(+Z)이 맞음
- 몬스터가 떠 보이던 문제(EnemyAI.GroundToVisual): 뼈대 모델의 bounds 가 실제 몸보다 크게 잡혀 발밑을 너무 낮게 계산했음. 뼈대 모델은 현재 자세를 구워(BakeMesh) 가장 낮은 점으로 발밑을 잼 (GetRendererBottom)
- 몬스터가 쫓다가 멈췄을 때와 공격 후딜레이 중에는 플레이어 쪽을 보게 함 (EnemyAI, 이동 방향만 보던 탓에 멈춘 뒤 옆이나 뒤를 봄)
- 게임 중 F8 로 몬스터 머리 위에 몸통 앞쪽 파란 선 표시 (DebugEnemyFacing, 에디터와 개발 빌드에서 자동 생성)
- UI_인벤창.png 새 그림으로 교체 (오른쪽 아래 칸 글씨 큐브창고에서 각인재료로, 크기 같음)
- 학자 이름 말테온으로 변경 (Town 씬 NPCInteractable.npcName)
- 타이틀에서 시작하면 몬스터 방향이 스폰 때 방향에 멈추던 문제: 타이틀 시작은 네트워크 세션(Host)이라 NetworkTransform 이 매 틱 몸 방향을 되돌림. EnemyAI 가 방향을 따로 기억(DesiredRotation, SetFacing)하고 LateUpdate 에서 다시 넣고, NetworkEnemy.FixedUpdateNetwork 에서 틱마다 넣어 전송되게 함 (정건희 파일, 김보민 12.10 표시)
- F8 방향 확인에 몬스터 상태와 대상 유무 글씨 추가 (EnemyAI.HasTarget)
- 새 나무 패키지 3개(Tree_s1_q, Tree_s2_q, Tree_v_q) 파일 넣음: Assets/Prefab/Tree (Tree_s1, tree_s1_q, Tree_s2_q, Tree_v, tree_v_q, tree_v_q 1, tree2_v_q, 재질, 텍스처), Assets/Scenes/Models/Tree_fbx/tree.fbx (2층과 마을이 이미 쓰던 빠진 모델), Assets/Prefab/er.prefab, New Material.mat, Fog Particles/Texture/Smoke Sprite Sheet.png
- 나무 모델 교체 창 (TreeModelSwapper, 메뉴 Yggdrasil/나무 모델 교체 (창)): 열린 씬의 tree 로 시작하는 옛 나무 그림만 끄고 그 자리에 새 나무를 높이 맞춰 놓음(NewTrees 아래). 옛 나무 콜라이더와 길찾기는 그대로. 묶음 프리팹(Tree_s2_q)은 한 그루를 본으로 씀. 기본값 1층 Tree_s1, 2층 Tree_s2_q, 마을 Tree_v. 되돌리기 버튼
- 새 UI 그림 (12.10)
  - 같은 크기라 파일만 덮어씀: 던전 진입 팝업창.png (확인창, 게임오버 창도 같이 씀), 설정창.png, NPC 대사.png 와 대화창 UI.png (대화창)
  - 새 파일: UI_긴막대.png, UI_버튼_둥근.png, UI_버튼_육각.png
  - 새 UI 이미지 적용 (12.10) 메뉴 (NewUIImageApplier1210): 9칸 자르기(Sliced) 설정 후 긴막대는 설정창 단축키 줄과 NPC 대화 선택지 버튼, 둥근 버튼은 확인창 네/아니오(씬과 ConfirmDialog 프리팹). 버튼 글씨는 진한 갈색. 육각 버튼은 쓸 곳 미정
- 새 나무 프리팹 Tree_s1, Tree_v 는 한 그루가 아니라 잎 덩어리 수십 개를 넓게 깔아 둔 숲 묶음(가로 약 1700 단위)이라 한 그루씩 바꾸는 방식에 맞지 않음
- 새 UI 이미지 적용 (12.10) 메뉴에 나머지 버튼 추가: 글씨에 구매, 판매, 감정, 강화, 각인, 제작, 수리, 교환이 들어간 버튼은 육각, 그 밖은 둥근 버튼. 아이템 칸, X 버튼, 슬라이더와 스크롤, 타이틀 메뉴(HoverFadeImage), 투명 버튼, 글씨 없는 버튼은 뺌
- UI_창.png 새 그림으로 교체 (500x1000 같은 크기, 장비칸 무기, 갑옷, 바지 칸 등 UI_창 을 쓰는 곳 전부)
- UI_X버튼.png 새 버튼과 같은 색(베이지 바탕, 진한 테두리, 점선, 갈색 X)으로 직접 그려 교체
- NPC 창 새 UI 정리 (NPCWindowRestyle1210, 메뉴 Yggdrasil/NPC 창 새 UI 정리 (12.10))
  - 대화창(NPC 대사, 대화창 UI 그림): 검은색 칠 제거, 화면 전체 크기로 맨 아래, 자기 Canvas 순서를 한 칸 뒤로 해서 NPC 창보다 뒤에 그림. Back 은 한 칸 더 뒤. 둘 다 GraphicRaycaster 붙여 클릭 유지
  - 이름 글씨(이름에 Name 이 들어간 글씨)를 새 대화창 이름판 위로, 진한 갈색
  - NPC 메뉴 버튼(대화창 페이드 효과 그림) 긴막대, 금테 버튼 그림(나가기, 감정하기 등) 둥근 버튼, 아이템 카드 프리팹 3개 둥근 버튼에 진한 글씨
  - 상인, 학자, 각인술사, 대장장이 창 배경(UI_상점창, InventoryPanel 그림) UI_창 (9칸 자르기)
  - 확인창 본문 크림색, 안내 글씨 진한 갈색 (씬과 ConfirmDialog 프리팹)
- 새 UI 전체 씬 적용 메뉴 (Yggdrasil/새 UI 전체 씬 적용 (12.10)): 타이틀, 마을, 1~3층을 차례로 열어 새 UI 이미지 적용과 NPC 창 정리를 모두 하고 저장
- 새 UI 적용 메뉴 보완: 글씨 있는 닫기, 나가기 버튼도 둥근 버튼으로 (X 그림 버튼만 뺌), 이름판 글씨 진입 도 진한 갈색
- 타이틀 버튼 글씨 (HoverFadeImage): 평소 밝은 크림색, 마우스를 올려 배경이 나타나는 만큼 진한 갈색으로 바뀜 (changeTextColor, normalTextColor, hoverTextColor)
- 소리 조절 바.png, 소리 조절 바(회색).png 바깥 흰 테두리를 어두운 갈색으로 바꿈
- NPC 창 새 UI 정리에 설정창 글씨 추가: 밝은 버튼, 막대 위 글씨는 진한 갈색, 나머지(볼륨 이름, 퍼센트 등)는 밝은 크림색
- NPC 창 새 UI 정리 보완: 초상화(Portrait)는 대화창 뒤(Back 은 그보다 뒤), 이름 글씨는 이름판 가운데에 이름판 크기로(판 안의 짧은 글씨도 이름으로 봄), 선택지 버튼(가로로 긴 버튼)은 대화창 판 위로 올림(다시 실행해도 같은 자리), 나가기와 닫기 버튼은 그림과 상관없이 둥근 버튼
- 다시 받은 Tree_v_q.unitypackage 는 이미 넣은 파일과 내용이 같음 (새로 넣을 파일 없음)
- 마을에 새 나무 넣기 (TownTreePlacer, 메뉴 Yggdrasil/마을에 새 나무 넣기 (Tree_v)): Tree_v 를 프리팹에 저장된 자리, 방향, 크기 그대로 Town 씬에 놓음. 이미 있으면 선택만. 옛 나무와 덤불은 그대로
- NPC 창 새 UI 정리 보완 2: 대사 글씨(DialoguePanel/DialogueText, ShopMenuPanel/TalkText)가 짧은 글씨 규칙에 걸려 이름판으로 옮겨졌던 것을 원래 자리로 되돌림, 이름에 Dialogue, Talk 가 들어간 글씨는 이름으로 보지 않음. 대화창이 있는 씬은 HUDPanel 을 대화창, 초상화보다 뒤(자기 Canvas 순서 -4). NPC 창 배경 테두리 얇게(pixelsPerUnitMultiplier 2.5)
- 오프닝 씬 (12.10)
  - 그림 4장: Assets/Programming/UI/Images/Opening/Opening_01~04.png (받은 시작 연출, 자막 제거본)
  - OpeningUI.cs: 오프닝 컷 재생, 끝나거나 건너뛰면 GameManager.FinishOpening 으로 마을(집 안). GameManager 가 없으면 Town 씬 바로 열기
  - GameManager: GameState.Opening 추가(맨 뒤), openingSceneName(Opening). StartNewGame 은 오프닝 씬이 빌드 목록에 있으면 오프닝 먼저, 없으면 바로 마을
  - CutscenePlayer.SkipAll(남은 컷 건너뛰고 끝 알림), IsPlaying
  - 오프닝 씬 만들기 메뉴 (OpeningSceneBuilder, Yggdrasil/오프닝 씬 만들기): 엔딩 씬과 같은 구성, 그림 4장과 임시 문구 4줄 연결, 오른쪽 위 건너뛰기 버튼(둥근 버튼), 빌드 목록 등록
  - 엔딩 건너뛰기: EndingUI.skipButton (누르면 남은 컷 넘기고 타이틀 복귀 버튼 표시). 메뉴 Yggdrasil/엔딩 씬에 건너뛰기 버튼 넣기 (복귀 버튼도 둥근 버튼으로)
- 1층 2층에 새 나무 넣기 메뉴 (TownTreePlacer 에 추가, Yggdrasil/1층 2층에 새 나무 넣기 (Tree_s1, Tree_s2_q)): Floor_1 에 Tree_s1, Floor_2 에 Tree_s2_q 를 Map 아래에 프리팹 저장값(자리, 방향, 크기) 그대로 넣고 저장. 2층은 맵을 줄여 둔 상태라 Map 아래에 넣어야 같은 비율. 이미 있으면 건너뜀, 옛 나무는 그대로
- 옛 나무 지우기 메뉴 (TownTreePlacer, Yggdrasil/옛 나무 지우기 (마을, 1층, 2층)): 이름이 tree 로 시작하는 오브젝트(새 나무 묶음 Tree_s1, Tree_s2_q, Tree_v 와 그 안 제외, Trees 같은 묶음 부모는 안으로 들어가 하나씩), 마을 큰 숲 b, NewTrees 를 지우고 저장. 다른 프리팹 안에 든 것은 끄기만 함. 지운 뒤 각 층 NavMesh 다시 굽기 필요
- 새 나무 막기 (TreeNavBlocker, 메뉴 Yggdrasil/새 나무 막기 + 길찾기 다시 굽기 (지금 씬)): 새 나무의 콜라이더와 걷기 금지는 잎(높은 곳)에만 있어 바닥이 길로 구워져 플레이어가 통과했음. 바닥에 닿는 나무 그림마다 바닥 상자(BoxCollider + NavMeshModifierVolume Not Walkable)를 TreeBlockers 아래에 세우고, 씬의 NavMeshSurface 굽기 시작(NavMeshAssetManager). 다시 실행하면 새로. 그림 없는 걷기 금지 오브젝트는 Console 경고로 알림 (2층 빈 구멍 원인 후보)
- 새 나무 막기 수정: 상자 대신 바닥에 닿는 나무 그림에 메쉬 콜라이더(이미 있으면 그대로), 나무 묶음에 걷기 금지(자식까지) 없으면 붙임, 예전 TreeBlockers 지움. 자동 굽기 실패 원인(NavMeshAssetManager.instance 가 부모 클래스에 있음) 수정
- 2층 빈 구멍 원인: Map 오브젝트에 NavMeshModifier 걷기 금지(자식까지) 가 걸려 있어 지형(Terrain, 걷기 가능 덮어씀) 위에 깔린 납작한 그림(길, 판석 등) 자리가 막힘. 지형 높이에 붙고 두께 0.6 미만인 그림에 걷기 가능 NavMeshModifier 를 붙여 해결 (FixFlatGround)
- 3층 위그드라실 포탈(StemConnector 올라가기 전용, 정건희 파일 김보민 12.10 표시): 윗층으로/마을로 선택창 대신 '윗층으로 이동할까요?' 예/아니오 확인창만. 예를 누르면 한 층 위로
- 타이틀 배경 영상 (12.10)
  - 영상: Assets/Programming/UI/Video/TitleBackground.mp4 (받은 타이틀_영상.mp4 를 1920x1080, 소리 없음으로 다시 인코딩, 32초)
  - TitleVideoBackground.cs: RawImage 에 VideoPlayer 영상을 반복 재생, 소리 끔, 첫 장면 준비 전에는 숨김, 끝과 처음 0.6초는 어둡게 해서 반복 지점이 튀지 않게(loopFadeTime), 밝기 조절(brightness)
  - 타이틀 배경 영상 넣기 메뉴 (TitleVideoSetup, Yggdrasil/타이틀 배경 영상 넣기): 타이틀 Canvas 맨 앞 자식으로 TitleVideoBG(화면 가득) 생성, 로고와 버튼보다 뒤
  - 수정: 처음에 PersistentCanvas(순서 10) 안에 들어가 버튼 Canvas(순서 0)를 덮었음. 영상 전용 TitleVideoCanvas 를 다른 Canvas 보다 낮은 순서로 만들고 TitleVideoBG 를 그리로 옮김
- 타이틀 버튼 왼쪽 배치 (TitleMenuLayout, 메뉴 Yggdrasil/타이틀 버튼 왼쪽 배치): 받은 시안처럼 로고 왼쪽 위, 버튼 4개 그 아래 왼쪽 세로, 글씨 왼쪽 정렬. 마우스 올리면 상자 대신 보라 밑줄(UI_타이틀밑줄)과 왼쪽 마름모(UI_타이틀마름모)가 나타나고 글씨가 하얗게. HoverFadeImage 에 extraTargets(같이 나타날 그림) 추가
- TitleVideoBackground: 실행할 때 자기 Canvas 를 붙여 순서 -100(맨 뒤)으로 그림. 어느 Canvas 안에 있어도 로고, 버튼을 덮지 않음 (PersistentCanvas 안에 남아 버튼을 가리던 문제)
- 타이틀 영상 소개: 게임을 켜면 5초(introSeconds) 동안 영상만 맨 앞에 화면 가득(그동안 버튼 클릭 막음, 준비 전에는 검은 화면), 그 뒤 맨 뒤로 가서 로고와 버튼이 보임
- 타이틀 소개 뒤 로고와 버튼이 1.2초(uiFadeInTime) 동안 서서히 나타남: 씬의 Canvas 에 CanvasGroup 을 붙여 소개 동안 투명, 다 나타난 뒤 클릭 가능. 영상이 없으면 바로 보임
- 타이틀 영상이 마을, 던전까지 따라오던 문제: TitleVideoBG 가 PersistentCanvas(DontDestroyOnLoad) 안에 있었음. 시작할 때 부모에서 떼어 내 자기 Canvas(Overlay, 순서 직접)로 그리고, 지금 씬이 Title 이 아니면 스스로 지움
- 오프닝 흐름 변경: 게임을 켜면 오프닝(빌드 목록 0번) 다음 타이틀. OpeningUI 가 끝나면 Title 로(nextSceneName). 새 캐릭터 시작(StartNewGame)은 다시 바로 마을로. 빌드에서 오프닝 뒤 GameManager 가 없어 마을로 바로 가 타이틀 영상이 안 보이던 원인
- TitleVideoBackground: 영상 오류나 4초 안에 준비가 안 되면 영상을 포기하고 버튼을 바로 보여 줌 (버튼이 영영 안 나오는 것 방지)
- 설정창 게임 나가기 버튼(SettingUI exitToTitleButton): 게임 중에도 타이틀로 가지 않고 게임을 끔. 게임 중이면 먼저 저장(SaveOnExit), 멀티 방 나가기(LeaveSession) 후 종료 (에디터는 플레이 정지)
- 떨어진 아이템이 공중에 뜨던 문제(바람 속성처럼 몸이 공중인 몬스터): DroppedItem 이 생길 때 아래로 쏴서 바닥(몬스터, 플레이어, 다른 아이템 제외, 없으면 NavMesh 높이)으로 내린 뒤 0.3 띄움 (SnapToGround)
- 재료 아이템 드롭 모델 9종 추가: Assets/Art/ModelingRigging/Models/Item/Drop/(Fang, Horn, Jelly, Scarf, Shell, Rock, Scale, Fluff, Feather). 각각 날카로운 독니, 날카로운 뿔, 슬라임 젤리, 머슈룸의 목도리, 단단한 등껍질, 암석 파편, 촉촉한 비늘, 화염 털뭉치, 돌풍의 날개깃
- Editor 도구 ItemDropModelLinker1210 (메뉴 Yggdrasil/아이템 드롭 모델 연결 (12.10)): 모델마다 프리팹을 만들고(텍스처 있는 독니, 뿔은 URP Lit 재질, 등껍질은 2st 텍스처를 프로젝트에서 찾음, 나머지는 FBX 색) 아이템 데이터 _prefab3D 에 연결한 뒤 유물 구체 메뉴를 이어서 실행
- 유물 빛나는 구체 파일(RelicOrb.fbx, mat, 텍스처)을 Item/RelicOrb 에 넣음. 모델 없는 유물 24종은 전부 구체로 통일
- 아트팀 zip 의 날개깃 png 는 설정화, 털뭉치 UV png 는 빈 검은 이미지라 텍스처로 쓰지 않음
- 인벤토리 스탯창(PlayerStatsPanelUI): 공격력에 유물 공격력(RelicAttackBonus)을 더해 표시 (실제 데미지는 원래부터 무기 + 유물로 계산되고 있었음). 체력/정신력 최대치를 / 100 고정 대신 MaxHealth, MaxMental 로 표시
- 새 나무(Tree_v, Tree_s1, Tree_s2_q)의 몸통이 안 보이던 문제: 몸통(Cylinder)은 tree.fbx(guid 963e109b...)를 쓰는데 프로젝트의 tree.fbx.meta guid 가 a5ef3301... 로 달라 연결이 끊겨 있었음. 메타 guid 를 아트팀 패키지와 같게 고침 (fbx 파일은 같은 파일)
- 이동 키를 누른 채 커서가 체력바 쪽으로 가면 캐릭터가 멈추던 문제: PlayerController 가 커서가 UI 위면 목적지를 갱신하지 않는데 HUD 체력바/정신력바/퀵슬롯 그림이 마우스를 막고 있었음. HUDManager.Start 에서 HUDPanel 아래 그림, 글자의 raycastTarget 을 끔 (클릭 스크립트가 붙은 칸은 제외)
- 마을 나무 몸통 재수정: tree.fbx.meta guid 를 963e109b 로 바꿨더니 프로젝트 안 다른 에셋이 이미 그 guid 를 써서 유니티가 b93cbdc5 로 다시 바꿈. 그래서 메타 대신 Tree_v.prefab 의 몸통 참조(메시, 재질 6곳)를 b93cbdc5 로 바꿔 연결. Tree_s1, Tree_s2_q(1, 2층)는 건드리지 않음
- 2층 시작 지점 아래 보이지 않는 벽: 몸통이 안 보이던 때 TreeNavBlocker 가 바닥에 닿는 잎에 메쉬 콜라이더를 넣고 나무 묶음 전체를 걷기 금지로 만든 것이 원인으로 봄. Tree_s2_q.prefab 몸통 참조(122곳)도 b93cbdc5 로 바꿔 몸통이 보이게 함
- TreeNavBlocker 변경: tree.fbx 메시(몸통)에만 메쉬 콜라이더 + 걷기 금지, 잎은 콜라이더를 지우고 길찾기 굽기에서 뺌(ignoreFromBuild), 나무 묶음 맨 위의 걷기 금지(자식까지)는 지움. 2층 열고 메뉴 다시 실행 후 굽기 끝나면 Ctrl+S
- ItemDropModelLinker1210 에 [InitializeOnLoad] 자동 실행 추가: RelicOrb.prefab 이 없고 RelicOrb.fbx 가 있으면 유니티가 스크립트를 읽을 때 한 번 연결을 실행 (유물이 바닥에서 회색 임시 구슬로 보이던 것은 메뉴를 아직 안 눌러서였음)
- 유물 구체가 계속 안 나오던 진짜 원인: RelicOrbLinker.cs 가 집 컴퓨터에 없어서 메뉴 실행이 실패했음. ItemDropModelLinker1210 안에 구체 프리팹 만들기 + 모든 RelicData 연결(LinkRelicOrb)을 직접 넣음
- 각인술사 각인 지우기 창(ResetView)의 확인 버튼 글자가 안 보이던 문제: ConfirmButton 아래 Text (TMP) 오브젝트가 꺼져 있었음. Town.unity 에서 켬
- 타이틀 영상 소개 건너뛰기 버튼: TitleVideoBackground 가 소개(5초)와 로고, 버튼 페이드인 동안만 오른쪽 위에 건너뛰기 버튼(자기 Canvas, 순서 1001, 둥근 버튼 그림, 글꼴은 타이틀 글자에서 빌림)을 띄움. 누르면 소개를 멈추고 로고, 버튼을 바로 보여 줌. Title.unity 에 skipButtonSprite(UI_버튼_둥근) 연결
- 유물 구체 블룸이 너무 강해 낮춤: RelicOrb.mat 발광 세기 1에서 0.25로, 구체 빛(Glow) 세기 1.5에서 0.6으로 (프리팹과 ItemDropModelLinker1210 상수 둘 다)
- 타이틀 건너뛰기 버튼 보강: 누르면 영상도 소개 끝 지점(introSeconds, 5초)으로 넘김 (영상 준비 전이면 준비된 뒤 넘김). 버튼은 CanvasGroup 으로 0.4초 동안 서서히 나타나고 사라짐 (사라지는 중에는 안 눌림)
- 마을 버튼이 못 누르는 상태일 때 너무 투명하던 것(학자 감정하기 등): Town.unity 버튼 44개의 Disabled Color 를 반투명(알파 0.5)에서 회색 진하게(0.7, 알파 0.9)로 바꿈
- 학자 감정 창 유물 그림이 흐리던 문제: 반투명 테두리 Image 가 Icon Image 보다 뒤 순서(위에 그려짐)라 그림을 덮고 있었음. ScholarPanel 자식 순서를 바꿔 테두리를 그림 뒤로 보냄
- 세계수가 사라졌던 문제: 옛 나무 지우기(TownTreePlacer)가 세계수 몸통 tree4.2 와 큰 잎 b 까지 지웠음. GitHub 12.09 art 커밋(a844863)의 Town.unity 에서 두 오브젝트(위치, 크기, 붙어 있던 콜라이더 포함)를 그대로 가져와 다시 넣음
- 몸이 큰 몬스터(땅 속성)는 체력바가 몸에 가려지던 문제: HealthBarBillboard 가 시작할 때 모델 꼭대기(뼈대 모델은 자세를 구워 계산) 0.5 위로 체력바를 올림. 원래 자리가 더 높으면 그대로

### 12.14 음악 크기 조절
- 오프닝 음악(OpeningBGM.mp3): 원본이 다른 곡보다 매우 작게 녹음되어 파일 자체를 키움 (약 -40에서 -13 LUFS, 파일 이름과 meta 그대로)
- 타이틀 음악: Title 씬 TitleVideoBackground.introSoundVolume 을 1에서 0.5로 낮춤
- 보스 BGM 이 안 나오던 문제: AudioManager.CheckBossMusic 를 한 번만 확인에서 매 프레임 확인으로 변경. 보스 머리가 화면에 보이거나(겉면 90m 안) 플레이어가 45m 안이면 보스 BGM. 사망으로 음악을 끈 상태는 건드리지 않음. 전환 시 콘솔에 "[AudioManager] 보스 발견" 로그
- 보스 BGM 판정을 거리 기준으로 다시 바꿈: 플레이어가 보스 머리 50m 안이면 보스 BGM, 70m 밖이면 3층 BGM 으로 복귀 (AudioManager 인스펙터 bossEnterDistance, bossExitDistance). 화면 판정은 3층 시작 지점에서도 켜져서 뺌
- 주의: BGM_Boss.mp3 파일이 처음부터 소리 없는 파일이었음 (12.11 적용분). 보스 음원 교체 필요
- 보스 음원 교체: BGM_Boss.mp3 를 Frost_Giants_Wrath.mp3 로 바꿔 넣음 (파일 이름과 meta 그대로, 앨범 그림 정보는 뺌)
- 보스 BGM 최종: 3층 BossArenaZone(BossZoneCamera 상자) 안이면 보스 BGM, 상자 밖 3m 더 나가면 3층 BGM. 이전 거리 방식은 보스 오브젝트 중심이 계산에 들어가서 구역을 나가도 70m 가 안 돼 복귀가 안 됐음
- 보스 처치(BossNidhogg.Phase 가 Dead 또는 Ending)하면 보스 BGM 을 2초 동안 줄여서 끄고 다시 켜지 않음
- 엔딩 음악: EndingUI 에 endingMusic 추가, Ending 씬에 OpeningBGM.mp3 연결. 엔딩이 열리면 AudioManager BGM 은 끄고 이 곡을 반복 재생 (볼륨은 배경음 설정)
- 대장장이(BlacksmithItemUI), 각인술사(InscriptionItemUI) 목록 카드에 등급 색 표시: 아이콘 뒤 등급 색 배경(RarityAuroraFX 일렁임) + 일반이 아닌 등급은 이름도 등급 색(양피지에서 읽히게 30% 어둡게). 색은 UIItemTooltip.GetRarityColor 공용
- 위 카드 보강: 등급 배경을 더 진하게(0.5, 색 25% 어둡게). 고른 카드는 아이콘 회색(0.4) + 카드 바탕 어둡게(0.55), 판매창에 담긴 아이템 표시와 같은 방식
- 테스트 키 추가: Test/RarityTestGiver.cs, F11 누르면 희귀/영웅/전설 장검 3개와 방어구 3개(희귀 투구, 영웅 갑옷, 전설 바지) 지급. Development Build 와 에디터에서만 생김 (등급 색 확인용)
- 상점 판매창: 같은 장비(무기, 방어구) 두 번째가 안 담기던 문제 수정. ShopSystem.StageForSale 에서 장비는 합치지 않고 칸마다 한 줄로 담음 (유물, 포션은 기존처럼 합침)
- 대장장이/각인술사 카드 등급 색 방식 변경: 아이콘 뒤 네모 대신 카드 바탕(버튼 자체)을 등급 색으로 50% 물들임. 고른 카드는 물든 색에서 어둡게
- 툴팁 바탕 전체가 등급 색으로 보이게: UIItemTooltip 바탕 물들임 최소 0.85, 위 덮개를 어두운 등급 색(밝기 0.55, 섞기 최소 0.9)으로. 씬마다 저장된 값보다 이 최소값이 우선
- 각인술사 원소 이름 글자 가독성: RuneInscriptionSystem.GetElementTextColor(원소, 어두운바탕?) 추가. 오른쪽 자원 줄은 진하고 어두운 색, 가운데 "○의 각인"은 밝은 색. 아이콘용 GetElementColor 는 그대로
- 툴팁 등급 색 더 진하게(바탕 물들임 1, 덮개 밝기 0.7, 덮개 최소 진하기 0.65) + 툴팁 덮개와 대장장이/각인술사 카드에 인벤토리와 같은 오로라 효과(RarityAuroraFX) 추가
- 카드/자원 줄 정리: RarityAuroraFX 에 ApplyShaped(그림 모양에 맞춘 오로라 겹, Mask 로 자름)와 GetContrastTextColor(바탕 밝기 0.5 기준 흰/검 글자) 추가. 대장장이/각인술사 카드 글자는 맨 위로 올리고 흰/검. 각인술사 자원 줄도 원소 색으로 물들이고 오로라 + 흰/검 글자 (바람만 검은 글자)
- 위 수정: 자원 줄 글자가 밖으로 밀리던 문제(줄의 가로 정렬에 오로라와 SetAsLastSibling 이 끼어듦) 수정. 오로라에 LayoutElement.ignoreLayout, 글자 순서는 건드리지 않음. 카드/자원 줄 글자는 흰색 + 얇은 어두운 테두리로 통일, 바탕은 어두운 등급 색(GetDarkTint). 대장장이/각인술사 가운데 아이콘 뒤에 등급 색 오로라 칸(SetIconBackdrop) 추가
