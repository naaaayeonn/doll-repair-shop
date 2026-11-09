# Drive 인형 모델 적용 — 2026-10-11 반입 / 2026-10-12 검증

원본: 사용자가 지정한 [Drive 폴더](https://drive.google.com/drive/folders/1l8vOBJGsg6qVPs8STrYVaLPu4bzF9o-y)의 `3d MODEL`.

## 게임에서 확인

Unity에서 `Assets/Scenes/Boot.unity` 또는 `Title.unity`를 열고 새 게임을 시작한다.

- 의뢰 순서: 토끼 → 곰 → 토끼 → 개구리 → 토끼 → 양 → 다람쥐. 기존 7개 템플릿의 ID·순서·수선 단계·가격·시간을 유지했다. 의뢰를 거절하면 다음 종류를 바로 확인할 수 있다.
- **인형 살펴보기**에서 실제 모델을 회전·확대할 수 있다. 한 바퀴 관찰 단서, 수선 완료 후 검사, 저장 후 이어하기를 유지한다.
- 수선해서 진열하면 **CCTV 진열실/현관**에도 해당 종류의 실제 3D 모델이 표시된다.
- 작업실·주문서·진열대·노트·책상 CCTV의 2D 초상은 같은 모델에서 렌더한 투명 이미지를 사용한다.
- 검사 창의 크기와 가로·세로 비율이 바뀌어도 모델 비율을 유지하며, 여러 인형이 동시에 현관에 접근할 때 행별 간격을 유지한다.

## 원본과 생성 에셋

- `Assets/_Project/Art/DriveDolls/Source/`: 다운로드한 GLB 5개와 Drive 파일 ID·수정 시각 기록. OBJ/MTL은 동일 모델의 대체 형식이므로 중복 임포트하지 않는다.
- `Assets/_Project/Art/DriveDolls/Generated/`: Unity Mesh와 재질. GLB에 포함된 색상, metallic/roughness, 양면 설정, 양·다람쥐의 vertex color를 반영한다.
- `Assets/_Project/Resources/DollModels/Drive/`: Rabbit, Bear, Frog, Squirrel, Sheep 프리팹. 원본의 공통 노드 이름 `teddy_bear` 아래에서 종류별 메시를 추출한다.
- `Assets/_Project/Resources/DollPortraits/`: Unity에서 정면으로 렌더한 512px 투명 초상 5개.
- 원본의 솜 주머니·핀 바구니·실패·바늘은 `RepairSupplies.prefab`로 별도 보관한다. 인형 검사와 CCTV의 크기 계산에는 포함하지 않는다.

Unity 메뉴 **Doll Shop > 3D > Rebuild Drive Doll Models**로 다시 생성한다. 배치 메서드는 `DollShop.Editor.DriveDollModelImporter.Rebuild`다. 기존 에셋의 GUID를 유지하며 AssetRegistry의 5종 canonical 키와 `VAR_*_01` 키도 연결한다. 다른 레지스트리 항목은 보존한다.

추가 런타임 패키지나 Blender 설치 없이 편집기에서 정적 메시로 변환한다. 게임 실행 중에는 GLB를 파싱하지 않는다. glTF의 좌표계·삼각형 방향을 Unity에 맞추고, 검사 화면은 전체 bounds, CCTV는 발바닥과 높이 기준으로 배치한다. 재질 단위로 메시를 합쳐 렌더러 수를 줄였다. 커스텀 URP 셰이더는 vertex color를 지원하며 `KHR_materials_sheen`은 근사 표현이다.

## 저장과 제공 범위

- 기존 저장의 표시 정보(모델 종류·이름·의뢰 문구·사연)만 바뀌었으면 이어갈 수 있다. 템플릿 ID/순서, 수선 단계/행동, 가격, 시간 또는 게임 규칙이 달라진 저장은 계속 거절한다.
- 새 GLB는 종류별 **한 가지 정적 모습**이며 리그·애니메이션·손상/완료 별도 스냅샷이 없다. 따라서 새 인형은 수선 전후에 같은 모델을 사용한다. 기존 토끼 FBX 두 상태는 삭제하지 않고 fallback으로 보존한다.
- 새 3종도 현재 Shift의 관찰·이상행동·대응·수선·정산을 사용한다. 새 3종 전용 영구 단서표/노트 페이지는 추가하지 않았다.

## 검증

2026-10-12, Unity **6000.3.24f1**, Windows / URP / D3D11에서 확인했다.

- **EditMode 51/51 통과**: 기존 저장에서 새 모델·문구로 이어 수선/배치 가능, 가격·규칙·템플릿 순서 변경 저장은 거절. 결과: `Logs/drive-dolls-EditMode.xml`.
- **PlayMode 22/22 통과**: 5종 실제 메시·초상화, 회전/확대/한 바퀴 관찰, 검사창 비율 변경, 검사 씬 해제, 수선·정산·저장 이어하기, CCTV 재열기/세션 교체/반복 갱신 시 인스턴스 유지, 현관 모델 높이와 위치 중복 방지. 결과: `Logs/drive-dolls-PlayMode-final.xml`.
- 실제 렌더 확인: 원본 색·vertex color 무늬, 검은 눈·코, 초상화 전체 여백, 검사 화면의 모델 비율과 현관 배치. Windows 125% DPI에서도 전체 preview를 512px로 리샘플한다.
- GLB 5개 다운로드 크기 및 SHA-256 확인. 출처 manifest에 기록했다.

대표 화면: [작업실](previews/drive-dolls/workshop.png), [인형 살펴보기](previews/drive-dolls/inspect.png). 5종 검사 렌더: [토끼](previews/drive-dolls/rabbit-front.png), [곰](previews/drive-dolls/bear-front.png), [개구리](previews/drive-dolls/frog-front.png), [다람쥐](previews/drive-dolls/squirrel-front.png), [양](previews/drive-dolls/sheep-front.png).

재현 명령은 Unity 실행 파일에 `-batchmode -projectPath <프로젝트 경로> -runTests -testPlatform EditMode|PlayMode -testResults <결과 XML> -logFile <로그>`를 전달한다. EditMode는 `-nographics`, PlayMode 렌더 검증은 `-force-d3d11`을 사용한다. 모바일 실기기 성능 측정은 이번 검증에 포함하지 않았다.
