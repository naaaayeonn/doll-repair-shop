# 3D 인형 표면 수선 — 2026-10-18

이 문서는 [1단계 작업대 기록](3D_REPAIR_STAGE1.md)에 이어 실제 표면 조작과 기존 주문 진행을 연결한 구현을 설명한다. 기존 가로형 **1600×900**, 주문서·노트·CCTV·진열·정산 흐름을 유지한다. 수선의 기본 입력은 실제 3D 모델 표면으로 전환했다.

## 현재 화면과 진행

1. `Boot` 또는 `Title`에서 새 게임이나 이어하기로 `Shop_Main`에 들어간다.
2. 편지와 인형을 살펴보고 의뢰를 접수한다. 준비 단계가 있으면 준비 버튼을 누른다. 바로 단추나 가위 작업을 시작하는 의뢰는 접수 직후 작업대가 열린다.
3. 첫 조작 단계에서 **3D 수선 작업대**가 자동으로 열린다. 중앙에는 실제 인형 모델, 오른쪽에는 도구상자, 아래에는 방향·크기 버튼과 진행률이 보인다. 상단 시간·경고는 계속 표시된다.
4. 도구를 선택한 뒤 밝게 표시된 인형 표면을 직접 누르고 끌어 작업한다. 각 작업을 마치면 같은 작업대에서 다음 조작 단계로 넘어간다. 준비 단계가 이어지면 수선실로 돌아간다.
5. 모든 단계를 마치면 작업대가 닫히고 기존의 `ReadyToPlace` 상태가 된다. 진열실의 빈 칸에 배치하면 기존 규칙에 따라 수선료가 지급된다.

기존 2D 미니게임 오브젝트는 기존 UI 아트 연결의 호환성을 위해 비활성 상태로 남아 있다. 기본 게임에서 실행하거나 결과를 제출하지 않는다. 의뢰 검토 중에는 **3D 작업대**, 작업 도중 나왔다면 **3D 수선 이어하기**로 다시 열 수 있다.

실제 Unity 1600×900 캡처: [작업대 전체](previews/repair-surface-workbench.png), [바늘로 수선하는 확대 화면](previews/repair-surface-needle-closeup.png), [단추를 고정한 뒤 다음 단계](previews/repair-surface-buttons.png).

## 조작

| 작업 / 버튼 | 조작과 결과 |
|---|---|
| 바늘 · 실 / SEAM | 밝은 시작점을 누른 뒤 다음 점을 따라 지그재그로 드래그한다. 표면에 실과 스티치가 생기고 벌어진 솔기 표시가 닫힌다. |
| 단추 / BUTTON | 밝은 부착 지점 위를 1.2초 동안 누른다. 각 지점을 고정하면 단추가 표면에 붙는다. |
| 가위 / CUT | 밝은 실밥에서 시작해 가로질러 짧게 드래그한다. 처리한 실밥 표시가 제거된다. |
| 수선 부위 확대 / 전체보기 | 현재 작업 지점을 가까이 보거나 인형 전체를 보는 화면으로 전환한다. |
| ◀ ▶ ▲ ▼ | 고정 작업대 위에서 인형만 90°씩 회전한다. 확대 중에 방향 버튼을 누르면 전체보기로 돌아간다. 뒤쪽으로 돌아간 지점은 정면으로 돌려야 다시 작업할 수 있다. |
| 정면 복귀 / − / + | 초기 자세로 돌아가거나 화면 안에서 인형 크기를 조절한다. |
| 수선실로 × | 현재 작업을 잠시 닫는다. CCTV·노트·방 이동은 수선실에서 이용한다. |
| Ⅱ | 시간과 수선 입력을 일시정지한다. 재개 후에는 표면을 다시 눌러 작업한다. |

도구가 다르거나 인형 표면 밖을 누르면 작업은 진행되지 않는다. 회전 중에는 새 수선 드래그를 시작할 수 없으며, 수선 드래그 중에는 회전·크기·도구 변경을 잠근다. 표면에서 벗어나거나 먼 지점을 한 번에 건너뛰면 정확도가 낮아질 수 있다. 허용 정확도와 성공 여부는 기존 Core 규칙이 판정한다. 수선 중에도 영업시간과 다른 인형의 사건은 진행된다.

## 기존 모델 파일 사용

이번 연결은 저장소에 있던 모델을 그대로 사용한다. 로컬 프로젝트에는 **`.blend` 원본이 없다**. Blender에서 편집할 원본 파일을 새로 만들거나 Blender를 실행한 작업으로 기록하지 않는다.

- 기본 모델: `Assets/_Project/Art/DriveDolls/Source/`의 `bunny_repair.glb`, `teddy_bear_repair.glb`, `frog_repair.glb`, `sheep_repair.glb`, `squirrel_repair.glb`.
- 게임 프리팹: `Assets/_Project/Resources/DollModels/Drive/{Rabbit,Bear,Frog,Sheep,Squirrel}.prefab`. 기존 `AssetRegistry` 매핑과 `DollModelLibrary`를 사용한다.
- 보존된 대체 토끼: `Assets/_Project/Art/Rabbit/Source/Doll_Rabbit_Repair_Damaged.fbx`, `Doll_Rabbit_Repair_Repaired.fbx`와 기존 재질·텍스처.
- GLB는 기존 에디터 importer가 Unity 메시·재질로 변환한 에셋을 사용한다. 게임 중 GLB를 다시 파싱하거나 모델을 다운로드하지 않는다.

출처와 반입 과정은 [Drive 모델 반입 기록](DRIVE_3D_IMPORT.md), [기존 토끼 FBX 기록](RABBIT_3D_IMPORT.md)에 남아 있다. 등록된 모델이 없으면 작업대가 오류 안내를 표시한다.

현재 수선 지점은 인형의 실제 메시 위에 Raycast로 투영한다. 모델별 수작업 앵커가 제공되지 않아 다섯 인형에 공통으로 적용하는 몸통 기준 경로를 사용하며, 편지에 적힌 귀·등·눈 등의 해부학적 부위와 아직 일대일 대응하지 않는다. 스티치·단추·실밥·손도구 표시는 모델에 붙는 런타임 3D 메시다. 원본 GLB의 정적 몸체 자체를 찢거나 봉제해 변형하는 천 시뮬레이션, 손·손가락 리그 애니메이션은 이번 범위에 포함하지 않는다.

## 닫기·재열기와 저장

같은 플레이 세션에서 작업대를 닫았다가 열면 **같은 주문 ID와 단계의 진행률·정확도·완료 지점**을 복원한다. 같은 의뢰에서 앞서 완료한 표면 작업의 기록도 다시 그려, 다음 단계에서 이전 스티치·부착 단추 등의 결과를 볼 수 있다. 작업대를 닫는 동안 모델, 표면 콜라이더, 렌더 텍스처와 임시 작업 씬을 정리하고, 다시 열 때 표면 표시를 복원한다. 닫힌 작업대는 매번 자동으로 다시 열리지 않는다. 방 이동이나 CCTV 확인 뒤에는 **3D 수선 이어하기**를 누른다.

기존 체크포인트 형식은 변경하지 않았다. **앱 종료·타이틀 복귀·씬 재생성 후 이어하기는 Core가 저장한 완료 단계부터 복원한다.** 아직 끝내지 않은 한 단계 안의 개별 스티치·단추 누름 시간·실밥 진행은 디스크 저장 대상이 아니므로 해당 단계부터 다시 작업한다. 전체 주문, 이미 마친 단계, 가격·시간·정산·진열 상태는 기존 저장 계약을 따른다.

## 연결과 책임

`SurfaceRepairInteraction`은 화면 포인터를 실제 메시의 표면 좌표로 바꾸고 도구별 작업·진행·정확도를 계산한다. `RepairWorkbenchPanel`은 주문과 단계 키를 붙인 완료 이벤트를 보낸다. `NightShiftController`가 현재 주문·단계·방·일시정지·중복 호출을 확인한 뒤 **`ShiftSession.CompleteRepairStep(orderId, step, accuracy)`만 호출**한다. Core의 `OnChanged` 이벤트로 다음 작업과 `ReadyToPlace` 화면을 갱신한다.

| 파일 | 변경 역할 |
|---|---|
| `Scripts/View/Inspect/SurfaceRepairInteraction.cs` | 실제 메시 표면 판정, SEAM/BUTTON/CUT 입력, 진행 보존, 도구/회전 잠금 연동. |
| `Scripts/View/Inspect/SurfaceRepairVisuals.cs` | 표면에 붙는 수선 지점·솔기·스티치·단추·실밥·도구 표시. |
| `Scripts/View/Inspect/RepairWorkbenchPanel.cs` | 작업 안내·진행률·완료 이벤트, 부위 확대/전체보기, 닫기/재열기 상태와 완료 표면 기록 복원. |
| `Scripts/View/Inspect/DollInspector3D.cs` | 작업대용 1280×768 렌더 텍스처, 수선 부위 확대, 전체보기 복귀, 커팅 매트와 기존 `RepairSupplies` 프리팹 배치. |
| `Scripts/View/Shift/NightShiftWorkbench.cs` | 현재 의뢰를 작업대에 연결하고 완료 결과를 기존 Core에 제출. |
| `Scripts/View/Shift/NightShiftRepair.cs` | 조작 단계의 기본 진입을 3D로 변경하고 기존 2D 결과 경로를 비활성화. |
| `Scripts/View/Shift/NightShiftController.cs`, `NightShiftLayout.cs` | 이벤트 정리와 현재 조작 방식에 맞춘 게임 안내. |
| `Assets/Tests/PlayMode/` | 실제 표면 입력 및 기존 게임 흐름과의 연결 검증. |

표의 `Scripts/`는 `Assets/_Project/Scripts/`를 뜻한다. Core·저장 스키마·가격·영업시간·프로젝트 화면 방향을 새 규칙으로 바꾸지 않는다. 수선 완료 이벤트에서 수입을 직접 지급하거나 별도로 시간을 차감하지 않는다.

## Unity 실행과 확인

1. Unity **6000.3.24f1**에서 이 프로젝트를 연다.
2. `Assets/Scenes/Boot.unity` 또는 `Title.unity`를 열고 Play → 새 게임을 시작한다. Game View는 1600×900으로 확인한다.
3. 토끼 의뢰를 접수하고 준비 버튼을 누른다. 작업대에서 바늘 · 실을 골라 밝은 점부터 수선한다.
4. 일부만 수선하고 작업대를 닫아 CCTV를 확인한 뒤 다시 연다. 같은 단계 진행이 남아 있어야 한다.
5. 끝까지 수선하고 진열실에 배치한다. 이후 곰의 단추, 토끼의 가위 작업과 다음 봉합 단계를 확인한다.
6. **수선 부위 확대 / 전체보기**로 작업 지점을 가까이 보고, 방향 버튼을 눌렀을 때 전체보기로 돌아가는지 확인한다. 앞 단계 결과가 남은 상태에서 작업대를 닫았다 열어 완료 표면 표시도 복원되는지 확인한다.
7. 일시정지·재개, 경고 확인, 회전 후 복귀, 잘못된 도구, 뒷면/표면 밖 클릭을 확인한다. 타이틀 저장·이어하기는 위의 완료 단계 저장 범위를 따른다.

Test Runner의 EditMode/PlayMode로 기존 테스트와 표면 수선 테스트를 실행한다. 배치 실행 시 이미 이 프로젝트를 연 Unity 에디터와 동시에 실행하지 않는다.

```powershell
$editorPath = 'D:\인형수선소_게임\6000.3.24f1\Editor\Unity.exe'
$projectPath = 'D:\UnityProjects\doll-repair-shop'
foreach ($platform in @('EditMode', 'PlayMode')) {
    $outputBase = Join-Path $projectPath ('Logs/surface-repair-' + $platform)
    $arguments = @('-batchmode', '-projectPath', $projectPath,
        '-runTests', '-testPlatform', $platform, '-testResults', ($outputBase + '.xml'),
        '-logFile', ($outputBase + '.log'))
    if ($platform -eq 'EditMode') { $arguments += '-nographics' }
    else { $arguments += '-force-d3d11' }
    $process = Start-Process -FilePath $editorPath -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
    if ($process.ExitCode -ne 0) { throw "$platform 테스트 실패: $outputBase.log" }
}
```

## 검증 결과

Unity **6000.3.24f1 / Windows / URP / Direct3D 11**에서 컴파일과 실행 테스트를 검증했다. 초기 제한된 환경에서 라이선스가 초기화되지 않아 패키지가 누락됐으나 정상 사용자 환경에서 복구했다. 첫 PlayMode 실행에서 발견한 단추 누름 중 씬 종료 시의 파괴된 오브젝트 참조 오류를 수정하고, 재현 테스트를 추가한 최종 전체 실행이 통과했다.

별도의 모델 기하 검사에서는 5종 모델의 SEAM 14개·BUTTON 2개·CUT 4개씩, 총 **100/100개 앵커**의 표면 투영을 확인했다. 이는 앵커의 기하 검사 결과이며 Unity 런타임 입력·렌더링·게임 진행 검증을 대신하지 않는다.

| 항목 | 상태 |
|---|---|
| Unity C# 컴파일 | Unity 6000.3.24f1에서 오류 없이 완료. |
| EditMode | **51/51 통과**. [결과 XML](validation/2026-10-18/surface-repair-EditMode.xml). |
| PlayMode / 실제 표면 수선 / 기존 흐름 | **31/31 통과**. [최종 결과 XML](validation/2026-10-18/surface-repair-final-PlayMode.xml). 다섯 모델의 세 작업, 실제 화면 좌표 → 표면 판정, 뒷면·잘못된 도구 차단, 회전/일시정지 잠금, 부분 진행 복원, 의뢰 단계 전환·진열·보상·저장 복원 포함. |
| 씬 종료 / 리소스 해제 | 누르는 도중 타이틀로 직접 전환하는 회귀 테스트 통과. 런타임 수선 씬·렌더 텍스처 해제 및 예외 없음 확인. |
| 1600×900 실제 화면 | 토끼 바느질 전체/확대, 곰 단추 부착, 가위 작업 전후 캡처를 육안 확인. 안내·도구상자·진행률의 겹침 없음. `Logs/SurfaceRepairScreens/` 및 위 미리보기 링크. 다섯 모델은 런타임 표면·가시성 테스트로 확인. |
| Android 실기기 터치·성능·빌드 | 미검증 |
