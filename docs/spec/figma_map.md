# Figma 매핑 — 봉제 인형 게임 UI

확인일: 2026-12-09
Figma 파일 키: `4kmOGcUtM24x4dpemBJT1x`
프레임 링크 형식: `https://www.figma.com/design/4kmOGcUtM24x4dpemBJT1x/?node-id=<node-id에서 :를 -로>`

- 모든 프레임에 글자가 들어 있지 않다. 글자는 TextMeshPro로 올린다.
- 화면 전체용 프레임은 960×540 또는 1280×720이다. 1920×1080 화면에 쓰려면 각각 2배, 1.5배로 내보내야 한다. 원본 이미지 해상도가 그보다 낮으면 흐려지므로 내보내기 전에 원본 해상도를 확인한다.
- Page 1의 프레임은 전부 400×300 보기용 틀이다. 실제 이미지는 프레임 안 레이어이므로, 내보낼 때는 안쪽 이미지 레이어의 원본 크기를 기준으로 한다. UI_DAY_CARD처럼 화면을 크게 덮는 것은 원본 해상도를 꼭 확인한다.
- 상태: ✅ 사용 가능 / ⚠️ 확인 필요 / ❌ 없음

## 1차 (2·3단계)

| 요청서 ID | Figma 페이지 | 프레임 이름 | node-id | 상태 | 메모 |
| --- | --- | --- | --- | --- | --- |
| UI_TITLE | 00_COMMON_UI_TITLE | UI_TITLE_bg | 234:3 | ⚠️ | 960×540. 05 페이지의 Shop_Exterior와 그림체·색감이 다름. 디자인팀 결정 대기 · 2단계는 기존 타이틀 배경 유지 |
| UI_TITLE (버튼) | 00_COMMON_UI_TITLE | UI_TITLE_button_default / hover / pressed | 234:4 / 234:5 / 234:6 | ✅ | 560×160, 2단계 적용 · 1×, 9-slice Sprite Swap |
| UI_DAY_CARD | Page 1 | UI_DAY_CARD | 231:11 | ✅ | 2단계 적용 · 이미지 원본 2172×724, 1× |
| UI_DAY_RESULT | Page 1 | UI_DAY_RESULT | 231:12 | ✅ | 2단계 적용 · 이미지 원본 1774×887, 1×. 전화기 비율을 유지한 정산 패널 |
| UI_RETRY | Page 1 | UI_RETRY_faint / UI_RETRY_timeout | 231:13 / 232:2 | ✅ | 2단계 적용 · 기절 / 시간 초과 2종 |
| UI_HUD_CLOCK | Page 1 | UI_HUD_CLOCK | 231:10 | ✅ | 2단계 적용. 원본에 고정 바늘이 포함되어 중앙을 가리고 TMP로 실제 시간을 표시 |
| UI_HUD_SANITY | Page 1 | 11_hud_sanity_latest | 2:11 | ✅ | 승인 · 2단계 적용. 기존 정신력 수치 및 게이지 갱신에 연결 |
| (HUD 기타) | Page 1 | 10_hud_date_latest, 12_hud_money_latest | 2:10, 2:12 | ✅ | 2단계 적용 · 날짜·돈(STAT_MONEY) 표시 |
| UI_BOOK (닫힌 책) | Page 1 | UI_BOOK_CLOSED | 142:7 | ✅ | |
| UI_BOOK_PAGE_body | Page 1 | UI_BOOK_PAGE_body | 142:8 | ✅ | 펼친 책 페이지 틀 하나 |
| UI_BOOK_PAGE_note | Page 1 | UI_BOOK_PAGE_note_A / note_B | 231:2 / 231:3 | ✅ | 쪽지 2종 |
| UI_BOOK_CHECK | Page 1 | UI_BOOK_CHECK_off / on | 231:4 / 231:5 | ✅ | |
| UI_DIALOG | Page 1 | UI_DIALOG | 231:6 | ✅ | 2단계 적용 · 공용 대화창과 이름표 탭 |
| UI_DIALOG (선택지 버튼) | Page 1 | UI_DIALOG_BUTTON_default / hover / pressed | 231:7 / 231:8 / 231:9 | ✅ | 2단계 적용 · 원본 1×, 9-slice Sprite Swap |

## 2차 (4단계: Day1~3 장면)

| 요청서 ID | Figma 페이지 | 프레임 이름 | node-id | 상태 | 메모 |
| --- | --- | --- | --- | --- | --- |
| BG_MY_ROOM | 01_DAY_01 | BG_MY_ROOM__DAY01_DAY03_SHARED | 237:2 | ✅ | 960×540, Day1·Day3 공용 |
| UI_PHONE | 01_DAY_01 | UI_PHONE_frame / UI_PHONE_notification | 235:4 / 235:3 | ✅ | |
| ITEM_STAFF_BADGE | 01_DAY_01 | ITEM_STAFF_BADGE_body / clip / photo_slot / info_slot | 240:4 / 240:3 / 240:2 / 240:5 | ✅ | 레이어 분리됨 |
| SLOT_B11 | 01_DAY_01 | SLOT_B11 | 241:2 | ✅ | |
| UI_PHOTO | 02_DAY_02 | UI_PHOTO_capture_frame / UI_PHOTO_record_card | 244:2 / 244:3 | ✅ | |
| ITEM_MAKER_LABEL | 02_DAY_02 | ITEM_MAKER_LABEL_normal / damaged | 245:3 / 245:2 | ✅ | Day2·Day4 |
| ITEM_RULER | 02_DAY_02 | ITEM_RULER_body / ITEM_RULER_marker | 246:3 / 246:2 | ✅ | |
| FX_WRIST_MARK | 02_DAY_02 | FX_WRIST_MARK_faint / dark | 247:2 / 247:3 | ✅ | |
| UI_CCTV | Page 1 | 04_cctv_monitor_skyblue, 24_cctv_expanded_four_screen_dark | 2:4, 164:2 | ⚠️ | 기존 에셋. Day4 녹음 표시(빨간 점)는 없음 |
| DOLL_BUNNY_2D | Page 1 | 02_rabbit_doll | 2:2 | ⚠️ | 분홍 리본 토끼. 스토리의 단추 토끼(짝짝이 단추 눈, 귀 끝 덧댐)와 다름. Day2 수선 전(왼쪽 눈 없음) 버전도 없음 |
| FX_EYE_TRACK | — | — | — | ❌ | 없음 |
| (신규) 가게 외관 | 05_Shop_Exterior_Lobby | 01_Shop_Exterior_Neutral | 213:4 | ⚠️ | 요청서에 없던 화면. 1280×720. 쓰이는 장면 확인 필요 |
| (신규) 가게 로비 | 05_Shop_Exterior_Lobby | 02_Shop_Lobby_Neutral | 213:5 | ⚠️ | 요청서에 없던 화면. 1280×720. 쓰이는 장면 확인 필요 |

## 3차 (7단계: 엔딩)

| 요청서 ID | Figma 페이지 | 프레임 이름 | node-id | 상태 | 메모 |
| --- | --- | --- | --- | --- | --- |
| UI_ENDING_TITLE | 03_ENDING_UI | UI_ENDING_TITLE | 249:3 | ✅ | |
| UI_GALLERY | 03_ENDING_UI | UI_GALLERY_thumbnail_frame / UI_GALLERY_locked | 250:3 / 250:2 | ✅ | |
| END_A ~ END_I | — | — | — | ❌ | 엔딩 컷씬 미납품 |
| CUT_PROLOGUE | — | — | — | ❌ | 프롤로그 영상 미납품 |

## 기존 작업대 에셋 (Page 1, 이미 게임에 쓰이는 것으로 추정)

01_background_neutral(1:2), 03_inspection_board_skyblue(2:3), 05_desk_lamp_skyblue(2:5), 06_scissors(2:6), 07_thread_pincushion(2:7), 08_cotton_tray(2:8), 09_button_tray(2:9), 14_nav_menu_button_latest(2:14), 17_nav_settings(2:17), 18_gingham_mat(2:18), 19_needle(2:19), 20_rotation_arrows(2:20), 21_fabric_scraps(2:21), inspection_board_selected_skyblue(131:2), inspection_board_front_skyblue(136:2)

그 밖의 페이지: 02_진열대(47:2), 03_책_쪽지_연출(64:2), 04_2D_인형_캐릭터(87:2)

## 디자인팀 확인 요청

1. 타이틀 배경: `UI_TITLE_bg`(회청색)와 `01_Shop_Exterior_Neutral`(따뜻한 색) 중 어느 쪽을 쓸지
2. 가게 외관·로비: 어느 장면에 쓰는 화면인지
3. 단추 토끼: 스토리 설정(크림색, 왼쪽 새 검은 단추 + 오른쪽 바랜 단추, 귀 끝 덧댐)에 맞춘 버전과 Day2 수선 전(왼쪽 눈 없음) 버전
4. FX_EYE_TRACK(Day3 시선 추적 2~3프레임), CCTV 녹음 표시(빨간 점)
5. 폰트: 개발 쪽에서 본문 = 고운돋움(Gowun Dodum), 손글씨 = 개구(Gaegu)로 정함(둘 다 SIL OFL). 그림체와 어울리는지만 확인
6. 배경 원본 해상도: 960×540·1280×720 프레임을 1920×1080으로 내보내도 선명한지
7. 엔딩 컷씬 A~I, 프롤로그 영상 일정
