# W2 토끼 수선 상태 v002

2026-09-19 · Blender 4.5.10 LTS · Unity 실행 미검증.

## 파일 선택

- `Doll_Rabbit_RepairKit.fbx`: 공통 13개 메시 + 상태 6개 + 본 13개. 실제 수선 전환용.
- `Doll_Rabbit_Repair_Repaired.fbx`: 전 부위 수선 후만 포함한 확인용 스냅샷. 7,582 tri.
- `Doll_Rabbit_Repair_Damaged.fbx`: 전 부위 수선 전만 포함한 확인용 스냅샷. 7,584 tri.
- `repair_states.json`: 정확한 메시 이름, 부위 위치, 기본 상태와 예산.
- `DollRepairStateSwitcher.cs`: Kit 루트 인스턴스에 붙일 전환 보조 코드. Unity 컴파일/실행은 아직 검증하지 않음.

**Kit의 양쪽 상태를 동시에 표시하면 안 됩니다.** FBX 가시성은 엔진 반입 시 보장되지 않습니다. Kit 전체는 8,077 tri지만, 부위마다 하나만 표시하면 모든 8가지 조합이 8,000 tri 이내이며 최대 7,772 tri입니다. 숨긴 메시도 메모리에는 남고, 드로콜/스키닝 비용은 별도 실기기 측정이 필요합니다.

## 전환

| 부위 | 수선 전 | 수선 후 |
|---|---|---|
| 솔기 | Repair_Seam_Damaged | Repair_Seam_Repaired |
| 단추 | Repair_Button_Damaged | Repair_Button_Repaired |
| 꼬리 | Repair_Tail_Damaged | Repair_Tail_Repaired |

공통 메시와 리그는 항상 유지합니다. 여섯 메시를 새 위치로 옮기지 마세요. 같은 캐릭터 원점과 본 가중치를 사용합니다. 각 행에서 한 Renderer만 활성화합니다.

Unity에서는 Generic 리그, Optimize Game Objects 해제 상태로 먼저 검사하세요. Kit 인스턴스 루트에 보조 스크립트를 붙이고 Play하거나 컴포넌트 메뉴의 `Apply Repair States`를 실행합니다. 기본값은 모두 수선 후입니다. 미니게임 완료 시 `SetSeamRepaired(true)` / `SetButtonRepaired(true)` / `SetTailRepaired(true)`를 호출합니다. Inspector 값을 바꾼 뒤에는 다시 Apply를 실행합니다. 코드 적용 전 또는 컴포넌트 제거 후에는 수동으로 중복 표시 여부를 확인하세요.

스냅샷 FBX에는 반대 상태가 없으므로 전환 스크립트를 붙이지 마세요. 셋 중 하나만 장면에 반입하여 겹침을 피하세요.

## 스케일·재질

- m 단위, 높이 약 0.567m, 발밑 원점. FBX Forward -Z / Up Y, leaf bone 없음.
- `Anim_Rabbit_RigCheck` 간단 점검 클립 포함. 실제 미니게임 애니메이션 아님.
- 기존 1024 Albedo/Normal/Roughness/MetallicSmoothness를 재사용. Albedo만 sRGB, Normal은 Normal Map, 나머지는 선형 데이터.
- URP Lit: Albedo → Base Map, Normal → Normal Map, MetallicSmoothness → Metallic Map, Smoothness Source → Metallic Alpha. Metallic=0, Smoothness 배율=1부터 확인.
- 추가 안쪽 천·솜·실·단추는 상수 색 PBR 재질입니다. FBX 변환 후 렌더 파이프라인에 맞게 재질을 다시 연결할 수 있습니다. 기존 상세 벨벳/기모 셰이더와 동일한 표현을 보장하지 않습니다.
- 단추 위치는 사용자 선택으로 **몸통 앞의 작은 장식 단추**로 확정했습니다. 기존 검정 눈은 유지합니다.

Blender 재반입: Kit 19메시/8,077 tri, 스냅샷 각각 16메시/위 예산, 본 13개와 클립 확인. Unity 실제 전환·확대·텍스처·성능 검증은 별도입니다.

