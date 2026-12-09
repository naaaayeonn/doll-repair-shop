# W5 화면 · 노트 · 저장 연동

## 실행

Unity 메뉴 **Doll Shop > W5 > Open Title** → Play. `Boot`, `Title`, `Tutorial`, `Shop_Main`의 기존 씬 진입점을 사용한다. 에셋과 씬을 다시 만드는 과정은 필요 없다.

요청의 `SaeSystem`은 프로젝트에 존재하는 `DollShop.Core.SaveSystem` 연동으로 해석했다.

## 구현된 흐름

- 타이틀: 이어서 일하기, 새로운 밤 시작, 설정, 근무 수칙. 유효한 저장/백업이 없으면 이어하기를 비활성화한다. 새 게임은 기존 영업·단서 초기화 확인창을 거친다.
- 수선 노트: 기존 편지/수칙에 **단서** 탭 추가. 토끼/문어/곰 페이지, 시각/소리/흔적 기록, 수집 개수·완성도, 미발견 내용 가림. 노트 열람 중 시간은 계속 흐른다.
- 설정: BGM/효과음 슬라이더, 진동 토글, 즉시 청음, 저장 후 닫기. 타이틀과 일시정지에서 같은 설정을 사용한다. 새 게임에도 설정이 유지된다.
- 일시정지: `Ⅱ` / `Esc`. 세션 시간, 위협, 수선 입력, Core DayTimer를 멈춘다. 설정을 닫으면 일시정지 상태로 돌아온다. 저장 후 타이틀 복귀 지원. 포커스 상실/앱 백그라운드 진입 시 자동 일시정지·저장, 복귀 후 수동 재개.
- 사망: `DollRuleSystem.OnAttack` / `LoopSystem.OnRunEnded` → 컷신 재생기 → 첫날 복귀 또는 타이틀. 에셋이 없는 경우 다음 프레임에 사망 결과로 넘어간다. 단서·사망 횟수는 루프 사이에 유지되고 중복 사망은 한 번만 집계한다.
- 엔딩: `EndingSystem.OnEscaped` / `SceneFlow.GoToEnding()` → 엔딩 화면·기록 요약·타이틀. 종료 화면도 저장해 이어하기에서 복원한다.
- 로딩: 비동기 씬 전환의 진행률, 전체 입력 차단, 중복 전환 방지. 최종 아트 없는 단순한 틀이다.

현재 플레이 루프는 기존 W3/W4의 Day 1이다. Day 2–6 시나리오·난이도·탈출 조건 완성은 이번 화면 작업에 포함하지 않았다. 따라서 Day 1 정산을 탈출 엔딩으로 취급하지 않는다. 기존 세 번째 기절은 정산/그날 재시작이며 사망 횟수를 올리지 않는다.

## 저장

`Application.persistentDataPath` 아래 `save.json`, `save.bak`, `settings.json`, `settings.bak`을 사용한다.

- schema 2: 의뢰 ID/변칙·관찰 기록, 완료한 수선 단계와 품질 합계, 아직 지급하지 않은 보상, 진열 인형/피해/사건 시간, 방, 시간·정신력·수입·공제, 정산, 사망/엔딩 화면, 단서와 열람한 컷신을 저장한다.
- 자동 저장: 영업 진입/정산, 단서 획득 행동 직후, 30초 간격, 일시정지, 포커스 상실, 종료. 저장 실패는 성공으로 표시하지 않고 타이틀 복귀를 막아 재시도할 수 있게 한다.
- 진행 중인 미니게임의 손가락 위치·부분 선긋기는 저장하지 않는다. 이어하기는 현재 미완료 단계 시작부터 재개한다. 완료한 단계/평균 정확도/보상은 유지한다. CCTV/검사 화면과 일시정지는 재개 시 닫힌다.
- 임시 파일을 flush한 뒤 원자 교체하고, 이전 정상 파일을 백업한다. 손상된 원본으로 정상 백업을 덮어쓰지 않는다. 손상/미지원 버전은 로드하지 않는다.
- v1은 노트·사망 횟수·기존 진행 필드를 읽되 W4 영업 스냅샷이 없으므로 영업을 처음부터 시작하고 안내한다. 수선 설정이 바뀐 경우에도 단서는 유지하고 해당 영업만 재시작한다.
- 타이틀에서 설정을 바꿔도 기존 영업 저장 파일은 덮어쓰지 않는다.

## 단서 데이터

원본은 `Assets/_Project/Data/ClueTable.csv`. `Tools > 인형수선소 > CSV 임포트 > ClueTable`은 런타임용 `Assets/_Project/Resources/ClueTableSO.asset`을 갱신한다. 9개 단서 문장은 CSV에서 가져왔다.

`NoteSystem.Discover(DollId, ClueChannel)`이 획득/중복 방지/영구 목록을 관리한다. 현재 W4 세션에서는 인형 회전 관찰 → SIGHT, CCTV로 사건이 활성화된 해당 방 관찰 → SOUND, 올바른 직접 대응 → TRACE. 기존 Core의 공정성 단서 이벤트와 `TimeService.EndInspect()`도 같은 노트에 연결되어 있다. 문어 의뢰를 만드는 Day 2–6 콘텐츠는 아직 없으므로 현재 Day 1만으로 모든 단서를 얻을 수 있다고 가정하지 않는다.

## 나중에 사망 컷신 연결

**3D 컷신 씬은 만들지 않았다.** `Assets/_Project/Resources/DeathCutscenes.asset`의 항목을 채운다.

1. ID는 `RABBIT`, `OCTOPUS`, `BEAR`, 공통 폴백은 `DEFAULT`.
2. 영상이면 `video`에 VideoClip을 넣는다. 영상은 내부 RenderTexture에 출력되고 준비/재생 완료·오류·건너뛰기를 처리한다.
3. 3D/Timeline이면 `sceneName`을 넣고 해당 씬을 Build Settings에 추가한다. 그 씬에 `DeathCutsceneSource`를 붙이고 `director`에 PlayableDirector를 연결한다. 이 씬에는 게임용 `DevBDemoBootstrap`을 넣지 않는다.
4. Timeline은 unscaled time으로 재생한다. Timeline 종료 또는 Signal에서 `DeathCutsceneSource.Complete()` 호출로 완료한다. 필요한 카메라/바인딩은 나중에 넣을 실제 씬이 소유한다.
5. `allowSkip`, `timeoutSeconds`를 항목별로 지정한다. 재생 후 추가 씬과 영상 리소스를 해제한다. 누락/재생 실패는 재시작 버튼을 막지 않는다. 실제 재생 완료/스킵에만 열람 기록을 남긴다.

## 로딩 아트 교체

`LoadingScreen.VisualRoot`가 교체 영역이다. `Resources/W5LoadingVisual.prefab`을 추가하면 이 영역에 생성된다. `LoadingScreen.Progress` / `OnProgress`로 커스텀 진행률 표현을 연결할 수 있다. 씬 로딩과 중복 입력 차단은 `GameFlowController`가 계속 담당한다.

## 검증

`tools/Test-W5.ps1 -UnityPath 'Unity.exe 전체 경로'`는 기존 프로젝트를 `Logs/W5Validation-*`에 복사해 EditMode/PlayMode를 실행한다. 테스트 저장은 `Logs/W5SaveTests`, `Logs/W5PlaySaves`로 분리되며 실제 플레이어 저장을 사용하지 않는다.

결과: `Logs/w5-EditMode.xml`, `Logs/w5-PlayMode.xml`. 렌더 캡처: `Logs/W5Screens/`.

Play 중 `Doll Shop > W5 > Preview Death (Play Mode)` / `Preview Ending (Play Mode)`로 기존 Day 1에서 도달할 수 없는 화면 연결을 확인할 수 있다. 이 메뉴는 현재 플레이 세션에 실제 사망/엔딩 이벤트를 적용하고 저장한다.

화면 미리보기: `docs/previews/w5-title.png`, `docs/previews/w5-notebook.png`, `docs/previews/w5-settings.png`.

최종 검증 (2026-09-28, Unity 6000.3.24f1): **EditMode 47/47, PlayMode 11/11 통과**. W5 신규 저장 테스트 9개와 화면 테스트 5개, 기존 W3/W4 회귀 테스트를 포함한다. 타이틀·설정·일시정지·단서 노트·사망·엔딩·로딩 캔버스 7종을 실제 렌더링해 확인했다.

기존 가위 PlayMode 테스트는 전체 실행 중 0.23초 렌더 지연에 의해 가상 포인터가 곡선을 건너뛰는 문제가 확인됐다. 테스트의 프레임별 이동을 20 캔버스 단위로 제한하고 실제 시간 기반 속도 판정은 유지했다. 게임의 가위 판정은 변경하지 않았다.

실제 사망 영상/Timeline과 모바일 실기기는 아직 제공되지 않아 에셋 삽입 후 별도 재생·터치 검증이 필요하다. 현재 테스트는 에셋 미지정 시 정상 복귀와 화면/저장 연결을 검증한다.

2026-09-29 W1–W5 후속 점검: 보조 화면과 수선 입력의 충돌, 검사 일시정지, 뒤로가기, 현관 대응 대상, 반환 안내와 체크리스트를 보완했다. 상세 변경·검증·남은 범위는 [W5_INTERACTION_AUDIT.md](W5_INTERACTION_AUDIT.md)를 따른다.
