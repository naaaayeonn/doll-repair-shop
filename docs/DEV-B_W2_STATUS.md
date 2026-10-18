# DEV-B W2 실행 기록

> 정정: 아래는 최초 골격 기록이며 당시 W2 전체 플레이가 가능한 상태는 아니었다.
> 2026-09-25에 시간만으로 완료되던 봉제·미연결 버튼·불완전한 뷰어를 교체했다.
> 현재는 `ShiftSession`으로 주문 → 살펴보기 → 봉제 → 클릭 진열 → 시간 종료 정산을 연결한다.
> 봉제는 UI 메시로 그리며 진열 드래그&드롭은 최신 요청에 따라 클릭 배치로 변경됐다.
> 최신 완료/제한 항목은 `DEV-B_W3_HANDOFF.md`를 따른다.

## 구현 범위

W2는 한 주문의 표시·살펴보기·봉제선 수선·완료 이벤트까지 이어지는 View 계층 골격으로 제한했다. 주문 판정, 보상, 진열 슬롯의 권위 상태는 `DollShop.Core`가 소유한다.

## 완료한 항목

- `SeamMinigame`: 드래그 시작/이동/종료 구독, 단조 진행도, 경로 오차 누적, 정확도 계산, LineRenderer 실 그리기, 완료 시 `RepairInput` 전달
- `DollInspector3D`: AssetRegistry 키 기반 임시 인형 프리팹 생성, RenderTexture 바인딩, 회전/핀치 확대 API, 종료 시 정리
- W1 씬/세이프 에어리어 자산은 그대로 유지

## 통합 연결 지점

- `SeamMinigame.OnCompleted`를 `OrderSystem.SubmitRepair(OrderId, RepairInput)` 호출부에 연결한다.
- `DollInspector3D.Open/Close`를 주문서의 살펴보기 버튼에 연결한다.
- 진열 드래그&드롭 UI는 Core의 `ShowroomSlots` API가 확정된 뒤 슬롯 프리팹에 연결한다.

## 검증 기준

- 에디터에서는 마우스 입력으로도 드래그 수선 경로를 시험할 수 있다.
- 실기기에서는 `TouchInput`의 정전식 터치 이벤트를 통해 같은 경로를 시험해야 한다.
- W2 게이트인 5단계 1회전은 아직 Core 주문 발행/정산 UI 연결 전이므로, 이 커밋에서 “완료”로 주장하지 않는다.
