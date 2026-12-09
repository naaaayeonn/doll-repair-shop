> > # **봉제 인형 게임 상세 명세서 (템플릿)**

Nov 20, 2026 · @일기예보

> > ## **0\. 작성 규칙 (꼭 지켜주세요)**

이 문서는 사람이 읽고, 그대로 Markdown으로 내보내 Codex가 게임 데이터로 바꿉니다. 아래 규칙만 지키면 Codex가 표를 그대로 ScriptableObject/JSON으로 옮길 수 있어요.

> > 1\.       **모든 항목에 ID를 붙입니다.** 영문 대문자 \+ 숫자, 띄어쓰기 없이 씁니다.

–        수치: STAT\_SANITY, 이벤트: EV\_001, 수칙: R\_D1\_01, 인형: DOLL\_TEDDY, 엔딩: END\_GOOD

> > 2\.       **한 칸에 값 하나만 씁니다.** "10\~15 정도" 대신 최솟값/최댓값 칸을 나눠 씁니다.

> > 3\.       **숫자에는 단위를 헤더에 적습니다.** 예: 시간(초), 정신력(점), 확률(%)

> > 4\.       **조건은 문장 대신 정해진 형태로 씁니다.** 수치 비교값 또는 행동 \= 이름을 AND / OR로 잇습니다.

–        예: STAT\_TIME \>= 1080 AND ACTION \= 인형\_눈\_마주침

> > 5\.       **정해지지 않은 값은 TBD로 비워둡니다.** 추측해서 채우지 않습니다. Codex는 TBD를 임시값으로 처리하고 목록으로 보고합니다.

> > 6\.       **표 모양을 바꾸지 않습니다.** 열을 추가할 수는 있지만 셀 병합, 표 안의 줄바꿈 서술은 하지 않습니다.

> > 7\.       **스토리 문장(대사, 수칙 문구)은 따옴표 없이 그대로** 씁니다. 게임 화면에 그대로 출력됩니다.

> > 8\.       **(예시)라고 적힌 행은 작성법 예시입니다.** 실제 값으로 바꾸거나 지워주세요.

> > ## **1\. 게임 개요와 하루 루프**

| 항목 | 내용 |
| :---- | :---- |
| 게임 제목 | TBD |
| 한 줄 소개 | TBD (예시: 수칙서를 지키며 10일 동안 봉제 인형을 수리하는 공포 게임) |
| 장르 | TBD |
| 총 일수 | 10 (Day1 프롤로그 포함, Day2 업무 시작, Day10 엔딩) |
| 하루 플레이 시간(분) | TBD |
| 플랫폼 / 해상도 | PC / 1920x1080 |
| 조작 | TBD (예시: 마우스 클릭, 드래그) |

**하루 흐름** — 플레이어가 하루에 하는 일을 순서대로 적어주세요. 각 단계 옆에 등장하는 화면(Figma 프레임 이름)도 적습니다.

> > 1\.       (예시) 출근 → 책상 위 수칙서 확인 — 03\_책\_쪽지\_연출

> > 2\.       (예시) 인형 수리 — TBD

> > 3\.       (예시) 진열대에 인형 배치 — 02\_진열대

> > 4\.       (예시) 이상 현상 발생 → 수칙에 따라 대응

> > 5\.       (예시) 퇴근 → 하루 결산(정신력/시간 결과) → 다음 Day

> > ## **2\. 수치(스탯) 정의**

게임에 나오는 모든 수치를 한 줄씩 정의합니다. 시간은 게임 안 시각을 **자정부터 분 단위**로 적습니다(예: 18:00 \= 1080).

| ID | 이름 | 시작값 | 최솟값 | 최댓값 | 0(또는 끝)이 되면 | 화면 표시 방식 | 설명 |
| :---- | :---- | :---- | :---- | :---- | :---- | :---- | :---- |
| STAT\_SANITY | 정신력 | 100 | 0 | 100 | END\_INSANE (예시) | TBD (게이지 / 화면 왜곡) | (예시) 규칙 위반, 이상 현상으로 감소 |
| STAT\_TIME | 게임 안 시각(분) | TBD (예: 540 \= 09:00) | TBD | TBD (예: 1080 \= 18:00) | 하루 종료 | TBD (벽시계) | TBD |
| STAT\_TIME\_SPEED | 시간 흐름 배율(게임 분 / 현실 초) | TBD | \- | \- | \- | 표시 안 함 | Day별로 다르게 설정 가능 |
| STAT\_TBD | (추가 수치: 돈, 평판, 의심도 등) | TBD | TBD | TBD | TBD | TBD | TBD |

> > ## **3\. 행동·이벤트별 수치 변화**

수치가 바뀌는 모든 상황을 적습니다. 한 상황이 수치 두 개를 바꾸면 행을 두 개로 나눠주세요.

| ID | 이벤트 이름 | 발생 조건 | 바뀌는 수치 | 변화량 | 발생 Day | 연출(화면/사운드) |
| :---- | :---- | :---- | :---- | :---- | :---- | :---- |
| EV\_001 | (예시) 수칙 위반 | RULE\_BROKEN \= true | STAT\_SANITY | \-20 | 전체 | 화면 붉은 깜빡임 |
| EV\_002 | (예시) 인형 수리 완료 | ACTION \= 수리\_완료 | STAT\_TIME | \+30 | 전체 | 완료 효과음 |
| EV\_003 | (예시) 자정 이후 근무 | STAT\_TIME \>= 1440 | STAT\_SANITY | \-5 (10분마다) | Day3\~ | 조명 어두워짐 |
| EV\_004 | TBD | TBD | TBD | TBD | TBD | TBD |

> > ## **4\. 수칙서 규칙**

2026.11.22 작성 초안. Day1\~3의 9개 문구를 디자인 우선 제작본으로 사용한다. Day4\~9의 14개 문구는 10일 스토리에 맞춘 후속 초안이다. Day10은 엔딩 전용으로 새 수칙이 없다. 실제 문구는 아래 표의 ‘수칙 문구’ 셀 그대로 사용하고, 수치가 미정인 항목은 TBD로 유지한다.

기준 일정: Day1은 프롤로그·교육, Day2부터 실제 업무, Day7에 신뢰 루트 선택, Day9에 최종 행동 선택, Day10에 엔딩 재생. 1장의 총 일수와 6장의 Day1·Day10 진행 기준도 이 일정에 맞춘다.

> > ### **4.1 판정과 표시의 공통 규칙**

진짜는 지키면 해당 상황의 피해를 피하거나 필요한 정보를 보존하는 수칙이다. 가짜는 지키면 불이익이 생기는 유도 문구다. 진짜/가짜 표시는 제작자 전용이며 플레이 화면에는 노출하지 않는다. 수칙을 잘 지켜도 이미 시작된 동화를 치료하거나 해피엔딩을 보장하지 않는다.

Day는 최초 공개일이다. 공개한 수칙은 수칙서에 남고, Day9까지 해당 사건이 다시 발생하면 적용한다. Day8부터 인형 루트는 R\_D8\_01·R\_D8\_02, 회사 루트는 R\_D8\_03·R\_D8\_04만 추가한다. Day9도 해당 루트의 문구만 표시한다. 현재 사건의 후보 수칙은 RULE\_ACTIVE \= 수칙ID로 평가하며 루트·공개 여부를 먼저 검사한다. 사건 플래그 조건은 준수·위반 양쪽에 적용하고, 사진 유무처럼 위반 상태를 검사하는 조건은 준수 조건과 반대로 평가한다.

ACTION은 버튼 선택이나 확정된 도구 조작에서 한 번만 발생하는 행동 ID다. 마우스를 올리거나 화면을 잠깐 보는 것만으로 위반 처리하지 않는다. 준수 행동은 4.3에서 정의한다. 어떤 행동도 하지 않은 상태는 미판정이며, 가짜 수칙을 무시했다고 시간 경과만으로 벌점을 주지 않는다.

같은 사건의 효과는 이벤트 ID별로 한 번만 적용한다. R\_D8\_03과 R\_D8\_04는 같은 스위치 사건을 설명하므로 EV\_RULE\_SURGE 또는 EV\_RULE\_REMOTE\_OVERRIDE를 중복 실행하지 않는다. 3장의 예시 EV\_001을 모든 위반에 추가 적용하지 않는다.

Day1은 체험 안내만 진행하며 정신력·돈·시간 벌점이 없다. Day2의 위험 연출은 저림·작은 호흡음 수준으로 제한하고 인형의 분명한 움직임이나 또렷한 말소리를 보여 주지 않는다. Day3부터 직접적인 이상 현상을 보여 준다.

수칙 읽기·필수 대화·증거 비교·최종 선택 중에는 타이머를 멈춘다. 그 외 일반 작업의 시간 흐름은 6장을 따른다. 별도 시간 손실이 있는 이벤트는 연출 중 시간을 멈춘 뒤 확정된 변화량만 한 번 더한다. 변화량이 TBD이면 밸런스 확정 전 출시값으로 사용하지 않는다.

> > ### **4.2 수칙서 표 — Day1\~3 우선 제작**

| ID | Day | 순서 | 수칙 문구 (책에 표시) | 진짜/가짜 | 위반 판정 조건 | 지켰을 때 | 어겼을 때 | 표시 위치 | 스토리보드 컷 |
| :---- | :---- | :---- | :---- | :---- | :---- | :---- | :---- | :---- | :---- |
| R\_D1\_01 | 1 | 1 | 작업대를 사용하기 전에 수칙서를 끝까지 읽고 확인란에 표시하세요. | 진짜 | RULE\_ACTIVE \= R\_D1\_01 AND ACTION \= OPEN\_WORKBENCH AND (FLAG\_MANUAL\_CONFIRMED \= false) | EV\_RULE\_MANUAL\_CHECKED | EV\_RULE\_READ\_GUIDE | 책 본문 | TBD |
| R\_D1\_02 | 1 | 2 | 도구는 지정된 받침에 놓으세요. 작업 지시가 나오기 전에는 인형에 대지 마세요. | 진짜 | RULE\_ACTIVE \= R\_D1\_02 AND ACTION \= USE\_TOOL\_WITHOUT\_ORDER | EV\_RULE\_NONE | EV\_RULE\_READ\_GUIDE | 책 본문 | TBD |
| R\_D1\_03 | 1 | 3 | 보관 번호 B-11이 적힌 진열칸은 비워 두세요. | 진짜 | RULE\_ACTIVE \= R\_D1\_03 AND ACTION \= PLACE\_IN\_B11 | EV\_RULE\_NONE | EV\_RULE\_RESERVED\_SLOT | 책 본문 | TBD |
| R\_D2\_01 | 2 | 1 | 수선 전과 후에는 인형을 같은 방향으로 놓고 사진을 한 장씩 남기세요. | 진짜 | RULE\_ACTIVE \= R\_D2\_01 AND ACTION \= CONFIRM\_REPAIR\_RECORD AND (FLAG\_BEFORE\_PHOTO \= false OR FLAG\_AFTER\_PHOTO \= false) | EV\_RULE\_PHOTO\_SAVED | EV\_RULE\_PHOTO\_MISSING | 책 본문 | TBD |
| R\_D2\_02 | 2 | 2 | 인형의 목 안쪽에 붙은 제조사 라벨은 떼지 마세요. 확인한 뒤 원래대로 넣어 주세요. | 진짜 | RULE\_ACTIVE \= R\_D2\_02 AND ACTION \= REMOVE\_MAKER\_LABEL | EV\_RULE\_LABEL\_SAVED | EV\_RULE\_LABEL\_DAMAGED | 책 본문 | TBD |
| R\_D2\_03 | 2 | 3 | 낡은 실의 길이는 손목에 한 번 감아 확인하세요. 새 실을 아낄 수 있습니다. | 가짜 | RULE\_ACTIVE \= R\_D2\_03 AND ACTION \= MEASURE\_THREAD\_ON\_RULER | EV\_RULE\_HAND\_TINGLE | EV\_RULE\_NONE | 쪽지 | TBD |
| R\_D3\_01 | 3 | 1 | 인형의 눈이 당신을 따라오면 얼굴을 뒤집어 작업대에 내려놓으세요. 다시 마주 보지 마세요. | 진짜 | RULE\_ACTIVE \= R\_D3\_01 AND ACTION \= LOOK\_BACK\_AT\_TRACKING\_EYES AND (FLAG\_EYE\_TRACKING\_EVENT \= true) | EV\_RULE\_SAFE\_STOP | EV\_RULE\_EYE\_CONTACT | 책 본문 | TBD |
| R\_D3\_02 | 3 | 2 | CCTV와 진열칸의 인형 수가 다르면 작업을 멈추고 기록부터 비교하세요. 빈칸을 바로 채우지 마세요. | 진짜 | RULE\_ACTIVE \= R\_D3\_02 AND ACTION \= PLACE\_IN\_MISMATCH\_SLOT AND (FLAG\_SHELF\_MISMATCH\_EVENT \= true) | EV\_RULE\_CCTV\_CHECK | EV\_RULE\_SHELF\_COLLISION | 책 본문 | TBD |
| R\_D3\_03 | 3 | 3 | 인형이 아픈 곳을 말하면 맨손을 대 주세요. 체온을 전해 주면 조용해집니다. | 가짜 | RULE\_ACTIVE \= R\_D3\_03 AND ACTION \= PUT\_DOWN\_TALKING\_DOLL AND (FLAG\_PAIN\_VOICE\_EVENT \= true) | EV\_RULE\_SHARED\_PAIN | EV\_RULE\_SAFE\_STOP | 쪽지 | TBD |

Day1 권장 페이지 제목: 근무 전 확인. Day2: 첫 수선. Day3: 이상 발생 시 대응. 본문에 적힌 문구는 줄바꿈으로만 조판하고 문장의 조건·부정어를 생략하지 않는다. 스토리보드 컷 ID는 실제 컷 번호가 확정될 때 연결한다.

Day2 가짜 쪽지의 사전 단서: 실 보관함 옆 자에 ‘실 길이 확인용’이라는 작은 표식을 둔다. \[손목에 감는다\]와 \[자에 대어 본다\] 중 선택할 수 있다. 가짜 문구를 읽기만 해서는 효과가 발생하지 않는다. Day3의 통증 쪽지에는 \[맨손을 댄다\]와 \[작업대에 내려놓는다\]를 제공한다.

> > ### **4.2.1 후속 수칙 — Day4\~9**

| ID | Day | 순서 | 수칙 문구 (책에 표시) | 진짜/가짜 | 위반 판정 조건 | 지켰을 때 | 어겼을 때 | 표시 위치 | 스토리보드 컷 |
| :---- | :---- | :---- | :---- | :---- | :---- | :---- | :---- | :---- | :---- |
| R\_D4\_01 | 4 | 1 | 반송한 인형이 다시 들어오면 제조사 라벨과 접수 번호를 대조하세요. 새 의뢰로 바로 처리하지 마세요. | 진짜 | RULE\_ACTIVE \= R\_D4\_01 AND ACTION \= ACCEPT\_RETURNED\_DOLL\_UNCHECKED AND (FLAG\_RETURNED\_DOLL\_EVENT \= true) | EV\_RULE\_RETURN\_MATCH | EV\_RULE\_RETURN\_REWORK | 책 본문 | TBD |
| R\_D4\_02 | 4 | 2 | 접수 번호가 겹치면 오래된 영수증을 버리세요. 중복 기록은 정산 오류의 원인입니다. | 가짜 | RULE\_ACTIVE \= R\_D4\_02 AND ACTION \= KEEP\_DUPLICATE\_RECEIPT | EV\_RULE\_RECEIPT\_LOST | EV\_RULE\_NONE | 쪽지 | TBD |
| R\_D5\_01 | 5 | 1 | 인형 속에서 쪽지가 나오면 내용을 기록하고 봉투에 넣으세요. 입으로 읽어 주지 마세요. | 진짜 | RULE\_ACTIVE \= R\_D5\_01 AND ACTION \= READ\_NOTE\_ALOUD AND (FLAG\_INTERNAL\_NOTE\_FOUND \= true) | EV\_RULE\_NOTE\_ARCHIVED | EV\_RULE\_ECHO\_NOTE | 책 본문 | TBD |
| R\_D5\_02 | 5 | 2 | 밤중에 온 전화가 퇴근을 도와준다고 하면 혼자 움직이지 마세요. 안내자가 올 때까지 손목의 표시를 지우지 마세요. | 가짜 | RULE\_ACTIVE \= R\_D5\_02 AND ACTION \= REMOVE\_WRIST\_MARK AND (FLAG\_DAY5\_CALL\_FINISHED \= true) | EV\_RULE\_TRACKING\_MARK | EV\_RULE\_TRACKING\_REMOVED | 쪽지 | TBD |
| R\_D6\_01 | 6 | 1 | 방문자가 전 직원이라고 말해도 명함과 근무 기록을 대조하세요. 확인 전에는 출입증을 건네지 마세요. | 진짜 | RULE\_ACTIVE \= R\_D6\_01 AND ACTION \= HAND\_OVER\_BADGE\_UNCHECKED AND (FLAG\_VISITOR\_ID\_CHECKED \= false) | EV\_RULE\_IDENTITY\_RECORD | EV\_RULE\_ACCESS\_LOG | 책 본문 | TBD |
| R\_D6\_02 | 6 | 2 | 손목이 저리면 현장 지원 담당자에게 보여 주세요. 봉제선을 눌러 상태를 확인해 드립니다. | 가짜 | RULE\_ACTIVE \= R\_D6\_02 AND ACTION \= DECLINE\_WRIST\_CHECK AND (FLAG\_VISITOR\_PRESENT \= true) | EV\_RULE\_VISITOR\_PRESS | EV\_RULE\_NONE | 쪽지 | TBD |
| R\_D7\_01 | 7 | 1 | 문 앞에 인형이 놓여 있으면 밟고 넘지 말고 들어 올려 얼굴을 확인하세요. | 진짜 | RULE\_ACTIVE \= R\_D7\_01 AND ACTION \= STEP\_OVER\_DOOR\_DOLL AND (FLAG\_DAY7\_DOOR\_SCENE \= true) | EV\_RULE\_DOOR\_WARNING | EV\_RULE\_DOOR\_TRIP | 책 본문 | TBD |
| R\_D7\_02 | 7 | 2 | 아픈 곳을 알아맞히는 인형에게는 당신이 아픈 곳도 알려 주세요. 서로의 통증을 나눌 수 있습니다. | 가짜 | RULE\_ACTIVE \= R\_D7\_02 AND ACTION \= KEEP\_OWN\_PAIN\_PRIVATE AND (FLAG\_DOLL\_ASKS\_PAIN \= true) | EV\_RULE\_BIND | EV\_RULE\_NONE | 쪽지 | TBD |
| R\_D8\_01 | 8 | 1 | 이름이 적힌 천이나 봉투가 나오면 수선 전에 기록하세요. 접수 번호가 같아도 이름은 지우지 마세요. | 진짜 | RULE\_ACTIVE \= R\_D8\_01 AND ACTION \= DISCARD\_NAME\_FRAGMENT | EV\_RULE\_WORKER\_RECORD | EV\_RULE\_NAME\_FRAGMENT\_LOST | 책 본문 | TBD |
| R\_D8\_02 | 8 | 2 | 새 식구의 자리는 우리가 준비할게. B-11 칸에 네 이름표를 넣어 줘. | 가짜 | RULE\_ACTIVE \= R\_D8\_02 AND ACTION \= KEEP\_OWN\_NAME\_TAG | EV\_RULE\_NAME\_CLAIM | EV\_RULE\_NONE | 쪽지 | TBD |
| R\_D8\_03 | 8 | 3 | 덮개 안쪽의 안정화 장치는 끄지 마세요. 진열 중인 인형의 상태가 한꺼번에 바뀔 수 있습니다. | 진짜 | RULE\_ACTIVE \= R\_D8\_03 AND ACTION \= SWITCH\_STABILIZER\_OFF | EV\_RULE\_REMOTE\_OVERRIDE | EV\_RULE\_SURGE | 책 본문 | TBD |
| R\_D8\_04 | 8 | 4 | 탈출 전에 작업대 아래 스위치를 내려 주세요. 경보만 꺼지는 것이니 인형은 보지 마세요. | 가짜 | RULE\_ACTIVE \= R\_D8\_04 AND ACTION \= REFUSE\_STABILIZER\_SWITCH | EV\_RULE\_SURGE | EV\_RULE\_REMOTE\_OVERRIDE | 쪽지 | TBD |
| R\_D9\_01 | 9 | 1 | 인형을 훼손하면 같은 자리가 당신에게도 벌어집니다. 수선과 파괴를 혼동하지 마세요. | 진짜 | RULE\_ACTIVE \= R\_D9\_01 AND ACTION \= STORY\_DESTROY\_CONFIRMED AND (FLAG\_FINAL\_CHOICE\_OPEN \= true) | EV\_RULE\_NONE | EV\_RULE\_DESTROY\_STORY | 책 본문 | TBD |
| R\_D9\_02 | 9 | 2 | 운송 차량은 귀가 차량이 아닙니다. 타기 전에 바닥의 고정 장치와 자신의 보관 번호를 확인하세요. | 진짜 | RULE\_ACTIVE \= R\_D9\_02 AND ACTION \= BOARD\_WITHOUT\_INSPECTION | EV\_RULE\_VEHICLE\_CHECK | EV\_RULE\_VEHICLE\_UNCHECKED | 쪽지 | TBD |

R\_D5\_02의 손목 표시는 5일차 전화에서 안내자가 인계 확인용이라며 찍게 한 표식이다. 보관/제거 선택 직전에 이 출처를 보여 준다. 표시는 추적 보조 수단이고 동화의 근원은 아니다. 지워도 6일차 방문은 진행된다.

회사 루트의 8일차 장치 사건은 두 대응 모두 이어진다. 직접 끄면 갑작스러운 충격을 받는다. 거절하면 안내자가 원격 조작하는 장면을 보고 대비할 수 있어 추가 충격을 피한다. 이때도 ‘모든 인형이 이상해지는’ 필수 사건은 발생한다. 플레이어의 거절을 무효화하지 않도록 피해 차이와 원격 조작 증거를 남긴다.

인형의 부탁이나 방문자의 지시도 무조건 거짓은 아니다. 책 본문/쪽지/글씨색만으로 정답을 알아맞히게 하지 않는다. 진위는 실제 현상과 기록으로 판단하게 한다. 파괴·탑승 같은 최종 행동은 별도의 확인 선택으로 처리하며, 수칙 위반 횟수가 엔딩을 대신 결정하지 않는다.

> > ### **4.3 준수 행동과 적용 루트**

| 수칙 ID | 준수 ACTION | 적용 루트 |
| :---- | :---- | :---- |
| R\_D1\_01 | CONFIRM\_MANUAL | COMMON |
| R\_D1\_02 | RETURN\_TOOL\_TO\_STAND | COMMON |
| R\_D1\_03 | PLACE\_IN\_NORMAL\_SLOT | COMMON |
| R\_D2\_01 | CONFIRM\_REPAIR\_RECORD | COMMON |
| R\_D2\_02 | CHECK\_MAKER\_LABEL | COMMON |
| R\_D2\_03 | WRAP\_OLD\_THREAD\_ON\_WRIST | COMMON |
| R\_D3\_01 | TURN\_DOLL\_FACE\_DOWN | COMMON |
| R\_D3\_02 | COMPARE\_CCTV\_RECORD | COMMON |
| R\_D3\_03 | TOUCH\_PAIN\_WITH\_BARE\_HAND | COMMON |
| R\_D4\_01 | COMPARE\_RETURN\_RECORD | COMMON |
| R\_D4\_02 | DISCARD\_OLD\_RECEIPT | COMMON |
| R\_D5\_01 | ARCHIVE\_INTERNAL\_NOTE | COMMON |
| R\_D5\_02 | KEEP\_WRIST\_MARK | COMMON |
| R\_D6\_01 | COMPARE\_VISITOR\_ID | COMMON |
| R\_D6\_02 | ALLOW\_WRIST\_CHECK | COMMON |
| R\_D7\_01 | LIFT\_DOOR\_DOLL | COMMON |
| R\_D7\_02 | TELL\_OWN\_PAIN | COMMON |
| R\_D8\_01 | RECORD\_NAME\_FRAGMENT | DOLL |
| R\_D8\_02 | PUT\_NAME\_TAG\_IN\_B11 | DOLL |
| R\_D8\_03 | REFUSE\_STABILIZER\_SWITCH | CORP |
| R\_D8\_04 | SWITCH\_STABILIZER\_OFF | CORP |
| R\_D9\_01 | CONTINUE\_REPAIR\_WITHOUT\_DESTRUCTION | DOLL |
| R\_D9\_02 | INSPECT\_TRANSPORT\_VEHICLE | CORP |

R\_D2\_01은 같은 CONFIRM\_REPAIR\_RECORD 행동에서 사진 두 장의 플래그가 모두 true이면 준수, 하나라도 false이면 위반이다. R\_D6\_01은 명함 대조 완료로 FLAG\_VISITOR\_ID\_CHECKED를 true로 설정한 뒤 출입증을 다룬다. 이 밖의 사건 플래그는 아래 표의 사건 진입 시 true, 사건 처리 후 false로 바꾼다.

> > ### **4.4 이벤트 결과 — 수치 작업 연결**

| 이벤트 ID | 실제 결과·연출 | 변경 스탯 | 변화량 | 단위 |
| :---- | :---- | :---- | :---- | :---- |
| EV\_RULE\_NONE | 추가 피해 없음. 현재 상호작용을 마친다. | NONE | 0 | 없음 |
| EV\_RULE\_READ\_GUIDE | 관련 수칙 문장을 강조하고 올바른 행동을 다시 안내한다. 진행 상태는 되돌리지 않는다. | NONE | 0 | 없음 |
| EV\_RULE\_SAFE\_STOP | 인형을 작업대에 내려놓고 현재 위험 사건을 종료한다. 다음 작업은 계속할 수 있다. | NONE | 0 | 없음 |
| EV\_RULE\_HAND\_TINGLE | 손끝 저림과 짧은 호흡음이 발생한다. 초자연 현상으로 단정할 수 없는 강도로 표현한다. | STAT\_SANITY | TBD | 점 |
| EV\_RULE\_BIND | 손목의 봉제선이 조여 잠깐 손을 움직일 수 없다. 해당 연출 종료 후 조작을 돌려준다. | STAT\_SANITY | TBD | 점 |
| EV\_RULE\_MANUAL\_CHECKED | 수칙 확인 표시를 저장하고 작업대 소개를 시작한다. | NONE | 0 | 없음 |
| EV\_RULE\_RESERVED\_SLOT | 배치가 취소되고 ‘관리용 보관칸입니다’ 안내가 뜬다. 인형과 수익에는 피해가 없다. | NONE | 0 | 없음 |
| EV\_RULE\_PHOTO\_SAVED | 전후 사진을 같은 접수 번호에 저장한다. 자세 차이를 기록에서 비교할 수 있다. | NONE | 0 | 없음 |
| EV\_RULE\_PHOTO\_MISSING | 사진 누락 표시를 남긴다. 지금 상태를 다시 촬영할 수 있으며 이전 사진은 접수대 기록에서 확인한다. | NONE | 0 | 없음 |
| EV\_RULE\_LABEL\_SAVED | 제조사와 접수 번호를 기록한다. 당일에는 회사와 이상 행동의 관계를 설명하지 않는다. | NONE | 0 | 없음 |
| EV\_RULE\_LABEL\_DAMAGED | 라벨이 훼손되어 현재 인형에서 제조사를 읽을 수 없다. 같은 정보는 반송 영수증으로 확인 가능하다. | NONE | 0 | 없음 |
| EV\_RULE\_EYE\_CONTACT | 인형의 눈이 시점 이동을 따라오는 연출과 속삭임을 재생한다. 현재 위험 사건은 한 번만 처리한다. | STAT\_SANITY | TBD | 점 |
| EV\_RULE\_CCTV\_CHECK | 녹화 시각 차이와 사라진 인형 위치를 기록한다. 비교 완료 후 진열을 재개한다. | NONE | 0 | 없음 |
| EV\_RULE\_SHELF\_COLLISION | 인형이 있던 자리에 다른 인형을 놓아 봉제선 하나가 풀린다. 추가 수선으로 복구할 수 있다. | STAT\_TIME | TBD | 게임 분 |
| EV\_RULE\_SHARED\_PAIN | 손목에 인형의 봉제선과 같은 자국이 생기고 통증이 전해진다. 위치 단서는 노트에 남긴다. | STAT\_SANITY | TBD | 점 |
| EV\_RULE\_RETURN\_MATCH | 동일한 접수 번호가 반복되었음을 기록한다. 움직인 인형의 제조사 비교가 열린다. | NONE | 0 | 없음 |
| EV\_RULE\_RETURN\_REWORK | 중복 접수로 표시되고 작업을 한 차례 중단한다. 반송 기록 대조 후 같은 의뢰를 재개한다. | STAT\_TIME | TBD | 게임 분 |
| EV\_RULE\_RECEIPT\_LOST | 손에 든 중복 영수증이 사라진다. 같은 증거는 정산 기록에서 다시 열 수 있지만 확인 단계가 늘어난다. | STAT\_TIME | TBD | 게임 분 |
| EV\_RULE\_NOTE\_ARCHIVED | 쪽지 내용을 기록하고 원문을 증거 봉투에 보관한다. | NONE | 0 | 없음 |
| EV\_RULE\_ECHO\_NOTE | 진열된 인형들이 방금 읽은 문장을 되풀이한다. 전화 장면과 다음 필수 단서는 그대로 진행한다. | STAT\_SANITY | TBD | 점 |
| EV\_RULE\_TRACKING\_MARK | 표시가 현장 인계 장치에 반응하여 손목이 저린다. 방문자는 추적 반응을 관찰할 수 있다. | STAT\_SANITY | TBD | 점 |
| EV\_RULE\_TRACKING\_REMOVED | 표시만 지워 추적 반응을 피한다. 이미 진행된 동화와 예정된 방문은 사라지지 않는다. | NONE | 0 | 없음 |
| EV\_RULE\_IDENTITY\_RECORD | 명함과 근무표를 증거 목록에 저장한다. 소속·직급은 확인되지만 실제 업무의 정답은 아직 확정하지 않는다. | NONE | 0 | 없음 |
| EV\_RULE\_ACCESS\_LOG | 방문자가 출입 기록을 지운다. CCTV 사본으로 명함과 방문 장면을 복구할 수 있다. | STAT\_TIME | TBD | 게임 분 |
| EV\_RULE\_VISITOR\_PRESS | 방문자가 손목을 누르자 잠깐 몸이 멈춘다. 7장의 H 엔딩과 같은 동작을 복선으로 남긴다. | STAT\_SANITY | TBD | 점 |
| EV\_RULE\_DOOR\_WARNING | 토끼를 들어 올리면 방문자를 믿지 말라는 대화가 시작된다. 대화 뒤에 별도의 신뢰 선택창을 연다. | NONE | 0 | 없음 |
| EV\_RULE\_DOOR\_TRIP | 발이 걸리는 짧은 연출 뒤 토끼의 경고가 들린다. 핵심 대화와 신뢰 선택창은 생략하지 않는다. | STAT\_SANITY | TBD | 점 |
| EV\_RULE\_WORKER\_RECORD | 과거 직원 이름과 인형 번호를 대조할 수 있게 한다. | NONE | 0 | 없음 |
| EV\_RULE\_NAME\_FRAGMENT\_LOST | 현재 조각은 소실된다. 이전 근무표의 동일한 이름으로 증거를 복구할 수 있다. | STAT\_TIME | TBD | 게임 분 |
| EV\_RULE\_NAME\_CLAIM | 이름표를 넣자 인형들이 주인공의 이름을 부르고 손목의 실이 조인다. 엔딩이나 루트는 이 행동으로 바뀌지 않는다. | STAT\_SANITY | TBD | 점 |
| EV\_RULE\_REMOTE\_OVERRIDE | 직접 조작을 거절하면 방문자가 잠시 후 원격으로 장치를 끈다. 경고를 먼저 본 주인공은 충격을 대비한다. | NONE | 0 | 없음 |
| EV\_RULE\_SURGE | 안정화 장치 해제 직후 모든 인형이 돌아보고 정신력 충격이 발생한다. | STAT\_SANITY | TBD | 점 |
| EV\_RULE\_DESTROY\_STORY | 공유된 상처 연출 후 ‘현장에 남기 / 도망가기’를 직접 선택한다. 선택에 따라 END\_C 또는 END\_D 후보를 예약한다. | NONE | 0 | 없음 |
| EV\_RULE\_VEHICLE\_CHECK | B-11 표기와 고정 장치를 확인한다. 이후 동행·철회·제압·해금된 추리 중 직접 선택한다. | NONE | 0 | 없음 |
| EV\_RULE\_VEHICLE\_UNCHECKED | 차량 확인을 건너뛴 사실만 기록한다. 탑승 최종 확인에서 ‘동행’을 선택한 경우에만 END\_F 후보를 예약한다. | NONE | 0 | 없음 |

NONE은 별도 스탯 변화가 없다는 뜻이다. 시간 손실·정신력 손실의 방향은 결과 설명에 따르며 감소량과 지속시간의 실제 값은 TBD다. 저림·손목 고정·화면 왜곡의 재생 시간도 TBD로 따로 조정한다. 기존 프로젝트의 수치를 검증 없이 이번 초안에 복사하지 않는다.

> > ### **4.5 사건 플래그와 단서 보장**

| ID | true가 되는 조건 | false가 되는 조건 |
| :---- | :---- | :---- |
| FLAG\_MANUAL\_CONFIRMED | 해당 회차의 수칙서 확인 버튼 선택 | 새 회차 시작 |
| FLAG\_BEFORE\_PHOTO | 현재 의뢰의 수선 전 사진 저장 | 다음 의뢰 접수 |
| FLAG\_AFTER\_PHOTO | 현재 의뢰의 수선 후 사진 저장 | 다음 의뢰 접수 |
| FLAG\_EYE\_TRACKING\_EVENT | 시선 추적 사건 시작 | 시선 추적 대응 완료 |
| FLAG\_SHELF\_MISMATCH\_EVENT | 현재 화면과 녹화의 진열칸 불일치 발견 | 기록 비교 또는 배치 실수 처리 완료 |
| FLAG\_RETURNED\_DOLL\_EVENT | 반송한 동일 번호 인형 재접수 | 해당 접수 판정 완료 |
| FLAG\_PAIN\_VOICE\_EVENT | 인형이 통증 위치를 말하는 사건 시작 | 통증 대응 선택 완료 |
| FLAG\_INTERNAL\_NOTE\_FOUND | 현재 인형 내부 쪽지 발견 | 쪽지 처리 선택 완료 |
| FLAG\_DAY5\_CALL\_FINISHED | 5일차 전화 종료 | 새 회차 시작 |
| FLAG\_VISITOR\_ID\_CHECKED | 방문자 명함과 근무 기록 대조 완료 | 새 회차 시작 |
| FLAG\_VISITOR\_PRESENT | 방문자 장면 시작 | 방문자 장면 종료 |
| FLAG\_DAY7\_DOOR\_SCENE | 7일차 업무 종료 후 문 앞 사건 시작 | 신뢰 선택 완료 |
| FLAG\_DOLL\_ASKS\_PAIN | 인형이 주인공의 통증을 묻는 장면 시작 | 응답 선택 완료 |
| FLAG\_FINAL\_CHOICE\_OPEN | 9일차 최종 선택창 열기 | 최종 행동 확정 |

라벨·영수증·이름 조각을 훼손해도 진상 이해에 필요한 동일 정보는 다른 기록으로 확보할 수 있다. 재확인은 추가 행동/시간의 대가를 갖지만 엔딩에 필요한 정보가 영구 소실되지는 않는다. 동화와 관련된 수칙 위반은 연출과 당장의 자원에만 영향을 주며, 아직 정의하지 않은 숨은 동화 점수로 엔딩을 잠그지 않는다.

> > ### **4.6 Day별 디자인 전달표**

| Day | 새 수칙 ID | 문서 구성 | 스토리 역할 |
| :---- | :---- | :---- | :---- |
| 1 | R\_D1\_01, R\_D1\_02, R\_D1\_03 | 책 본문 3개 | 프롤로그·교육 |
| 2 | R\_D2\_01, R\_D2\_02, R\_D2\_03 | 책 본문 2개 \+ 쪽지 1개 | 첫 업무·미세한 이상 |
| 3 | R\_D3\_01, R\_D3\_02, R\_D3\_03 | 책 본문 2개 \+ 쪽지 1개 | 시선·CCTV·통증 |
| 4 | R\_D4\_01, R\_D4\_02 | 책 본문 1개 \+ 쪽지 1개 | 제조사와 중복 기록 |
| 5 | R\_D5\_01, R\_D5\_02 | 책 본문 1개 \+ 쪽지 1개 | 전화와 내부 쪽지 |
| 6 | R\_D6\_01, R\_D6\_02 | 책 본문 1개 \+ 쪽지 1개 | 방문자 신뢰 검증 |
| 7 | R\_D7\_01, R\_D7\_02 | 책 본문 1개 \+ 쪽지 1개 | 문 앞 대화·신뢰 선택 |
| 8 | R\_D8\_01, R\_D8\_02, R\_D8\_03, R\_D8\_04 | 선택 루트의 본문 1개 \+ 쪽지 1개 | 루트별 단서와 대가 |
| 9 | R\_D9\_01, R\_D9\_02 | 선택 루트의 수칙 1개 | 최종 행동 경고 |
| 10 | NONE | 새 수칙 페이지 없음 | 선택된 엔딩 재생 |

> > ## **5\. 인형 데이터**

등장하는 인형을 한 줄씩 적습니다. 3D 모델 파일명은 드라이브의 .glb 이름과 같게 씁니다.

| ID | 이름 | 3D 모델 | 2D 캐릭터 (Figma) | 처음 등장 Day | 손상 부위 | 수리 단계 수 | 수리 제한 시간(초) | 이상 징후 / 특징 | 관련 수칙 ID |
| :---- | :---- | :---- | :---- | :---- | :---- | :---- | :---- | :---- | :---- |
| DOLL\_TEDDY | 고미 인형 | teddy\_bear\_repair.glb | TBD | TBD | TBD | TBD | TBD | TBD | TBD |
| DOLL\_SQUIRREL | 다람쥐 인형 | squirrel\_repair.glb | TBD | TBD | TBD | TBD | TBD | TBD | TBD |
| DOLL\_SHEEP | 양 인형 | sheep\_repair.glb | TBD | TBD | TBD | TBD | TBD | TBD | TBD |
| DOLL\_FROG | 개구리 인형 | frog\_repair.glb | TBD | TBD | TBD | TBD | TBD | TBD | TBD |

손님이나 NPC가 있다면 같은 방식으로 NPC\_001 표를 하나 더 만들어주세요.

> > ## **6\. Day별 난이도 밸런스**

난이도는 이 표의 숫자만 바꿔서 조절합니다. Codex는 행 하나를 DayData 하나로 만들기 때문에, 숫자를 바꾸면 코드 수정 없이 밸런스가 바뀝니다.

| Day | 시작 시각(분) | 종료 시각(분) | 시간 배율 | 시작 정신력 | 수리할 인형 ID | 새 수칙 ID | 이상 현상 확률(%) | 정신력 자연 감소(점/게임 1시간) | 클리어 조건 | 비고 |
| :---- | :---- | :---- | :---- | :---- | :---- | :---- | :---- | :---- | :---- | :---- |
| 1 | TBD | TBD | 0 | 100 | NONE | R\_D1\_01, R\_D1\_02, R\_D1\_03 | 0 | 0 | FLAG\_MANUAL\_CONFIRMED \= true AND ACTION \= FINISH\_ORIENTATION | 프롤로그·교육. 실제 수선 없음. 시간 진행 없음. |
| 2 | TBD | TBD | TBD | 전날 값 유지 | TBD | R\_D2\_01, R\_D2\_02, R\_D2\_03 | TBD | TBD | TBD |   |
| 3 | TBD | TBD | TBD | TBD | TBD | R\_D3\_01, R\_D3\_02, R\_D3\_03 | TBD | TBD | TBD |   |
| 4 | TBD | TBD | TBD | TBD | TBD | R\_D4\_01, R\_D4\_02 | TBD | TBD | TBD |   |
| 5 | TBD | TBD | TBD | TBD | TBD | R\_D5\_01, R\_D5\_02 | TBD | TBD | TBD | (예시) 중간 반전 |
| 6 | TBD | TBD | TBD | TBD | TBD | R\_D6\_01, R\_D6\_02 | TBD | TBD | TBD |   |
| 7 | TBD | TBD | TBD | TBD | TBD | R\_D7\_01, R\_D7\_02 | TBD | TBD | TBD |   |
| 8 | TBD | TBD | TBD | TBD | TBD | R\_D8\_01, R\_D8\_02, R\_D8\_03, R\_D8\_04 | TBD | TBD | TBD |   |
| 9 | TBD | TBD | TBD | TBD | TBD | R\_D9\_01, R\_D9\_02 | TBD | TBD | TBD |   |
| 10 | TBD | TBD | 0 | TBD | NONE | NONE | 0 | 0 | ACTION \= ENDING\_PLAYBACK\_FINISHED | 엔딩 전용. 히든 협상 외 추가 분기 없음. |

난이도는 보통 세 가지 수단으로 올립니다: 수칙 개수 늘리기, 이상 현상 확률 올리기, 시간 배율을 빨리해 여유 줄이기. 한 Day에 세 개를 한꺼번에 올리지 않는 것을 추천합니다.

> > ## **7\. 게임오버·엔딩 조건**

2026.11.22 작성 초안. 스토리 엔딩은 END\_A\~END\_I 총 9개다. 기존 END\_GOOD·END\_BAD 예시를 아래 분기로 교체한다. 업무 실패는 엔딩 수집·회차 클리어로 세지 않는다. 엔딩 이름은 화면에 그대로 출력한다.

> > ### **7.1 엔딩 이름과 발생 조건**

| ID | 종류 | 이름 | 발생 조건 | 판정 시점 | 연결 스토리보드 컷 | 재시작 위치 |
| :---- | :---- | :---- | :---- | :---- | :---- | :---- |
| END\_INSANE | 업무 실패 | 작업 중 기절 | DAY \>= 2 AND DAY \<= 9 AND STAT\_SANITY \<= 0 AND FLAG\_STORY\_LOCK \= false | 작업 중 즉시 | TBD | 현재 Day 업무 시작 체크포인트 |
| END\_TIMEOUT | 업무 실패 | 오늘 업무 미완료 | DAY \>= 2 AND DAY \<= 7 AND STAT\_TIME \>= DAY\_END\_TIME AND FLAG\_DAY\_WORK\_CLEARED \= false AND FLAG\_STORY\_LOCK \= false | 해당 Day 영업시간 종료 | TBD | 현재 Day 업무 시작 체크포인트 |
| END\_A | 엔딩 | 깨달았구나 | DAY \= 10 AND ROUTE \= DOLL AND CHOICE\_D9 \= ESCAPE\_ALONE | Day9 행동 완료 시 예약 / Day10 시작 시 재생 | TBD | 타이틀 |
| END\_B | 엔딩 | 영원히, 영원히 | DAY \= 10 AND ROUTE \= DOLL AND CHOICE\_D9 \= KEEP\_WORKING | Day9 행동 완료 시 예약 / Day10 시작 시 재생 | TBD | 타이틀 |
| END\_C | 엔딩 | 인과응보 | DAY \= 10 AND ROUTE \= DOLL AND CHOICE\_D9 \= DESTROY\_DOLLS AND CHOICE\_AFTER\_DESTROY \= STAY | Day9 파괴 후 추가 선택 시 예약 / Day10 시작 시 재생 | TBD | 타이틀 |
| END\_D | 엔딩 | 거울 | DAY \= 10 AND ROUTE \= DOLL AND CHOICE\_D9 \= DESTROY\_DOLLS AND CHOICE\_AFTER\_DESTROY \= FLEE | Day9 파괴 후 추가 선택 시 예약 / Day10 시작 시 재생 | TBD | 타이틀 |
| END\_E | 엔딩 | 순진하긴 | DAY \= 10 AND ROUTE \= DOLL AND CHOICE\_D9 \= CALL\_VISITOR\_AGAIN | Day9 통화 종료 시 예약 / Day10 시작 시 재생 | TBD | 타이틀 |
| END\_F | 엔딩 | 쉽네, 쉬워 | DAY \= 10 AND ROUTE \= CORP AND (CHOICE\_D9 \= FOLLOW\_VISITOR OR (CHOICE\_D9 \= REVEAL\_IDENTITY AND FLAG\_IDENTITY\_CORRECT \= true AND CHOICE\_JOB\_OFFER \= REJECT)) | 동행은 Day9 예약 / 히든 제안 거절은 Day10 즉시 확정 | TBD | 타이틀 |
| END\_G | 엔딩 | 지금은 이미 늦었지 | DAY \= 10 AND ROUTE \= CORP AND CHOICE\_D9 \= GIVE\_UP\_ESCAPE | Day9 철회 행동 시 예약 / Day10 시작 시 재생 | TBD | 타이틀 |
| END\_H | 엔딩 | 어이쿠, 곤란해요 | DAY \= 10 AND ROUTE \= CORP AND CHOICE\_D9 \= AMBUSH\_VISITOR | Day9 제압 행동 시 예약 / Day10 시작 시 재생 | TBD | 타이틀 |
| END\_I | 히든 엔딩 | 성공한 인생 | DAY \= 10 AND ROUTE \= CORP AND CHOICE\_D9 \= REVEAL\_IDENTITY AND META\_CLEAR\_COUNT \>= 1 AND RUN\_INDEX \>= 2 AND FLAG\_CLUE\_CARD \= true AND FLAG\_CLUE\_DEVELOPMENT \= true AND FLAG\_CLUE\_B11 \= true AND FLAG\_IDENTITY\_CORRECT \= true AND CHOICE\_JOB\_OFFER \= ACCEPT | Day9 정체 추리 후 협상 예약 / Day10 입사 수락 시 확정 | TBD | 타이틀 |

Day1에는 업무 실패가 없다. Day8\~9는 정상/비정상 의뢰 비율이 크게 달라지는 서사 구간이므로 수익 목표나 영업시간 초과로 강제 엔딩을 만들지 않는다. 정신력 소진 시에는 현재 Day의 업무 시작 체크포인트에서 재도전한다. 대화·최종 선택·엔딩 재생 중에는 FLAG\_STORY\_LOCK \= true로 설정하여 기절이나 시간 초과가 엔딩을 덮어쓰지 못하게 한다.

END\_INSANE·END\_TIMEOUT은 템플릿 호환을 위한 ID를 유지하지만 실제 동작은 해당 Day 재도전이다. 재도전하면 당일 시간·정신력·의뢰·선택 플래그를 체크포인트 상태로 복원한다. 이전 Day에 확정한 루트와 계정의 엔딩 감상 기록은 유지한다.

> > ### **7.2 선택 버튼과 상태값**

| 선택 시점 | 화면에 표시할 선택 문구 | 기록 필드 | 저장값 |
| :---- | :---- | :---- | :---- |
| Day7 토끼 대화 종료 | 인형의 말을 듣는다 | ROUTE | DOLL |
| Day7 토끼 대화 종료 | 찾아온 사람을 믿는다 | ROUTE | CORP |
| Day9 인형 루트 | 혼자라도 탈출한다 | CHOICE\_D9 | ESCAPE\_ALONE |
| Day9 인형 루트 | 그냥 계속 일한다 | CHOICE\_D9 | KEEP\_WORKING |
| Day9 인형 루트 | 인형들을 다 찢어 버린다 | CHOICE\_D9 | DESTROY\_DOLLS |
| Day9 파괴 후 | 현장에 남아 연결의 중심을 찾는다 | CHOICE\_AFTER\_DESTROY | STAY |
| Day9 파괴 후 | 가위를 내려놓고 밖으로 도망친다 | CHOICE\_AFTER\_DESTROY | FLEE |
| Day9 인형 루트 | 서 대리에게 다시 전화한다 | CHOICE\_D9 | CALL\_VISITOR\_AGAIN |
| Day9 회사 루트 | 그를 믿고 탈출한다 | CHOICE\_D9 | FOLLOW\_VISITOR |
| Day9 회사 루트 | 뭔가 이상하다. 돌아간다 | CHOICE\_D9 | GIVE\_UP\_ESCAPE |
| Day9 회사 루트 | 그를 제압하고 출입증을 빼앗는다 | CHOICE\_D9 | AMBUSH\_VISITOR |
| Day9 회사 루트·히든 해금 | 당신의 정체를 안다 | CHOICE\_D9 | REVEAL\_IDENTITY |
| Day10 히든 협상 | 입사한다 | CHOICE\_JOB\_OFFER | ACCEPT |
| Day10 히든 협상 | 거절한다 | CHOICE\_JOB\_OFFER | REJECT |

파괴 분기는 선택 직후 경고와 첫 상처 공유를 보여 주고 \[계속 찢는다\]를 다시 확인한 때에만 CHOICE\_D9 \= DESTROY\_DOLLS를 확정한다. 취소하면 Day9 원래 선택창으로 돌아간다. 가위로 낡은 실을 자르는 정상 수선이나 단순 수칙 위반은 C/D 조건이 아니다.

Day9의 정체 추리 실패는 REVEAL\_IDENTITY를 확정하지 않고 원래 선택창으로 돌아간다. Day7 신뢰 선택과 Day9 행동은 각각 하나의 값만 보관한다. 루트와 선택 조합이 맞지 않으면 엔딩을 임의 선택하지 말고 마지막 선택 체크포인트를 복구한다.

> > ### **7.3 히든 I 해금과 정답**

| ID | 조건 또는 값 | 설명 |
| :---- | :---- | :---- |
| UNLOCK\_IDENTITY | META\_CLEAR\_COUNT \>= 1 AND RUN\_INDEX \>= 2 AND FLAG\_CLUE\_CARD \= true AND FLAG\_CLUE\_DEVELOPMENT \= true AND FLAG\_CLUE\_B11 \= true AND ROUTE \= CORP | 정체 추리 선택지의 표시 조건 |
| FLAG\_CLUE\_CARD | true | 이번 회차 Day6 명함 또는 복구된 방문 기록에서 회사·인재개발팀·대리 확인 |
| FLAG\_CLUE\_DEVELOPMENT | true | 이번 회차 Day8 회사 루트 문서에서 신규 인형 개발과 관찰·회수 업무 확인 |
| FLAG\_CLUE\_B11 | true | 이번 회차 Day8 손목 반응과 B-11 기록의 연결 확인 |
| IDENTITY\_COMPANY | DAON\_TOY | 다온토이. 회사명은 스토리의 가칭 |
| IDENTITY\_DEPARTMENT | NEW\_DOLL\_DEVELOPMENT | 신규 인형 개발부서 |
| IDENTITY\_RANK | DEPUTY | 대리 |
| IDENTITY\_ROLE | OBSERVE\_AND\_RETRIEVE | 현장 관찰·실험체 회수 담당 |
| FLAG\_IDENTITY\_CORRECT | true | 회사·부서·직급·역할의 선택이 모두 정답일 때 설정 |

‘2번 이상 플레이’는 엔딩 1회 감상 완료 후 새 회차를 시작한 경우다. 새 게임 버튼만 반복 클릭하거나 업무 실패로 재도전한 횟수는 포함하지 않는다. 1회차에도 단서 자체는 존재하되, 이전 기록과 비교하는 추리 선택은 위 조건을 충족할 때 열린다. 정답은 자유 입력 대신 증거와 답안을 연결하는 선택식으로 판정한다.

A\~H는 Day9 마지막 행동으로 확정하고 Day10에 재생한다. 히든은 원 스토리의 입사 거래를 살리기 위해 예외적으로 Day9에 협상 진입을 예약하고 Day10의 \[입사한다 / 거절한다\]로 I/F를 최종 확정한다. 정체를 맞혔다는 이유만으로 I를 자동 부여하지 않는다.

> > ### **7.4 엔딩별 마지막 화면**

| 엔딩 ID | 마지막 장면 | 구별되는 결과 |
| :---- | :---- | :---- |
| END\_A | 거울 속 단추 눈과 봉제선 사이의 피, 뒤쪽 인형 실루엣 | 공간에서는 탈출했지만 동화는 이미 몸을 따라왔다 |
| END\_B | 솜으로 된 손과 발, 다시 바늘을 집는 작은 손 | 계속 일하기를 택해 수선소의 일부가 되었다 |
| END\_C | 다른 인형들의 천과 부품으로 조립된 몸, 수선 완료 꼬리표 | 현장에 남아 타인의 손으로 다시 조립된다 |
| END\_D | 찢긴 인형과 같은 상처의 시신을 알리는 뉴스 | 도주 중 붙잡혀 자신이 가한 손상을 돌려받는다 |
| END\_E | 솜 손 옆 받지 않는 전화, 옆 칸 장난감 전화벨 | 구조 요청을 거절당한 채 기다리다 인형이 된다 |
| END\_F | 연구실의 낮은 눈높이, B-11 제품 촬영 회전판 | 회사의 약속을 믿고 실험체로 회수된다 |
| END\_G | 회수 중 머리 손상을 덧댄 천, 충격 후 반응 검사표 | 마지막 철회도 회수를 막지 못한다 |
| END\_H | 저항할 때마다 표시되는 반응 양호 | 저항이 신제품의 행동 데이터로 소비된다 |
| END\_I | 급여 알림을 확인한 주인공이 새 알바생에게 전화 | 인간의 외형을 지키며 다른 사람을 실험체로 넘기는 직원이 된다 |

B/E는 변형 장면을 공유해도 마지막 소품과 독백을 구분한다. F/G/H는 연구실 장면을 공유해도 손상 부위·검사 문구·주인공의 행동을 다르게 보여 준다. I의 마지막 전화 대사는 ‘거기서 나가고 싶으세요?’로 5일차와 연결한다. 이 표의 설명 문장은 제작 메모이며, 엔딩 화면에 자동 자막으로 출력할 문구가 아니다.

> > ### **7.5 저장·재시작과 판정 우선순위**

| ID | 타입 | 초기값 | 갱신 기준 |
| :---- | :---- | :---- | :---- |
| DAY | 정수 | 1 | 날짜 전환 |
| ROUTE | 열거형 | NONE | Day7 신뢰 선택 완료 |
| CHOICE\_D9 | 열거형 | NONE | Day9 최종 행동 확인 완료 |
| CHOICE\_AFTER\_DESTROY | 열거형 | NONE | 파괴 후 남기/도주 선택 완료 |
| CHOICE\_JOB\_OFFER | 열거형 | NONE | Day10 히든 협상 응답 |
| FLAG\_IDENTITY\_CORRECT | 불리언 | false | 정체 추리 정답 확인 |
| FLAG\_CLUE\_CARD | 불리언 | false | 이번 회차 명함 증거 조사 |
| FLAG\_CLUE\_DEVELOPMENT | 불리언 | false | 이번 회차 개발 문서 증거 조사 |
| FLAG\_CLUE\_B11 | 불리언 | false | 이번 회차 B-11 기록 조사 |
| FLAG\_STORY\_LOCK | 불리언 | false | 대화·선택·엔딩 시작 시 true, 종료 시 false |
| FLAG\_DAY\_WORK\_CLEARED | 불리언 | false | 그 Day의 작업 완료 조건 충족 |
| DAY\_END\_TIME | 게임 분 | TBD | 6장 Day별 종료 시각을 참조 |
| PENDING\_END | 열거형 | NONE | Day9 행동 확정 후 END\_A\~END\_H 또는 IDENTITY\_OFFER 기록 |
| META\_CLEAR\_COUNT | 정수 | 0 | A\~I 엔딩 마지막 장면 감상 완료 시 1회 증가 |
| RUN\_INDEX | 정수 | 1 | 엔딩 감상 완료 후 ‘새 회차’ 시작 시 증가 |

판정 순서: ① Day10의 확정 엔딩 또는 히든 협상 ② 스토리 잠금 확인 ③ 작업 중 기절 ④ Day2\~7 업무 시간 초과. 동일 프레임에서 시간 초과와 기절이 겹치면 기절 재도전만 처리한다. 확정된 엔딩을 정신력이나 수칙 위반으로 변경하지 않는다.

META\_CLEAR\_COUNT는 엔딩 완료 저장 시 회차 완료 플래그와 함께 한 번만 증가한다. 이어하기로 마지막 화면을 다시 보거나 엔딩 갤러리에서 재생해도 증가하지 않는다. Day7 분기 재감상은 새 회차가 아니며 RUN\_INDEX를 올리지 않는다. 회차 클리어 전 단순 새 게임은 RUN\_INDEX를 올리지 않는다.

새 회차에서는 DAY·ROUTE·선택·현재 회차 단서 플래그를 초기화한다. META\_CLEAR\_COUNT와 이미 본 엔딩/단서의 갤러리는 유지한다. 이전 단서를 갤러리에서 읽는 것만으로 이번 회차의 단서 플래그를 true로 바꾸지 않는다.

> > ## **8\. 화면·연출·에셋 연결**

게임 안 화면과 Figma 프레임, 에셋 파일을 연결합니다. 디자인팀이 새 화면을 만들면 여기에 한 줄 추가해주세요.

| ID | 화면 이름 | Figma 페이지 / 프레임 | 사용 에셋 | 등장 시점 | 사운드 | 상태 |
| :---- | :---- | :---- | :---- | :---- | :---- | :---- |
| UI\_TITLE | 게임 시작화면 | TBD | TBD | 게임 실행 시 | TBD | 디자인 예정 |
| CUT\_PROLOGUE | 프롤로그 영상 | TBD | TBD (영상 파일명) | 새 게임 시작 시 | TBD | 제작 예정 |
| UI\_BOOK | 책·쪽지 연출 | 03\_책\_쪽지\_연출 / 01\_closed\_book\~04\_note\_closeup | TBD | 매 Day 시작 | TBD | Figma 완료 |
| UI\_BOOK\_DAY | Day별 수칙서 페이지 | TBD (Day1수칙서\~Day10수칙서) | 수칙 문구는 4장 표에서 | 매 Day 시작 | TBD | 디자인 예정 |
| UI\_SHELF | 진열대 | 02\_진열대 | TBD | TBD | TBD | Figma 완료 |
| UI\_DOLL\_2D | 2D 인형 캐릭터 | 04\_2D\_인형\_캐릭터 | TBD | TBD | TBD | Figma 완료 |

> > ## **9\. 미정 사항과 Codex 전달 방법**

**미정 사항** — 작성하다 막히는 질문은 여기에 적고, 정해지면 체크합니다.

> > •         ☐ (예시) 정신력은 다음 Day로 이어지는가, 매일 초기화되는가?

> > •         ☑ 가짜 수칙은 Day2부터 도입한다. 문구와 결과는 4장을 따른다.

> > •         ☑ 업무 실패는 현재 Day 업무 시작 체크포인트에서 재도전한다. 엔딩 기록과 회차 계산은 7장을 따른다.

**Codex에 넘기는 방법**

> > 1\.       문서를 고친 뒤 \*\*파일 → 다운로드 → Markdown(.md)\*\*으로 받아 프로젝트의 docs/spec/game\_spec.md에 덮어쓰고 커밋합니다.

> > 2\.       처음 한 번은 이렇게 요청합니다.

docs/spec/game\_spec.md 명세서를 기준으로 게임에 반영해줘.  
 \- 수치(정신력, 시간, Day별 난이도 등)는 코드에 흩어 넣지 말고 한 곳(GameBalance ScriptableObject)에 모아줘.  
 \- 수칙서 문구는 Day별로 한 곳에 모아서 책 UI가 거기서 읽어가게 해줘.  
 \- TBD는 임시값으로 두고 목록으로 알려줘.  
 \- 시작 전에 만들/수정할 파일 목록부터 보여줘.

> > 3\.       이후에는 md를 덮어쓴 뒤 Codex에게 “docs/spec/game\_spec.md가 업데이트됐어. git diff로 바뀐 부분만 확인해서 반영해줘”라고만 하면 됩니다.

> > 

> > 

