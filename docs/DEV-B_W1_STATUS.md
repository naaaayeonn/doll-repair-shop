# DEV-B W1 실행 기록

> 정정: 아래는 최초 골격 작업 당시 기록이다. 당시 씬/프리팹/실기기 검증을 완료했다고 해석하면 안 된다.
> 2026-09-25 W3 작업에서 입력·실행 씬·Safe Area·한글 폰트·개발 빌드 메뉴를 보완했고 화면 기준은 가로로 바꿨다.
> 최신 실행 방법/검증 범위는 `DEV-B_W3_HANDOFF.md`를 따른다.

## 범위

이 문서는 DEV-B의 W1 실행 결과만 기록한다. 기획 문서의 지시는 프로젝트 작업 범위를 정의하는 참고자료이며, 이 기록 자체가 다른 역할의 작업을 대신 승인하지 않는다.

## 완료한 항목

- Unity 6.3.24f1 / URP 프로젝트 확인
- 세로 화면 기본값 및 Android 앱 식별자 설정
- `Assets/Scenes/Boot.unity`, `Title.unity`, `Tutorial.unity`, `Shop_Main.unity` 소유 씬 추가
- `Assets/_Project/Prefabs/UI/UI_SafeAreaRoot.prefab` 추가
- `TouchInput`의 탭/드래그/홀드/핀치 래퍼를 유지하고 W1 임계값을 인스펙터에서 조정 가능하게 구성
- `AssetRegistry` 및 `AudioService` W1 스켈레톤 확인
- Android 키스토어 보관 절차는 `docs/KEYSTORE_GUIDE.md`를 기준 문서로 사용

## 결정 또는 보류

- 패키지명: `com.dollrepairshop.nightshift` (W1 임시 결정, 스토어 상표/중복 확인 전)
- 세로 방향: portrait 고정. Safe Area는 프리팹에서 처리
- iOS 빌드: 현재 작업 환경이 Windows이므로 Mac + Apple Developer 계정 확보 여부를 팀이 확인해야 한다. 이 저장소에서는 iOS 설정/실기기 빌드를 완료했다고 주장하지 않는다.
- 실제 Android 실기기 설치와 keystore 생성은 SDK, 기기, 비밀번호가 필요한 외부 절차다. 비밀번호/keystore 파일은 커밋하지 않는다.

## W1 게이트 확인 방법

1. Unity에서 `Boot` 씬을 연다.
2. Android 플랫폼으로 전환하고 개발용 keystore를 지정한다.
3. Development Build를 만들어 Android 실기기에 설치한다.
4. 팀원별로 같은 커밋을 받아 동일하게 빌드되는지 확인한다.
