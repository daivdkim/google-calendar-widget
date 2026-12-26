<p align="center">
  <img src="assets/app-icon.png" width="72" height="72" alt="Google Calendar Desktop Widget 아이콘" />
</p>

# Google Calendar Desktop Widget
> WinForms + Edge WebView2 기반의 가벼운 Windows용 구글 캘린더 · 할 일 통합 데스크톱 위젯

[English](README.md) | **한국어**

Material 3 (GM3 Light) 디자인, 투명 클릭 통과 배경, 깜빡임 없는 패널 펼침/접힘 애니메이션, 자석 스냅 기능을 갖춘 Windows 바탕화면 위젯입니다. 모든 데이터는 별도 중계 서버 없이 사용자 PC에서만 처리됩니다.

<p align="center">
  <img src="docs/preview-ko.png" alt="Google Calendar Desktop Widget 미리보기 (캘린더 · 할 일 나란히 보기)" width="840" />
</p>

## 설치 / 시작하기 (Installing / Getting started)

**요구 사항**
- Windows 10 또는 Windows 11 (x64)
- [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) (Windows 11 및 대부분의 Windows 10에 기본 설치)
- .NET Framework 4.x (Windows 기본 내장)

[GitHub Releases](https://github.com/daivdkim/google-calendar-widget/releases)에서 최신 릴리스를 내려받아 설치하세요.

#### 방법 1 — 설치 파일 (`setup.exe`, 권장)
`GoogleCalendarWidget-v1.3.0-setup.exe`를 실행하세요. 관리자 권한 없이 `%LOCALAPPDATA%\Programs\GoogleCalendarWidget`에 설치되며, 시작 메뉴 바로가기(바탕화면 바로가기는 선택)를 만들어 줍니다. 새 버전을 덮어 설치해도 `bin\config.json`, `data\`, `userdata\`는 유지되며, 삭제할 때도 로그인 정보와 설정을 남길지(기본값: **남기기**) 선택할 수 있습니다.

#### 방법 2 — 무설치 압축 파일 (`win-x64.zip`)
`GoogleCalendarWidget-v1.3.0-win-x64.zip`을 원하는 폴더에 압축 해제한 뒤 `launch.cmd` (또는 `bin\GoogleCalendarWidget.exe`)를 실행하세요.

```shell
# GoogleCalendarWidget-v1.3.0-win-x64.zip 압축 해제 후:
launch.cmd
```

- **zip 업데이트 방법:** 실행 중인 위젯을 먼저 종료한 뒤, 새 버전을 **기존에 쓰던 폴더에 덮어써야** `data\`, `userdata\`, `bin\config.json` 설정이 유지됩니다.
- **zip → `setup.exe`로 설정 옮기기:** `setup.exe`로 설치한 뒤 위젯이 열렸으면 종료하고, 기존 zip 폴더의 `data\`와 `bin\config.json`을 `%LOCALAPPDATA%\Programs\GoogleCalendarWidget\`에 복사하면 됩니다 (`userdata\`는 WebView2 캐시라 복사하지 않아도 무방합니다).

실행하면 작업 표시줄 트레이 아이콘과 함께 바탕화면에 위젯이 표시됩니다. 코드 서명이 없는 오픈소스 빌드이므로 `setup.exe` 또는 앱 첫 실행 시 Windows SmartScreen 경고가 뜰 수 있으며, 공식 릴리스를 받았다면 **추가 정보 → 실행**을 누르면 됩니다.

Windows 시작 시 자동 실행하려면 위젯 **`⋮`** 메뉴 또는 트레이 아이콘 우클릭 메뉴에서 **`Windows 시작 시 자동 실행`**을 켜기만 하면 됩니다.

### 초기 설정 (Initial Configuration)

모든 인증 키와 토큰은 로컬 `data\` 폴더에만 저장되며 Git 및 릴리스 압축파일에서 완전히 제외됩니다. 모든 저장 토큰은 **Windows DPAPI (`CurrentUser`)**로 암호화되어 평문 토큰 파일이 남지 않습니다.

```text
GoogleCalendarWidget/
└── data/
    ├── oauth_client.json        # 통합 OAuth 2.0 데스크톱 키 (Calendar + Tasks)
    └── oauth_token.dat          # DPAPI로 암호화된 통합 토큰 (로그인 시 자동 생성)
```

> 기존 개별 경로(`data\calendar\token.dat`, `data\tasks\token.dat`)도 폴백으로 지원되며, 예전 평문 `data\tasks\token.json` 파일이 남아 있으면 실행 시 자동으로 DPAPI 암호화(`data\tasks\token.dat`)로 전환하고 평문 파일은 삭제됩니다.

#### 1단계 — Google Cloud 프로젝트 만들기
- **[새 프로젝트 만들기](https://console.cloud.google.com/projectcreate)** 페이지를 열고 이름(예: `calendar-widget`)을 입력한 뒤 **만들기**를 클릭합니다.

#### 2단계 — 필수 API 사용 설정
상단 바에서 방금 만든 프로젝트가 선택돼 있는지 확인한 뒤, 두 API를 각각 활성화합니다.
- **[Google Calendar API](https://console.cloud.google.com/apis/library/calendar-json.googleapis.com)** → **사용** 클릭
- **[Google Tasks API](https://console.cloud.google.com/apis/library/tasks.googleapis.com)** → **사용** 클릭

#### 3단계 — OAuth 동의 화면 설정 및 **프로덕션 전환 (중요!)**
- **[OAuth 동의 화면](https://console.cloud.google.com/apis/credentials/consent)** 페이지를 엽니다.
- **외부(External)**를 선택하고 앱 이름·이메일을 입력해 저장합니다.
- 게시 상태를 반드시 **앱 게시(Publish app)**로 눌러 **`프로덕션(In production)`**으로 바꿔주세요.
  - **이유:** **테스트(Testing)** 상태로 두면 Google 정책상 **7일마다 로그인이 풀립니다.**
  - 본인 PC에서만 쓰는 경우 구글 앱 검수를 제출할 필요가 없으며, 로그인할 때 경고 화면이 뜨면 **고급 → `<앱 이름>`(으)로 이동(안전하지 않음)**을 한 번만 누르면 됩니다.

#### 4단계 — 데스크톱 OAuth 클라이언트 키 발급
- **[OAuth 클라이언트 ID 만들기](https://console.cloud.google.com/apis/credentials/oauthclient)** (또는 **[사용자 인증 정보](https://console.cloud.google.com/apis/credentials)** → **+ 사용자 인증 정보 만들기 → OAuth 클라이언트 ID**)를 엽니다.
- 애플리케이션 유형에서 **데스크톱 앱**을 선택해 생성한 뒤 JSON 파일을 내려받습니다.

#### 5단계 — 위젯 안에서 1클릭 로그인
- 위젯을 실행하고 **`⋮` → Google 계정 연결...**을 엽니다(처음 실행 시 자동으로 열림).
- 내려받은 JSON 파일을 선택한 뒤 **Google 계정으로 로그인**을 누르면 캘린더·할 일·생일이 자동 연동됩니다(통합 OAuth 사용 시 `ical_url.txt` 불필요).

> **보안 주의:** OAuth JSON 파일, 암호화된 `*.dat` 토큰, 비공개 iCal 주소는 절대 외부에 공유하지 마세요.

## 개발 환경 (Developing)

저장소를 클론한 뒤, 공식 NuGet에서 Microsoft WebView2 SDK DLL을 내려받습니다(바이너리 DLL은 Git에 커밋하지 않습니다).

```powershell
git clone https://github.com/daivdkim/google-calendar-widget.git
cd google-calendar-widget
powershell -ExecutionPolicy Bypass -File scripts\fetch-webview2.ps1
```

### 빌드 (Building)

Visual Studio 솔루션 없이 Windows 기본 64비트 .NET Framework 4.0 `csc.exe`로 바로 빌드됩니다.

```cmd
build.cmd
```

`csc.exe` 4.0 기준이므로 C# 코드는 반드시 **C# 5 문법**을 유지해야 합니다(`?.`, `$""` 문자열 보간, expression-bodied 멤버 사용 금지). `www\` 아래 HTML/CSS/JS/SVG만 수정한 경우에는 재빌드 없이 `GoogleCalendarWidget.exe`만 재시작하면 반영됩니다.

### 배포 / 버전업 (Deploying / Publishing)

버전 기준 파일은 루트의 [`VERSION`](VERSION) (`X.Y.Z`)이며 변경 이력은 [`CHANGELOG.md`](CHANGELOG.md)에서 관리합니다.

```powershell
# 1. VERSION 수정 (예: 1.2.1, 1.3.0) 및 CHANGELOG.md 기록
# 2. 실행 중인 위젯 종료 → AssemblyInfo 동기화 → 빌드 → zip + setup.exe 생성:
Stop-Process -Name GoogleCalendarWidget -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 600
powershell -ExecutionPolicy Bypass -File scripts\package.ps1
powershell -ExecutionPolicy Bypass -File scripts\package-installer.ps1 -SkipBuild

# 3. 커밋, 태그, GitHub Release 발행:
git add VERSION CHANGELOG.md src/AssemblyInfo.cs
git commit -m "chore(release): v1.2.1"
git tag -a v1.2.1 -m "Release v1.2.1"
git push origin main --tags
gh release create v1.2.1 dist\GoogleCalendarWidget-v1.2.1-setup.exe dist\GoogleCalendarWidget-v1.2.1-win-x64.zip --title "v1.2.1" --notes "See CHANGELOG.md for details."
```

`scripts\package-installer.ps1`은 Inno Setup 6 (`ISCC.exe`)으로 zip과 동일한 파일만 담아 `dist\GoogleCalendarWidget-v<VERSION>-setup.exe`를 생성합니다. 자세한 체크리스트는 [docs/RELEASE.md](docs/RELEASE.md)를 참고하세요.

## 주요 기능 (Features)

- **실시간 양방향 동기화**: 바탕화면에서 등록·완료한 일정과 할 일이 구글 계정을 통해 웹과 모바일(Android / iOS) Google Calendar · Tasks 앱에도 자동으로 연동됩니다
- **캘린더 · 할 일 통합 위젯**: 탭 전환형(**A**) / 우측 접이식 패널형(**B**) 지원
- **요일 헤더 바 & 3가지 달력 표시 방식**: `자동(5~6줄)` / `월말까지만` / `6주 고정` 실시간 전환 및 6주 달력 동일 가독성 유지
- **다방향 실시간 창 크기 조절 & 자석 스냅**: 좌·좌하단·우·우하단·하단 드래그 조절, **`정사각형 (468×468)`** 프리셋, 현재 모니터 우상단 기본 위치 초기화, 작업 영역/형제 위젯 경계 자동 부착
- **깜빡임 없는 애니메이션 & 선명한 ClearType 렌더링**: 고정 크기 투명 창 + `SetWindowRgn` 클릭 통과 클리핑 및 애니메이션 구간 한정 GPU 레이어 적용
- **빠른 일정/할 일 등록 · 완료(실행 취소 스낵바) · 삭제**
- **통합 OAuth 2.0 1클릭 로그인 & Windows DPAPI 토큰 암호화**: 위젯 내 설정 모달, `127.0.0.1` 루프백 PKCE 로그인, `CurrentUser` 암호화 저장 (텔레메트리 및 중계 서버 없음)
- **한/영 실시간 전환** 및 언어별 공휴일 피드 연동
- **Google 연락처 생일 표시** (읽기 전용)
- **새 버전 업데이트 알림**: 실행 시 · 하루 1회 GitHub 최신 릴리스를 조용히 확인해 상단 배지(`↑ vX.Y.Z`)와 변경 사항 모달(건너뛰기 지원)을 띄우며, `⋮` · 트레이 메뉴의 **업데이트 확인**으로 수동 확인도 지원
- **트레이 · 메뉴 제어**: 표시/숨김, 레이아웃 모드, 달력 표시 방식, 항상 위, **Windows 시작 시 자동 실행**, 언어 전환, 위치 초기화, Google 계정 연결, 업데이트 확인, 종료

## 설정 (Configuration)

실행 시 `bin\config.json`이 자동 생성됩니다(Git 제외).

| 키 | 타입 | 기본값 | 설명 |
|---|---|---|---|
| `lang` | `String` (`"ko"` \| `"en"`) | `"ko"` | UI 언어 및 공휴일 피드 언어 |
| `calendar.layoutMode` | `String` (`"A"` \| `"B"`) | `"A"` | `"A"` 탭 전환형 / `"B"` 나란히 보기 |
| `calendar.activeTab` | `String` (`"calendar"` \| `"tasks"`) | `"calendar"` | A 모드에서 현재 열린 탭 |
| `calendar.sideOpen` | `Boolean` | `true` | B 모드에서 우측 할 일 패널 펼침 여부 |
| `calendar.sidePanelWidth` | `Number` (`240`~`420`) | `280` | 우측 할 일 패널 너비(px) |
| `calendar.gridMode` | `String` (`"auto"` \| `"only"` \| `"fixed6"`) | `"auto"` | 달력 표시 방식 (`자동 5~6줄` / `월말까지만` / `6주 고정`) |
| `calendar.x`, `y`, `w`, `h` | `Number` | 주 모니터 우상단 자동 배치, `540×435` | 저장된 창 위치 및 기본 크기(px, 화면 밖이면 자동 보정) |
| `calendar.topMost` / `visible` | `Boolean` | `false` / `true` | 항상 위 고정 / 시작 시 표시 여부 |

## 기여 (Contributing)

포크 후 feature 브랜치를 만들어 PR을 보내주시면 환영합니다.
- C# 코드는 **C# 5 문법**을 유지해주세요.
- `data/`, `userdata/`, `bin/*.log`, `bin/config.json`은 절대 커밋하지 마세요.
- 디자인 토큰: [docs/design_system.md](docs/design_system.md) / 릴리스 절차: [docs/RELEASE.md](docs/RELEASE.md)

## 링크 (Links)

- 저장소: https://github.com/daivdkim/google-calendar-widget
- 릴리스: https://github.com/daivdkim/google-calendar-widget/releases
- 이슈 트래커: https://github.com/daivdkim/google-calendar-widget/issues (API 키·토큰·비공개 iCal URL 절대 첨부 금지)
- 변경 이력: [CHANGELOG.md](CHANGELOG.md)

## 라이선스 (Licensing)

이 프로젝트의 코드는 [MIT 라이선스](LICENSE)를 따릅니다.

**서드파티 고지**
- **Roboto** 웹폰트 (`www/calendar/assets/fonts/Roboto-*.woff2`) — Apache License 2.0
- **Microsoft Edge WebView2 SDK** (`scripts/fetch-webview2.ps1`로 다운로드) — Microsoft Software License Terms

**면책 문구**  
본 프로젝트는 비공식 개인 오픈소스이며 Google LLC와 제휴·보증·후원 관계가 없습니다. Google Calendar 및 Google Tasks는 Google LLC의 상표입니다.
