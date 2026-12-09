# DEV-B 인터랙션 파트 → 시스템 A 인계 보고서

작성 기준: **2026-09-30, 한국 시간(KST)**  
대상: 시스템 A 담당자 및 시스템 A의 AI 개발 에이전트  
프로젝트: 인형수선소 야간 알바 / `doll-repair-shop`  
기준: DEV-B 로컬 작업 폴더의 실제 파일, Git 상태, 테스트 XML, 기존 작업 기록

## 1. 먼저 공유할 현재 상태

**B 파트는 Day 1의 접수 → 관찰 → 수선 → 진열 → 감시·대응 → 정산 흐름과, W5의 타이틀·노트·설정·일시정지·저장/이어하기 화면까지 구현된 상태다.** 봉제·단추·절개는 실제 포인터 입력을 사용하는 미니게임으로 연결되어 있다. Day 2–6 전체 진행이나 출시 준비가 완료된 상태는 아니다.

시스템 A와 맞춰야 할 핵심 사항은 다음과 같다.

1. **실제 실행의 권위 상태는 `Core/Shift/ShiftSession`이 소유한다.** 기존 정적 `OrderSystem`·`DayFlow`·`AnomalySystem`을 함께 시작하면 안 된다. B가 실행 가능한 흐름을 만들면서 Core 파일도 추가·수정했으므로 View만 가져오면 연결되지 않는다.
2. **Unity는 `6000.3.24f1`, 앱 버전은 `0.2.0`, 화면은 가로 16:9 / UI 기준 1600×900이다.** 초기 문서의 세로 1080×1920 설명은 현재 화면과 다르다.
3. **보고서 작성 전 Git 상태는 수정 35개 + 미추적 파일 154개다.** 최신 구현 상당 부분이 아직 커밋에 없다. 현재 브랜치 HEAD만 공유하거나 pull해서는 이 보고서의 상태가 재현되지 않는다.
4. 최신 보관 테스트는 **2026-09-29 EditMode 49/49, PlayMode 17/17 통과**다. 이번 보고서 작성 시 재실행한 결과가 아니다. 대신 현재 `Assets`·`Packages`·`ProjectSettings`의 파일 **341개 전부가 당시 검증 복사본의 대응 파일과 바이트 단위로 동일함**을 확인했다.
5. 사망·엔딩 화면과 이벤트 수신부는 있으나 **실제 사망 컷신 에셋 및 Day 2–6/탈출 조건의 플레이 연결은 미완료**다. Android/iOS 실기기 검증 완료로 해석하면 안 된다.

이 문서는 확인 가능한 현재 상태를 정리한 것이다. 파일이 존재한다는 사실을 모든 플랫폼에서 검증되었다는 뜻으로 쓰지 않았으며, 개별 설정을 누가 언제 바꿨는지는 Git/기록으로 확인되는 범위만 구분했다. 시스템 A의 현재 작업 폴더 및 최신 원격 상태는 이번 조사에 포함되지 않는다.

## 2. 버전·브랜치·동기화 기준

| 항목 | 확인값 / 의미 |
|---|---|
| 작업 폴더 | `D:\UnityProjects\doll-repair-shop` |
| 저장소 | `https://github.com/naaaayeonn/doll-repair-shop.git` |
| 현재 브랜치 | `Dev-B-interaction` — 대소문자 그대로 사용 |
| HEAD | `b1f0fef7885c4500b0d44522044b851e657384e4` |
| HEAD 일시/제목 | 2026-09-22 19:19 KST / `fix: configure Unity project and resolve compilation errors` |
| 앞선 A 통합 기록 | `e419cc8` — 2026-09-20 `origin/DEV-A-system` 병합 |
| 로컬에 기록된 A 참조 | `origin/DEV-A-system` → `32b2e31735bc4869041355874c5530c68f09d4ad` |
| 로컬에 기록된 B 원격 참조 | `origin/Dev-B-interaction` → 현재 HEAD와 같음 |
| 원격 최신 여부 | 이번 작업에서 fetch하지 않음. 위 참조는 로컬 캐시이며 서버 최신 상태라고 단정하지 않음 |
| Unity | `6000.3.24f1 (4e7b9b5b6244)` |
| 제품 버전 / Android 코드 | `0.2.0` / `2` |
| 저장 스키마 | `2`, 구버전 `1` 읽기 경로 유지 |
| 조사 시 Git 상태 | tracked 수정 35개, untracked 파일 154개, staged 변경 없음. 이번 보고서 산출물 추가 전 수치 |

`W1`–`W5`는 작업 구분명이고 Unity 버전이나 출시 마일스톤 통과 여부가 아니다. W1/W2 기록에는 후속 정정이 있고, W3/W4 문서 일부도 이후 구현보다 오래되었다. 충돌 시 **현재 소스/설정 → 해당 소스와 일치하는 검증 결과 → 최신 작업 기록 → 초기 기록** 순서로 확인한다. A/B의 최종 설계 합의가 완료되었다는 의미는 아니다.

상세 파일 상태와 SHA-256은 [파일 목록](handoff/2026-09-30/file-manifest.csv), 전체 Git 상태는 [상태 스냅샷](handoff/2026-09-30/git-status.txt)에 보관했다.

## 3. 실제 실행 구조와 소유권

```text
Boot → Title → Shop_Main
          ↕ Tutorial(근무 수칙)

각 씬의 NightShift 오브젝트
  └─ DevBDemoBootstrap
       ├─ GameFlowController (씬 간 유지 / 화면·저장·설정·로딩)
       └─ NightShiftController (Shop_Main에서 생성)
            ├─ 입력·UI·3D 검사·CCTV·미니게임
            └─ ShiftSession (Core의 영업 상태·규칙·보상)

NoteSystem / SaveSystem / LoopSystem / EndingSystem / SceneFlow
  ↔ GameFlowController가 필요한 이벤트와 저장을 연결
```

| 영역 | 현재 역할 / 인계 시 주의 |
|---|---|
| `Assets/_Project/Scripts/Core/` | 원래 DEV-A 소유. B가 `Shift/`와 W5 저장·노트·화면 연동을 추가했다. A 변경과 수동 대조 필요 |
| `Assets/_Project/Scripts/View/` | DEV-B 소유. Core 명령 호출, 상태 표시, 터치/포인터, 화면 생성과 연출 |
| `Assets/Scenes/` | DEV-B 소유. 씬 파일 공동 수정 금지 원칙 유지 |
| `Assets/Editor/` | CSV 임포트, 실행 씬 열기, 공유 에셋 준비, Android 개발 빌드, W5 화면 미리보기 |
| `Assets/_Project/Resources/` | 실행 설정 JSON, 노트 SO, 믹서, 폰트, 이미지, 컷신 카탈로그 |
| `Assets/Tests/` | EditMode / PlayMode 회귀 검증 |

화면 대부분은 **Play 시작 시 코드로 생성**된다. 편집 중 씬 Hierarchy에 `NightShift` 하나만 있어도 정상이다. UI를 수정할 때 씬에 완성된 Canvas가 들어 있다고 가정하지 말고 `View/Shift/NightShiftLayout.cs`, `NightShiftStorybook.cs`, `NightShiftPresentation.cs`, `View/Flow/GameFlowScreens.cs`를 먼저 확인한다.

`ShiftSession.Advance(Time.deltaTime)`은 `NightShiftController.Update()` 한 곳에서 호출한다. 다른 시스템에서 추가 호출하거나 별도 주문/보상 타이머를 동시에 시작하지 않는다. 현재 세션의 돈·시간·정신력은 기존 `GameState`의 모든 필드와 실시간 동기화되는 구조가 아니므로 HUD·저장·정산에 어느 상태를 사용하는지 구분해야 한다.

## 4. B 인터랙션 구현 범위

| 기능 | 현재 구현 | 제한 / 근거 파일 |
|---|---|---|
| 씬 진입 | Boot, Title, Tutorial, Shop_Main 및 비동기 전환 | `DevBDemoBootstrap`, `GameFlowController` |
| 타이틀 | 이어하기, 새 게임, 설정, 근무 수칙. 유효 저장 없으면 이어하기 비활성화, 새 게임 초기화 확인 | `GameFlowScreens` |
| 접수 | 의뢰 설명·편지·사연·체크리스트, 수락/거절, 관찰 기록 | `NightShiftStorybook`, `ShiftSession` |
| 의뢰 구성 | 런타임 템플릿 7종, 한 영업 9건. 템플릿 순환, 변칙은 seed 기반 추첨 | 초기 W3 문서의 5종과 다름 |
| 3D 검사 | 드래그 회전, 관성, 90도 회전 버튼, 마우스 휠/핀치 확대 | 절차적 임시 인형. 최종 모델 아님 |
| 봉제 SEAM | 시작점부터 순차 드래그, 경로 오차 정확도, 중간 해제 후 이어가기 | 점프/가만히 누르기로 완료 불가 |
| 단추 BUTTON | 눈 두 곳에 드래그 배치 → 스냅 → 다시 누르고 홀드, 진행 게이지·효과음·완료 눈 깜빡임 | 중단 시 현재 홀드 30% 감소, 이미 고정한 눈 유지 |
| 절개 CUT | 경로와 속도 판정, 너무 느림/빠름/이탈 피드백, 현재 지점부터 재개 | 낮은 정확도면 해당 단계 재시도 |
| 준비 단계 | 낡은 실 정리, 솜 손질·채우기, 팔 맞추기, 이물질 제거 | 버튼 상호작용. 별도 정밀 미니게임으로 완료된 것이 아님 |
| 수선 도구 | 바늘/단추/가위 선택. 다른 도구면 입력 정지·안내 | 수선 도구와 사건 대응 도구는 구분 |
| 진열 | 6개 고정 슬롯에 클릭 배치, 배치 시 보상 1회, 인수 대기 후 반환 | 드래그&드롭 계획에서 클릭 방식으로 변경됨 |
| 이상현상 | 다른 인형 공격, 선반 화재, 배회/현관 접근. 경고·방치 피해·공제 | 현재 `ShiftSession` 규칙 |
| 사건 대응 | 공격→가위, 화재→방염포, 배회→실. 해당 방에서 직접 대응 | CCTV를 보면서 원격 해결 불가 |
| CCTV | 작업실/진열실/내 방/현관 4채널, 작은 모니터와 확대 화면, 노이즈·시간·채널 표시 | 진열실/현관은 별도 3D 감시 세트. 최종 아트·모든 이동 애니메이션 완성 아님 |
| 시간·정신력 | 22:00–06:00 표시, 기본 300초 영업, 이동/기절 시간 손실, 정신력 경고 | 노트·검사·CCTV를 보는 동안 영업은 계속됨 |
| 정산 | 수입·공제·보너스·완료/거절·기절 표시, Day 1 재시작 | 정상 정산은 탈출 엔딩이 아님 |
| 노트 | 편지/수칙/단서 탭, 3종 인형×3채널, 미발견 내용 가림, 완성도 | 문어 의뢰가 없어 현재 Day 1에서 9개 전체 수집을 보장하지 않음 |
| 설정 | BGM/SFX 볼륨, 진동, 시험음, 타이틀/일시정지 공용 | 새 게임에도 설정 유지 |
| 일시정지 | 영업·위협·수선 입력·검사 회전/확대 중지, 저장, 복귀 | 포커스 상실/백그라운드 진입 시 자동 정지·저장, 복귀는 수동 재개 |
| 저장·이어하기 | 세션·진열·보상·관찰·노트·정산·사망/엔딩 상태 보관 | 진행 중 손가락 위치·부분 선긋기는 미보관 |
| 사망 화면 | Core 이벤트 수신, 컷신 재생부, 스킵·실패 폴백, 재시작/타이틀 | 카탈로그에 실제 영상/Timeline 미지정 |
| 엔딩 화면 | 이벤트 수신, 기록 요약, 타이틀 복귀, 저장 복원 | 탈출 조건의 실제 Day 2–6 플레이 연결 미완료 |
| 로딩 | 진행률, 전체 입력 차단, 중복 전환 방지, 커스텀 시각 영역 | 최종 로딩 아트 미적용 |
| 오디오·햅틱 | BGM/SFX/AMB 믹서, SFX 8채널, 긴장 레이어, 진동 설정 래퍼 | 오디오는 합성 임시 톤. iOS 네이티브 햅틱 미구현 |

### 9월 29일 후속 보완까지 반영된 동작

- 노트·CCTV·검사를 열거나 방 이동/기절을 시작하면 누른 채 남아 있던 수선 포인터를 해제한다. 다시 조작하려면 새 입력이 필요하다.
- 검사 화면에서 일시정지/설정을 열면 회전 관성과 핀치도 멈춘다. 덮인 화면의 버튼이 동작하지 않도록 입력을 차단한다.
- 보조 화면은 서로 교체되며 CCTV를 떠나면 감시 상태를 해제한다. Esc는 설정 닫기, 확인창 닫기, 보조 화면 닫기, 일시정지/재개 등 현재 화면에 맞춰 처리한다.
- 현관 대응은 현관에 도착한 배회 인형 중 사건 시간이 가장 오래 지난 대상을 고른다. 먼저 진열된 다른 인형이 현관 대응을 막던 문제를 보완했다.
- 인수 시점이 된 대응 완료/파손 인형에 반환 안내를 표시한다. 완료 단계는 `✓`, 현재 단계는 `→`로 보이며 이어하기에서도 유지된다.
- 효과음 슬라이더 시험음과 진동 활성화 피드백을 연결했다.

## 5. Project Settings — 현재 확인값

아래는 동기화에 영향이 큰 항목이다. **전체 `ProjectSettings/` 원문과 나머지 세부 설정은 [설정 스냅샷 JSON](handoff/2026-09-30/settings-snapshot.json)의 `files`에 포함**했다. 사람이 설정창에서 다시 맞추기보다 같은 설정 파일과 `.meta`를 전달하는 편이 정확하다. 기기별 개인 Preferences/인증정보는 이 공유 설정에 포함하지 않는다.

### 5.1 Player / 화면 / 플랫폼

| 항목 | 현재 값 |
|---|---|
| Company Name / Product Name | `DefaultCompany` / `DollRepair_Setup` |
| Version | `0.2.0` |
| Default Orientation | `LandscapeLeft` (`defaultScreenOrientation: 3`) |
| 런타임 Canvas | Screen Space Overlay, Scale With Screen Size, **1600×900**, Match **0.5** |
| 플레이 확인 비율 | Display 1 / 가로 16:9 |
| Player 기본 창 크기 | 1024×768. UI 기준 해상도와 별개이며 Game 뷰 16:9를 자동 보장하지 않음 |
| Android 기본 창 크기 | 1920×1080, 최소 400×300 |
| Safe Area | `SafeAreaRoot`가 `Screen.safeArea`/화면 크기 변경에 맞춰 anchor 갱신 |
| Android Safe Area 밖 렌더 | 켜짐. UI의 Safe Area 처리는 별도 컴포넌트가 담당 |
| 자동 회전 허용 플래그 | 네 방향 모두 1, `useOSAutorotation: 1`; 현재 선택 방향은 LandscapeLeft이며 AutoRotation 선택은 아님 |
| Color Space | Linear (`m_ActiveColorSpace: 1`) |
| Active Input Handling | Input System Package (`activeInputHandler: 1`) |
| Run In Background | 꺼짐 (`0`) |
| 목표 프레임 | Shop 진입 시 `Application.targetFrameRate = 60` |
| Android Application ID | `com.dollrepairshop.nightshift` — 임시 식별자로 기록되어 있음 |
| Standalone / iOS ID | 둘 다 `com.Unity-Technologies.com.unity.template.urp-blank` 잔존 |
| Android Version Code | `2` |
| Android Minimum / Target SDK | `25` / `0`(자동 선택). 고정된 Target SDK 번호로 기록하지 않음 |
| Android Scripting Backend | IL2CPP (`Android: 1`) |
| Android Target Architecture | ARM64 (`AndroidTargetArchitectures: 2`) |
| Android Graphics API | 자동 선택 꺼짐, 직렬화 값 `150000000b000000` — Vulkan, OpenGLES3 순서 |
| Android Custom Keystore | 사용 꺼짐, 경로/alias 비어 있음 |
| Android Custom Manifest/Gradle | 관련 사용자 템플릿 옵션 꺼짐 |
| iOS Target OS | `15.0`; Team ID/프로비저닝 미지정, 자동 서명 꺼짐 |
| 아이콘/스플래시 | 사용자 아이콘 텍스처 미지정, Unity 스플래시/로고 표시 켜짐 |
| Incremental GC / Unsafe Code | 켜짐 / 꺼짐 |
| Deterministic Compilation | 켜짐 |
| Standalone Define | `APP_UI_EDITOR_ONLY` |
| API Compatibility / Managed Stripping | 플랫폼별 명시 override 없음 (`{}`). 임의의 고정 선택값으로 해석하지 않음 |

Company/Product 이름은 현재 저장 위치 식별에도 영향을 줄 수 있으므로, A가 이름을 정리할 때 기존 저장 파일 확인과 함께 진행해야 한다.

### 5.2 Build Settings / 실행 씬

활성 씬의 빌드 순서는 다음과 같다. `SampleScene`은 목록에 있지만 **비활성화**되어 있다.

| 빌드 인덱스 | 씬 | GUID |
|---|---|---|
| 0 | `Assets/Scenes/Boot.unity` | `9a1c2d3e4f5061728394a5b6c7d8e901` |
| 1 | `Assets/Scenes/Title.unity` | `0a1b2c3d4e5f60718293a4b5c6d7e8f9` |
| 2 | `Assets/Scenes/Tutorial.unity` | `1a2b3c4d5e6f708192a3b4c5d6e7f809` |
| 3 | `Assets/Scenes/Shop_Main.unity` | `2a3b4c5d6e7f8091a2b3c4d5e6f70819` |

`EditorBuildSettings.asset`에 Input Actions 참조가 등록되어 있고 Player의 Preloaded Assets에도 같은 입력 자산이 있다. 현재 편집기의 활성 빌드 타깃이나 개인 Game 뷰 배치는 이 씬 목록만으로 단정하지 않는다.

### 5.3 Quality / URP / 그래픽

| 항목 | Mobile | PC |
|---|---|---|
| 플랫폼 기본 | Android/iPhone | Standalone |
| Quality 인덱스 | 0 | 1 — 현재 `m_CurrentQuality` |
| RP Asset | `Assets/Settings/Mobile_RPAsset.asset` | `Assets/Settings/PC_RPAsset.asset` |
| Renderer | `Mobile_Renderer.asset` | `PC_Renderer.asset` |
| Renderer 모드 원시값 | `m_RenderingMode: 0` | `m_RenderingMode: 2` |
| Render Scale | **0.8** | **1.0** |
| Depth / Opaque Texture | 꺼짐 / 꺼짐 | 켜짐 / 켜짐 |
| HDR | 켜짐 | 켜짐 |
| MSAA | 1 sample | 1 sample |
| Main Light Shadowmap | 1024 | 2048 |
| Shadow Distance / Cascades | 50 / 1 | 50 / 4 |
| Soft Shadows | 꺼짐 | 켜짐 |
| SRP Batcher / Dynamic Batching | 켜짐 / 꺼짐 | 켜짐 / 꺼짐 |
| VSync Count | 0 | 0 |
| LOD Bias | 1 | 2 |

`GraphicsSettings.asset`의 기본 RP는 PC_RPAsset이며 플랫폼별 Quality가 해당 RP를 선택한다. 공용 `DefaultVolumeProfile.asset`과 `UniversalRenderPipelineGlobalSettings.asset`도 함께 전달해야 한다. URP 설정과 일반 QualitySettings에 같은 이름의 그림자 필드가 함께 있으므로 일반 Quality 값만 복사해서 렌더 결과가 같다고 보지 않는다.

### 5.4 Editor / Time / Audio / Layer / 서비스

| 항목 | 확인값 |
|---|---|
| Asset Serialization | Force Text (`m_SerializationMode: 2`) |
| Version Control | Visible Meta Files |
| Enter Play Mode | 옵션 사용 켜짐, 옵션 비트 `0` — Domain/Scene Reload를 끄는 비트 없음 |
| Fixed Timestep | `0.02`초 |
| Maximum Allowed Timestep | `0.33333334`초 |
| Time Scale / Maximum Particle Timestep | `1` / `0.03`초 |
| Audio | Master 1, Sample Rate 0, DSP buffer 직렬화값 1024, Virtual Voices 512 / Real Voices 32, Disable Audio 꺼짐 |
| 커스텀 Tag / Sorting Layer | 커스텀 Tag 없음, Sorting Layer는 Default |
| 런타임 전용 Layer | CCTV **29**, 인형 검사 **30**. TagManager에서 이름이 비어 있어도 코드에서 번호를 사용하므로 다른 용도로 중복 사용하지 않음 |
| Unity Connect | `m_Enabled: 1`; 프로젝트의 `cloudEnabled: 0` |
| Analytics / Ads / Purchasing | 개별 서비스 `m_Enabled: 0` |
| Package Registry | `https://packages.unity.com`, 별도 Scoped Registry 없음 |
| 물리·NavMesh·VFX·XR 등 | 설정 파일 존재. 세부값은 스냅샷 원문 참조; 이 기능들이 게임 플레이에 통합됐다는 뜻은 아님 |

## 6. 패키지와 Assembly 의존성

`Packages/manifest.json`과 `packages-lock.json`을 함께 기준으로 삼는다. 이번 확인에서 직접 의존성의 선언 버전과 lock 버전 간 불일치는 없었다.

| 패키지 | 버전 |
|---|---|
| URP | `17.3.0` |
| Input System | `1.20.0` |
| Unity UI(UGUI) | `2.0.0` |
| Test Framework | `1.6.0` |
| Timeline | `1.8.13` |
| Cinemachine | `2.10.1` |
| 2D Sprite | `1.0.0` |
| AI Assistant / Inference / Navigation | `2.19.0-pre.2` / `2.6.1` / `2.0.14` |
| Collab Proxy | `2.13.6` |
| Rider / Visual Studio | `3.0.40` / `2.0.26` |
| Multiplayer Center | `1.0.1` |
| Pipeline | `0.7.0-exp.1` |
| Visual Scripting | `1.9.12` |

위 패키지는 설치 선언 목록이며, Cinemachine·Multiplayer 등의 실제 게임 사용을 의미하지 않는다. 나머지 `com.unity.modules.*` 직접 의존성은 모두 `1.0.0`; 전이 의존성까지 포함한 정확한 전체 버전은 부록의 manifest/lock 원문으로 비교한다.

| Assembly | 참조 및 용도 |
|---|---|
| `DollShop.Core` | 다른 프로젝트 Assembly 참조 없음. `noEngineReferences: false`이며 SO/JsonUtility 등 UnityEngine 사용 가능; 게임 오브젝트·UI·MonoBehaviour 의존 금지 원칙과 구분 |
| `DollShop.View` | Core, Unity.ugui, Unity.InputSystem, Unity.TextMeshPro, URP Core/Universal Runtime |
| `DollShop.Editor` | Core, View, Unity.ugui / Editor 전용 |
| `DollShop.Tests` | Core, View, Unity TestRunner / Editor / NUnit / `UNITY_INCLUDE_TESTS` |
| `DollShop.PlayTests` | Core, View, UI/Input/URP/TestRunner / NUnit / `UNITY_INCLUDE_TESTS` |

모두 `autoReferenced: false`이므로 필요한 참조는 asmdef에 명시한다. Core는 View를 참조하지 않는다. `AssemblyInfo.Tests.cs`에는 테스트 내부 접근용 구성이 추가되어 있다.

## 7. 런타임 상세 조정값

### 7.1 영업 설정 — 실제 JSON 기준

파일: `Assets/_Project/Resources/W3ShiftConfig.json`. 이름은 W3이지만 **현재 W5 실행에서도 사용하는 설정**이다.

| 키 | 값 | 의미 |
|---|---:|---|
| `durationSeconds` | 300 | 영업 기본 길이(초) |
| `abnormalChance` | 0.25 | 의뢰별 비정상 추첨 확률 |
| `maxSanity` | 100 | 최대 정신력 |
| `passiveDrainPerSecond` | 0.035 | 기본 초당 정신력 감소 |
| `acceptanceShock` | 25 | 초기 단서가 있는 인형 수락 충격; 배회 방치에도 재사용 |
| `incidentDrainPerSecond` | 0.4 | 활성 사건당 초당 정신력 감소 |
| `incidentDelay` | 18 | 진열 후 사건 시작까지 시간 |
| `incidentDeadline` | 27 | 사건 대응 제한 시간 |
| `faintRestore` | 55 | 기절 후 정신력 회복값 |
| `faintTimeLoss` | 40 | 기절 시간 손실(초) |
| `faintLimit` | 3 | 실패 정산 기절 횟수 |
| `movementSeconds` | 3 | 방 이동 시 소비하는 시뮬레이션 시간 |
| `repairRecovery` | 3 | 최종 수선 완료 정신력 회복 |
| `wrongToolPenalty` | 5 | 잘못된 사건 대응 도구의 정신력 감소 |
| `approachShock` | 8 | 배회 접근 단계 변화 충격 |
| `slotCount` | 6 | 진열 슬롯. 화면도 6칸 기준 |
| `damagePenalty` | 30 | 인형 파손 공제 |
| `noAccidentBonus` | 50 | 공제/기절 없고 수선 완료 1건 이상일 때 보너스 |
| `orderCount` | 9 | 한 영업 의뢰 건수 |
| `minimumAccuracy` | 60 | 단계 통과 최소 정확도 |

현재 컨트롤러 기본 seed는 **230923**이다. 템플릿은 배열 순서대로 순환하며, 변칙 여부/종류를 seed 기반 RNG로 결정한다. 25%는 의뢰당 확률이므로 한 판에서 정확히 25%가 나온다는 뜻이 아니며, 같은 설정/seed의 새 세션은 같은 추첨 순서를 만든다.

인수 가능 시간은 진열 후 **18+27=45초**이며 활성 사건이 없어야 한다. 의뢰 9건을 모두 처리해도 남은 영업시간을 기다리는 상태로 전환한다. 방 이동/기절 손실 시간도 같은 시뮬레이션을 통해 진행하므로 위협 시간이 함께 경과한다.

현재 보상식은 `round(기본가격 × 시간배율 × 품질배율)`이다. 시간배율은 목표 시간 이내 1.2, 그 외 1.0; 품질배율은 완료한 미니게임 정확도 평균 95 이상 1.5, 80 이상 1.2, 그 외 1.0이다. 수선 완료 시 보상을 대기시키고 **진열 배치 성공 시 한 번만 지급**한다. 이 배율/정확도 구간은 현재 `ShiftSession.cs`에 상수로 들어 있으며 JSON으로 모두 외부화되어 있지는 않다.

### 7.2 수선 템플릿 7종

조작 번호: `Prepare=0`, `Seam=1`, `Button=2`, `Cut=3`. `actions`가 없으면 마지막 단계=Seam, 그 앞=Prepare로 해석한다.

| ID | 의뢰 | 순서 / 조작 | 기본가격 | 목표(초) |
|---|---|---|---:|---:|
| `ear` | 토끼 / 풀어진 귀 | 낡은 실 제거(0) → 새 실로 봉합(1) | 40 | 35 |
| `eyes` | 곰 / 떨어진 단추 눈 | 단추 눈 두 개 고정(2) → 얼굴 솔기 봉합(1) | 65 | 45 |
| `patch` | 토끼 / 해진 등 천 | 해진 천 절개(3) → 등 봉합(1) | 65 | 40 |
| `cotton` | 곰 / 터져 나온 솜 | 넘친 솜 제거(0) → 배 봉합(1) | 45 | 40 |
| `limb` | 토끼 / 떨어진 팔 | 같은 팔 맞추기(0) → 팔 봉합(1) | 50 | 40 |
| `refill` | 곰 / 부족한 솜 | 등 절개(3) → 새 솜 채우기(0) → 등 봉합(1) | 55 | 50 |
| `foreign` | 토끼 / 몸속 이물질 | 등 절개(3) → 이물질 제거(0) → 등 봉합(1) | 60 | 50 |

일반 편지, 변칙 편지, 인형 사연도 같은 JSON에 있으며 부록에 원문을 포함했다. 금액 단위는 화면에서 원(₩)으로 표현하지만 아직 밸런스 테스트 값이다.

### 7.3 입력·미니게임·렌더·오디오

| 항목 | 현재 값 / 동작 |
|---|---|
| TouchInput | 드래그 임계 12px, 홀드 0.5초; 탭/드래그/홀드/핀치 이벤트, 마우스 대체 입력 |
| UI 입력 | `EventSystem` + `InputSystemUIInputModule`; 기본 액션 연결 |
| Input Actions 자산 | `Assets/InputSystem_Actions.inputactions`; Player/UI 맵. B의 포인터 미니게임 전체가 Player 맵에 매핑된 것은 아님 |
| 봉제 | 허용 거리 26(캔버스 좌표), 순차 경로·오차 판정 |
| 단추 | 스냅 반경 60, 홀드 1.2초, 해제 시 진행량 ×0.7, 중단 1회당 정확도 3 감점 및 위치오차 반영 |
| 절개 | 최소 400 / 최대 900 캔버스 단위/초, 허용 거리 26; 화면 픽셀 속도와 구분 |
| 3D 검사 | 768×768 ARGB32 RenderTexture, depth 16, Layer 30, orthographic size 1.35, 확대 1–2.5배 |
| CCTV 3D | 960×540 ARGB32 RenderTexture, depth 16, Layer 29, FOV 54, near 0.1 / far 20 |
| 리소스 생명주기 | 검사/CCTV 닫을 때 카메라·RenderTexture·임시 씬 등 해제; 재개 시 현재 세션 상태로 표시 |
| AudioMixer | `Resources/NightAudio.mixer`, Master 아래 BGM/SFX/AMB |
| SFX 풀 | 8개 AudioSource |
| 설정 기본값 | BGM 0.8 / SFX 1.0 / Haptic true |
| 볼륨 적용 | 음악 ×0.1875, 효과음 ×0.25, 앰비언스는 효과음 ×0.1로 소스 볼륨 적용 |
| 햅틱 | Android의 현재 실제 호출은 `Handheld.Vibrate()`; 강도별 VibrationEffect/iOS UIImpactFeedbackGenerator는 TODO |

## 8. 데이터 소스와 A/B 계약의 차이

초기 원칙은 CSV → ScriptableObject를 통한 수치 관리다. 현재 실제 플레이는 **`W3ShiftConfig.json`을 읽는 ShiftSession 경로**를 사용하며, 기존 CSV/SO 기반 정적 Core 경로와 병존한다. 보고서를 전달한다고 이 차이가 합의·통합된 것은 아니다.

| 데이터 | 현재 상태 |
|---|---|
| 영업·주문·정신력·진열 수치 | 런타임 JSON이 기준. `DayConfig.csv`, `OrderTemplates.csv`, `SanityConfig.csv`만 수정해서 현재 씬이 바뀐다고 가정하지 않음 |
| 단서 | `Data/ClueTable.csv` → `Resources/ClueTableSO.asset` → `NoteSystem`; 9개 등록 |
| 나머지 CSV | AnomalyTable, DayConfig, DollRules, OrderTemplates, SanityConfig, ShopItems 존재. 정적 Core 초안/후속 통합용 |
| CSV 임포터 | ClueTable 출력 위치를 런타임 Resources로 변경함. 다른 SO 출력 경로와 혼동 주의 |
| 수선 도구 | `RepairAction`의 Prepare/Seam/Button/Cut |
| 사건 대응 도구 | `ResponseTool.Thread/Scissors/Blanket` |
| 기존 정적 도구 | `ToolId.SCISSORS/THREAD/KNIFE` 및 `CounterType` — 위 enum과 자동 호환되지 않음 |
| 단계 상태 | `ShiftPhase.Review/Repair/ReadyToPlace/Waiting/Ended`; 기존 DollStage와 다른 종류의 상태 |

`CLAUDE.md`의 Core/View 분리 원칙은 유지할 기준이다. 다만 세로 화면 설명과 “모든 수치가 CSV/SO에서 온다”는 전제로 현재 코드를 이해하면 실제 실행과 어긋난다. 통합 시 데이터 소스, 보상 상수, 상태 권위, 도구/사망 규칙을 함께 정리해야 한다.

## 9. 시스템 A가 검토해야 할 Core 변경

모든 경로는 `Assets/_Project/Scripts/` 기준이다. 이 목록은 **현재 B 작업본에서 확인되는 차이**이며 변경 승인 이력을 의미하지 않는다.

| 파일/영역 | 변경 내용 | 통합 포인트 |
|---|---|---|
| `Core/Shift/ShiftTypes.cs` (신규) | ShiftConfig/Template/Order/DisplayDoll/Report 및 enum | 상태·데이터 계약 채택/어댑터 여부 |
| `Core/Shift/ShiftSession.cs` (신규) | 실제 주문·수선·진열·사건·기절·정산·관찰·현관 대상 선택 | 현재 실행의 단일 권위. 기존 정적 시스템과 중복 실행 금지 |
| `Core/Shift/ShiftCheckpoint.cs` (신규) | 캡처/복원, 주문/슬롯 검증, RNG 위치 복구, 설정 일치 확인 | 저장 호환성, 향후 Day 진행 확장 |
| `Core/Save/SaveSchema.cs` | schema 1→2, shift/hasShift/screen/deathCutscene 추가 | 이전 A 저장 포맷과 충돌 확인 |
| `Core/Save/SaveSystem.cs` | 원자 저장/백업/복원, 설정 분리, Shift 저장, 컷신 열람 기록 | 기존 Save/Load/NewGame 호출은 유지, 새 API 포함 필요 |
| `Core/Note/NoteSystem.cs` | 실제 테이블 기반 완성도, 등록 ID 검증, 중복 방지, 영구 데이터 동기화, 공정성 단서 구독 | Initialize 순서와 이벤트 중복 구독 방지 |
| `Core/Data/ClueTableSO.cs` | null entries 방어 | 런타임 SO 참조 |
| `Core/Flow/LoopSystem.cs` | 영구 데이터 기준 사망 횟수, 중복 사망 방지, 화면 표시 상태, 루프 재시작 | 기절 정산과 실제 사망을 구분 |
| `Core/Flow/EndingSystem.cs` | Reset 추가, 탈출 실행 후 해금 상태 소모 | 새 게임/루프/로드 간 상태 누수 방지 |
| `Core/Flow/SceneFlow.cs` | `NotifyScreenLoaded` 추가 | 화면 반영 완료 통지; 재전환 이벤트를 만들지 않음 |
| `Core/Time/TimeService.cs` | 검사 종료 시 SIGHT 단서 획득 | 기존 틱 기반 서비스는 여전히 일부 TODO 존재 |
| `Core/AssemblyInfo.Tests.cs` | PlayMode 테스트 내부 접근 허용 | asmdef/테스트 이름 보존 |

`Assets/Editor/CsvToScriptableObject.cs`, 관련 asmdef, `Assets/Tests/EditMode/OrderSystemTests.cs`, `docs/CORE_API.md`도 함께 바뀌었다. 특히 이름이 `OrderSystemTests`인 테스트도 현재 ShiftSession의 보상 흐름을 검증하므로 이름만 보고 기존 정적 OrderSystem의 완성도를 판단하지 않는다.

### 현재 View가 사용하는 주요 API

```csharp
// Core의 영업 인스턴스
new ShiftSession(config, seed)
Advance(deltaSeconds)               // 호출 주체는 NightShiftController 한 곳
Accept(); Reject();
PrepareStep(orderId, step)
CompleteRepairStep(orderId, step, accuracy)
SubmitRepair(orderId, accuracy)      // 마지막 미니게임용 호환 경로
Place(slot); Collect(slot);
Move(room); Watch(roomOrNull);
Respond(slot, tool); RespondAtDoor();
Observe(ObservationTarget.Request /* 또는 DollTurn, Monitor */);
SetPaused(value);
Capture(); ShiftSession.Restore(config, checkpoint);

// 이벤트
OnChanged; OnNotice; OnClueEmitted; OnFaint; OnEnded;

// 저장·노트·화면 연결
SaveSystem.HasSave;
SaveSystem.TrySave(session); SaveSystem.Load();
SaveSystem.TryRestoreShift(config, out session);
SaveSystem.LoadSettings(); SaveSystem.UpdateSettings(bgm, sfx, haptic);
NoteSystem.Discover(dollId, channel);
SceneFlow.NotifyScreenLoaded(screen);
```

API의 전체 시그니처는 실제 C#과 [CORE_API.md](CORE_API.md)를 함께 본다. 위 코드는 연결 지도를 위한 발췌이며 그대로 컴파일하는 코드 블록은 아니다.

## 10. 저장·재시작·사망·엔딩의 정확한 범위

저장 경로는 `Application.persistentDataPath`. 파일은 `save.json`, `save.bak`, `settings.json`, `settings.bak`이며 쓰기 중 임시 `.tmp`를 사용한다. Windows 경로는 Company/Product 영향을 받으므로 다른 PC의 절대 저장 경로를 복사해 고정하지 않는다.

| 구분 | 실제 동작 |
|---|---|
| 자동 저장 | 영업 진입/정산, 단서 행동 완료 후, 30초 간격, 일시정지, 포커스 상실, 종료 |
| 보관 상태 | 주문 ID/변칙/관찰, 완료 단계·품질 합, 미지급 보상, 진열/사건 시간/피해, 방·시간·정신력·수입·공제, 정산, 노트, 사망/엔딩·컷신 열람 |
| 미보관 상태 | 현재 미니게임의 부분 선긋기·홀드·포인터. 미완료 단계는 시작부터 재개 |
| 재개 UI | CCTV·검사 화면·일시정지는 닫힌 상태로 시작 |
| 저장 안정성 | flush 후 파일 교체, 정상 이전 파일 백업; 손상된 원본으로 정상 백업을 덮지 않음 |
| 실패 처리 | 저장 실패를 성공으로 표시하지 않고, 저장 후 타이틀 이동을 막아 재시도 가능 |
| v1 읽기 | 노트·사망 횟수·기존 진행 필드는 읽지만 Shift 스냅샷이 없어 현재 영업은 재시작 |
| 설정 변경 | `ShiftCheckpoint`의 config 직렬화 내용과 현재 설정이 다르면 영업 복원을 거부하고 단서는 유지한 채 새 영업 시작 |
| 새 게임 | 영업·영구 단서/사망 등 초기화, 사용자 음량·진동 설정 유지 |
| 루프 재시작 | 영업 재시작, 노트·사망 횟수 등 영구 기록 유지 |
| 3번째 기절 | 실패 정산/Day 1 재시작. 현재 세션에서는 사망 횟수 증가가 아님 |
| 실제 사망 신호 | `DollRuleSystem.OnAttack` → `LoopSystem.EndRun` → GameFlow 사망 화면. 현재 Day 1 Shift 위협이 이 전체 사망 규칙을 구동하는 것은 아님 |
| 엔딩 신호 | `EndingSystem.OnEscaped` / `SceneFlow.GoToEnding()` → 엔딩 화면. Day 1 정산과 별개 |

설정 호환성 검사는 현재 `JsonUtility.ToJson(config)`의 전체 일치이므로 수치뿐 아니라 템플릿 사연/문구 변경도 기존 영업 스냅샷의 재시작을 유발할 수 있다. A가 콘텐츠를 병합할 때 이어하기 기대 동작을 함께 확인해야 한다.

기존 `RunSave`에는 heldTools/ownedItems/placedItems/dollStages 등의 필드가 남아 있으나, 현재 `SaveSystem.BuildSaveData()`/`ApplySaveData()`는 그 모든 정적 Core 시스템 상태를 저장·복원하는 통합 구현이 아니다. **W5 저장 완료를 상점·가구·기존 모든 인형 규칙 저장 완료로 확대 해석하지 않는다.**

## 11. 에셋·연출 교체 지점과 에디터 메뉴

| 항목 | 현재 파일 / 교체 방법 |
|---|---|
| 메인 배경/인형 | `Resources/Storybook/workshop.png`, `rabbit.png`, `bear.png` |
| 이미지 제작 기록 | 같은 폴더 `GenerationPrompts.json`; 기존 작업 기록상 AI 생성 프로젝트 이미지. 최종 아트 확정 의미는 아님 |
| 한글 폰트 | `Resources/Fonts/NotoSansKR-Regular.otf`, 동봉 `OFL.txt`; 출처 기록은 `docs/LICENSES.md` |
| 공유 UI 프리팹 | `Prefabs/UI/UI_SafeAreaRoot.prefab`; 1600×900 / Match 0.5 |
| AssetRegistry | `Resources/AssetRegistry.asset`; 토끼/곰 키 2개가 같은 placeholder 프리팹 참조. thumbnail 및 나머지 room/anomaly/shop/cutscene/clue 배열 비어 있음 |
| 3D 인형 | 현재 절차적 임시 모델 경로. Registry의 키를 채우는 것만으로 모든 메인 일러스트/검사 모델이 자동 교체된다고 가정하지 않음 |
| 사망 카탈로그 | `Resources/DeathCutscenes.asset`; DEFAULT/RABBIT/OCTOPUS/BEAR 4개, sceneName/video 비어 있음, skip=true, timeout=120초 |
| 영상 컷신 | 항목의 VideoClip 지정. 준비·완료·오류·스킵 처리는 기존 재생부 사용 |
| Timeline 컷신 | sceneName 지정, 씬을 빌드 목록에 추가, `DeathCutsceneSource`의 director 연결. 게임용 Bootstrap은 추가하지 않음 |
| 컷신 완료 | unscaled time 재생, Timeline 종료/Signal에서 `Complete()`; 누락 시 다음 프레임에 사망 결과로 진행 |
| 로딩 시각 | `LoadingScreen.VisualRoot`; `Resources/W5LoadingVisual.prefab` 추가 시 생성. Progress/OnProgress 연결 가능 |
| 사운드 | `AudioService`의 임시 합성 클립을 최종 사운드로 교체하는 후속 작업 필요 |

| Unity 메뉴 | 용도 / 주의 |
|---|---|
| `Doll Shop > W5 > Open Title` | 전체 흐름 확인의 권장 진입점 |
| `Doll Shop > W3 > Open Playable Shop` | Shop_Main 직접 열기 |
| `Doll Shop > W4 > Open Interaction Shop` | 같은 Shop_Main 직접 열기 |
| `Doll Shop > W3 > Prepare Shared Assets` | 프리팹/Registry 준비 및 가로 방향 설정. 파일을 다시 쓰므로 단순 실행에 필수 아님 |
| `Doll Shop > W3 > Build Android Development APK` | 활성 씬 목록, IL2CPP/ARM64, Development APK. 내부에서 PrepareAssets 호출 |
| `Doll Shop > W5 > Preview Death (Play Mode)` | 실제 플레이 세션에 사망 이벤트·저장을 적용하는 개발 메뉴 |
| `Doll Shop > W5 > Preview Ending (Play Mode)` | 실제 플레이 세션에 엔딩·저장을 적용하는 개발 메뉴 |
| `Tools > 인형수선소 > CSV 임포트 > ClueTable` | 런타임 ClueTableSO 갱신 |

사망/엔딩 미리보기 메뉴는 현재 진행 저장을 바꾼다. 계속 사용할 플레이 저장과 분리된 검증 환경에서 확인한다. 씬·프리팹·SO를 새로 만들어 GUID를 바꾸는 방식의 재설정은 현재 상태 재현에 필요하지 않다.

## 12. 검증 근거와 미검증 범위

### 보관된 최신 결과

| 검증 | KST 실행 시각 | 결과 |
|---|---|---|
| EditMode | 2026-09-29 15:27:45–15:27:46 | **49/49 Passed**, 실패/스킵 0 |
| PlayMode | 2026-09-29 15:30:08–15:30:48 | **17/17 Passed**, 실패/스킵 0 |
| Unity | 두 실행 로그 | `6000.3.24f1 (4e7b9b5b6244)` |
| 검증 복사본 | `Logs/W5Validation-20260929-151622` | 본 프로젝트와 별도 경로 |
| 이번 파일 대조 | 2026-09-30 | 현재 Assets/Packages/ProjectSettings 341개 모두 대응 파일과 동일; 차이/누락 0 |

EditMode 구성: OrderSystemTests 8, ShiftSessionTests 20, SmokeTest 2, W4InteractionTests 10, W5PersistenceTests 9. PlayMode XML의 fixture는 NightShiftPlayTests 6, W5FlowPlayTests 11이며 partial 클래스에 W4/W5 상호작용 검증이 포함된다.

검증에는 중복 보상 방지, 잘못된 주문/단계 거절, 준비 버튼으로 미니게임 건너뛰기 방지, 정확도/절개 속도, 일시정지, CCTV 감시 조건, 현장 대응, 현관 대상 선택, 기절, 화면 전환 입력 해제, 검사 관성 중지, 저장·백업·v1 호환·설정 분리·관찰/RNG 복구·체크리스트/반환 안내 등이 포함된다.

9월 25일의 `w4-EditMode.xml`에는 절개 샘플 간격 테스트 1개 실패 기록이 남아 있다. 이를 숨기거나 최신 결과로 섞지 않았다. 동일 케이스 `CorrectCutIsIndependentOfInputSampleRate(20)`를 포함한 관련 3개 케이스가 9월 29일 최종 XML에서는 모두 통과한다. 9월 28일 문서의 47/11 결과와 감사 문서의 “최종 결과 대기”보다 위 XML이 최신이다.

이번 보고서 작성에서는 게임 코드/설정을 바꾸거나 Unity 테스트를 새로 실행하지 않았다. 위 동일성 비교는 현재 파일 341개와 검증 복사본의 대응 파일에 대한 확인이며, 새 기기/새 플랫폼의 런타임 보장은 아니다. XML 사본과 테스트별 결과는 [검증 부록](handoff/2026-09-30/verification.json)에 연결했다.

### 재현 방법

1. Unity **6000.3.24f1**로 같은 파일 묶음을 연다. 패키지 복원/컴파일이 끝날 때까지 기다린다.
2. `Doll Shop > W5 > Open Title` → Game 뷰 **Display 1 / 16:9** → Play.
3. 새 게임 → 첫 의뢰 접수 → 준비 → 봉제 → 진열실 빈 칸 클릭 → 돈 1회 지급을 확인한다.
4. 두 번째 의뢰의 단추, 세 번째 의뢰의 절개를 확인한다. 빠르게 도달하려면 앞 의뢰를 거절할 수 있다.
5. 노트/검사/CCTV/설정/일시정지를 열고 닫으며 입력이 뒤 화면으로 남지 않는지 확인한다.
6. 저장 후 타이틀 → 이어하기로 완료 단계·보상·진열·노트가 복구되는지 확인한다.
7. 자동 테스트는 프로젝트 루트 PowerShell에서 다음을 실행한다.

```powershell
.\tools\Test-W5.ps1 -UnityPath 'D:\인형수선소_게임\6000.3.24f1\Editor\Unity.exe' -Platform Both
```

경로는 현재 B PC의 설치 경로이며 A PC에서는 실제 Unity.exe 경로로 바꾼다. 스크립트는 `Logs/W5Validation-*`로 복사해 검증하므로 열린 원본 에디터와 분리된다. `Library/PackageCache`를 재사용하므로 새 체크아웃은 먼저 Unity에서 패키지 복원을 완료해야 한다. 결과는 `Logs/w5-EditMode.xml`, `Logs/w5-PlayMode.xml`; 테스트 저장은 검증 프로젝트의 별도 Logs 경로를 사용한다. Unity 라이선스 서비스 및 PlayMode 그래픽 실행 환경도 필요하다.

### 모바일/빌드 확인 수준

Android 개발 출력은 `Builds/Android/DollShop-W3-Development.apk`로 설정되어 있다. 현재 설치의 AndroidPlayer/OpenJDK는 확인했으나 **해당 설치 아래 SDK/NDK 폴더는 없고 관련 환경변수도 미지정**이다. 다른 외부 SDK 경로가 Unity 개인 Preferences에 지정되어 있는지까지 확인한 것은 아니다. 이번 조사에서 APK 성공 산출물이나 실기기 테스트 근거는 확인하지 못했다.

Android/iOS의 터치 감도, 멀티터치, Safe Area 기종별 모습, 실제 진동, 저장 파일 교체, 백그라운드 복귀, 성능/메모리, 실제 영상·Timeline 재생은 별도 기기 검증이 필요하다. iOS는 Windows 작업본의 설정만으로 빌드/서명/배포 완료로 볼 수 없다.

## 13. 시스템 A 통합 시 우선 확인할 사항

| 우선 | 항목 | 필요한 결정/작업 |
|---|---|---|
| 1 | 동일 파일 확보 | HEAD뿐 아니라 미커밋·미추적 구현과 `.meta` 포함 여부 확인. 보고서/설정 부록만으로 실행 소스 전체가 전달되는 것은 아님 |
| 2 | Core 변경 충돌 | A의 실제 최신 Core와 9절 목록 비교. B의 Core 추가분을 누락하거나 A 소스를 일괄 덮어쓰지 않음 |
| 3 | 단일 실행 권위 | ShiftSession 유지/확장 또는 A 시스템으로 어댑터 통합 방식을 결정. 시간·주문·정산의 중복 실행 방지 |
| 4 | 데이터 소스 | JSON과 CSV/SO를 어느 기준으로 통합할지 결정. 현재 판정 배율 상수와 저장 config 비교 방식 포함 |
| 5 | 사망·Day 진행 | 기절 정산/실제 사망/루프/Day 2–6/탈출 해금을 구분해 플레이에 연결 |
| 6 | 저장 확장 | schema 2 유지/마이그레이션, 기존 정적 도구·상점·가구·인형 상태의 추가 저장 범위 합의 |
| 7 | 환경 동기화 | Unity/Packages/ProjectSettings/Assets Settings/Resources/asmdef/Input Actions를 함께 맞춤 |
| 8 | 회귀 검증 | 49 EditMode + 17 PlayMode 및 수동 Day 1 흐름, 이후 모바일 실기기 |

권장 전달 단위는 **현재 구현 전체를 보존한 소스 커밋/PR 또는 별도 소스 스냅샷 + 이 보고서**다. 이 보고서 작성 작업은 커밋·push·merge·외부 전송을 수행하지 않았다.

필수 소스 범위는 `Assets/`(모든 `.meta` 포함), `Packages/`, `ProjectSettings/`, `tools/`, `docs/CORE_API.md`와 관련 인계 문서다. `Library/Temp/Logs/UserSettings`는 빌드 캐시/개인 상태이므로 소스 동기화와 구분하고, 검증 근거는 아래 작은 부록으로 공유한다. 현재 신규 씬/Shift 코드/Resources/테스트/tools가 미추적 상태라는 점을 특히 확인한다.

## 14. 미완료·보류 범위

- **플레이 콘텐츠:** Day 2–6, 문어 의뢰, 일자별 난이도/이벤트, 실제 탈출 조건과 엔딩 도달.
- **기존 정적 Core 통합:** OrderSystem 템플릿 생성, DollRuleSystem 날짜별 초기화, AnomalySystem 풀/발생, TimeService 실제 시간 환산, ShopSystem 효과/패시브 등의 TODO.
- **상점/가구:** 구매·배치·아이템 효과가 현재 Day 1 실행 루프에 완전히 연결된 상태가 아님.
- **아트/사운드:** 최종 3D 인형/방/사망 컷신/로딩 아트/최종 음원 교체. 현재 일러스트와 절차적 3D/합성음의 수준을 구분.
- **관찰 연출:** 현재 구현된 편지 체크칸/봉제선/단추/자세/카메라 불일치 외, 창밖 집 이동·창문 실루엣 등은 미포함.
- **모바일/배포:** SDK/NDK 환경 확정, Android 실기기 빌드·입력·진동·성능 검증, iOS 환경/서명/네이티브 햅틱, 실제 컷신 에셋 재생 검증.
- **외부 서비스:** Firebase/스토어 업로드/계정 준비 완료 근거 없음. 패키지 존재나 개발용 빌드 메뉴로 완료를 판단하지 않음.
- **합의/형상관리:** A/B 최종 API·데이터 소스 합의, 현재 미커밋 구현의 전달 및 A 최신 작업과 충돌 해결.

전체 프로젝트의 객관적인 백분율을 계산할 승인된 작업 목록/가중치가 없으므로 임의의 “전체 완성도 80%” 같은 수치는 제시하지 않는다. **Day 1 인터랙션 및 W5 화면·저장 범위 구현/데스크톱 회귀 검증 완료, 다일차·최종 콘텐츠·모바일 출시 검증은 남음**으로 공유하는 것이 정확하다.

## 15. 시스템 A AI 에이전트에게 전달할 컨텍스트

아래 블록은 담당자가 같은 소스를 확보한 뒤 A 에이전트에게 전달할 수 있는 작업 컨텍스트다.

```text
프로젝트: doll-repair-shop. DEV-B의 2026-09-30 로컬 인계 상태를 검토한다.
Unity 6000.3.24f1 / URP 17.3.0 / Input System 1.20.0 / UGUI 2.0.0.
앱 버전 0.2.0, Android code 2, schema 2, 가로 16:9, UI 1600x900.
B 브랜치 Dev-B-interaction, 기준 HEAD b1f0fef7885c4500b0d44522044b851e657384e4.
중요: 이 HEAD에는 현재 구현 전체가 없다. 보고서 전 35 modified + 154 untracked.
먼저 인계 파일 목록/해시와 수신 소스를 비교하고, 없는 파일을 추정 생성하지 말 것.

우선 읽기:
docs/DEV-B_SYSTEM-A_HANDOFF_2026-09-30.md
docs/CORE_API.md
Assets/_Project/Scripts/Core/Shift/{ShiftTypes,ShiftSession,ShiftCheckpoint}.cs
Assets/_Project/Scripts/Core/Save/{SaveSchema,SaveSystem}.cs
Assets/_Project/Scripts/View/DevBDemoBootstrap.cs
Assets/_Project/Scripts/View/Shift/NightShiftController.cs 및 partial 파일
Assets/_Project/Scripts/View/Flow/GameFlowController.cs 및 화면 파일
Assets/_Project/Resources/W3ShiftConfig.json

현재 Shop_Main의 권위 상태는 ShiftSession이다.
정적 OrderSystem/DayFlow/AnomalySystem을 동시에 시작하거나 보상을 중복 지급하지 말 것.
Advance는 NightShiftController 한 곳에서 호출. 실제 지급은 Place 성공 시 1회.
Core는 규칙/상태, View는 입력/표시. 씬은 DEV-B 소유. 기존 GUID/.meta 보존.
B의 Core 변경을 먼저 A 최신 Core와 대조하고 공통 API를 확인할 것.
초기 세로 문서보다 실제 가로 설정이 최신. 7종 템플릿/9건/6슬롯/300초.
현재 영업 데이터는 JSON, 단서는 CSV→Resources SO. 데이터 경로를 혼동하지 말 것.
노트/CCTV/검사 중 시간 흐름, 일시정지 중 시간/입력 멈춤을 유지할 것.
Day 1 정산/3회 기절은 탈출 엔딩이나 실제 사망과 다르다.
W5 저장은 현재 Shift 스냅샷 중심이며 모든 기존 상점/도구 상태의 완전 저장이 아니다.
Day 2–6, 문어 의뢰, 실제 컷신, 모바일 실기기는 완료로 기록하지 말 것.

최신 보관 검증: 2026-09-29 EditMode 49/49, PlayMode 17/17 Passed.
2026-09-30 현재 Assets/Packages/ProjectSettings 341개가 그 검증 복사본과 동일.
병합 후 tools/Test-W5.ps1 및 실제 Day 1 흐름으로 회귀를 확인할 것.
API/데이터 정책을 바꾸면 Core, View, 저장 호환성, CORE_API 문서를 함께 검토할 것.
```

## 16. 부록과 화면 참고

| 파일 | 용도 |
|---|---|
| [settings-snapshot.json](handoff/2026-09-30/settings-snapshot.json) | 전체 ProjectSettings/Packages, 렌더 자산, 런타임 설정/CSV/SO/믹서/입력/asmdef/임포트 메타 등 원문과 SHA-256 |
| [file-manifest.csv](handoff/2026-09-30/file-manifest.csv) | 조사 대상 파일별 Git 상태·바이트 크기·SHA-256·검증 복사본 일치 여부 |
| [git-status.txt](handoff/2026-09-30/git-status.txt) | 보고서 생성 전 Git 상태 189개 파일 |
| [verification.json](handoff/2026-09-30/verification.json) | 테스트 결과/케이스 및 현재 파일 대조 근거 |
| [w5-EditMode.xml](handoff/2026-09-30/w5-EditMode.xml) | 최신 EditMode 원본 결과 사본 |
| [w5-PlayMode.xml](handoff/2026-09-30/w5-PlayMode.xml) | 최신 PlayMode 원본 결과 사본 |

다음 이미지는 기존 작업에서 보관한 화면 미리보기이며 이번 보고서 작성 중 새로 캡처한 것이 아니다. 마지막 입력/체크리스트 보완의 모든 상태를 이 정지 화면만으로 확인할 수는 없다.

![동화책 작업실 화면](previews/storybook-workshop.png)

![W5 타이틀 화면](previews/w5-title.png)

![W5 단서 노트 화면](previews/w5-notebook.png)

기존 상세 기록: [W1](DEV-B_W1_STATUS.md), [W2](DEV-B_W2_STATUS.md), [W3](DEV-B_W3_HANDOFF.md), [W4](DEV-B_W4_INTERACTIONS.md), [동화책 UI](STORYBOOK_UI.md), [W5](DEV-B_W5_INTERACTIONS.md), [9/29 인터랙션 감사](W5_INTERACTION_AUDIT.md).
