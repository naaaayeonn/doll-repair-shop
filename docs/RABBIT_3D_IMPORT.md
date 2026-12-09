# 토끼 3D 모델 연결

2026-10-11: 현재 게임은 새 Drive 5종의 토끼 모델을 우선 사용한다. 아래의 W2 FBX·재질·프리팹은 fallback으로 보존되어 있다. 최신 연결과 검증은 [DRIVE_3D_IMPORT.md](DRIVE_3D_IMPORT.md)를 참고한다.

원본: [Drive W2_Repair_v002](https://drive.google.com/drive/folders/15uvenpILA81sFu1riMw_p6W7ax6PBH8y), 2026-10-05 가져옴.

`Assets/_Project/Art/Rabbit/Source`에 손상·수선 완료 FBX 2개와 Albedo, Normal, Roughness, MetallicSmoothness PNG 원본을 보관한다. `.blend` 직접 참조나 Blender 설치 없이 Unity에서 FBX를 임포트한다.

## 게임 연결

- 토끼 의뢰의 **인형 살펴보기**: 접수 전에는 `Resources/DollModels/RabbitDamaged`, 모든 수선 단계가 끝나 진열을 기다릴 때에는 `RabbitRepaired`를 표시한다.
- 실제 FBX의 리그·스킨 메시·재질을 사용한다. 검사 화면의 회전·확대·전체 회전 관찰 단서 동작을 유지한다.
- 두 프리팹을 동시에 생성하지 않는다. 검사 종료 시 인스턴스와 렌더 텍스처를 정리한다.
- 포함된 RigCheck 클립은 점검용이므로 자동 재생하지 않는다.
- 모델 크기와 중심은 검사 화면에 맞춰 자동 조정한다. 원본 FBX의 미터 스케일과 리그는 유지한다.
- 이번 교체는 토끼 3D 검사 모델 대상이다. 곰의 임시 3D 모델과 작업실·진열실·노트의 2D 초상은 기존 표현을 사용한다.

## 재질과 재생성

Unity 메뉴 **Doll Shop > 3D > Rebuild Rabbit Models**로 공유 URP Lit 재질 7개와 프리팹 2개를 다시 생성한다. 기존 에셋 GUID는 유지한다.

- `M_Rabbit_Fabric_Game`: Albedo → Base Map, Normal → Normal Map, MetallicSmoothness → Metallic Map. Smoothness는 Metallic Alpha, 배율 1.
- Albedo만 sRGB. Normal은 Normal Map으로, Roughness/MetallicSmoothness는 선형 데이터로 임포트한다.
- 별도 Roughness는 원본으로 보관하고, URP에서는 제공된 MetallicSmoothness의 alpha를 사용한다.
- 안쪽 천·겉천·솜·실·장식 단추·검정 눈은 원본 FBX의 상수 색과 거칠기를 반영한 재질이다.
- Generic 리그, Optimize Game Objects 해제. 리그와 메시 이름을 보존한다.

현재 게임의 토끼 의뢰 종류(귀·등·팔 등)와 원본 모델의 세부 손상 부위(솔기·장식 단추·꼬리)는 일대일 대응하지 않는다. 요청한 두 스냅샷을 사용해 수선 전/전체 완료 시점을 전환하며, 부위별 중간 수선 애니메이션은 추가하지 않았다.

## 검증

Unity 검증 결과와 화면 캡처는 작업 완료 후 아래에 기록한다.
