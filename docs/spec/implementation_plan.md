# 10일 구조 구현 계획

작성일: 2026-11-23 / 갱신일: 2026-12-09  
상태: 1~3단계 및 사전 정리 완료. 로컬 브랜치에서 검증하며 4~7단계는 진행하지 않는다.

## 1. 현재 범위와 기준

- 사용자 최종 지시(2026-12-09)에 따라 GitHub 연동/원격 기준 이식은 중단하고 기존 로컬 코드를 기준으로 개발한다. fetch/push하지 않는다. 원격 비교·백업 기록은 워크스페이스의 _codex_backups에 보존한다.
- 정본은 이 Unity 프로젝트의 docs/spec/game_spec.md·story.md·decisions.md다. decisions가 게임 로직 결정에서 우선하며, 장면·대사는 story를 따른다. 다운로드 첨부본이나 구 P/Spec/game_spec.md는 편집 입력으로 쓰지 않는다.
- 승인된 B안으로 문서 7개를 docs/spec/으로, 작업 규칙을 프로젝트 AGENTS.md로 이동했다. 기존 docs/ 이름은 유지하며 상위 Docs/는 README에 ‘이동됨’만 남긴다. 변경 확인은 `git diff -- docs/spec/ AGENTS.md`다.
- 임포터는 프로젝트 기준 docs/spec/game_spec.md와 decisions.md를 읽는다. story 자동 변환기는 만들지 않는다. 작가용 진실·제작 메모를 플레이어 자막으로 가져오지 않는다.
- 현재 단계는 수칙서 UI(3단계)다. 근무 시작/퇴근/밤 기록 확인 화면은 진행 경계 확인용이며, 날짜별 확정 대사·사건·루트 선택·실제 엔딩은 4~7단계에서 연결한다. 수칙서의 편집 가능한 임시 UI와 읽기/확인은 3단계에서 연결하며 최종 디자인은 납품 후 교체한다.
- 대상은 Dev-B-interaction뿐이다. 다른 Unity 프로젝트의 Assets 및 기존 씬/프리팹 이름은 변경하지 않는다. 단계 완료 시 로컬 커밋한다.

## 2. 현재 코드와 요구 구조의 차이

현재 코드를 단순히 “6일까지만 구현”이라고 설명하면 부정확하다. 날짜·씬·저장은 이미 10일까지 확장되었고, 이전 6일 탈출 규칙과 반복 영업 방식이 함께 남아 있다.

| 항목 | 현재 코드에서 확인한 상태 | 문서 요구 / 구현 차이 |
| --- | --- | --- |
| 날짜·씬 | Core/GameState.cs의 LastDay=10. View/Flow/CampaignScenes.cs가 Day01~Day10을 인식한다. Assets/Scenes에 Prologue와 10개 날짜 씬이 있으며 EditorBuildSettings에도 등록되어 있다. | 날짜 수 확대·씬 10개 신규 생성은 불필요. 기존 진입점에 날짜별 역할과 장면 진행을 연결한다. |
| 6일 탈출 잔재 | Core/Flow/EndingSystem.cs의 CheckEscape는 노트 100% + Day6 + 의뢰 5건을 검사한다. DayFlow.RequestNextDay는 현재 마지막 날 이후 이 함수를 호출한다. docs/DAY_SCRIPT.md도 Day6 최종 구조다. | Day7 루트 → Day9 선택 예약 → Day10 재생으로 교체. 이전 탈출 이벤트가 새 엔딩을 덮어쓰지 않도록 호출 경로까지 정리한다. |
| 실제 주 진행 | DevBDemoBootstrap → GameFlowController → NightShiftController → ShiftSession. 별도로 DayFlow/DayTimer/LoopSystem의 정적 흐름이 남아 있다. | ShiftSession을 업무 진행의 중심으로 재사용하고 공통 캠페인 상태·판정을 연결한다. 두 경로에서 시간·실패·정산을 중복 실행하지 않는다. |
| 날짜별 업무 | Resources/Days/Day01.json~Day10.json은 모두 300초·9건·이상 확률 0.25와 같은 7종 템플릿 목록이다. 실제 값은 GameSpecAdapter가 SO로 일부 덮어쓴다. 기존 DAY_01.asset의 원본은 첫날 인형 수선 템플릿이다. | Day1 실제 수선 없음·시간 정지, Day2 첫 업무, Day8~9 지정 사건 중심, Day9 마지막 의뢰 1건, Day10 업무 없음으로 분리한다. 기존 300초·9건을 확정 밸런스로 사용하지 않는다. |
| 데이터 임포트 | Assets/Editor/GameSpecMarkdown.cs는 최상위 장 번호별 단일 스키마를 가정한다. Resources/GameSpec에는 수칙 3개, 예시 이벤트 EV_001~004와 END_GOOD/BAD 등이 있다. | 첨부의 수칙 23개, 준수 ACTION·루트·플래그·이벤트 결과·엔딩·히든 표를 분리해 읽어야 한다. 인용·굵은 글씨·이스케이프가 있는 헤더도 처리해야 한다. |
| 조건 평가 | ConditionParser.cs는 비교·AND/OR·괄호와 우선순위를 이미 지원한다. SpecSessionRuntime.Context와 임포터 변수 검증은 STAT, ACTION, RULE_BROKEN, DAY 등 구 템플릿 변수 위주다. | 파서는 재사용. RULE_ACTIVE, FLAG_*, ROUTE, CHOICE_*, META_CLEAR_COUNT, RUN_INDEX, DAY_END_TIME을 상태와 바인딩한다. 우변 변수 DAY_END_TIME도 누락을 검사한다. |
| 수칙 판정 | RuleBelongs와 RulesText는 주로 당일 ruleIds만 사용한다. 자동 Tick은 위반만 추론하고, ResolveRule은 외부 bool을 받아 결과를 실행한다. 반복 호출을 사건 전체에 걸쳐 막지는 않는다. | 공개된 수칙은 Day9까지 누적 적용. 루트·공개·사건 진입·확정 ACTION으로 준수/위반/미판정을 구분한다. 진입 조건과 ACTION/상태 위반 조건을 분리하고 준수는 4.3 ACTION으로만 판정한다. 동일 사건의 이벤트 ID는 1회만 적용한다. |
| 이벤트 효과 | EventDef는 단일 스탯 변화 중심이며 Fire는 스탯 정의를 못 찾으면 반환한다. PresentSpecEvent는 문장에 포함된 “깜빡임/효과음” 정도로 연출한다. | NONE 이벤트도 플래그·사진·증거·배치 취소·장면 전환을 실행해야 한다. 수치 효과와 장면 효과를 분리하고 게임 분·현실 초를 구별한다. EV_001/004는 비활성, EV_002/003은 실제 규칙으로 채택한다(Q-05). |
| 시간·실패 | ShiftConfig.Validate는 양수 배율·업무시간·의뢰 수를 요구하고 Adapter는 시간 배율로 나눈다. ShiftSession은 시간 만료 시 기본적으로 End(false), 정신력 0에서 구 기절 복구/횟수 제한을 사용한다. | Day1/10 배율 0을 안전하게 지원. Day2~7 미완료 시간 초과, Day2~9 정신력 소진을 당일 업무 시작으로 복원한다. Day8~9는 영업시간·수익으로 종료시키지 않는다. Day1~9 시작 정신력은 매일 100이며 55 회복·3회 제한은 사용하지 않는다. Day2~7은 모든 의뢰 처리 즉시 종료 사건으로 간다. |
| 책·쪽지 UI | NightShiftStorybook, NightShiftReferenceLayout, BookNoteSequence와 UI 프리팹이 있다. 수칙·쪽지를 SO에서 읽는 연결도 있다. 본문은 당일 중심이며 책 열람이 업무 시계 정지와 연결되지 않았다. | 누적 공개·루트 필터·확인 버튼·페이지 조판·읽기 중 시간 정지를 추가한다. Day10은 책을 열지 않으며 기준 해상도는 1920×1080이다. 진짜/가짜 정보가 색·폰트·배지로 노출되지 않아야 한다. |
| 저장·재시작 | SaveSystem은 schemaVersion 3, JSON 원자 교체·백업·중간 업무 복원을 지원한다. ShiftCheckpoint는 현재 업무 스냅샷이다. NewGame은 영구 데이터도 초기화하고, RestartShift는 LoopSystem.RestartRun을 경유한다. | 이어하기 스냅샷과 당일 시작 체크포인트를 분리. 회차/영구 상태·루트·선택·단서·장면 위치·예약 엔딩을 저장한다. 재도전이 루트·갤러리를 지우지 않게 한다. 구 버전 저장은 변환하지 않고 설정만 유지하며, 구 노트/영상은 이관하지 않는다. |
| 엔딩·회차 | GameFlowController.ShowEnding은 공통 패널 또는 이름을 표시한다. A~I 선택·협상·완료 횟수·회차 자격은 없다. 엔딩 종류 검사는 “엔딩” 문자열 중심이다. | A~I 고유 연출, IDENTITY_OFFER 협상, 완료 1회 증가, 새 회차 자격, 갤러리 재생 비가산을 구현한다. “업무 실패/히든 엔딩”도 별도 처리한다. |
| 검증 | GameSpecTests에 파서·임포트·중간 복원 테스트, CampaignSaveTests와 CampaignPlayTests에 10일 이동·저장 테스트가 있다. 일부는 Day1 수선·재시도 Day1·동일 수칙 반복 피해를 전제한다. | 기존 테스트를 버리지 않고 전제를 갱신한다. 10일 씬 이동 테스트 통과만으로 10일 스토리 완료라고 판정하지 않는다. 이번 검토에서 테스트를 실행한 것은 아니다. |

기존 검토의 핵심 경로(LastDay=10, SaveSystem 버전 3, Day6 탈출 잔재)를 이번에도 확인했다. 아래 작업과 완료 기준은 새 결정을 반영한 향후 구현 요구이며 구현 완료를 뜻하지 않는다.

위 표의 Core/, View/는 Dev-B-interaction/Assets/_Project/Scripts/ 아래의 경로다.

## 3. 재사용 / 수정 / 신규

| 구분 | 대상 | 사용 방침 |
| --- | --- | --- |
| 재사용 | ConditionParser, SpecDefinition의 원문 위치 정보, SO 데이터베이스, ID별 에셋 갱신 | 새 파서를 별도로 만들지 않는다. ID와 GUID를 유지하고 미지원 필드·하위 표를 확장한다. |
| 재사용 | 접수·관찰·수선·진열·CCTV·정산, RepairWorkbenchPanel·SurfaceRepairInteraction·미니게임·DollModelLibrary | 실제 수선 조작과 모델 연결을 유지한다. 수선 성공 회복·도구 실수 피해·접수 충격·진열 피해·수선료 및 기존 경제 배수는 유지한다. 단, 같은 행동의 같은 스탯에 3장 이벤트가 겹치면 3장 이벤트만 적용한다. 일반 Cut 조작은 서사 파괴 선택과 분리한다. |
| 재사용 | Boot/Title/Prologue/Day01~Day10, SceneFlow·로딩·설정·일시정지·저장 백업 | 씬을 삭제·개명하지 않고 진입 동작을 바꾼다. 기존 씬은 새 역할이 확인된 뒤 연결만 조정한다. |
| 수정 | RuleDef·EventDef·DayData·EndingDef·SpecSessionRuntime·GameSpecAdapter | 루트/공개일/준수 행동, 수치 없는 효과, 업무 없는 날, 예약/재생/협상 시점을 표현한다. |
| 수정 | ShiftSession·ShiftCheckpoint·GameState·SaveSchema·SaveSystem·GameFlowController·LoopSystem·EndingSystem | 진행·실패·재시작·회차를 분리하고 판정 권한을 한 곳으로 모은다. |
| 수정 | NightShiftStorybook·NightShiftReferenceLayout·BookNoteSequence·NotebookPanel | 누적 수칙, 증거 재확인, 필수 대화 및 읽기 중 시계 정지, 회차 기록 비교를 연결한다. |
| 신규 | 캠페인 상태·날짜별 장면 데이터/실행기·증거 데이터·선택/추리 UI·엔딩 재생/갤러리 | 고정 대사와 수치를 코드에 넣지 않고 데이터에서 읽는다. 아래 신규 파일명은 제안이며 기존 파일명으로 오인하지 않는다. |

## 4. 단계별 실행 계획

단계는 요청한 순서를 유지한다. 각 단계의 테스트·완료 확인 후 다음 단계로 간다. 아래 목록은 향후 구현 후보이며 이번 작업의 변경 목록이 아니다.

경로 기준:

- P = Dev-B-interaction/Assets/_Project/
- S = P/Scripts/, R = P/Resources/
- E = Dev-B-interaction/Assets/Editor/, T = Dev-B-interaction/Assets/Tests/
- C = Dev-B-interaction/Assets/Scenes/
- E·T·C 및 같은 프로젝트의 ProjectSettings 수정은 새 AGENTS와 Q-02에서 허용되었다. 아래 연계 파일은 별도 범위 승인 없이 단계별로 필요한 경우 수정할 수 있다. 다른 Unity 프로젝트의 Assets는 포함하지 않는다.
- 생성 에셋의 .meta는 해당 구현 단계에서 함께 관리하고 기존 ID의 GUID를 보존한다. 삭제·개명은 이 계획에 포함하지 않는다.

### 1) 데이터와 조건식 평가기

**작업**

- 원문 정규화 후 표의 열과 절 번호로 스키마를 식별한다. 4.2/4.2.1 수칙, 4.3 행동·루트, 4.4 이벤트 결과, 4.5 플래그, 6장 Day, 7.1 엔딩, 7.2 선택, 7.3 해금·정답, 7.5 상태를 구분한다. 설명/제작 메모를 대사로 가져오지 않는다.
- 기존 파서를 단일 조건 평가기로 유지하고 상태 심벌 검증을 확장한다. 없는 플래그를 임의 true로 만들거나 잘못된 조건을 실행하지 않는다.
- 수칙에 진입 조건(RULE_ACTIVE·루트·사건 플래그)과 위반 조건(ACTION·상태 검사) 필드를 분리한다(Q-07). FLAG_*_EVENT, FLAG_VISITOR_PRESENT, FLAG_DAY*_..., FLAG_FINAL_CHOICE_OPEN은 진입 조건으로, 매뉴얼 확인·사진·방문자 신분 확인은 상태 검사로 분류한다. 준수는 4.3의 ACTION에서만 판정한다. 위반식 전체 부정·호버·책 읽기·미행동으로 효과를 발생시키지 않는다.
- R_D6_01은 출입증 전달 확정 순간의 FLAG_VISITOR_ID_CHECKED로 위반 여부를 정한다. 이미 확인한 뒤 전달하면 위반이 아니며 재조사로 기존 판정을 바꾸지 않는다.
- 사건 인스턴스는 의뢰 ID + 사건 종류 + 그날 발생 순번이다(Q-06). Day별로 이력 범위를 나누어 저장하고 인스턴스별 이벤트 ID를 1회만 적용한다. 사건은 해당 Day 스토리 데이터에 배치한 것만 발생하며 무작위 이상 현상이 시선 추적·통증 음성 등을 임의 생성하지 않는다. 재등장도 스토리 재배치가 있을 때만 허용한다. 스위치의 두 수칙은 SURGE 또는 REMOTE_OVERRIDE를 1회만 실행한다.
- EV_001은 쓰지 않고 EV_004는 비운다. EV_002는 수리 완료 시 STAT_TIME +30, EV_003은 Day3부터 STAT_TIME >= 1440에서 게임 10분마다 정신력 -5로 채택하되 그날 종료 시각이 1440보다 늦을 때만 허용한다(Q-05). 같은 행동의 기존 효과와 3장 이벤트가 같은 스탯을 바꾸면 3장 이벤트만, 서로 다른 스탯이면 둘 다 적용한다. 수칙 위반 피해는 EV_RULE_*로 처리한다.
- STAT_MONEY를 원 단위 공식 스탯으로 추가한다(초기 0, 최솟값 0, 최댓값 없음). DOLL_BUNNY(첫 등장 Day2, 왼쪽 단추 눈 손상, 귀 끝 덧댐)를 등록하고 bunny_repair.glb의 실제 대소문자를 구현 때 확인한다. story 자동 변환기는 추가하지 않는다.
- NONE을 스탯 ID로 찾지 않고 비수치 이벤트로 처리한다. 제시된 수칙·선택·엔딩 문구를 데이터로 보존한다.
- TBD는 확정값과 구분하고, 향후 구현 시 AGENTS의 주석 및 docs/spec/tbd_list.md 기록을 적용한다. 이번에는 해당 파일을 생성하지 않는다.

**수정할 기존 파일**

- S/Core/Spec/ConditionParser.cs, SpecSessionRuntime.cs, RuleDef.cs, EventDef.cs, DayData.cs, EndingDef.cs, DollDef.cs, GameSpecDatabase.cs, GameSpecAdapter.cs
- S/Core/Shift/ShiftSpecIntegration.cs
- P/Spec/game_spec.md — 구 템플릿을 직접 수정하지 않는다. 임포터 입력에서 제외하며 루트 docs/spec/game_spec.md 직접 읽기로 전환
- docs/spec/game_spec.md·docs/spec/story.md·docs/spec/decisions.md — 배치 완료된 읽기 전용 입력. 임포터는 이 원본을 수정하지 않음
- R/GameSpec/GameSpecDatabase.asset 및 StatDef/, RuleDef/, EventDef/, DollDef/, DayData/, EndingDef/의 ID별 에셋 — 재임포트 산출물
- E/GameSpecMarkdown.cs, GameSpecImporter.cs, GameSpecPostprocessor.cs — 필수 연계 후보
- T/EditMode/GameSpecTests.cs — 필수 연계 후보

**새로 만들 파일**

- S/Core/Story/CampaignState.cs — 회차의 루트·선택·플래그·예약 상태 형식
- S/Core/Spec/SpecCampaignEvaluator.cs — 조건 기반 엔딩/잠금/실패 판정 API
- 장면 재생용 StorySceneDef·StoryChoiceDef·EvidenceDef·StoryDatabase는 실제 장면을 구현하는 4단계로 이관한다. 1단계는 수칙·이벤트·상태/선택/해금 표를 구조화한다.
- S/Core/Spec/RuleResolution.cs — 공통 판정 결과와 사건별 중복 방지
- E/GameSpecDecisions.cs — 정본 decisions의 데이터 보정, 문구/수치는 원문에서 읽기
- T/EditMode/RuleResolutionTests.cs, SpecCampaignTests.cs — 공통 판정/엔딩 테스트
- T/EditMode/SpecImportTests.cs — Google Docs 형식, 실제 정본, 오류 시 참조 유지 검증

**완료 기준**

- 전체 수칙 정의 23개를 원문대로 읽되 플레이어에게 모든 루트의 수칙을 동시에 공개하지 않는다.
- 괄호·AND/OR 우선순위·상태 변수·잘못된 ID·사진 조합·미행동·루트 제한·저장 후 중복 방지를 EditMode에서 확인한다.
- Day1/10의 0 배율, NONE, 새 엔딩 종류/시점, 첨부 Markdown 형식을 오류 없이 구조화한다. 미정 셀은 미정으로 남는다. 비영업일의 기존 데모 어댑터 진입은 보존하며 실제 교육/엔딩 진행 연결은 2단계다.
- 적용 결정: Q-01~02, Q-05~10은 확정. 남은 임시값은 Q-16/TBD-01~04, 시간 점프는 R-04에 따라 자정 기준으로 넘은 모든 10분 경계를 적용한다.

### 2) 하루 진행·저장·재시작

**작업**

- Day1 교육 / Day2~7 영업+필수 사건 / Day8~9 조사·선택 / Day10 엔딩 모드를 분리한다. 배율 0·의뢰 없음은 업무 시뮬레이터를 돌리지 않으며 0 나누기를 피한다.
- 하루 도입→수칙 확인→업무→종료 사건→밤 기록→다음 날의 진행 위치를 저장한다. 업무 시작 체크포인트는 출근 장면과 수칙 확인 직후, 첫 업무 직전이다(Q-14). 재도전 때 도입은 재생하지 않는다. 중간 이어하기와 업무 시작 복구는 서로 다른 스냅샷이다.
- Day1~9 업무 시작 정신력은 매일 100으로 초기화하며 전날 값을 잇지 않는다(Q-04). Day2~7은 수선 또는 허용된 거절로 그날 의뢰를 모두 처리하면 남은 시간과 무관하게 FLAG_DAY_WORK_CLEARED=true로 설정하고 종료 사건으로 즉시 이동한다(Q-03). 종료 사건·필수 대화에는 STORY_LOCK을 건다. 의뢰 수는 6장 TBD를 임시값으로 검증하며 Day2 3건은 결정 문서의 예시이지 확정값이 아니다.
- 기존 수선료·정확도/속도 배수·파손 공제·무사고 보너스를 유지하고 정산 합계를 일급으로 표시·입금한다. STAT_MONEY 누적과 중간 저장/재시도로 정산이 중복되지 않도록 저장한다. 계약 완료 수당은 TBD이며 Day10에는 지급 예정 연출만 둔다. 품질에 따른 대사·단서 편의 차이는 이번 구현에서 제외한다(Q-11).
- 당일 재도전 시 시간·정신력·의뢰·당일 선택/플래그/사건 적용 이력을 시작 스냅샷(정신력 100)으로 되돌린다. 이전 날 루트와 계정 갤러리는 유지한다.
- 판정 순서를 Day10 엔딩/협상 → STORY_LOCK → 기절 → Day2~7 미완료 시간 초과로 고정한다. Day8~9 시간/돈 목표 및 구 기절 자동 회복이 새 규칙을 우회하지 않게 한다.
- 시간 정지와 입력 차단을 분리한다. 필수 선택을 누를 수 있으면서 업무 시계·자연 감소·주변 사건 시계는 멈춰야 한다. 모달을 닫을 때 다른 잠금 사유가 남아 있으면 재개하지 않는다.
- 새 회차 초기화와 메타 유지, RUN_INDEX/META_CLEAR_COUNT의 저장 형식을 이 단계에서 준비한다. 완료 횟수 증가를 실제 엔딩 완료에 연결하는 작업은 7단계에서 한다.
- 구 6일 탈출 경로·Day1 복귀 경로를 새 흐름에 연결한다. 스키마 버전을 올리고 구 저장은 읽거나 변환하지 않으며 설정만 유지한 새 게임을 Day1에서 시작한다(Q-13). 구 노트·영상은 새 갤러리로 옮기지 않는다. 음량 등 기존 설정 보존을 검증하고 해상도 설정 보존은 해당 저장 필드가 존재하는 범위에서 처리한다.

**실제 수정 파일 (2단계)**

- S/Core/GameState.cs; S/Core/Save/SaveSchema.cs, SaveSystem.cs
- S/Core/Shift/ShiftTypes.cs, ShiftSession.cs, ShiftCheckpoint.cs, ShiftSpecIntegration.cs
- S/Core/Spec/GameSpecAdapter.cs, SpecSessionRuntime.cs, SpecCampaignEvaluator.cs
- S/Core/Flow/DayFlow.cs, EndingSystem.cs — 구 Day6/별도 타이머 경로 차단. LoopSystem/DayTimer/TimeService는 실제 캠페인 호출 경로에서 분리되어 직접 수정하지 않았다.
- S/View/Flow/GameFlowController.cs, GameFlowScreens.cs
- S/View/Shift/NightShiftController.cs, NightShiftPresentation.cs
- R/Days/Day09.json (마지막 의뢰 1건), R/GameSpec/GameSpecDatabase.asset (정본 이동에 따른 해시)
- E/GameSpecImporter.cs — 정본을 docs/spec/에서 읽는 상대경로
- T/EditMode/CampaignSaveTests.cs, W5PersistenceTests.cs, FixedIntervalEventTests.cs; T/PlayMode/CampaignPlayTests.cs
- 기존 씬·프리팹·CampaignScenes·DevBDemoBootstrap은 삭제/개명/수정하지 않는다.

**새로 만든 파일**

- S/Core/Story/CampaignProgression.cs — 하루 단계, DayStartCheckpoint, 중첩 시간 잠금 및 ShiftSession 연결을 한 파일에 둔다.
- S/View/Shift/NightShiftCampaign.cs — 임시 진행 확인 UI와 후속 장면용 완료 진입점
- R/CampaignFlow.json — 진행 확인 문구 데이터
- T/EditMode/CampaignProgressionTests.cs — 진행·저장·실패·정산 회귀
- 위 Assets 파일의 .meta, 프로젝트 AGENTS.md, docs/spec/의 승인된 문서 7개

**완료 기준**

- Boot→새 게임→Day1 교육→Day2, Day7 이어하기, Day8~9 시간 초과 무강제 종료, Day10 업무 미생성을 Unity에서 확인한다.
- 기절과 시간 초과가 같은 프레임에 발생해도 기절 복구 1회만 처리한다. STORY_LOCK 중 정신력 0이 최종 선택을 덮어쓰지 않는다.
- 중간 저장·실패 복구·새 회차가 각각 올바른 상태를 유지한다. 매일 시작/재시도 정신력 100, 도입 재생 생략, 마지막 의뢰 처리 즉시 종료, 정산 1회 입금, 구 저장 제외·설정 보존을 확인한다. 새 스키마의 저장 실패 롤백·백업 복구는 유지하며 구 버전 백업으로 진행을 되살리지 않는다.
- 적용 결정: Q-03~04, Q-08, Q-11~14는 확정. 의뢰 수/밸런스 TBD는 구현 차단 질문이 아니며 임시 데이터로 구조를 검증한다.

### 3) 수칙서 UI

**작업**

- 기존 책/쪽지 연출을 재사용하고, 공개일·순서·루트에 따라 누적 목록을 구성한다. 이전 수칙은 Day9까지 재열람하며 Day10은 수칙 페이지도 책 열기도 제공하지 않는다(Q-15).
- 본문·쪽지의 문구, 부정어와 조건을 그대로 표시하고 길이에 따라 페이지/스크롤을 제공한다. 진위는 제작자 데이터에만 둔다.
- Day1 끝까지 읽기와 확인 버튼을 연결해 FLAG_MANUAL_CONFIRMED를 기록한다. 취소·다시 열기를 확인으로 취급하지 않는다.
- 책·쪽지·증거 비교 모달에 2단계 시간 잠금을 연결한다. 수칙 확인 뒤에도 대화 잠금이 남으면 업무를 재개하지 않는다.
- UI_BOOK_DAY는 Day9까지로 해석한다. 기준 해상도는 1920×1080이며 Figma 납품 전 최종 레이아웃·폰트·확인란은 플레이스홀더로 구성한다(Q-15).

**실제 수정 파일 (3단계)**

- S/Core/Spec/GameSpecDatabase.cs — 공개 이력·날짜·루트 교집합의 정렬된 수칙 목록
- S/View/Shift/NightShiftStorybook.cs, NightShiftReferenceLayout.cs, NightShiftCampaign.cs, NightShiftController.cs — 책/쪽지/증거 모달의 시간 잠금과 새 수칙서 연결
- S/View/Flow/BookNoteSequence.cs — 기존 쪽지 아트에 긴 문구 스크롤 연결
- R/CampaignFlow.json — 필수 확인의 책 열기 버튼 문구
- T/PlayMode/GameSpecPlayTests.cs, CampaignPlayTests.cs, DesignUiPlayTests.cs — 실제 수칙서 읽기·확인 절차로 회귀 전제 갱신
- 기존 BookNoteSequence.prefab의 아트와 GUID는 유지한다. 쪽지 스크롤은 컴포넌트에서 연결한다. NotebookPanel은 책 전체의 잠금으로 보호하므로 직접 수정하지 않는다. DesignUiPlayTests는 실제 업무가 있는 Day2에서 확인 후 기존 조작을 검증하도록 바꾼다.

**새로 만든 파일**

- S/View/Flow/RulebookPanel.cs — 페이지·스크롤·명시적 확인·취소, 페이지별 읽기 완료
- S/View/Shift/NightShiftRulebook.cs — 필수 확인 및 업무 중 재열람 연결, 중첩 모달 잠금
- E/RulebookPrefabBuilder.cs — 기존 파일이 없을 때 생성 / 메뉴에서 명시적으로 재생성
- R/UI/RulebookPanel.prefab — 1920×1080 Canvas 포함 편집용 프리팹. 런타임에는 내부 패널만 기존 Canvas에 배치
- R/RulebookText.json — 제목·본문/쪽지 표기·조작 안내 문구
- T/EditMode/RulebookContentTests.cs, T/PlayMode/RulebookPlayTests.cs 및 위 Assets의 .meta

**완료 기준**

- Day1 책 본문 3개, Day2 신규 본문 2개+쪽지 1개, Day3 신규 본문 2개+쪽지 1개를 표시한다.
- Day8은 DOLL 또는 CORP의 신규 2개만, Day9은 해당 루트 신규 1개만 보인다. 공개 이력을 유지하고 다른 루트의 문구를 노출하지 않는다.
- Unity의 1920×1080에서 긴 문구·확인 버튼·닫기·재열람과 타이머 정지를 확인한다.
- 적용 결정: Q-03·Q-15 확정. 디자인/에셋은 Q-16/TBD-05~06에 따라 임시 화면으로 검증한다.

### 4) Day1~3 장면

**작업**

- Day1: 생활비/공고→지원→가게 교육→주인공 직원 출입증 수령→도구·CCTV·B-11 안내→확인·FINISH_ORIENTATION. 출입증 수령은 대사 한 줄의 임시 문구로 두고 스토리 담당 확인을 남긴다(Q-09). 사진·라벨은 매뉴얼에서 문장으로 예고만 하고 실제 수칙 공개는 Day2로 유지한다(Q-10). 실제 의뢰·벌점·시간 진행 없음.
- Day2: DOLL_BUNNY 단추 토끼 왼쪽 눈 수선(필수 의뢰, 거절 버튼 숨김), 전후 사진·제조사 라벨, 자의 사전 단서와 실 길이 선택, 미세한 자세 차이·저림, 일급 입금·귀가. 분명한 움직임이나 또렷한 목소리는 금지한다.
- Day3: 시선 추적, 통증 위치 음성, CCTV 시간/진열 불일치, 손목 자국·귀가 후 소리. 각 사건 진입/종료 플래그와 준수/위반 선택을 연결한다. 정상 수선 뒤 모든 플레이어에게 엷은 손목 자국과 귀가 후 소리를 보여 주고, EV_RULE_SHARED_PAIN을 받은 경우에만 진한 자국과 정신력 피해를 추가한다(Q-10).
- 토끼 외 의뢰는 거절 가능하다. 사진 누락·라벨 손상·의뢰 거절에도 영수증/CCTV/근무표/정산 기록에서 핵심 정보를 복구한다. 대체 기록은 사건 직후 노트/기록 화면에서 열고 추가 시간은 4.4장 TBD를 따른다(Q-08). 무작위 현상으로 날짜별 스토리 사건을 생성하지 않는다.
- Prologue와 Day01이 서로 다른 “첫날”로 중복 재생되지 않도록 2단계 진입 흐름에 연결한다.

**수정할 기존 파일**

- S/Core/Story/CampaignProgression.cs, StoryDatabase.cs
- S/Core/Shift/ShiftSession.cs, ShiftTypes.cs
- S/View/Flow/PrologueView.cs, GameFlowController.cs, NotebookPanel.cs
- S/View/Shift/NightShiftController.cs, NightShiftWorkbench.cs, NightShiftRepair.cs, NightShiftCctv.cs, NightShiftDesignShelf.cs
- S/View/Inspect/RepairWorkbenchPanel.cs, SurfaceRepairInteraction.cs — 확정 도구 행동을 사건 ACTION에 연결
- R/Days/Day01.json, Day02.json, Day03.json 및 R/GameSpec의 해당 Day/수칙/이벤트/인형 에셋
- C/Prologue.unity, Day01.unity, Day02.unity, Day03.unity — 필요한 바인딩만 수정하는 연계 후보

**새로 만들 파일**

- S/Core/Story/StorySequenceRuntime.cs
- S/View/Flow/StorySequencePlayer.cs, StoryChoicePanel.cs
- S/View/Inspect/RepairEvidenceInteraction.cs — 사진·라벨·내부 증거 상호작용
- R/Story/Day01.asset, Day02.asset, Day03.asset 및 R/Story/StoryDatabase.asset
- T/PlayMode/OpeningStoryPlayTests.cs — 필수 연계 후보

**완료 기준**

- Boot부터 Day3 종료까지 장면 순서와 귀가·복선을 확인한다. Day1 수칙 위반이 벌점을 만들지 않는다.
- Day2 가짜 쪽지를 읽기만 하거나 자에 대면 피해 없음, 손목에 감는 확정 행동에만 저림이 발생한다.
- 토끼 의뢰에는 거절 버튼이 없고, 그 밖의 수선/거절 선택에서는 필수 장면·대체 기록이 보장된다. 같은 사건의 효과는 중복되지 않으며 Day3 기본 자국과 맨손 접촉 추가 피해가 구별된다.
- 적용 결정: Q-03~11의 해당 항목 확정. 출입증 대사는 R-01의 임시 사용 확정 문구를 사용하고 수치/아트는 TBD-01~06에 남긴다.

### 5) Day4~7과 루트 선택

**작업**

- Day4: 퇴사·귀가·통화 시도 실패→제조사/반송 중복 기록 조사→탈출 수첩·녹음 표시.
- Day5: 전화→인계 표시 출처 설명·보관/제거→내부 쪽지의 위로/부탁 변화→토끼의 다른 반응.
- Day6: 방문자의 실제 도움·출입·달력·명함→“출입 기록 정리용” 주인공 직원 출입증 요청→[명함과 근무 기록을 대조한다] 후 [출입증을 건넨다 / 건네지 않는다], 또는 바로 [출입증을 건넨다]→손목 대응·근무표(Q-09). 전달 확정 때 신분 확인 값을 판정한다. Day9에 빼앗을 방문자 본인의 출입증과 별개다. 명함을 놓쳐도 방문 기록 복구 경로를 연다.
- Day7: 업무 중 R_D7_02 통증 응답 사건→업무 종료·퇴근→문 앞 토끼 사건→근거 대조→제한시간 없는 신뢰 선택. 밟고 넘겨도 핵심 대화는 생략하지 않는다.
- ROUTE는 DOLL/CORP 단일 값으로 저장한다. UI에는 story의 “남겨진 목소리 / 바깥으로 가는 길”을 사용한다. 루트 선택 직후 저장한다.

**수정할 기존 파일**

- S/Core/Story/CampaignProgression.cs, StorySequenceRuntime.cs, CampaignState.cs
- S/Core/Note/NoteSystem.cs — 기존 단서 기능과 새 증거 기록 연결, 영구 기록과 이번 회차 확보 분리
- S/View/Flow/StorySequencePlayer.cs, StoryChoicePanel.cs, NotebookPanel.cs, GameFlowController.cs
- S/View/Shift/NightShiftController.cs, NightShiftCctv.cs, NightShiftPresentation.cs
- R/Days/Day04.json, Day05.json, Day06.json, Day07.json 및 R/GameSpec의 해당 Day/수칙/이벤트 에셋
- C/Day04.unity, Day05.unity, Day06.unity, Day07.unity — 연계 후보

**새로 만들 파일**

- S/Core/Story/EvidenceJournal.cs
- R/Story/Day04.asset, Day05.asset, Day06.asset, Day07.asset 및 R/Story/Evidence/ 아래 명함·근무표·영수증 데이터
- T/PlayMode/CommonStoryRoutePlayTests.cs — 필수 연계 후보

**완료 기준**

- 두 루트 각각 Day7 완료→종료→이어하기에서 같은 루트를 유지한다.
- 쪽지/표식/신분 대조 실패가 Day6 방문 또는 Day7 선택을 막지 않는다. 직원 출입증 수령·대조 후 전달/미전달·미확인 전달의 각 선택을 Q-07/Q-09로 검증한다. Day7 통증 사건은 문 앞 대화보다 앞서 진행한다.
- 대화 중 시간·주변 위험이 멈추고, 선택 전 양쪽 증거를 다시 확인할 수 있다.
- 적용 결정: Q-03~04, Q-07~11 확정. Day6 요청 대사는 R-01 임시 문구를 사용하며 스토리 담당 확인 후 교체, 피해/시간과 에셋은 TBD 항목으로 추적한다.

### 6) Day8~9 루트별 진행과 최종 선택

**작업**

- DOLL Day8: 이전 근무자 이름·급여 봉투·번호 대조, B-11 빈자리와 이름표 대응, 통증 예감, 방문자의 메시지.
- CORP Day8: 업무 시작 체크포인트 이후 안정화 장치 직접 해제 또는 거절→원격 해제. 필수 활성화는 모두 진행하되 SURGE 피해/원격 증거는 구분한다. 개발 문서와 손목-B-11 기록 조사를 이번 회차 단서로 저장한다. 재도전 시 사건 적용 이력도 복원되므로 장치 사건은 다시 발생한다(Q-14).
- Day8~9에서 기존 정상 수락/비정상 거절·돈·영업시간 때문에 진행이 막히지 않게 한다. 정신력 소진은 당일 시작 복구 규칙을 유지한다.
- Day9 마지막 의뢰와 최종 선택. DOLL의 파괴는 경고→첫 상처 공유→계속 찢기 재확인→STAY/FLEE를 거쳐 확정한다. 일반 가위 조작과 연결하지 않는다.
- CORP는 차량 조사/미조사와 동행 확정을 구분한다. 탑승 조사 생략 자체로 F를 예약하지 않는다.
- 해금 조건을 충족할 때만 정체 추리를 표시한다. 오답은 원래 선택창, 정답은 IDENTITY_OFFER 예약으로 진행한다. 선택 후 “10일차 / 계약 종료일” 전환을 명확히 보여 준다. 추리는 회사·부서·역할 3개를 증거와 연결하며 직급 대리는 명함에서 자동 채운다(Q-12). 오답 2~3개씩의 임시 문구는 open_questions R-02 초안으로 관리한다.
- Day9 행동 선택, 파괴 재확인, 파괴 후 선택의 각 창 직전에 별도 마지막 선택 체크포인트를 저장한다(Q-14).

**수정할 기존 파일**

- S/Core/Story/CampaignProgression.cs, CampaignState.cs, StorySequenceRuntime.cs, EvidenceJournal.cs
- S/Core/Spec/SpecSessionRuntime.cs, RuleResolution.cs
- S/Core/Flow/EndingSystem.cs
- S/Core/Shift/ShiftSession.cs, ShiftSpecIntegration.cs
- S/View/Flow/StorySequencePlayer.cs, StoryChoicePanel.cs, NotebookPanel.cs, GameFlowController.cs
- S/View/Shift/NightShiftController.cs, NightShiftWorkbench.cs, NightShiftCctv.cs, NightShiftDesignShelf.cs
- R/Days/Day08.json, Day09.json 및 R/GameSpec의 해당 Day/수칙/이벤트 에셋
- C/Day08.unity, Day09.unity — 연계 후보

**새로 만들 파일**

- S/Core/Story/IdentityDeduction.cs
- S/View/Flow/IdentityDeductionPanel.cs
- R/Story/Day08_DOLL.asset, Day08_CORP.asset, Day09_DOLL.asset, Day09_CORP.asset
- R/Story/IdentityDeduction.asset — 정답·증거 매핑·표시 조건·선택 문구
- T/EditMode/EndingDecisionTests.cs, IdentityDeductionTests.cs 및 T/PlayMode/FinalChoicePlayTests.cs — 필수 연계 후보

**완료 기준**

- A~H 후보 각각과 IDENTITY_OFFER를 정확히 예약하고 저장/복원한다. 루트/선택 조합 오류는 마지막 선택 체크포인트를 복구한다.
- 파괴 취소, 추리 오답, 차량 미조사 뒤 철회/제압, 스위치 두 수칙 중복 평가를 검증한다.
- Day7 선택이나 수칙 위반만으로 엔딩을 확정하지 않는다. 숨은 동화 점수·정신력 임계값으로 A~I를 교체하지 않는다.
- 적용 결정: Q-03~04, Q-07~12, Q-14 확정. 추리 임시 오답은 R-02, 사건 비용/아트는 TBD 항목을 따른다.

### 7) Day10 엔딩 A~I와 히든 해금

**작업**

- Day10은 업무·책 열기·수칙 페이지·수익 목표 없이 PENDING_END의 엔딩 하나를 재생한다. 협상 예약만 예외로 입사 ACCEPT→I / REJECT→F를 확정한다.
- A 거울/단추 눈, B 작은 손의 수선, C 혼합 재조립, D 뉴스/대응 상처, E 받지 않는 전화/장난감 벨, F 제품 촬영, G 머리 보수/충격 검사, H 저항/반응 양호, I 급여/다음 알바생 전화로 결말을 구별한다.
- B/E 변형 및 F/G/H 연구실 장면은 공유하되 마지막 소품·대사·손상·행동은 분리한다. I의 마지막 대사는 “거기서 나가고 싶으세요?”로 연결한다.
- 엔딩 마지막 장면 완료를 회차 완료 플래그와 함께 저장하고 META_CLEAR_COUNT를 1회만 증가시킨다. 갤러리·이어보기·Day7 분기 재감상은 회차 자격을 늘리지 않는다.
- 완료 후 새 회차를 시작할 때만 RUN_INDEX를 증가시킨다. 이번 회차 단서/몸 상태·돈·선택을 초기화하되 영구 엔딩/단서 갤러리는 유지한다.
- 엔딩 감상 후 타이틀/갤러리에 “Day7부터 다시 하기”를 제공한다. 해당 회차 Day7 시작 체크포인트의 돈·증거·사건 이력을 복원한다. 이 모드에서 처음 본 엔딩은 갤러리에만 추가하고 META_CLEAR_COUNT·RUN_INDEX는 올리지 않는다(Q-12). 일반 새 회차와 구분해 저장한다.
- Day10 히든 협상 창이 열리기 직전에 마지막 선택 체크포인트를 저장한다(Q-14). R-03에 따라 처음 보는 엔딩은 스킵 불가, 이미 본 엔딩만 스킵 가능하며 스킵으로 META_CLEAR_COUNT/RUN_INDEX를 변경하지 않는다. 도입·대사 스킵과 엔딩 스킵은 구분한다.
- 엔딩 컷씬은 END_A_cutscene.png~END_I_cutscene.png 납품을 연결한다. 납품 전에는 플레이스홀더를 사용하고 꼬리표·모니터 문구·엔딩 제목은 이미지에 굽지 않고 TextMeshPro로 올린다(Q-16). story의 연출 차이는 각 데이터에 남긴다.

**수정할 기존 파일**

- S/Core/Flow/EndingSystem.cs
- S/Core/Story/CampaignProgression.cs, CampaignState.cs, IdentityDeduction.cs
- S/Core/Save/SaveSchema.cs, SaveSystem.cs 및 S/Core/GameState.cs
- S/View/Flow/GameFlowController.cs, GameFlowScreens.cs, TitleScreenView.cs, StorySequencePlayer.cs
- S/View/Shift/NightShiftController.cs — Day10 공통 정산/엔딩 패널 진입을 새 재생기로 연결
- R/GameSpec/EndingDef/END_A.asset~END_I.asset 및 END_INSANE.asset, END_TIMEOUT.asset, GameSpecDatabase.asset
- C/Day10.unity, Title.unity — 연계 후보

**새로 만들 파일**

- S/Core/Story/EndingCompletion.cs
- S/View/Flow/EndingSequencePlayer.cs, EndingGalleryPanel.cs
- R/Story/Endings/END_A.asset~END_I.asset 및 R/Story/Day10_IdentityOffer.asset
- R/Story/Endings/END_A_cutscene.png~END_I_cutscene.png — 예정 납품명. 저장 폴더는 제안이며 납품 전 플레이스홀더로 대체
- T/EditMode/EndingCompletionTests.cs 및 T/PlayMode/EndingStoryPlayTests.cs — 필수 연계 후보

**완료 기준**

- 모든 A~I 분기와 히든 거절 F를 EditMode의 조건/우선순위 테스트 및 Unity 재생으로 확인한다.
- 1회차 단서 완비 시 히든 숨김, 엔딩 1회 완료 후 새 회차·회사 루트·이번 회차 3개 증거 확보 시 추리 표시, 오답 복귀·수락 I·거절 F를 검증한다.
- 마지막 장면 직전/직후 저장, 종료 후 이어보기, 갤러리 재생에도 완료 횟수가 중복 증가하지 않는다. Day7 다시 하기로 새 엔딩을 보아도 갤러리만 추가되고 두 메타 수치는 그대로다. Day7 돈·증거·이력이 해당 회차 스냅샷으로 복원된다.
- 제작 메모와 진짜/가짜 표시가 플레이 화면에 나오지 않는다. Day10 재생 중 정신력/시간 초과가 확정 엔딩을 덮어쓰지 않는다.
- 적용 결정: Q-12~16 확정. 스킵 정책은 R-03으로 확정되었고, 최종 컷/수위/사운드는 TBD-05~06으로 추적한다.

## 5. 구현과 인계

1. 단계 하나의 실제 수정/생성 파일 목록을 먼저 공유하고 해당 단계만 진행한다. 기존 파일/씬/프리팹 삭제·개명은 별도 확인을 받는다.
2. 확정 결정은 재승인 질문으로 돌리지 않는다. TBD는 데이터 기본값을 사용하고 tbd_list.md에 표시한다.
3. 단계 완료 시 변경 요약, 실제 테스트 결과, Unity 확인 경로, 잔여 TBD/질문을 보고한다. 이전 단계 결과를 이번 검증으로 인용하지 않는다.
4. 새 로컬 브랜치에서 단계별로 커밋한다. 아래 6~7장은 당시 결과 기록이며 현재 정본 위치는 docs/spec/이다.

## 6. 1단계 구현·검증 기록 (2026-12-08)

상태: 1단계 구현 및 지정 EditMode 회귀 검증 완료. 2~7단계는 착수하지 않았다.

- 정본: docs/spec/game_spec.md + docs/spec/decisions.md를 직접 읽으며 두 문서의 해시로 변경을 감지한다. story는 수동 데이터화 원칙에 따라 자동 임포트하지 않는다. 원본 문서 내용은 수정하지 않았다.
- Google 문서 내보내기의 인용 표시·굵은 제목·이스케이프를 정리하고, 실제 원본 행 번호를 진단에 보존한다.
- 수칙 23개·EV_RULE 이벤트 35개·A~I와 업무 실패 2개, 행동/플래그/선택/해금/상태 표를 구조화했다. decisions의 정신력·STAT_MONEY·DOLL_BUNNY·이벤트 보정도 적용했다.
- RuleResolution은 공개·루트·사건 진입·확정 ACTION, 사건별 이벤트 1회 적용을 처리한다. CampaignState는 조건 컨텍스트와 직렬화 가능한 상태 계약이다. SpecCampaignEvaluator는 엔딩/협상·스토리 잠금·기절·시간 초과 우선순위를 반환하며 씬 재생이나 계정 클리어 증가는 수행하지 않는다.
- 기존 SpecSessionRuntime에 상태/사건 판정을 연결했고 NONE 이벤트도 연출 콜백을 발생시킨다. Day1 수치 벌점은 공통 경로에서 차단한다.
- 비영업일의 기존 업무 어댑터는 기존 데모 설정을 유지해 0 나누기를 피한다. 따라서 이번 단계로 Day1 교육·Day10 엔딩 플레이가 완성된 것은 아니며 실제 전용 진입/저장/재시작/시계 잠금 연결은 2단계다.
- 검증: Unity 6000.3.24f1 EditMode의 GameSpecTests·SpecImportTests·RuleResolutionTests·SpecCampaignTests, 최종 48/48 통과. 결과는 Dev-B-interaction/Logs/stage1-tests-final.xml, 로그는 같은 폴더의 stage1-tests-final.log. 전체 PlayMode/전체 캠페인 검증은 실행하지 않았다.
- 재임포트의 ID/GUID 유지·오류 시 기존 에셋 유지, 사진 4조합·호버/미행동·루트/공개일·스위치 중복·JSON 복원 후 중복 방지·Day1 벌점·엔딩/히든/실패 우선순위를 검증했다.
- 1단계 당시 미결이던 R-01~05는 이번 사용자 결정으로 정책 확정. R-01~02 임시 문구 유지, R-03 최초 엔딩 스킵 금지/재감상만 허용, R-04 자정 기준 경계 전체 적용, R-05 두 플래그 진입 조건 유지로 정리한다. 최종 수치/아트는 여전히 TBD다.
- TBD: docs/spec/tbd_list.md에 원본 186개 미정 셀의 위치·처리를 기록했다. 정신력/시간 피해 TBD는 0 + deltaPending이며 확정 밸런스가 아니다.

### Unity에서 확인

1. Dev-B-interaction 프로젝트를 Unity 6000.3.24f1에서 열고 Assets/Scenes/Boot.unity를 연다. 이번 단계 확인에는 Play를 누를 필요가 없다.
2. Tools → Import Game Spec을 실행한다. Console에 오류가 없고 Resources/GameSpec의 RuleDef·EventDef·DayData·EndingDef 및 GameSpecDatabase Inspector에 정본 데이터가 반영되는지 본다. TBD 경고는 tbd_list와 대조한다.
3. Window → General → Test Runner → EditMode에서 위 네 테스트 클래스를 실행한다. UI/날짜별 장면 검증은 후속 단계에서 한다.

### Git 기록 범위

새 브랜치는 Dev-B-interaction 저장소의 codex/step1-spec-data-evaluator다. 원래 저장소는 커밋 없이 모든 소스가 미추적 상태여서 변경 대상의 기존 파일만 기준 커밋(c6d889c)으로 기록한 뒤 1단계 차이를 커밋한다. 다른 미추적 소스는 임의로 추가하지 않는다. 상위 Doll-Repair-Shop은 Git 저장소가 아니므로 상위 Docs 변경은 이 하위 저장소 커밋에 포함되지 않으며 파일로 별도 남는다.

1단계 구현 커밋: 447a849 (feat: import canonical campaign data and evaluate rules). 상위 Docs 파일은 위 Git 범위 제한에 따라 커밋 밖에 보존한다.

## 7. 2단계 전 정리 기록

- 사용자 결정 R-01~05를 decisions/open_questions에 반영했다. R-04 반복 계산은 공통 런타임에서 확정 정책대로 보완 완료. 최초 엔딩 스킵 금지/재감상 스킵 비가산은 7단계에 반영했다.
- 전체 EditMode 수정 전 102/102, 최종 115/115. CampaignSaveTests 3/3, W5PersistenceTests 11/11이며 저장 코드/기존 테스트 기대값 변경 없음. 경로 경고 6회→0회.
- Git 현황·권장 편입안·코드와 테스트 판단 근거는 pre_stage2_report.md에 기록했다. 실제 이동/저장소 구조 변경/원격 설정은 사용자 확인 전까지 보류한다.
- 2단계 일일 진행/저장/재시작 구현은 착수하지 않고 여기서 멈춘다.

2단계 전 정리 커밋: 898d600 / codex/pre-stage2-cleanup. 승인 전 이동 없음, 2단계 미착수.

## 8. 로컬 2단계 구현 기록 (2026-12-09)

- 작업 브랜치: codex/stage2-local-campaign. 이전 로컬 브랜치와 원격 비교 백업을 보존한다. 이번 작업은 fetch/push/원격 이식을 수행하지 않았다.
- 하루 위치를 Intro → Manual → Working → Outro → NightRecord → Complete로 저장한다. Day10은 Ending 전용이며 의뢰·수선 시계·책 진입을 만들지 않는다. Day1은 실제 수선 없이 확인 후 교육을 마치는 진행 경계만 연결했다. 확정 대사/사건은 4단계 이후다.
- 대화/필수 선택의 시간 잠금은 업무 입력과 분리했다. 중첩 잠금 하나만 닫아도 다른 잠금이 남으면 시계를 재개하지 않는다. 저장에는 하루 위치를 담고 일시적인 UI 잠금은 복원하지 않는다.
- Day2~7은 처리 건수(완료+허용된 거절)로 즉시 종료 사건에 진입한다. Day8~9는 시간/돈으로 종료하지 않고 후속 스토리의 명시적 완료 호출을 기다린다. Day7은 루트 미선택, Day9는 예약 엔딩 미설정 상태에서 날짜 전환을 막는다. 루트/최종 선택 화면 자체는 5~6단계다.
- 정산 결과를 누적 돈에 한 번만 입금하고 지급 여부를 저장한다. 실패/재시도에는 입금하지 않는다.
- schemaVersion 4: 현재 업무 저장과 당일 업무 시작 기록을 분리한다. Day7 시작 및 마지막 선택 직전 기록의 저장 형식/API도 준비했다. 마지막 선택 UI/Day7 재감상 연결은 후속 단계다.
- 업무 시작 기록은 도입과 확인 후 첫 업무 직전에 저장한다. 재시작은 같은 Day의 시간·정신력·의뢰·플래그·사건 이력을 복원하며 도입을 다시 보지 않는다. 이전 날 루트와 계정 감상 기록은 유지한다.
- schema 1~3 진행은 제외하고 설정만 읽는다. 새 회차는 돈·선택·이번 회차 단서를 초기화하고 메타/감상 기록을 보존한다. 완료 횟수의 실제 증가는 7단계에서 연결하며 이 단계에서는 업무 실패/재시도/새 게임으로 증가시키지 않는다.
- 구 DayFlow 타이머·Day6 탈출 판정은 정본 캠페인에서 실행되지 않는다. 기존 작업 시뮬레이터의 별도 테스트용 비캠페인 모드는 유지한다.

### 검증

- Unity 6000.3.24f1 EditMode 전체 **134/134 통과**: Logs/stage2-final-editmode.xml. 기존 115개에 구 스키마 배제 2사례 및 새 캠페인 회귀 17개를 더했다.
- CampaignSaveTests 3/3, W5PersistenceTests 13/13. schema1 노트 유지/구 schema2 진행 허용 전제는 Q-13에 따라 교체했다. 새 형식 JSON의 빈 선택 체크포인트 복원 문제는 코드에서 존재 플래그로 수정했다.
- CampaignPlayTests 최종 **3/3 통과**: Logs/stage2-final-playmode.xml. Day1→Day2→Day3, Day7 이어하기/당일 재시작/분기 차단, Day10 업무 미생성/일시정지·타이틀 복귀를 확인했다.
- Invalid AssetDatabase path 경고: 최종 EditMode 0회. 전체 PlayMode 제품군은 실행하지 않았으며 전체 10일 스토리/엔딩 완료 검증으로 해석하지 않는다.

### Unity 확인 순서

1. Assets/Scenes/Boot.unity를 열고 Play → 새 게임 → 프롤로그의 시작 버튼을 누른다.
2. Day01에서 ‘수칙 확인으로’ → ‘확인하고 시작’ → ‘교육 마치기’ → ‘밤 기록으로’ → ‘정산 확인’ → ‘다음 날로’. Day1에는 인형 의뢰와 업무 시계 진행이 없어야 한다.
3. Day02에서 수칙 확인 후 접수·관찰·수선·진열을 진행한다. 마지막 의뢰를 처리하면 종료 시각을 기다리지 않고 퇴근 단계가 나타나야 한다. 밤 기록 확인 후 정산과 다음 날 이동을 확인한다.
4. Day07.unity를 직접 재생해 확인 후 업무를 조금 진행하고 일시정지 메뉴로 타이틀 → 이어하기. 중간 위치가 유지되어야 한다. ‘다시 시작’은 같은 Day 업무 시작(정신력 100)이며 도입 확인 화면은 다시 나오지 않는다. 아직 루트 선택 UI가 없으므로 Day7에서 자동으로 Day8로 넘기지 않는다.
5. Day10.unity를 직접 재생하면 업무/수칙 확인 없이 엔딩 준비 화면만 나온다. Esc로 일시정지하고 타이틀로 돌아갈 수 있다. 실제 A~I 재생/협상/클리어는 7단계다.
6. 자동 검증은 Test Runner → EditMode 전체, PlayMode → CampaignPlayTests를 실행한다.

### 잔여 사항

- 새 차단 질문 없음. 의뢰 수/시각/피해량의 TBD는 tbd_list.md를 따른다. Day9는 마지막 의뢰 1건이고 나머지 미정 의뢰 수는 기존 JSON 9건의 임시값이다.
- 다음 단계는 3단계 수칙서 UI다. 이번 작업에서 시작하지 않는다.

## 9. 3단계 수칙서 UI 구현 기록 (2026-12-09)

- 로컬 브랜치: codex/stage3-rulebook. 4~7단계 스토리/선택/엔딩은 진행하지 않는다. GitHub fetch/push 없음.
- 수칙 목록은 공개 이력과 날짜/현재 루트의 교집합이다. 날짜·순서·ID로 정렬하며 Day1 본문 3개, Day2 신규 본문 2개+쪽지 1개, Day3 신규 본문 2개+쪽지 1개를 누적한다. Day8은 DOLL/CORP 각 신규 2개, Day9는 각 신규 1개이고 다른 루트의 공개 ID가 저장에 남아 있어도 숨긴다. Day10은 책을 열지 않는다.
- 한 수칙당 한 페이지로 원문을 표시하고 긴 문구는 스크롤한다. 부정어/조건을 줄이거나 리치 텍스트로 해석하지 않는다. 본문과 쪽지는 동일한 글꼴·색·크기이며 진위 필드는 플레이어 UI에서 사용하지 않는다.
- 필수 확인은 모든 페이지의 끝까지 읽은 뒤 명시적으로 버튼을 눌렀을 때만 업무 시작/FLAG_MANUAL_CONFIRMED/업무 시작 저장으로 연결된다. 닫기·재열람·페이지 이동은 확인하지 않는다. 닫으면 준비 화면에서 다시 열 수 있으며 업무 중에는 노트의 수칙 탭으로 재열람한다.
- 책 전체(편지/단서), 기존 쪽지 연출/의뢰판, 새 수칙서는 독립적인 시간 잠금을 보유한다. 업무 시계·자연 감소·진열 사건 시계는 함께 멈추며 다른 대화 잠금이나 일시정지는 닫기로 해제하지 않는다. 일시 모달은 이어하기에서 닫힌 상태로 복원하며 필수 Manual 진행 위치와 확인 결과는 기존 저장 계약을 따른다.
- 기존 책/쪽지 아트와 prefab GUID를 유지하고, 새 RulebookPanel.prefab에는 편집용 1920×1080 Canvas를 포함했다. 런타임에는 내부 패널만 기존 Canvas에 넣는다. 기존 파일/씬/프리팹 삭제·개명 없음.

### 검증

- 전체 EditMode 142/142 통과: Logs/stage3-editmode.xml. 기존 134개와 새 공개/루트/누락/Day10 검증 8개다.
- 3단계 PlayMode 최종 **9/9 통과**: Logs/stage3-reviewed-playmode.xml. 화면 정리 후 재확인한 결과다. 대상은 RulebookPlayTests 3개, CampaignPlayTests 3개, GameSpecPlayTests 1개, DesignUiPlayTests 2개다.
- 기존 테스트의 Day1 수선 전제는 Day2 실제 업무 + 책 확인 절차로 바꿨다. 첫 UI 검증의 2개 실패는 Editor Game 뷰 크기에 따른 측정 좌표 및 같은 프레임의 새 UI 클릭 문제였으며, 기준 Canvas 좌표/한 프레임 후 실제 raycast로 수정했다. 제품 입력을 우회하지 않는다.
- 1920×1080 직접 렌더 캡처: Logs/RulebookScreens/stage3-day1.png, stage3-note.png, stage3-long-rule.png. 본문/쪽지의 동일 표현, 긴 문구의 마스크·스크롤·확인 버튼 배치를 시각 검토했다. 테스트의 긴 임시 문구는 finally에서 정본 데이터로 되돌린다.
- 전체 PlayMode 제품군과 전체 10일 스토리 완료 검증은 이번 범위가 아니다.

### Unity에서 확인

1. 편집 화면: Assets/_Project/Resources/UI/RulebookPanel.prefab을 더블클릭한다. Play 전에도 Canvas 아래 종이·제목·본문 영역·버튼을 보고 배치/크기를 수정할 수 있다. 문구는 RulebookText.json, 실제 수칙 본문은 GameSpec 데이터에서 읽는다. 명시적으로 재생성할 때만 Doll Shop → UI → Build Rulebook Prefab 메뉴를 사용한다(프리팹의 수동 배치 수정을 생성기 기본 배치로 바꾸므로 일반 편집 후에는 실행할 필요가 없다).
2. 실행 확인: Assets/Scenes/Boot.unity → Play → 새 게임 → Day1 → 수칙 확인으로 → 수칙서 펼치기. 이전/다음으로 3페이지를 읽고 모두 읽고 확인을 누른다. 중간에 접어 두면 업무는 시작되지 않으며 다시 열 수 있다.
3. Day2/Day3에서는 이전 날짜 수칙이 누적되고 쪽지 페이지도 함께 나온다. 업무 중 수선 노트 → 수칙 또는 단서 탭을 열고 시각·정신력·진열 사건이 멈추는지 확인한다. 닫으면 다른 잠금이 없을 때만 재개된다.
4. Day10에는 수선 노트 버튼과 수칙서 진입이 없다. 루트 선택 장면과 Day8~9 진행 연결은 이후 5~6단계다.

### 잔여 사항

- 새 차단 질문 없음. 최종 책 배치·글꼴·확인란 디자인은 Q-15 및 tbd_list.md의 임시 UI 범위다. 새 밸런스 수치/대사/루트 선택을 임의로 추가하지 않았다.
- 다음 단계는 4단계 Day1~3 장면이며 이번에는 시작하지 않는다.
