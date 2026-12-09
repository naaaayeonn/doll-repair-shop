# 2단계 전 정리 보고

작성일: 2026-12-08

## 1. 변경 전 Git 실측

| 항목 | 확인 결과 |
| --- | --- |
| 상위 폴더 | C:/Users/sm-pc/Desktop/Doll-Repair-Shop — .git 없음 |
| Git 작업 트리 | C:/Users/sm-pc/Desktop/Doll-Repair-Shop/Dev-B-interaction |
| Git 메타데이터 | Dev-B-interaction/.git 디렉터리 |
| 원격 | git remote -v 결과 없음. GitHub origin 등 미설정. 로컬 커밋만 존재 |
| 시작 브랜치/커밋 | codex/step1-spec-data-evaluator / 447a849 |
| 정리 브랜치 | codex/pre-stage2-cleanup |
| 추적 파일 | 243개 |
| 추적 파일의 미커밋 변경 | 정리 시작 시 staged/unstaged 모두 0 |
| 미추적 파일 | 900개, 182,496,761바이트(174.04 MiB) |
| 집계 제외 | .gitignore가 제외한 Library/Temp/Logs 등 캐시·산출물 |
| 상위 Docs | 정리 시작 시 7개 파일, 182,810바이트. 전부 Git 밖 |
| AGENTS 실제 위치 | 상위 docs/spec/AGENTS.md. 상위/프로젝트 루트 AGENTS.md는 없음 |

미추적 파일은 Assets 812개(144,143,476바이트), docs 51개(38,262,006바이트), ProjectSettings 26개, Packages 2개, tools 3개와 루트 파일 등이다. 프로젝트의 대부분은 아직 Git에 들어 있지 않다. 이 파일들을 이번 정리 커밋에 일괄 추가하지 않는다.

## 2. 버전 관리 제안 — 승인 전 이동 금지

**권장 A: 기존 Dev-B-interaction 저장소에 정본과 작업 규칙을 편입한다.**

- 상위 docs/spec/AGENTS.md → Dev-B-interaction/AGENTS.md.
- 상위 docs/spec/game_spec.md, story.md, decisions.md, implementation_plan.md, open_questions.md, tbd_list.md 및 이 보고서 → Dev-B-interaction/docs/spec/의 같은 이름.
- 기존 Dev-B-interaction/docs에는 51개 개발 문서/자료가 있다. Windows에서는 docs와 Docs가 별개 폴더가 아니므로 기존 내용을 보존하면서 하나의 Docs로 정규화·병합해야 한다. 현재 최상위 파일명끼리의 겹침은 확인되지 않았다.
- 대소문자 변경은 임시 이름을 거치는 2단계 이동으로 Git에도 명시한다. 아직 미추적인 기존 docs 파일은 추적 대상을 먼저 선별하고, 덮어쓰기 없이 병합한다. 기존 파일 삭제/개명 목록도 승인 전에 다시 제시한다.
- 승인 후 임포터 입력은 Unity 프로젝트 기준 ../docs/spec/game_spec.md로 바꾼다(Application.dataPath 기준). decisions도 같은 폴더를 읽는다. 현재 외부 정본 경로는 이동 승인 전까지 유지한다.
- README 등 개발 문서 링크와 .gitignore의 docs/KEYSTORE.md 제외 경로도 정규화된 경로에 맞춰 검토한다. .gitignore/.gitattributes 자체도 현재 미추적이므로 함께 추적할 범위를 확인한다.
- 이후 Dev-B-interaction에서 git diff -- docs/spec/로 명세 변경을 볼 수 있고, AGENTS.md가 프로젝트 루트에 있어 작업 지침으로 발견된다.
- 새 원격은 만들거나 연결하지 않았다. 연결할 기존 GitHub 저장소 URL과 최초 업로드 범위는 별도로 결정해야 한다. 이 정리에서는 push하지 않는다.

장점: 기존 두 커밋과 브랜치를 유지하면서 정본/코드 버전을 함께 관리한다. 다른 Unity 프로젝트의 Assets를 편입하지 않는다.

**대안 B: lowercase docs를 유지한다.** 상위 정본은 Dev-B-interaction/docs/spec/에 편입하고 AGENTS만 프로젝트 루트로 옮긴다. 경로명 변경 범위가 작고 기존 링크를 유지하기 쉽지만 지침·임포터와 diff 명령은 docs/spec 경로로 갱신해야 한다.

**대안 C: 상위 Doll-Repair-Shop 전체를 새 Git 루트로 만든다.** 세 Unity 프로젝트와 기존 하위 Git의 중첩 처리, 큰 에셋 추적 범위를 다시 설계해야 하므로 이번 정리에는 권하지 않는다. 기존 .git 이동/삭제나 새 상위 저장소 생성은 수행하지 않았다.

현재 상태: 파일 이동, 폴더 대소문자 변경, .git 이동/재초기화, 원격 설정 모두 미실행. 이번 수정과 테스트는 현재 경로에서만 수행한다.

## 3. 임포트 경고와 R 결정

- 경고 원인: 임포터가 외부 파일 SourcePath(절대 경로)를 AssetDatabase.LoadMainAssetAtPath에 전달했다. 이는 Assets/Packages 상대 경로를 요구하는 API 계약 위반이다.
- 수정: 문서는 File.ReadAllText로 읽고, Unity 로그 context는 Assets/_Project/Resources/GameSpec/GameSpecDatabase.asset을 사용한다. 임포터 입력 경로는 승인 전이므로 변경하지 않았다.
- 수정 전 전체 테스트 로그에는 경고 6회, 최종 전체 테스트 로그에는 0회. 실제 임포트를 실행하면서 해당 경고가 없는지 검사하는 회귀 테스트를 추가했다.
- R-01/R-02: 임시 대사/오답 문구 그대로 사용, 스토리 담당 확인 후 교체.
- R-03: 최초 감상 엔딩은 스킵 불가, 이미 본 엔딩만 스킵 가능, 스킵으로 완료 횟수/회차 불변. 엔딩 UI 연결은 7단계 대상이다.
- R-04: 자정 1440 기준 10분 경계를 넘은 수만큼 모두 반영하도록 공통 런타임을 수정했다. 기준점·주기는 decisions에서 읽는다. 1445→1475는 3회(-15), 1435→1475는 자정 포함 4회(-20).
- 같은 시각 재평가·저장/복원 후 중복을 막기 위해 기존 SpecTrigger.minute를 마지막 처리 시각으로 보존한다. 동일 상수 피해는 경계 수를 곱해 합산하고 연출 통지는 평가 1회에 한 번 발생한다. 업무 시작 시각 자체가 정확한 유효 경계이면 그 경계를 한 번 처리한다.
- R-05: 두 사건 플래그를 진입 조건으로 다루는 현재 구현은 유지하고 미결 주석만 확정 결정에 맞춰 정리했다.
- 고정 경계 메타데이터를 EV_003 에셋에 반영하고 재임포트했다. 기존 ID/GUID 유지 방식을 그대로 사용했다.

## 4. EditMode 전체 회귀 검증

Unity 6000.3.24f1에서 -testPlatform EditMode로 필터 없이 전체 실행했다.

| 검증 | 수정 전 | 최종 | 판단 |
| --- | --- | --- | --- |
| EditMode 전체 | 102/102 | 115/115 | 기존 테스트 모두 통과. 신규 회귀 13개 포함 |
| CampaignSaveTests | 3/3 | 3/3 | 코드/기대값 수정 없음 |
| W5PersistenceTests | 11/11 | 11/11 | 코드/기대값 수정 없음 |
| 고정 경계 회귀 | 없음 | 11/11 | 자정·정확한 경계·다중 점프·분할 진행·복원·Day/종료 시각 제한·정신력 바닥 검증 |
| 신규 임포트 회귀 | 없음 | 2/2 | 외부 경로 경고 제거, 명세보다 decisions의 주기 우선 적용 |
| Invalid AssetDatabase path | 6회 | 0회 | 경고 억제가 아닌 잘못된 API 입력 수정 |

### 코드 수정과 테스트 전제 판단

- 기존 102개에서 실패한 테스트가 없어 기대값 완화나 삭제는 하지 않았다. CampaignSaveTests와 W5PersistenceTests 파일, Core/Save 구현도 수정하지 않았다.
- 경고는 원래 테스트를 실패시키지는 않았지만 잘못된 API 사용이므로 코드 수정으로 해결했다. 새 회귀 테스트가 같은 경고의 재발을 감시한다.
- R-04는 기존 미확정 구현(평가 1회)에서 사용자 확정 정책(넘은 경계 모두)으로 변경된 것이므로 런타임/이벤트 데이터 코드를 수정했다. 기존 일반 주기 테스트를 바꾸는 대신 정본의 고정 경계를 검증하는 테스트를 추가했다.
- 저장 테스트 중 구 저장을 읽는 전제는 현재 스키마 3 구현의 회귀 계약이다. decisions Q-13의 새 스키마 전환은 2단계 대상이므로 이번에 코드 없이 기대값만 변경하지 않았다.

결과: Dev-B-interaction/Logs/prestage2-before.xml, prestage2-before.log 및 prestage2-final.xml, prestage2-final.log. 중간 실행 114/114도 통과했으며 최종 결과는 추가한 우선순위 사례를 포함한 115/115다. PlayMode는 이번 요청 범위에 없어 실행하지 않았다.

## 5. 인계와 중단 상태

- 정리 완료 후 2단계 구현을 시작하지 않는다.
- 원본 game_spec.md/story.md와 AGENTS.md 내용은 수정하지 않았다. decisions/open_questions/implementation_plan/tbd_list와 이 보고서만 현재 상위 Docs에서 갱신했다.
- 파일 이동·기존 폴더 이름 변경·Git 루트 변경·원격 설정·900개 미추적 파일의 일괄 추가는 수행하지 않았다. 권장 A 또는 대안 B/C의 확인을 받은 뒤에만 별도 작업으로 진행한다.
- 상위 Docs는 아직 Git 밖이므로 이 문서 변경은 정리 브랜치의 코드 커밋에 포함되지 않는다.

정리 커밋: 898d600 (codex/pre-stage2-cleanup). 코드·회귀 테스트·생성 에셋을 커밋했으며, 기존 900개 미추적 파일을 일괄 편입하지 않았다. 상위 Docs 수정은 파일로 보존하고 이동안 승인 전에는 Git에 편입하지 않았다.

## 후속 사용자 결정 반영 (2026-12-09)

- 팀 원격 기준 이식은 충돌 목록 보고 후 보류되었으며, 이후 사용자가 GitHub 연동 없이 기존 로컬 기준 개발로 변경했다. 이번 개발에서는 fetch/push하지 않았다.
- 승인된 B안으로 정본 7개는 Dev-B-interaction/docs/spec/, AGENTS.md는 Dev-B-interaction/AGENTS.md로 이동했다. 기존 docs 이름을 유지하며 상위 Docs/README.md는 ‘이동됨’만 표시한다.
- 임포터는 Unity 프로젝트 기준 docs/spec/game_spec.md와 docs/spec/decisions.md를 읽는다. 이후 변경 확인은 git diff -- docs/spec/ AGENTS.md를 사용한다.
- 2단계 진행·저장·재시작 결과와 실제 검증 파일은 implementation_plan.md 8장에 기록한다. 본 보고서 앞부분의 Git 개수/이동 보류/2단계 미착수는 당시 사전 점검 기록이다.
