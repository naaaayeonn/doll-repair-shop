# 3D 수선 작업대 — 1단계

> 2026-10-16 후속 구현: 실제 3D 표면 수선과 주문 진행 연결은 [3D_SURFACE_REPAIR.md](3D_SURFACE_REPAIR.md)를 참고한다. 아래 내용과 검증 수치는 2026-10-14의 관찰·도구 준비 단계에 대한 역사적 기록이며, 현재 수선 기능의 상태를 설명하지 않는다.

2026-10-14. 요청 후 추가 지시에 따라 **기존 가로형 1600×900**을 유지한다. 이번 구현 범위는 실제 모델 표시, 고정 작업대, 방향 조작, 도구상자 및 기존 화면 연결이다. SEAM/BUTTON/CUT의 3D 표면 작업은 아직 구현하지 않았다.

## 저장소 분석과 기존 구현과의 차이

| 확인 항목 | 실제 저장소 상태 / 이번 결정 |
|---|---|
| Unity / 렌더링 | `ProjectVersion.txt`: 6000.3.24f1. URP 17.3.0. Mobile / PC 품질별 RPAsset 사용, Android는 Mobile 품질. 설정 변경 없음. |
| 입력 / 화면 | Input System 1.20.0, `activeInputHandler: 1`, `InputSystemUIInputModule`. 현재 `NightShiftCanvas`는 1600×900, LandscapeLeft. 기존 `SafeAreaRoot` 안에 작업대를 배치한다. |
| 실제 게임 흐름 | Boot → Title → Shop_Main. `NightShiftController`가 `ShiftSession`을 생성/복원하고 `Advance`를 호출한다. 접수 → Prepare → SEAM/BUTTON/CUT → ReadyToPlace → Place. |
| 기존 미니게임 | `SeamMinigame`, `ButtonMinigame`, `CutMinigame` 모두 `MinigameBase` 상속. `Begin(OrderId)` / `Abort()` / `OnCompleted(RepairInput)` 계약. `NightShiftRepair.InteractiveRepairCompleted`가 `CompleteRepairStep(id, step, accuracy)` 호출. |
| Core 계약 | `OrderSystem.SubmitRepair`, `RepairInput(Accuracy, Seconds, Aborted)`, `TimeService`는 실제 존재하지만 Shop_Main의 수선 제출 계약은 **인스턴스 `ShiftSession.CompleteRepairStep`**이다. 두 경로를 동시에 호출하지 않는다. 지급은 `Place`에서 처리한다. |
| 3D 뷰어 | 기존 `DollInspector3D`의 프리팹 로딩, bounds 정규화, 카메라, 768×768 RenderTexture, layer 30 및 런타임 씬 해제를 재사용. 기존 살펴보기의 자유 드래그/휠/핀치와 한 바퀴 관찰 이벤트는 유지한다. |
| 의존성 | `DollShop.View` → `DollShop.Core`, uGUI/Input System/URP. Core → View 참조 추가 없음. asmdef 변경 없음. |
| 모델 매핑 | `Resources/AssetRegistry.asset`의 canonical 및 `VAR_*_01` 키 → 실제 프리팹. 레지스트리 우선, 기존 `DollModelLibrary` fallback 사용. 작업대에서 실제 모델이 없으면 실패 메시지를 표시하고 닫는다. |
| 기존 UI 재사용 | `ShopUi`, `SafeAreaRoot`, `DesignUiAssets`의 바늘·실·가위·단추 이미지, `AudioService`의 tap SFX, `Haptics` 사용. 기존 씬/프리팹 재생성 없음. |
| 이동 / CCTV | 기존 W5의 **2D 수선 중** 이동/CCTV는 진행 상태를 보존하는 동작이다. 새 작업대가 열린 동안에만 이동·CCTV·주문 변경·기존 2D 입력을 막는다. 닫으면 기존 수선 진행이 이어진다. 영업 시간은 계속 흐른다. |

`CLAUDE.md`, `docs/CORE_API.md`, DEV-B W1~W5 기록, 2026-09-30 인계서, 모델 반입 문서를 확인했다. 원래 DEV-B 실행계획서 및 10주 실행계획서 첨부 원문은 저장소/제공 첨부에서 찾지 못했다. 과거 세로형 명세와 현재 가로형의 차이는 W3 인계서에도 기록되어 있다.

## 실제 모델 및 아트 준비 상태

- 사용 모델: `Assets/_Project/Resources/DollModels/Drive/{Rabbit,Bear,Frog,Squirrel,Sheep}.prefab`.
- 원본: `Assets/_Project/Art/DriveDolls/Source/*.glb` 5개. `.blend` 없음. `DriveDollModelImporter`가 에디터에서 Unity Mesh/URP 재질로 변환하므로 런타임 GLB 파싱은 없다.
- 변환 프리팹은 재질별로 합쳐진 **단일 정적 상태**이다. 현재 단계에서 수선 전/후 상태가 달라진다고 표시하지 않는다. 원본 GLB에는 몸통/머리/어깨/팔/다리 등 부위 노드가 있으나 현 importer가 재질별로 합친다.
- 기존 `Rabbit/Source`에는 `Doll_Rabbit_Repair_Damaged.fbx`, `Doll_Rabbit_Repair_Repaired.fbx`와 Albedo/Normal/Roughness/MetallicSmoothness 텍스처가 보존되어 있다. 손상/복구 부위 이름은 존재하지만, 원본 README에 언급된 RepairKit FBX·`repair_states.json`·상태 전환 스크립트는 없다.
- 수선 경로 Anchor, 표면 법선, 대상 Collider, 단추 스냅 Anchor, 실밥별 상태 데이터는 정의되어 있지 않다. `docs/ANCHORS.md`는 TBD인 2D 배경 픽셀 앵커 문서이며 3D 수선 표면 정보가 아니다.
- `RepairSupplies.prefab`는 솜 주머니·핀 바구니·실패·바늘의 정적 모델이다. 관절이 있는 가위/바늘 애니메이션 모델은 없다. 이번 작업대에는 이를 추가 로딩하지 않는다.
- 작업대 받침은 런타임 Cube와 단색 URP 재질로 만든 임시 배경 소품이다. **인형 자체는 제공된 실제 메시**다. 아트 작업대가 준비되면 `CreateWorktable()`의 받침만 프리팹으로 교체하면 된다.

현재 생성 메시의 삼각형 수(전체 submesh indexCount / 3 합계):

| 인형 | 삼각형 | Renderer |
|---|---:|---:|
| Bear | 123,744 | 4 |
| Frog | 125,332 | 4 |
| Rabbit | 126,656 | 4 |
| Sheep | 157,024 | 7 |
| Squirrel | 128,116 | 6 |

이 예산으로 Android 60fps를 보장하지 않는다. 아트 LOD/감면과 실제 기기 프로파일링이 필요하다. 768² RT 1개, 현재 인형 1개, 기존 3개 조명만 작업대가 열려 있는 동안 유지한다. 작업대 닫기/비활성화/씬 종료 시 모델·RT·전용 생성 재질·런타임 씬을 해제한다.

## 변경 파일과 책임

모든 경로는 저장소 루트 기준이다. 기존 로컬 변경은 보존했으며 아래는 이번 작업의 범위다.

| 파일 | 변경 내용 |
|---|---|
| `Assets/_Project/Scripts/View/Inspect/DollInspector3D.cs` | 작업대 모드 추가. 고정 카메라/받침, 실제 모델만 로드, 구형 bounds 기반 전 방향 여백, RawImage 화면좌표 → 카메라 Ray 변환. 기존 살펴보기 모드 유지. |
| `Assets/_Project/Scripts/View/Inspect/DollRotationController.cs` + meta | 정수 직교 기저 24개 자세로 회전 목표를 계산. 고정 stage X/Y 축의 90° 입력 큐, 부드러운 보간, 정확한 최종 정렬, 정면 복귀, 입력 잠금. |
| `Assets/_Project/Scripts/View/Inspect/RepairToolboxUI.cs` + meta | 독립된 측면 영역, 닫힌 초기 상태, 슬라이드/뚜껑 애니메이션, 단일 도구 선택/표시, 닫아도 선택 유지, SFX/햅틱 연결. |
| `Assets/_Project/Scripts/View/Inspect/RepairWorkbenchPanel.cs` + meta | 1600×900 작업 화면, D-pad, 안전 범위 크기 조절, 일시정지, 시간/알림 표시, 작업대 세션 열기/닫기, 도구/회전/향후 드래그 입력 잠금 조율. Core 결과 제출 없음. |
| `Assets/_Project/Scripts/View/Shift/NightShiftWorkbench.cs` + meta | 레지스트리 조회, 현재 의뢰 인형으로 작업대 열기, 기존 화면으로 복귀, 시간/경고 메시지 전달 및 정신력 화면 효과 유지. |
| `Assets/_Project/Scripts/View/Shift/NightShiftLayout.cs` | 기존 빌드 과정에 작업대 화면/진입 버튼 연결. |
| `Assets/_Project/Scripts/View/Shift/NightShiftController.cs` | 새 모달을 입력 차단 대상에 포함. 이동/CCTV/살펴보기 중복 열기 방지, 종료/화면 전환 정리. |
| `Assets/_Project/Scripts/View/Shift/NightShiftRepair.cs` | 기존 일시정지/입력 가용성 갱신과 새 작업대를 연결. |
| `Assets/_Project/Scripts/View/Shift/NightShiftStorybook.cs` | 작업대 위에서 노트 중복 열기 차단. |
| `Assets/Tests/PlayMode/RepairWorkbenchPlayTests.cs` + meta | 실제 프리팹/6방향/고정 카메라/좌표 변환/연속 회전/입력 잠금/도구 선택/기존 진행 보존/해제 검증. |

Core, 저장 데이터, 주문 가격·시간·성공 판정, 모델 원본, 레지스트리, 기존 프리팹/씬, 프로젝트 방향/품질 설정은 이번 작업에서 수정하지 않았다.

런타임 계층:

```text
InspectionStage (고정)
├─ InspectionCamera (고정 → RenderTexture → WorkbenchDollRender)
├─ StudioLight × 3 (고정)
├─ Worktable (고정)
└─ Doll (회전/크기 Pivot, DollRotationController)
   └─ ImportedModel (bounds 정규화)
      └─ 실제 등록 프리팹

NightShiftCanvas / SafeArea / RepairWorkbench3D (고정 2D UI)
├─ WorkbenchDollRender
├─ WorkbenchToolbox
└─ WorkbenchNavigation
```

연속 회전은 동시에 하나의 애니메이션만 실행하며 대기 입력은 최대 16개다. 가득 차면 새 입력을 거절한다. 정면 복귀는 대기 입력을 비우고 identity로 보간한다. 수선 대상은 아직 생성하지 않으며 향후 대상/스티치/부착 부품은 실제 모델 하위 로컬 공간에 둔다. `CanBeginRepairDrag`와 `SetRepairDragActive`는 회전 중 드래그 시작 및 드래그 중 회전/도구 변경을 차단하기 위한 연결점이다.

## Unity Editor에서 확인

1. Unity 6000.3.24f1에서 `Assets/Scenes/Boot.unity` 또는 `Title.unity`를 열고 Play → 새 게임.
2. Game View를 1600×900으로 설정. 수선실 중앙의 **3D 작업대**를 누른다. 별도 씬 재생성/메뉴 실행/Inspector 수동 연결은 필요 없다.
3. 실제 토끼와 받침을 확인하고 좌/우/상/하를 반복한다. 정면·후면·좌측·우측·위·아래를 볼 수 있으며 카메라·받침·조명은 회전하지 않아야 한다. **정면 복귀**로 초기 자세로 돌아간다.
4. **도구상자 열기** → 바늘·실/단추/가위 선택 → 닫기. 선택 표시가 유지되는지 확인한다. 측면 영역이 3D 작업 영역과 겹치지 않아야 한다.
5. **수선실로**로 복귀한 뒤 의뢰 접수/Prepare/기존 수선을 진행한다. 일부 바느질 후 작업대를 열었다 닫아도 진행률이 유지되어야 한다. 기존 완료/진열 흐름은 기존 미니게임으로 수행한다.
6. 작업대가 열린 동안 이동/CCTV/노트는 차단된다. 상단 **Ⅱ**로 일시정지했다가 복귀하면 같은 인형/자세/도구가 유지되어야 한다. 앱 포커스 상실 시에도 입력이 멈춰야 한다. 상단 시간·알림 및 정신력 화면 효과가 가려지지 않아야 한다. 실제 터치·기기 Safe Area는 기기에서 별도 확인한다.
7. **인형 크기 − / +**는 Pivot의 크기만 바꾸며 75~100%의 전 방향 안전 범위로 제한된다. 정면 복귀는 100%로 되돌린다.

실제 Unity 렌더: [작업대와 열린 도구상자](previews/repair-workbench-stage1.png).

## 검증 결과

Unity **6000.3.24f1**, Windows, URP / D3D11에서 최종 소스를 검증했다.

| 검증 | 결과 / 근거 |
|---|---|
| 스크립트 컴파일 | C# 컴파일 오류 없음. 두 배치 실행 모두 종료 코드 0. |
| 전체 EditMode | **51/51 통과**, [결과 XML](../Logs/workbench-final-EditMode.xml). |
| 전체 PlayMode | **28/28 통과**, [결과 XML](../Logs/workbench-final-PlayMode.xml). 기존 주문/수선/진열, 저장 이어하기, 화면 전환, CCTV, 실제 모델 테스트 포함. |
| 새 작업대 테스트 | 전체 PlayMode에 `RepairWorkbenchPlayTests` 4개 포함. 5종 실제 메시, 6방향 및 2개 작업 영역 비율, 고정 카메라/받침, 연속·혼합축 회전과 정면 복귀, 로컬 Transform 유지, 레지스트리, 변환된 RawImage/UV Ray 좌표, 모델 누락 시 실패 처리 검증. |
| 입력 / 상태 | 도구상자 선택 유지, 회전·도구·드래그 잠금, UI 중심점 Raycast, 확대/축소, 일시정지/복귀, 시간/알림 및 정신력 효과 계층, 부분 진행된 기존 SEAM 보존, 이동/CCTV/주문 변경 차단, 닫기/재열기 및 RT/씬 해제 검증. |
| 화면 확인 | `Logs/WorkbenchScreens/closed-toolbox.png`, `open-toolbox.png`의 실제 1600×900 렌더를 육안 확인. 잘린 문구/버튼 겹침 없음. |

이 테스트는 Unity 포인터 이벤트와 UI Raycast를 사용한 에디터 검증이다. **Android 실기기의 터치/멀티터치/햅틱/Safe Area, 60fps·30fps 하한, Android 빌드는 미검증**이다. 앱 포커스 상실 경로는 기존 pause 연결을 코드에서 확인했으며 이번 신규 테스트는 명시적인 pause/resume을 실행했다. 3D 수선 전후 외형 변화·스티치·부품 부착은 2~3단계 범위로 아직 구현/검증하지 않았다.

재실행: Unity Test Runner에서 EditMode/PlayMode 전체를 실행하거나 아래 배치 명령을 사용한다. Unity Editor가 해당 프로젝트를 열고 있지 않은 상태에서 실행한다.

```powershell
$editorPath = 'D:\인형수선소_게임\6000.3.24f1\Editor\Unity.exe'
foreach ($platform in @('EditMode', 'PlayMode')) {
    $outputBase = 'D:\UnityProjects\doll-repair-shop\Logs\workbench-final-' + $platform
    $arguments = @('-batchmode', '-projectPath', 'D:\UnityProjects\doll-repair-shop',
        '-runTests', '-testPlatform', $platform, '-testResults', ($outputBase + '.xml'),
        '-logFile', ($outputBase + '.log'))
    if ($platform -eq 'EditMode') { $arguments += '-nographics' } else { $arguments += '-force-d3d11' }
    $process = Start-Process -FilePath $editorPath -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
    if ($process.ExitCode -ne 0) { throw "$platform 테스트 실패: $outputBase.log" }
}
```

새 테스트만 실행하려면 PlayMode 명령에 `-testFilter DollShop.PlayTests.RepairWorkbenchPlayTests`를 추가한다. 초기 제한된 환경에서는 라이선스 클라이언트가 초기화되지 않아 중단했고, 일반 사용자 환경에서 다시 실행한 위 최종 결과를 근거로 삼았다.

## 다음 단계에 필요한 작업

2단계는 아직 진행하지 않았다. 먼저 한 실제 인형(토끼 권장)의 **손상 부위와 수선 경로를 아트 기준으로 확정**해야 한다.

1. 원본 노드/본을 보존하는 프리팹 또는 별도 authoring wrapper를 준비하고, 경로 포인트·법선·표면 Collider·작업 종류/도구·손상/복구 오브젝트/블렌드셰이프를 명시한다. 이름/좌표/방향/미터 스케일을 실제 아트에서 검증한다.
2. 로컬 경로에 Ray hit을 매핑하고 바늘 동작·스티치·솔기 닫힘을 구현한다. 현재 ray 변환은 계산 기반만 제공하며 표면 판정을 수행하지 않는다.
3. `ShiftSession.CompleteRepairStep(orderId, step, accuracy)`에 성공 결과를 연결한다. Core에 중복 시간 차감이나 보상 로직을 만들지 않는다. 새로운 Core API는 이번 단계에 필요하지 않다.
4. 개별 스티치/부착 부품 상태를 앱 종료 후에도 저장해야 한다면 기존 체크포인트에는 그 계약이 없다. DEV-A와 별도로 부위 상태 저장 인터페이스를 합의해야 한다. 화면 내 회전으로 유지되는 로컬 Transform 상태와 저장 복원은 구분한다.
5. BUTTON 스냅/홀드, CUT 실밥별 제거, 3D 도구 애니메이션은 3단계 작업으로 남긴다.
