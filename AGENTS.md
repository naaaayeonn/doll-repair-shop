# AGENTS.md — 인형수선소 (봉제 인형 게임)

Codex는 이 프로젝트에서 작업할 때마다 이 파일의 규칙을 따른다.

## 1. 기준 문서와 우선순위

| 문서 | 무엇의 기준인가 |
| --- | --- |
| `docs/spec/game_spec.md` | 규칙, 수치, ID, 조건식, 플래그, 엔딩 판정, 저장/재시작. **게임 로직은 이 문서를 따른다.** |
| `docs/spec/story.md` | 날짜별 장면 순서, 대사, 연출, 복선, 엔딩 장면. **대사와 연출은 이 문서를 따른다.** |
| `docs/spec/implementation_plan.md` | 단계별 작업 계획. Codex가 만들고 팀이 확인한 뒤 갱신한다. |
| `docs/spec/open_questions.md` | 문서 충돌, 빈 값, 결정이 필요한 질문 목록. |
| `docs/spec/decisions.md` | open_questions에 대한 팀 결정. `game_spec.md`에 반영되기 전까지는 **이 문서가 `game_spec.md`보다 우선**한다. |

- `story.md`는 팀이 확정한 스토리다. 문서 안의 "신규 제안 / 코드 반영본 아님" 문구는 무시한다.
- 두 문서가 충돌하면 임의로 고르지 않는다. 로직은 `game_spec.md`, 대사와 연출은 `story.md`를 임시 기준으로 삼고, 충돌 내용을 `docs/spec/open_questions.md`에 기록한 뒤 보고한다.
- `story.md` 2장 "작가용 진실"은 설정 참고용이다. 플레이어 화면에 그대로 출력하지 않는다.
- `game_spec.md` 7.4의 "마지막 장면 / 구별되는 결과"처럼 제작 메모로 표시된 문장은 자막으로 출력하지 않는다.
- 수칙의 진짜/가짜 여부는 제작자 전용이다. UI, 색, 글씨체로 드러내지 않는다.

## 2. 데이터 규칙

- 수치, 수칙 문구, 선택지 문구, 엔딩 이름은 코드에 하드코딩하지 않는다. 데이터 에셋(ScriptableObject 또는 이 프로젝트의 기존 데이터 방식)에 둔다.
- ID는 명세서 표기 그대로 쓴다. 예: `R_D1_01`, `EV_RULE_SURGE`, `FLAG_STORY_LOCK`, `END_A`, `ROUTE = DOLL`.
- 조건식은 하나의 평가기로 처리한다. 문법: `=`, `>=`, `<=`, `AND`, `OR`, 괄호. 대상: `RULE_ACTIVE`, `ACTION`, `FLAG_*`, `STAT_*`, `DAY`, `ROUTE`, `CHOICE_*`, `META_CLEAR_COUNT`, `RUN_INDEX`.
- 값이 `TBD`인 칸은 임시값을 넣고, 코드에 `// TBD: game_spec N장` 주석을 단다. 그리고 `docs/spec/tbd_list.md`에 기록한다. 임시값을 확정값처럼 보고하지 않는다.
- 명세서 4.1, 4.5, 7.5의 판정 규칙(같은 이벤트 1회만 적용, 미행동은 미판정, Day1 벌점 없음, 판정 우선순위, FLAG_STORY_LOCK)은 데이터가 아니라 공통 로직으로 구현한다.

## 3. 기존 코드 다루기

- 작업 대상: Dev-B-interaction 프로젝트. 주로 `Assets/_Project/`에서 작업하고, 같은 프로젝트의 `Assets/Editor`, `Assets/Tests`, `Assets/Scenes`, `ProjectSettings`도 필요하면 수정할 수 있다.
- 다른 Unity 프로젝트(DEV-A-system, feat-art2d-figma-log 등)의 Assets는 건드리지 않는다.
- 기존 흐름(접수 → 판별 → 수선 → 진열 → CCTV → 정산)과 기존 6일 구조는 최대한 재사용한다.
- 기존 파일, 씬, 프리팹을 삭제하거나 이름을 바꾸기 전에는 목록을 먼저 보여주고 확인을 받는다.
- 데이터를 다시 만들 때는 ID 기준으로 덮어써서 씬과 프리팹 참조가 깨지지 않게 한다.

## 4. 작업 방식

- `implementation_plan.md`의 단계를 **한 번에 하나만** 진행한다.
- 코드를 고치기 전에 만들거나 수정할 파일 목록을 먼저 보여준다.
- 단계가 끝나면 다음을 보고한다.
  1. 바뀐 것 요약
  2. Unity에서 확인하는 방법(어느 씬을 열고 무엇을 눌러 보면 되는지)
  3. 새로 생긴 TBD와 open question
- 새 브랜치에서 작업하고 단계마다 커밋한다.
- 문서가 업데이트되면 `git diff docs/spec/`로 바뀐 부분만 확인해서 반영한다.
- 조건식 평가기와 엔딩 판정에는 EditMode 테스트를 만든다.
