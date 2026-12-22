# 연결과 꾸미기

## 내 Discord 앱 만들기

채팅을 읽으려면 내 이름으로 만든 Discord 앱이 하나 필요합니다. 처음 한 번만 하면 됩니다.

1. [Discord 개발자 페이지](https://discord.com/developers/applications)에서 **New Application**을 누르고 이름을 정합니다.
2. **OAuth2** 메뉴의 **Redirects**에 `http://127.0.0.1:29170/discord`를 넣고 저장합니다.
3. 같은 메뉴의 **Public Client**를 켭니다. 켜 두면 로그인이 자동으로 연장됩니다. 끄면 약 일주일마다 다시 로그인해야 합니다.
4. **General Information**의 **Application ID**를 복사해 게임에 붙여넣습니다.

클라이언트 시크릿은 필요하지 않습니다. 어디에도 넣지 마세요. 앱은 만든 사람의 계정으로 쓰는 것을 기준으로 합니다.

## 권한과 저장

| 권한 | 쓰는 곳 |
| --- | --- |
| `identify` | 나를 멘션한 메시지 찾기 |
| `rpc` | 이 컴퓨터의 Discord 앱에 연결 |
| `messages.read` | 고른 채널의 메시지 읽기 |

- 로그인 정보는 이 기기의 게임 설정에만 저장합니다. 내보낸 프로필이나 `Mods` 폴더에는 들어가지 않습니다.
- 메시지는 저장하지 않습니다. 프로필 사진만 Discord의 이미지 서버에서 받습니다.
- **로그아웃**을 누르면 이 기기의 로그인 정보와 채널을 지웁니다. 권한까지 거두려면 Discord의 **설정 → 승인한 앱**에서 앱을 해제하세요.
- 비공개 채널을 고르면 방송 화면에도 그대로 나옵니다.

## 연결이 안 될 때

- **Discord 앱을 켜 주세요**: 데스크톱 앱이 필요합니다. 브라우저의 Discord에는 연결할 수 없습니다.
- **Discord가 이 앱을 거절했어요**: 애플리케이션 ID가 맞는지, 리디렉션 주소를 저장했는지 확인하세요.
- **이 채널을 읽을 수 없어요**: Discord에서 내가 볼 수 있는 채널인지 확인하세요.
- **다른 프로그램이 로그인 주소를 쓰고 있어요**: 29170 포트를 쓰는 프로그램을 끄고 다시 로그인하세요.

## 메시지 표시

- 같은 사람이 7분 안에 이어 쓴 메시지는 한 이름 아래에 묶입니다.
- 스포일러는 가린 채로 보입니다. 사진과 파일, 스티커는 이름으로 표시합니다. 서버 전용 이모지는 `:이름:`으로 보입니다.
- 모든 채팅 요소가 같은 채널을 보여줍니다.

## 개발용 확인

폴더 구조와 지켜야 할 계약은 [architecture.md](architecture.md)를 보세요. 경로 설정은 [설정 예시](../.env.example)를 `.env`로 복사해 바꿉니다.

| 명령 | 확인하는 내용 |
| --- | --- |
| `./scripts/run.sh build` | 모드와 테스트 빌드 |
| `./scripts/run.sh check` | 빌드 후 테스트를 나란히 실행. `ELEMENT_DISCORD_INSTALLED=1`이면 켜져 있는 Discord 앱과의 연결도 확인 |
| `./scripts/run.sh ui-check` | 별도 Unity 프로젝트에서 한국어·영어 화면을 그려 `build/ElementDiscord-preview/`에 저장 |
| `./scripts/run.sh package` | 테스트 후 `build/ElementDiscord.zip` 생성과 검증 |
| `./scripts/run.sh install` | 검증한 두 파일을 `Mods/ElementDiscord`에 설치 |
