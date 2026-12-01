# Yggdrasil

북유럽 신화를 배경으로 한 쿼터뷰 액션 RPG 던전 크롤러.
위그드라실을 타락시키는 니드호그를 쓰러뜨리기 위해 마을과 지하 던전(1~3층)을 오가며 성장한다.
혼자 플레이할 수 있고, 방 코드로 최대 2인 멀티 플레이를 지원한다.

## 팀
| 파트 | 담당 |
| --- | --- |
| 기획 / 사운드 | 원효주 (팀장), 강준모 |
| 프로그래밍 - 게임 플레이 | 정건희 (프로그래밍 총괄) |
| 프로그래밍 - UI | 김보민 |
| 아트 - 모델링 | 최민서 (아트 총괄), 이기현, 한성미, 장윤주, 홍혜인 |
| 아트 - 2D | 최예린 |
| 아트 - VFX | 배정우 |

## 개발 환경
- Unity 6000.3.10f1 (Unity 6.3) / C#
- URP 17.3
- New Input System
- AI Navigation (NavMeshSurface)
- Photon Fusion 2.1.4 (Host 모드)

## 씬
- 빌드 순서: Title, Town, Floor_1, Floor_2, Floor_3, Ending
- 테스트 씬 (Assets/Programming/TestScenes): BossTest, SampleScene

## 브랜치
| 브랜치 | 용도 |
| --- | --- |
| main | 통합 브랜치. 파트 브랜치에서 PR 로만 병합 |
| Planning | 기획 (수치 테이블) |
| Programming/GamePlay | 게임 플레이 프로그래밍 |
| Programming/UI | UI 프로그래밍 |
| Art/Modeling | 모델링, 리깅 |
| Art/VFX | 이펙트 |

- main 은 직접 push 할 수 없고 PR 로만 병합한다.
- 파트 브랜치는 삭제와 강제 push 가 막혀 있다.

## 폴더 구조
```text
Assets/
  Planning/          수치 테이블 JSON (Tables 엑셀에서 변환)
  Art/
    ModelingRigging/ 모델, 애니메이션, 머티리얼, 텍스처, 환경 에셋
    VFX/             이펙트, 디졸브, 보스 장판 표시
  Programming/
    Scripts/         게임 스크립트
    Editor/          에디터 도구
    Input/           PlayerInputActions
    Data/            ScriptableObject 에셋
    Prefabs/         게임 프리팹
    UI/              UI 이미지, UI 프리팹
    TestScenes/      테스트 씬
  Scenes/            빌드 씬
  Photon/            Photon Fusion SDK
Tables/              수치 테이블 엑셀 원본
Build/               빌드 출력 (결과물은 git 제외)
```

## 수치 테이블 작업 순서
1. 레포 루트 `Tables/` 의 엑셀 파일(Weapon, Armor, Enhance, SetBonus 등)을 수정한다.
2. Unity 메뉴 `Tools > 테이블 변환` 을 실행하면 `Assets/Planning/*.json` 이 갱신된다.
3. 게임은 실행 시 `GameTables` 에서 JSON 수치를 읽는다. ScriptableObject 에셋에는 ID, 아이콘, 프리팹 같은 에셋 연결만 둔다.

- 비율 수치는 모두 % 단위로 적는다.
- 아이템 이름 한글은 `Localization` 테이블에서 Id 기준으로 관리한다.

## 스크립트 담당

### 정건희 (게임 플레이)
**Core**
- GameManager 게임 상태, 씬 전환 관리
- SaveSystem 게임 저장/불러오기
- SaveGameButton ESC 설정창 저장 버튼
- InputReader 입력 중앙 관리
- GameEnums 전역 열거형
- InitBase 초기화 베이스 클래스
- ScreenFader 화면 페이드

**Player**
- PlayerController 우클릭 NavMesh 경로 이동, 달리기, 회전
- PlayerStats 체력 / 방어력 / 정신력
- PlayerCombat 무기별 공격, 원소 데미지
- HitboxSystem 리치/너비 기반 공격 판정
- PlayerEquipment 장비 장착/해제
- SetEffectController 세트 특수 효과 (확률, 지속, 범위형)
- PlayerDeath 사망 처리 (아이템 전부 잃음)
- PlayerDeathDissolve 사망 디졸브 연출
- PlayerHitDeathAnimator 피격, 사망 애니메이션
- StartingEquipment 기본 무기 지급

**Camera**
- CameraFollow 플레이어 추적 카메라
- DevTestCamera 테스트용 카메라

**Combat (적)**
- EnemyBase 적 베이스 (체력, 피격, 달란 지급)
- EnemyAI 순찰/추적/공격 상태머신
- EnemySpawner 층별 적 스폰
- SpawnPoint 스폰 지점
- EnemyStatusEffect 적 상태 이상 (세트 효과용)
- EnemyDeathDissolve 처치 디졸브 연출
- EnemyAttackAnimator, EnemyWalkAnimator, EnemyAttackModelSwap, EnemyFacePlayer 적 애니메이션, 방향
- ResourceDropEnemy 자원 드롭 몬스터

**Boss (3층 보스 구역)**
- BossNidhogg 보스전 단계와 수치 관리
- BossHead 머리별 공격 (왼쪽 투사체, 오른쪽 장판, 가운데 근접)
- BossProjectile 투사체
- BossGroundField 이동속도/공격속도 감소 장판
- BossPlayerZone 머리별 공격 구역

**Dungeon**
- FloorManager 층 이동 관리
- StemManager 줄기 열쇠 분배, 층 전환
- StemConnector 내려가는 줄기
- StemAscender 올라가는 줄기
- PartyKeyRing 파티 공유 열쇠 목록
- YggdrasilPortal 마을 중앙 위그드라실 포탈
- DungeonDifficultyScaler 층별 난이도
- BossZoneBGM 보스 구역 BGM 전환

**Data / Items**
- ItemData 아이템 베이스 ScriptableObject
- WeaponData, ArmorData, EquipmentData 무기, 방어구 데이터
- ConsumableData 소모품 (물약, 초기화 주문서)
- ResourceData 자원 (불 / 물 / 바람 / 땅 / 어둠)
- RelicData 유물
- FloorKeyData 줄기 열쇠
- EnhanceMaterialData 강화 재료
- SellableData 판매 전용 아이템
- GameTables, TableRows 수치 테이블 보관소와 행 정의
- ItemInstance 런타임 아이템 베이스
- WeaponInstance 무기 런타임 (강화 단계)
- ArmorInstance 방어구 런타임 (각인, 착용 상태)
- ConsumableResourceInstance 소모품/자원 런타임
- RelicInstance 유물 런타임
- ItemDataRegistry 아이템 데이터 레지스트리
- DroppedItem 바닥 아이템
- LootTable 드롭 테이블
- ResourceNode 자원 채집 노드
- ArmorSetManager 원소별 세트 집계, 발동

**Inventory**
- InventorySystem 격자 인벤토리 (디아블로식)
- ResourceInventory 자원 전용 인벤토리

**Multi**
- NetworkLauncher 멀티 세션 관리 (방 코드 생성, 참가)
- NetworkPlayerAvatar 상대 화면에 보이는 플레이어 분신, 동기화 RPC
- NetworkEnemy 몬스터 동기화
- NetworkInputData 네트워크 입력 데이터

**Editor 도구**
- TableConverterMenu, TableJsonBuilder, XlsxReader 엑셀 테이블을 JSON 으로 변환
- ItemDataRegistryAutoCollect 아이템 레지스트리 자동 수집
- TitleJoinPanelBuilder 타이틀 방 코드 입력 창 생성
- EndingSceneBuilder 엔딩 씬 생성
- AnimationAutoLinker, DaggerModelLinker, ScholarModelPlacer, EnemyFacingFixer 모델, 애니메이션 연결 보조
- FloorColliderAdder, FloorColliderCleaner 바닥 콜라이더 정리

**테스트 도구 (임시)**
- DebugGiveRelic, DebugInscriptionTest, DebugGiveSetArmor, DebugGiveDagger, DebugGiveEnhanceMaterials

### 김보민 (UI)
**NPC 시스템**
- ShopSystem, ShopItemUI, MerchantTalk 상인
- ScholarSystem 학자 (유물 감정)
- BlacksmithSystem, BlackSmithItemUI 대장장이
- EnhancementSystem 코인 강화
- CoinFlipUI 강화 코인 연출
- InscriptionMasterSystem, InscriptionItemUI 각인술사
- RuneInscriptionSystem 각인 조합
- ResourceRowUI 자원 행 표시
- HouseSystem 집 (창고, 회복)
- NPCDialogue NPC 대화
- NPCInteractable NPC 상호작용

**인벤토리 UI**
- InventoryUI 인벤토리 화면
- InventorySlot 개별 슬롯
- ItemInventoryPanel, ResourceInventoryPanel 아이템/자원 패널
- PlayerStatsPanelUI 스탯 패널
- EquipmentSlotUI 장비 슬롯
- UIItemTooltip 아이템 툴팁
- QuickSlotSystem 퀵슬롯
- StorageUI, StorageInteractable 창고

**HUD / 화면**
- HUDManager 체력 / 방어력 / 정신력 바, 세트 효과 표시
- BossHealthBarUI 보스 체력바
- HealthBarBillboard 적 체력바
- MinimapUI 미니맵
- TownMapUI 마을 맵
- TitleSceneUI 타이틀
- EndingUI 엔딩
- CutscenePlayer 오프닝 컷신 (스킵 가능)
- RoomCodeStatusText 방 코드 표시
- DalanIconLabel 달란 표시

**설정 / 공용 UI**
- PauseMenuManager ESC 설정창
- SettingUI, AudioSettingUI 설정, 사운드 설정
- KeyBindingManager, KeySettingUI 키 설정
- ConfirmDialogUI 확인창
- PersistentCanvas 씬 유지 Canvas
- EscapeButtonClick ESC 버튼
- PlayerInteractionLock UI 열림 시 이동 잠금
- InteractionHint, InteractableHighlight, InteractOutlineEffect, InteractTintPulse 상호작용 표시
- InscriptionColorHelper 각인 원소 색
- HouseDoorInteractable 집 문 상호작용
- AudioManager BGM / SFX
