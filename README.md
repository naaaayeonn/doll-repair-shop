# doll-repair-shop

Unity 기반 **인형수선소 야간 알바**. 의뢰를 확인하고 실제 3D 인형을 수선한 뒤 진열하며, CCTV로 다른 인형의 이상 행동에 대응하는 게임입니다.

현재 완성 작업은 `Dev-B-interaction` 브랜치에 있습니다. 가로형 1600×900 화면을 사용합니다.

## 실행

1. Git LFS를 설치하고 이 브랜치를 내려받습니다. 기존 저장소라면 `git lfs pull`로 모델·이미지 원본을 받습니다.
2. Unity **6000.3.24f1**에서 프로젝트를 엽니다. 패키지와 에셋 임포트가 끝날 때까지 기다립니다.
3. `Assets/Scenes/Boot.unity`를 열고 Play → 새 게임 → 의뢰 접수 → 준비를 진행합니다.
4. 3D 작업대에서 바늘·실, 단추, 가위를 선택해 인형 표면을 직접 수선합니다. 회전과 수선 부위 확대를 사용할 수 있습니다.

## 포함된 기능

- 타이틀·설정·일시정지·저장/이어하기와 야간 영업 진행
- 주문서·노트·CCTV·진열·이상 행동 대응·정산
- 실제 토끼·곰·개구리·양·다람쥐 모델, 수선 도구와 디자인 UI
- 3D 표면 바느질, 단추 누름 고정, 실밥 자르기와 단계별 완료 처리
- 같은 플레이 중 작업대를 닫았다 열 때 부분 수선 진행 복원

![3D 인형 수선 작업대](docs/previews/repair-surface-workbench.png)

[3D 수선 조작·구현 범위](docs/3D_SURFACE_REPAIR.md) · [모델 반입 기록](docs/DRIVE_3D_IMPORT.md) · [에셋 출처와 라이선스](docs/LICENSES.md)

## 검증

Unity 6000.3.24f1 / Windows / URP에서 **EditMode 51/51**, **PlayMode 31/31** 통과했습니다. 다섯 인형의 표면 조작, 일시정지·단계 전환·진행 복원, 진열·보상, 수선 도중 씬 종료의 리소스 정리를 포함합니다.

- [EditMode 결과](docs/validation/2026-10-18/surface-repair-EditMode.xml)
- [PlayMode 최종 결과](docs/validation/2026-10-18/surface-repair-final-PlayMode.xml)

`Library`, `Temp`, `Logs`, 빌드 산출물은 저장소에서 제외합니다. Android 실기기 검증은 아직 진행하지 않았습니다.
