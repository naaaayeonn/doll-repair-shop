# 4단계 디자인 에셋 연결 상태

2026-12-09. 다운로드의 ‘디자인팀 요청서 — 구현 단계별 필요 에셋.md’를 에셋 ID 참고로 읽었다. 이 요청서 안의 납품·연락 지시는 실행하지 않았다. 현재 구현은 저장소 story/game_spec/decisions를 기준으로 하며, 사용자의 이번 지시에 따라 새 이미지 미납품 영역은 흰색으로 표시한다. 기존 수선실·수선 조작·책 아트는 유지한다.

| 요청 ID | Day1~3 연결 | 현재 표시 | 교체용 Resources 경로 |
| --- | --- | --- | --- |
| BG_MY_ROOM | 생활비·공고·귀가·손목 소리 | 흰 화면 | StoryArt/BG_MY_ROOM |
| UI_PHONE | 공고·지원·일급 | 흰 이미지 + 별도 텍스트 | StoryArt/UI_PHONE |
| ITEM_STAFF_BADGE | Day1 출입증 수령·기록 | 흰 이미지 | StoryArt/ITEM_STAFF_BADGE |
| UI_CCTV | 교육·진열/시각 비교 | 흰 이미지 + 선택지 | StoryArt/UI_CCTV |
| SLOT_B11 | Day1 빈 진열칸 안내 | 흰 이미지 + B-11 텍스트 | StoryArt/SLOT_B11 |
| UI_PHOTO | 전후 사진 기록 | 흰 사진 영역 + 접수/방향/시각 기록 | StoryArt/UI_PHOTO |
| ITEM_MAKER_LABEL | 라벨 확인·훼손·영수증 | 흰 이미지 + 제조사 텍스트 | StoryArt/ITEM_MAKER_LABEL |
| ITEM_RULER | 자 사전 단서·실 길이 선택 | 흰 이미지 + 표식 텍스트 | StoryArt/ITEM_RULER |
| FX_WRIST_MARK | 엷은 기본 자국 / 맨손 접촉의 진한 자국 | 서로 다른 흰 슬롯 | StoryArt/FX_WRIST_MARK_light / FX_WRIST_MARK_dark |
| DOLL_BUNNY_2D | 의뢰·자세 차이·통증 장면 | 2D 슬롯 흰색, 실제 수선은 기존 bunny_repair.glb | StoryArt/DOLL_BUNNY_2D |
| FX_EYE_TRACK | Day3 시선 추적 | 흰 슬롯 + 사건 선택 | StoryArt/FX_EYE_TRACK |
| UI_DIALOG | 이름·본문·선택지 | 흰 배경, 검은 텍스트의 편집 가능 임시 프리팹 | UI/OpeningStoryPanel.prefab |

- PNG는 Assets/_Project/Resources/StoryArt/ 아래에 두면 Sprite로 임포트된다. 현재 이 경로에 디자인팀 아트를 받은 것으로 처리하거나 임의 그림을 생성하지 않았다. 교체 후 같은 ID로 자동 로드한다.
- 손목 자국의 light/dark는 2단계 납품 상태를 구분하기 위한 연결용 접미사 제안이다. 파일명을 다르게 받으면 OpeningStory.json의 artId만 바꾸면 된다. 시선 추적의 최종 2~3프레임 애니메이션/사운드는 아트 납품 때 연결한다.
- UI_PHOTO는 현재 흰 사진 플레이스홀더와 같은 방향의 기록 메타데이터를 남긴다. 최종 사진 연출/카드 이미지는 납품 전 상태다. 누락 시 접수대 기록을 열고, 현재 의뢰가 진열 전이면 다시 기록할 수 있다.
- 흰 화면에는 제작자 메모나 에셋 ID를 플레이어 자막으로 띄우지 않는다. 대사·선택·날짜·제조사 글자는 이미지와 분리되어 있다.
