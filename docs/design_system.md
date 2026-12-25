# Google Calendar Desktop Widget — GM3 Design System

Material 3 (GM3 Light) 기반 월간 캘린더 + 할 일 통합 데스크톱 위젯의 디자인 시스템 문서입니다. CSS 토큰 원본은 [tokens.css](../www/shared/tokens.css)에 정의되어 있습니다.

## 1. Color Tokens (GM3 Light)

| Role | Token | Hex / Value | Usage |
|---|---|---|---|
| Shell Background | `--gm3-surface-container-low` | `#F8FAFD` | 앱 외곽 배경, 상단 헤더 배경 |
| Card Surface | `--gm3-surface` | `#FFFFFF` | 월간 캘린더 카드(`20px`), 할 일 카드(`16px`), 팝오버 |
| Row / Menu Hover | `--gm3-surface-hover` | `#F0F4F9` | 메뉴 항목·할 일 행 호버 |
| State Layer Hover | `--gm3-state-hover` | `rgba(68, 71, 70, 0.08)` | 아이콘 버튼·`오늘` 버튼·비활성 세그먼트 호버 |
| State Layer Active | `--gm3-state-active` | `rgba(68, 71, 70, 0.14)` | 버튼 눌림·리플 |
| Outline | `--gm3-outline` | `#747775` | `오늘` 버튼 테두리, `[📅 \| ✓]` 세그먼트 외곽·중앙 구분선 |
| Grid Line | `--gm3-outline-variant` | `#DDE3EA` | 캘린더 내부 셀 경계선(외곽선 없음) |
| Menu Border | `--gm3-menu-border` | `#DADCE0` | 드롭다운·팝오버 테두리 |
| Menu Separator | `--gm3-menu-sep` | `#ECEFF1` | 메뉴 구분선 |
| Text Primary | `--gm3-on-surface` | `#1F1F1F` | 제목, 날짜 숫자, 할 일 본문 |
| Text Secondary | `--gm3-on-surface-variant` | `#444746` | 요일 라벨, 보조 텍스트, 비활성 아이콘 |
| Primary Accent | `--gm3-primary` | `#0B57D0` | 오늘 원형 배지, `+ 할 일 추가`, 체크마크, 저장 버튼 |
| Primary Hover | `--gm3-primary-hover` | `#0842A0` | 오늘 원형·주요 버튼 호버 |
| Active Segment Fill | `--gm3-secondary-container` | `#C2E7FF` | Chrome 실측 `[📅 \| ✓]` 활성 구간 배경 |
| Active Segment Icon | `--gm3-on-secondary-container` | `#004A77` | Chrome 실측 `[📅 \| ✓]` 활성 아이콘 색 |
| Inverse Surface | `--gm3-inverse-surface` | `#303134` | 스낵바·툴팁 배경 |
| Inverse Text | `--gm3-inverse-on-surface` | `#F2F2F2` | 스낵바·툴팁 본문 |
| Inverse Action | `--gm3-inverse-primary` | `#A8C7FA` | 스낵바 `실행 취소` |

## 2. Semantic Chip Taxonomy

| Category | Token | Default | Hover | Note |
|---|---|---|---|---|
| 캘린더 일정 | `--cal-event` | `#039BE5` | `#0288D1` | 시간/종일 일정 |
| 마감일 있는 할 일 | `--task-chip` | `#4285F4` | `#1A73E8` | 좌측 미니 체크 원형, 완료 시 `#9AA0A6` + 취소선 |
| 공휴일 / 기념일 | `--cal-holiday` | `#7986CB` | `#6C79C0` | 대한민국 공휴일 및 주요 기념일 |
| 연락처 생일 | `--cal-birthday` | `#33B679` | `#289E65` | Google Contacts 생일(읽기 전용) |
| 기한 초과 | `--task-overdue` | `#B3261E` | — | 마감일 경과 미완료 할 일 |
| 오류 | `--cal-sun` | `#D93025` | — | 동기화 실패 배지·삭제 버튼 |

## 3. Segmented Switcher Spec (`[ 📅 | ✓ ]`)

상단 뷰 전환 스위치 규격:
- **웹 실측 크기**: 높이 `40px`, 외곽 `1px solid #747775`, 중앙 구분선 `1px solid #747775`, 활성 채움 `#C2E7FF`, 활성 아이콘 `#004A77`, 비활성 아이콘 `#444746`.
- **컴팩트 위젯 권장 크기**: 높이 `32px`, 좌/우 각 `40px` (총 `81px`), `border-radius: 16px`, 내부 아이콘 `18×18px`, 전환 애니메이션 `120ms cubic-bezier(0.4, 0, 0.2, 1)`.

## 4. Typography & Shape

- **Display (`--font-display`)**: `"WidgetSans", "Segoe UI", "Malgun Gothic", sans-serif` (Apache 2.0 Roboto `400`/`500` 기반) — 월 제목 `20px/24px 400`, 할 일 목록 제목 `18px/24px 400`.
- **Body (`--font-body`)**: `"WidgetSans", "Segoe UI", "Malgun Gothic", sans-serif` — 할 일 본문 `14px/20px`, 버튼 `13px/18px 500`, 날짜 숫자 `12px/24px 500` (`24×24px` 원형), 요일 `11px/15px 500`, 칩 `10.5px/19px 500`.
- **Border Radius**: 칩 `4px` · 메뉴 `8px` · 오늘 원형 `12px` · 버튼/할 일 카드 `16px` · 캘린더 카드 `20px` · 스위치 필 `9999px`.
- **Motion**: hover `80ms linear`, state `120ms --ease-std`, popover `140ms --ease-decel`, ripple `225ms --ease-std`.

## 5. Layout Options Comparison

| 항목 | A안 · 탭 전환형 (Google Calendar 웹과 동일) | B안 · 사이드패널 확장형 |
|---|---|---|
| 창 크기 | 고정 `540×480` (공간 절약) | 기본 `540×480` ↔ 펼침 `840×480` |
| 전환 동작 | `[📅 \| ✓]` 클릭 시 카드 전체 전환 | `[✓]` 토글로 우측 할 일 패널 열기/닫기 |
| 동시 확인 | 캘린더 내 마감 할 일 칩으로 간접 확인 | 월간 달력 + 전체 할 일 목록 동시에 확인 |
| 바탕화면 점유 | 가장 작고 깔끔함 (날씨 위젯 1개와 2위젯 구성) | 펼칠 때 가로 폭이 커져 `1920px` 화면 기준 44% 차지 |
| 날짜 클릭 추가 | `일정` / `할 일` 탭 통합 팝오버 | `일정` / `할 일` 탭 통합 팝오버 |
