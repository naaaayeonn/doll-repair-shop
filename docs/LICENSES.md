# LICENSES.md — 사운드·폰트·에셋 라이선스 증빙

> 스토어 심사 대비. W6에 완성. 상업적 사용 가능 여부 필수 확인.

## 폰트
| 폰트명 | 출처 | 라이선스 | 상업 사용 | 확인자 |
|---|---|---|---|---|
| Noto Sans KR Regular | [notofonts/noto-cjk](https://github.com/notofonts/noto-cjk/tree/main/Sans/SubsetOTF/KR) | SIL Open Font License 1.1 | 허용, 라이선스 동봉 | 2026-09-25 |

폰트 파일과 원문 라이선스: `Assets/_Project/Resources/Fonts/`.
Windows의 맑은 고딕을 복사하거나 모바일 기본 폰트에 의존하지 않는다.

## 사운드
| 에셋명 | 출처 | 라이선스 | 확인자 |
|---|---|---|---|
| W3 임시 톤/앰비언스 | AudioService의 사인파 합성 코드 | 프로젝트 자체 생성, 외부 음원 없음 | 2026-09-25 |

## 3D/2D 에셋
| 에셋명 | 제작자 | 라이선스 | 확인자 |
|---|---|---|---|
| 전량 자체 제작 | ART-3D/2D | 자체 IP | |

W3 실행 화면의 임시 인형/작업대는 코드 기반 도형이다. 디자이너 시안 이미지는 레이아웃 참고로만 사용했다.

## 2026-09-27 동화책 화면 에셋

- `Assets/_Project/Resources/Storybook/workshop.png`, `rabbit.png`, `bear.png`: 내장 image_gen으로 생성한 배경 및 인형 일러스트. 기존 도형 인형의 메인 화면 표시를 대체함.
- 생성 프롬프트와 방식: 같은 폴더의 `GenerationPrompts.json`.
- 사용자 제공 시안은 분위기와 구도 참고로 사용했으며, 첨부 원본 이미지를 게임 리소스로 포함하지 않음.

## 2026-10-05 토끼 3D 원본

- 사용자가 지정한 [공유 Drive W2_Repair_v002](https://drive.google.com/drive/folders/15uvenpILA81sFu1riMw_p6W7ax6PBH8y)의 손상/수선 완료 FBX와 텍스처 4개를 가져옴.
- 원본과 파일 ID 기록: `Assets/_Project/Art/Rabbit/Source/`. 연결 설명: `docs/RABBIT_3D_IMPORT.md`.
- 원본 FBX를 변경하지 않고 Unity 임포트 설정과 URP 재질, 검사 화면용 프리팹을 추가함. 외부 에셋 스토어 자료는 사용하지 않음.

## 2026-10-11 Drive 인형 5종

- 사용자가 지정한 [공유 Drive](https://drive.google.com/drive/folders/1l8vOBJGsg6qVPs8STrYVaLPu4bzF9o-y)의 `3d MODEL`에서 토끼·곰·개구리·다람쥐·양 GLB를 가져옴.
- 원본 파일과 출처 기록: `Assets/_Project/Art/DriveDolls/Source/`. 연결 설명: `docs/DRIVE_3D_IMPORT.md`.
- Unity 프리팹·재질·초상화는 제공된 원본에서 변환·렌더한 결과이며, 외부 에셋 스토어 자료는 사용하지 않음. 원본의 별도 라이선스 문서는 폴더에서 확인되지 않았음.

## 2026-10-13 디자이너 FIG UI

- 사용자가 디자이너 시안으로 제공한 `봉제 인형 게임 UI - 분리 에셋.fig`의 원본 PNG를 직접 추출하여 적용함.
- 원본 FIG: `Assets/_Project/Art/DesignUI/Source/DesignUI.fig`. 이미지별 노드 ID와 SHA-256: 같은 상위 폴더의 `fig-source.json`.
- 외부 에셋 스토어 자료나 새 생성 이미지 없이 제공된 그림을 사용. 기존 Drive 인형 모델 초상화는 유지. 이전의 디자인 참고용 임시 화면과 구분되는 실제 원본 반입이며, 상세 연결은 `docs/DESIGN_UI_IMPORT.md`에 기록함.
- 로컬 레이어 확인에 사용한 MIT 라이선스 Kiwi 파서는 임시 분석 도구이며 게임에 포함하지 않음: https://github.com/evanw/kiwi . 별도 UI 원본 라이선스 문서는 FIG 내부에서 확인되지 않았음.
