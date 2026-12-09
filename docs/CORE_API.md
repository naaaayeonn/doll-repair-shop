# CORE_API.md — 인터페이스 계약 최신판

## W4 수선 단계 확장 (2026-09-25)

- `RepairAction`: Prepare=0, Seam=1, Button=2, Cut=3.
- `ShiftTemplate.actions`: `steps`와 같은 길이. 미지정 데이터는 기존 동작(마지막 Seam / 앞 단계 Prepare)을 유지한다.
- `ShiftSession.CurrentRepairAction`: 현재 단계의 읽기 전용 조작 종류.
- `CompleteRepairStep(orderId, step, accuracy)`는 현재 주문 ID/단계/영업 상태/작업실/정확도를 검증한다. 성공한 미니게임만 다음 단계로 진행하며, 마지막에 정확도 평균으로 수선료를 계산한다.
- `PrepareStep`은 Prepare 단계만 허용한다. 기존 `SubmitRepair`는 마지막 미니게임에만 사용한다.
- 실제 돈 지급은 기존과 같이 `Place`에서 한 번만 한다. 중복 콜백·잘못된 단계·미니게임 건너뛰기는 거절한다.
- BUTTON/CUT의 포인터·드래그 판정은 View가 담당한다. 순서·보상·단계 진행은 Core가 소유한다.

## W3 실행 씬의 계약 (2026-09-25)

현재 `Shop_Main`은 새 사용자 규칙을 구현한 인스턴스형 `ShiftSession`을 사용한다.
아래의 기존 정적 API는 이전 초안이며 W3 씬에 동시에 바인딩하지 않는다.

- 상태: `Phase, Current, Elapsed, Remaining, Sanity, Money, Faints, Room, WatchedRoom, Slots, Report` (읽기 전용)
- 입력: `Accept(), Reject(), PrepareStep(orderId, step), SubmitRepair(orderId, accuracy), Place(slot), Collect(slot), Move(room), Watch(room?), Respond(slot, tool), RespondAtDoor(), SetPaused(bool)`
- `RespondAtDoor()`는 현관에 도달한 배회 인형 중 사건 시간이 가장 많이 경과한 대상을 선택한다. 진열실에 남은 인형은 건너뛰며, 현장·일시정지·CCTV 검사는 기존 `Respond`와 동일하다.
- 진행: `Advance(deltaSeconds)` — View 한 곳에서만 호출. 이동·기절의 시간 손실도 같은 시뮬레이션을 통과한다.
- 이벤트: `OnChanged, OnNotice, OnClueEmitted, OnFaint, OnEnded`
- `SubmitRepair`는 돈을 지급하지 않는다. 유효한 수선을 빈 슬롯에 `Place`할 때 한 번만 지급한다.
- 수선 취소/거절과 손질 단계/결과 제출은 주문 ID와 현재 상태를 검증한다.
- `Watch`는 접근 타이머만 멈춘다. 영업 시간·정신력·화재·타 인형 피해 타이머는 계속된다.
- `ShiftConfig`와 `ShiftTemplate`은 `W3ShiftConfig.json`에서 읽는다.
- 이 계약은 구현 초안이다. DEV-A와의 대면 합의/승인이 완료됐다고 기록하지 않는다.

기존 API 기록:

> **변경 시 DEV-A·DEV-B 양쪽 문서를 같은 커밋에서 갱신한다.**
> 최종 권위: 이 파일 → `CLAUDE.md` 요약 순.

## 방향 규칙
```
Core (DEV-A) ──이벤트──▶ View (DEV-B)   상태 변화 알림
Core (DEV-A) ◀──메서드── View (DEV-B)   플레이어 의도 전달
```

## 이벤트 (Core → View)

```csharp
// 시간
DayTimer.CurrentTick : int
DayTimer.MaxTick     : int
DayTimer.IsPaused    : bool
DayTimer.OnTick      : Action<int>          // 현재 틱
DayTimer.OnDayEnd    : Action<DayEndReason> // COMPLETE/TIMEOUT/DEATH/FAINT_LIMIT

// 정신력
SanitySystem.Current    : float
SanitySystem.Max        : float
SanitySystem.FaintCount : int
SanitySystem.OnChanged     : Action<float,float>  // (current, max)
SanitySystem.OnDrained     : Action<SanityCause>  // 급감 연출 트리거
SanitySystem.OnFaint       : Action<int>          // 누적 기절 횟수
SanitySystem.OnDayRestart  : Action              // 기절 3회

// 의뢰
OrderSystem.Current    : Order?
OrderSystem.Remaining  : int
OrderSystem.TotalToday : int
OrderSystem.OnOrderIssued   : Action<Order>
OrderSystem.OnOrderJudged   : Action<OrderResult>
OrderSystem.OnAllOrdersDone : Action

// 인형
DollRuleSystem.StageOf(DollId)       : DollStage
DollRuleSystem.IsNeutralized(DollId) : bool
DollRuleSystem.OnStageChanged  : Action<DollId,DollStage>
DollRuleSystem.OnClueEmitted   : Action<ClueInfo>    // 공정성 단서 — 3중 표현 필수
DollRuleSystem.OnCounterResult : Action<DollId,bool>
DollRuleSystem.OnAttack        : Action<DollId>       // 사망 컷신 신호

// 이상현상
AnomalySystem.OnRaised   : Action<AnomalyInfo>
AnomalySystem.OnResolved : Action<AnomalyId,bool>
AnomalySystem.OnTicking  : Action<AnomalyId,int>  // 남은 틱

// 경제·상점
EconomySystem.Gold : int
EconomySystem.OnGoldChanged : Action<int,int>        // (new, delta)
EconomySystem.OnSettlement  : Action<DaySettlement>
ShopSystem.OnPurchased : Action<ItemId>
ShopSystem.OnPlaced    : Action<ItemId,Vector2Int>

// 진행·노트
DayFlow.CurrentDay : int
DayFlow.OnDayStarted     : Action<int>
DayFlow.OnScriptedEvent  : Action<string>
NoteSystem.Completion : float
NoteSystem.Unlocked   : IReadOnlyList<ClueId>
NoteSystem.OnClueAdded    : Action<ClueId>
NoteSystem.OnNoteCompleted : Action
LoopSystem.DeathCount : int
LoopSystem.OnRunEnded     : Action<DollId?>
LoopSystem.OnRunRestarted : Action
EndingSystem.IsEscapeUnlocked : bool
EndingSystem.OnEscapeUnlocked : Action
EndingSystem.OnEscaped        : Action
```

## 메서드 (View → Core)

```csharp
OrderSystem.SubmitRepair(OrderId, RepairInput)    -> OrderResult
DollRuleSystem.TryCounter(DollId, CounterType)   -> CounterResult
AnomalySystem.TryResolve(AnomalyId)              -> bool

TimeService.SpendMove(RoomId)        -> bool
TimeService.BeginCctv(RoomId)        -> void
TimeService.EndCctv()                -> void
TimeService.BeginInspect(DollId)     -> void
TimeService.EndInspect()             -> ClueId?
TimeService.SpendRepairTicks(float)  -> void
TimeService.SetPaused(bool)          -> void

ToolState.TryTake(ToolId)    -> bool
ToolState.TryStoreKnife()    -> bool

ShopSystem.TryBuy(ItemId)               -> BuyResult
ShopSystem.TryPlace(ItemId, Vector2Int) -> bool
ShopSystem.TryUse(ItemId)               -> bool

DayFlow.RequestNextDay()  -> void
EndingSystem.TryEscape()  -> bool
SaveSystem.Save()         -> void
SaveSystem.Load()         -> bool
SaveSystem.NewGame()      -> void
```

## 공용 타입
```csharp
enum DollId       { RABBIT, OCTOPUS, BEAR }
enum DollStage    { Attack=0, AtDoor=1, Approaching=2, Idle=3 }
enum CounterType  { IMMEDIATE, TOOL, PREVENT }
enum RoomId       { WORKSHOP, SHOWROOM, FRONT, MYROOM }
enum MinigameType { SEAM, BUTTON, CUT }
enum ClueChannel  { SIGHT, SOUND, TRACE }
enum DayEndReason { COMPLETE, TIMEOUT, DEATH, FAINT_LIMIT }
enum ToolId       { SCISSORS, THREAD, KNIFE }
enum BuyResult    { OK, NO_GOLD, OWNED, NO_SPACE }
enum SanityCause  { TICK, ANOMALY_MISS, DOOR_STAGE, COUNTER_FAIL, ITEM }

struct Order          { OrderId, DollVariantId, MinigameType, RepairRequirement[], TargetSeconds }
struct RepairInput    { Accuracy, Seconds, Aborted }
struct OrderResult    { Success, Reward, Complaint }
struct CounterResult  { Success, FailReason }
struct ClueInfo       { DollId, ClueChannel, HintKey }
struct AnomalyInfo    { AnomalyId, RoomId, LimitTick }
struct DaySettlement  { Day, Earned, Penalty, Bonus, Total }
```

## 2026-09-27 관찰형 화면 연결

- `ShiftSession.Observe(ObservationTarget)` (`Request`, `DollTurn`, `Monitor`): 조작이 가능한 동안 현재 의뢰의 관찰 사실만 기록한다. 재관찰은 멱등이며 의뢰 변경 시 초기화된다.
- `ShiftOrder.RequestRead`, `TurnedAround`, `MonitorChecked`: 읽기 전용 관찰 기록.
- `ShiftOrder.ExtraCheckbox`, `ExtraSeam`, `ChangedPose`, `CameraMismatch`, `ExtraButton`: 기존 Oddity에 따른 표시 상태. View가 확률/판정을 중복 구현하지 않는다.
- `ShiftTemplate.story`: 수선 노트 왼쪽 페이지의 인형 소개.
- `Watch` / `CctvView.SwitchTab`: 네 방을 지원한다. Wander 진행 정지는 해당 진열실/현관을 보고 있을 때만 기존대로 적용된다.

## W5 화면 및 저장 API (2026-09-28)

기존 `Save()`, `Load()`, `NewGame()` 시그니처는 유지된다. 추가 API:

```csharp
SaveSystem.HasSave                        // 유효한 원본 또는 백업 존재
SaveSystem.TrySave(ShiftSession session)   // 성공 여부, LastError
SaveSystem.TryRestoreShift(config, out session)
SaveSystem.LoadSettings()
SaveSystem.Settings                       // 방어적 복사
SaveSystem.UpdateSettings(bgm, sfx, haptic)
ShiftSession.Capture()                    // JSON 직렬화 가능한 ShiftCheckpoint
ShiftSession.Restore(config, checkpoint)  // 상태 검증 및 RNG 진행 위치 복원
NoteSystem.Entries                        // CSV에서 생성한 단서 테이블
NoteSystem.IsUnlocked(clueId)
NoteSystem.Discover(dollId, channel)
SceneFlow.NotifyScreenLoaded(screen)      // View의 씬/화면 반영 완료, 재요청 없음
```

`NoteSystem.TryAddClue`는 등록된 ID만 허용하고 `GameState.Persistent.UnlockedClues`와 동기화한다. `LoopSystem.DeathCount`는 로드된 영구 데이터에서 읽고 동일 사망의 중복 처리를 막는다. `EndingSystem.Reset()`은 새 게임/루프에서 이전 탈출 해금 상태를 지운다.

`GameFlowController`가 SceneFlow/LoopSystem/EndingSystem의 화면 이벤트를 구독한다. W4 세션의 영업 상태를 저장하고 복원하는 연결부다. W4는 기존 단일 Day 1 루프를 계속 사용한다. 자세한 화면/컷신/로딩 연결은 `docs/DEV-B_W5_INTERACTIONS.md` 참조.
