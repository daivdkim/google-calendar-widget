(function () {
  "use strict";

  const wv = window.chrome && window.chrome.webview;
  function postHost(msg) {
    if (wv) wv.postMessage(msg);
  }

  // Unified Header & Layout DOM
  const calHeaderControls = document.getElementById("calHeaderControls");
  const tasksHeaderControls = document.getElementById("tasksHeaderControls");
  const monthTitle = document.getElementById("monthTitle");
  const listBtn = document.getElementById("listBtn");
  const listTitleEl = document.getElementById("listTitle");
  const listCaret = document.getElementById("listCaret");
  const sideListBtn = document.getElementById("sideListBtn");
  const sideListTitleEl = document.getElementById("sideListTitle");
  const sideListCaret = document.getElementById("sideListCaret");
  const sideCountBadge = document.getElementById("sideCountBadge");
  const sideCloseBtn = document.getElementById("sideCloseBtn");
  const listMenu = document.getElementById("listMenu");
  const dragArea = document.getElementById("dragArea");
  const statusBadge = document.getElementById("statusBadge");
  const todayBtn = document.getElementById("todayBtn");
  const prevBtn = document.getElementById("prevBtn");
  const nextBtn = document.getElementById("nextBtn");
  const layoutToggleBtn = document.getElementById("layoutToggleBtn");
  const segCal = document.getElementById("segCal");
  const segTasks = document.getElementById("segTasks");
  const widgetShell = document.getElementById("widgetShell");
  const moreBtn = document.getElementById("moreBtn");
  const moreMenu = document.getElementById("moreMenu");
  const menuClearDone = document.getElementById("menuClearDone");
  const menuRefresh = document.getElementById("menuRefresh");
  const menuLang = document.getElementById("menuLang");
  const menuTopMost = document.getElementById("menuTopMost");
  const menuTopMostLabel = document.getElementById("menuTopMostLabel");
  const menuTopMostCheck = document.getElementById("menuTopMostCheck");
  const menuAutoStart = document.getElementById("menuAutoStart");
  const menuAutoStartLabel = document.getElementById("menuAutoStartLabel");
  const menuAutoStartCheck = document.getElementById("menuAutoStartCheck");
  const menuGridModeLabel = document.getElementById("menuGridModeLabel");
  const menuGridBtns = document.querySelectorAll(".menu-grid-btn");
  const menuSquareSize = document.getElementById("menuSquareSize");
  const menuAuthSetup = document.getElementById("menuAuthSetup");
  const menuCheckUpdate = document.getElementById("menuCheckUpdate");
  const menuHelp = document.getElementById("menuHelp");
  const menuExit = document.getElementById("menuExit");
  const updatePill = document.getElementById("updatePill");
  const updatePillVer = document.getElementById("updatePillVer");
  const updateOverlay = document.getElementById("updateOverlay");
  const updTitle = document.getElementById("updTitle");
  const updVerPill = document.getElementById("updVerPill");
  const updCloseBtn = document.getElementById("updCloseBtn");
  const updNotesTitle = document.getElementById("updNotesTitle");
  const updNotesList = document.getElementById("updNotesList");
  const updOpenBtn = document.getElementById("updOpenBtn");
  const updHint = document.getElementById("updHint");
  const updSkipBtn = document.getElementById("updSkipBtn");
  const updLaterBtn = document.getElementById("updLaterBtn");
  let updateState = { manual: false, ok: true, currentVersion: "1.3.0", latestVersion: "1.3.0", hasUpdate: false, skipped: false, releaseUrl: "https://github.com/daivdkim/google-calendar-widget/releases", notes: [] };
  const authOverlay = document.getElementById("authOverlay");
  const authTitle = document.getElementById("authTitle");
  const authCloseBtn = document.getElementById("authCloseBtn");
  const authStatusPill = document.getElementById("authStatusPill");
  const authStatusMsg = document.getElementById("authStatusMsg");
  const authStep1Title = document.getElementById("authStep1Title");
  const authClientMeta = document.getElementById("authClientMeta");
  const authPickBtn = document.getElementById("authPickBtn");
  const authGuideToggle = document.getElementById("authGuideToggle");
  const authGuidePanel = document.getElementById("authGuidePanel");
  const authGuideSummary = document.getElementById("authGuideSummary");
  const authGuideSteps = document.getElementById("authGuideSteps");
  const authGuideNoteText = document.getElementById("authGuideNoteText");
  const authGuideReadmeLink = document.getElementById("authGuideReadmeLink");
  const authStep2Title = document.getElementById("authStep2Title");
  const authStep2Desc = document.getElementById("authStep2Desc");
  const authLoginBtn = document.getElementById("authLoginBtn");
  const authCancelLoginBtn = document.getElementById("authCancelLoginBtn");
  const authDisconnectBtn = document.getElementById("authDisconnectBtn");
  const authDoneBtn = document.getElementById("authDoneBtn");
  let authState = { authenticated: true, mode: "legacy", hasClient: false, clientSource: "", loginInProgress: false };
  let autoAuthPrompted = false;
  const tAddLabel = document.getElementById("tAddLabel");
  const helpTitle = document.getElementById("helpTitle");
  const helpBody = document.getElementById("helpBody");

  // Main Containers
  const mainCol = document.getElementById("mainCol");
  const mainCard = document.getElementById("mainCard");
  const calendarPane = document.getElementById("calendarPane");
  const tasksFullPane = document.getElementById("tasksFullPane");
  const tasksSidePanel = document.getElementById("tasksSidePanel");
  const tasksSideMount = document.getElementById("tasksSideMount");
  const sideDragArea = document.getElementById("sideDragArea");
  const tasksViewRoot = document.getElementById("tasksViewRoot");
  const calWeekdays = document.getElementById("calWeekdays");
  const calGrid = document.getElementById("calGrid");
  let gridMode = "auto";

  // Shared Tasks View DOM
  const tAddBtn = document.getElementById("tAddBtn");
  const tScrollArea = document.getElementById("tScrollArea");
  const tAddRow = document.getElementById("tAddRow");
  const tAddInput = document.getElementById("tAddInput");
  const tAddDue = document.getElementById("tAddDue");
  const tOpenList = document.getElementById("tOpenList");
  const tEmptyState = document.getElementById("tEmptyState");
  const tEmptyImg = document.getElementById("tEmptyImg");
  const tEmptyTitle = document.getElementById("tEmptyTitle");
  const tEmptySub = document.getElementById("tEmptySub");
  const tDoneSection = document.getElementById("tDoneSection");
  const tDoneHeader = document.getElementById("tDoneHeader");
  const tDoneArrowPath = document.getElementById("tDoneArrowPath");
  const tDoneLabel = document.getElementById("tDoneLabel");
  const tDoneWrap = document.getElementById("tDoneWrap");
  const tDoneList = document.getElementById("tDoneList");

  // Popovers & Toast DOM
  const backdrop = document.getElementById("backdrop");
  const addPopover = document.getElementById("addPopover");
  const addDateBadge = document.getElementById("addDateBadge");
  const addCloseX = document.getElementById("addCloseX");
  const addTabEv = document.getElementById("addTabEv");
  const addTabTk = document.getElementById("addTabTk");
  const addTitleInput = document.getElementById("addTitleInput");
  const addTimeInput = document.getElementById("addTimeInput");
  const addTaskDueHint = document.getElementById("addTaskDueHint");
  const addCancelBtn = document.getElementById("addCancelBtn");
  const addSaveBtn = document.getElementById("addSaveBtn");

  const eventPopover = document.getElementById("eventPopover");
  const evDot = document.getElementById("evDot");
  const evTitle = document.getElementById("evTitle");
  const evCloseX = document.getElementById("evCloseX");
  const evTimeLine = document.getElementById("evTimeLine");
  const evRecBadge = document.getElementById("evRecBadge");
  const evDeleteBtn = document.getElementById("evDeleteBtn");
  const evToggleTaskBtn = document.getElementById("evToggleTaskBtn");
  const evCloseBtn = document.getElementById("evCloseBtn");

  const dayPopover = document.getElementById("dayPopover");
  const dayPopTitle = document.getElementById("dayPopTitle");
  const dayCloseX = document.getElementById("dayCloseX");
  const dayPopList = document.getElementById("dayPopList");
  const dayAddBtn = document.getElementById("dayAddBtn");

  const helpPopover = document.getElementById("helpPopover");
  const helpCloseX = document.getElementById("helpCloseX");
  const helpCloseBtn = document.getElementById("helpCloseBtn");
  const helpSyncMeta = document.getElementById("helpSyncMeta");

  const snackEl = document.getElementById("snack");
  const snackText = document.getElementById("snackText");
  const snackUndo = document.getElementById("snackUndo");
  const gTip = document.getElementById("gTip");
  const resizeLeft = document.getElementById("resizeLeft");
  const resizeRight = document.getElementById("resizeRight");
  const resizeBottom = document.getElementById("resizeBottom");
  const resizeCornerBL = document.getElementById("resizeCornerBL");
  const resizeCorner = document.getElementById("resizeCorner");

  // Material 3 Tooltip
  let tipTimer = null;
  let tipTarget = null;
  function hideTip() {
    if (tipTimer) { clearTimeout(tipTimer); tipTimer = null; }
    tipTarget = null;
    gTip.classList.remove("show");
    gTip.setAttribute("aria-hidden", "true");
  }
  function showTipFor(el) {
    const text = el && el.dataset && el.dataset.tip;
    if (!text) return;
    gTip.textContent = text;
    gTip.classList.add("show");
    gTip.setAttribute("aria-hidden", "false");
    const sr = widgetShell.getBoundingClientRect();
    const r = el.getBoundingClientRect();
    const tw = gTip.offsetWidth;
    const th = gTip.offsetHeight;
    let left = Math.round((r.left - sr.left) + r.width / 2 - tw / 2);
    left = Math.max(8, Math.min(sr.width - tw - 8, left));
    let top = Math.round((r.bottom - sr.top) + 6);
    if (top + th > sr.height - 6) top = Math.round((r.top - sr.top) - th - 6);
    gTip.style.left = left + "px";
    gTip.style.top = top + "px";
  }
  document.addEventListener("mouseover", function (e) {
    const el = e.target && e.target.closest ? e.target.closest("[data-tip]") : null;
    if (!el || tipTarget === el) return;
    hideTip();
    tipTarget = el;
    tipTimer = setTimeout(function () {
      if (tipTarget === el) showTipFor(el);
    }, 300);
  });
  document.addEventListener("mouseout", function (e) {
    if (!tipTarget) return;
    if (!e.relatedTarget || !tipTarget.contains(e.relatedTarget)) hideTip();
  });
  document.addEventListener("mousedown", hideTip);
  document.addEventListener("keydown", hideTip);
  tScrollArea.addEventListener("scroll", hideTip);

  function attachRipple(btn) {
    if (!btn) return;
    let activeWave = null;
    btn.addEventListener("pointerdown", function (e) {
      if (e.button !== 0) return;
      const rect = btn.getBoundingClientRect();
      const size = Math.max(rect.width, rect.height) * 2.1;
      const wave = document.createElement("span");
      wave.className = "ripple-wave";
      wave.style.width = size + "px";
      wave.style.height = size + "px";
      wave.style.left = (e.clientX - rect.left - size / 2) + "px";
      wave.style.top = (e.clientY - rect.top - size / 2) + "px";
      btn.appendChild(wave);
      activeWave = wave;
      requestAnimationFrame(function () {
        if (wave.parentNode) wave.classList.add("expand");
      });
    });
    function release() {
      if (!activeWave) return;
      const w = activeWave;
      activeWave = null;
      w.classList.add("fade-out");
      setTimeout(function () { if (w.parentNode) w.parentNode.removeChild(w); }, 180);
    }
    btn.addEventListener("pointerup", release);
    btn.addEventListener("pointerleave", release);
    btn.addEventListener("pointercancel", release);
  }
  attachRipple(todayBtn);
  attachRipple(tAddBtn);
  attachRipple(document.querySelector(".done-arrow"));

  // KST helpers & i18n
  const KST_MS = 9 * 3600 * 1000;
  const DAY_MS = 24 * 3600 * 1000;
  const WEEKDAYS_KO = ["일", "월", "화", "수", "목", "금", "토"];
  const WEEKDAYS_EN = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];
  const MONTHS_SHORT_EN = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
  const MONTHS_LONG_EN = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];
  let lang = "ko";
  function isEn() { return lang === "en"; }
  function weekdayName(dow) { return isEn() ? WEEKDAYS_EN[dow] : WEEKDAYS_KO[dow]; }

  function kstNowParts() {
    const d = new Date(Date.now() + KST_MS);
    return { y: d.getUTCFullYear(), m: d.getUTCMonth(), d: d.getUTCDate() };
  }
  function makeKstMs(y, m, d, hh, mm, ss) {
    return Date.UTC(y, m, d, hh || 0, mm || 0, ss || 0) - KST_MS;
  }
  function kstParts(ms) {
    const d = new Date(ms + KST_MS);
    return {
      y: d.getUTCFullYear(),
      m: d.getUTCMonth(),
      d: d.getUTCDate(),
      hh: d.getUTCHours(),
      mm: d.getUTCMinutes(),
      ss: d.getUTCSeconds(),
      dow: d.getUTCDay()
    };
  }
  function pad2(n) { return n < 10 ? "0" + n : String(n); }
  function dateKey(y, m, d) { return y + pad2(m + 1) + pad2(d); }
  function isoDate(y, m, d) { return y + "-" + pad2(m + 1) + "-" + pad2(d); }
  function kstDateKeyFromMs(ms) { const p = kstParts(ms); return dateKey(p.y, p.m, p.d); }
  function kstIsoDateTimeFromMs(ms) {
    const p = kstParts(ms);
    return p.y + "-" + pad2(p.m + 1) + "-" + pad2(p.d) + "T" + pad2(p.hh) + ":" + pad2(p.mm) + ":" + pad2(p.ss);
  }
  function kstCompactFromMs(ms) {
    const p = kstParts(ms);
    return p.y + pad2(p.m + 1) + pad2(p.d) + pad2(p.hh) + pad2(p.mm);
  }
  function formatDateKo(y, m, d) {
    const dow = new Date(Date.UTC(y, m, d)).getUTCDay();
    if (isEn()) return MONTHS_SHORT_EN[m] + " " + d + " (" + WEEKDAYS_EN[dow] + ")";
    return (m + 1) + "월 " + d + "일 (" + WEEKDAYS_KO[dow] + ")";
  }
  function formatIsoKo(iso) {
    const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(iso || "");
    if (!m) return iso || "";
    return formatDateKo(parseInt(m[1], 10), parseInt(m[2], 10) - 1, parseInt(m[3], 10));
  }
  function formatDueShort(iso) {
    const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(iso || "");
    if (!m) return "";
    const yr = parseInt(m[1], 10);
    const mo = parseInt(m[2], 10);
    const dy = parseInt(m[3], 10);
    const today = kstNowParts();
    if (isEn()) {
      return MONTHS_SHORT_EN[mo - 1] + " " + dy + (yr !== today.y ? (", " + yr) : "");
    }
    return (yr !== today.y ? (yr + "년 ") : "") + mo + "월 " + dy + "일";
  }
  function formatDoneFromIso(iso) {
    const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(iso || "");
    if (!m) return "";
    const y = parseInt(m[1], 10), mo = parseInt(m[2], 10) - 1, dy = parseInt(m[3], 10);
    const dow = new Date(Date.UTC(y, mo, dy)).getUTCDay();
    if (isEn()) return "Completed: " + MONTHS_SHORT_EN[mo] + " " + dy + " (" + WEEKDAYS_EN[dow] + ")";
    return "완료일: " + (mo + 1) + "월 " + dy + "일 (" + WEEKDAYS_KO[dow] + ")";
  }
  function formatDoneWhenToday() {
    const d = new Date();
    if (isEn()) return "Completed: " + MONTHS_SHORT_EN[d.getMonth()] + " " + d.getDate() + " (" + WEEKDAYS_EN[d.getDay()] + ")";
    return "완료일: " + (d.getMonth() + 1) + "월 " + d.getDate() + "일 (" + WEEKDAYS_KO[d.getDay()] + ")";
  }
  function formatListTitle(raw) {
    const s = (raw || "").trim();
    if (isEn()) {
      if (!s || s === "내 할 일 목록" || s === "할 일 목록") return "My Tasks";
      return s;
    }
    if (!s || s === "My Tasks") return "내 할 일 목록";
    return s;
  }
  function applyI18n() {
    const en = isEn();
    document.documentElement.lang = en ? "en" : "ko";
    document.title = en ? "Google Calendar & Tasks" : "구글 캘린더 · 할 일";
    const lt = formatListTitle(tHeader && tHeader.ListTitle);
    listTitleEl.textContent = lt;
    sideListTitleEl.textContent = lt;
    todayBtn.textContent = en ? "Today" : "오늘";
    todayBtn.dataset.tip = en ? "Jump to today (T)" : "이번 달로 이동 (T)";
    prevBtn.dataset.tip = en ? "Previous month (←)" : "이전 달 (←)";
    nextBtn.dataset.tip = en ? "Next month (→)" : "다음 달 (→)";
    segCal.dataset.tip = en ? "Calendar" : "캘린더";
    segTasks.dataset.tip = en ? "Tasks" : "할 일 (Tasks)";
    moreBtn.dataset.tip = en ? "Options" : "옵션 보기";
    sideCloseBtn.dataset.tip = en ? "Collapse panel" : "패널 접기";
    menuClearDone.textContent = en ? "Delete all completed tasks" : "완료된 할 일 모두 삭제";
    menuRefresh.textContent = en ? "Refresh" : "새로고침";
    menuLang.textContent = en ? "언어: 한국어" : "Language: English";
    menuTopMostLabel.textContent = en ? "Always on Top" : "항상 위에 고정";
    if (menuAutoStartLabel) menuAutoStartLabel.textContent = en ? "Start with Windows" : "Windows 시작 시 자동 실행";
    if (menuGridModeLabel) menuGridModeLabel.textContent = en ? "Grid" : "달력 표시";
    if (menuGridBtns && menuGridBtns.length) {
      const lbls = en ? { only: "Month", auto: "Auto", fixed6: "6 Wks" } : { only: "월말만", auto: "5~6줄", fixed6: "6주" };
      menuGridBtns.forEach(function (b) {
        const k = b.getAttribute("data-grid");
        if (lbls[k]) b.textContent = lbls[k];
        b.classList.toggle("active", k === gridMode);
      });
    }
    menuSquareSize.textContent = en ? "Square Size (468×468)" : "정사각형 크기 (468×468)";
    if (menuAuthSetup) menuAuthSetup.textContent = en ? "Google Account Setup..." : "Google 계정 연결...";
    renderUpdateUI();
    menuHelp.textContent = en ? "Help" : "도움말";
    renderAuthOverlay();
    menuExit.textContent = en ? "Hide" : "종료";
    tAddLabel.textContent = en ? "Add a task" : "할 일 추가";
    tAddInput.placeholder = en ? "Title" : "제목";
    tAddDue.title = en ? "Due date (optional)" : "마감일 (선택)";
    addTabEv.textContent = en ? "Event" : "일정";
    addTabTk.textContent = en ? "Task" : "할 일";
    addTimeInput.placeholder = en ? "Time (14:00 / 14:00-15:30 / blank = all day)" : "시간 (14:00 / 14:00-15:30 / 비우면 종일)";
    addCancelBtn.textContent = en ? "Cancel" : "취소";
    addSaveBtn.textContent = en ? "Save" : "저장";
    evRecBadge.textContent = en ? "Recurring event (deletes this occurrence)" : "반복 일정 (이 회차만 삭제)";
    evDeleteBtn.textContent = en ? "Delete" : "삭제";
    evCloseBtn.textContent = en ? "Close" : "닫기";
    dayAddBtn.textContent = en ? "+ Add" : "+ 추가";
    snackUndo.textContent = en ? "Undo" : "실행 취소";
    helpTitle.textContent = en ? "Google Calendar & Tasks Help" : "구글 캘린더 · 할 일 도움말";
    helpCloseBtn.textContent = en ? "Close" : "닫기";
    helpBody.innerHTML = en
      ? '<div><b>Side-by-side</b> — Click the split icon to show Calendar and Tasks together</div>'
        + '<div><b>Click a day</b> — Add a new event or a due-dated task</div>'
        + '<div><b>Task chip on grid</b> — Click the circle to mark done/undone instantly</div>'
        + '<div><b>Quick add tasks</b> — Press <code>Enter</code> to keep adding; click a title to edit</div>'
        + '<div><b>Shortcuts</b> — <code>←</code> / <code>→</code> month, <code>T</code> today, <code>Esc</code> close</div>'
        + '<div><b>Move / resize</b> — Drag header space or right/bottom edges</div>'
      : '<div><b>나란히 보기</b> — 상단 분할 아이콘으로 캘린더와 할 일을 함께 표시</div>'
        + '<div><b>날짜 빈 칸 클릭</b> — 새 일정 또는 마감일 있는 할 일 추가</div>'
        + '<div><b>달력 할 일 칩</b> — 작은 동그라미 클릭 시 즉시 완료/해제</div>'
        + '<div><b>할 일 연속 입력</b> — <code>Enter</code>로 계속 추가, 제목 클릭으로 수정</div>'
        + '<div><b>단축키</b> — <code>←</code> / <code>→</code> 월 이동, <code>T</code> 오늘, <code>Esc</code> 닫기</div>'
        + '<div><b>창 이동 / 크기</b> — 상단 빈 공간 끌기, 우·하단 모서리 끌기</div>';
  }
  function addMonthsKst(ms, delta) {
    const p = kstParts(ms);
    const targetM = p.m + delta;
    const d = new Date(Date.UTC(p.y, targetM, 1, p.hh, p.mm, p.ss));
    const expectedM = ((targetM % 12) + 12) % 12;
    d.setUTCDate(p.d);
    if (d.getUTCMonth() !== expectedM) return null;
    return d.getTime() - KST_MS;
  }
  function addYearsKst(ms, delta) {
    const p = kstParts(ms);
    const d = new Date(Date.UTC(p.y + delta, p.m, p.d, p.hh, p.mm, p.ss));
    if (d.getUTCMonth() !== p.m || d.getUTCDate() !== p.d) return null;
    return d.getTime() - KST_MS;
  }

  const TZ_OFFSETS = {
    "Asia/Seoul": 540, "Asia/Tokyo": 540, "Asia/Shanghai": 480, "Asia/Singapore": 480,
    "UTC": 0, "Etc/UTC": 0, "Europe/London": 0, "Europe/Paris": 60, "Europe/Berlin": 60,
    "America/New_York": -300, "America/Chicago": -360, "America/Denver": -420, "America/Los_Angeles": -480
  };

  function unescIcs(s) {
    return (s || "").replace(/\\[nN]/g, " ").replace(/\\,/g, ",").replace(/\\;/g, ";").replace(/\\\\/g, "\\").trim();
  }

  function parseIcsDate(val, params) {
    if (!val) return null;
    const v = val.trim();
    const p = params || "";
    if (/VALUE=DATE(;|$)/i.test(p) || /^\d{8}$/.test(v)) {
      return { ms: makeKstMs(parseInt(v.slice(0, 4), 10), parseInt(v.slice(4, 6), 10) - 1, parseInt(v.slice(6, 8), 10), 0, 0, 0), allDay: true };
    }
    const mt = /^(\d{4})(\d{2})(\d{2})T(\d{2})(\d{2})(\d{2})(Z?)/.exec(v);
    if (!mt) return null;
    const y = parseInt(mt[1], 10), m = parseInt(mt[2], 10) - 1, d = parseInt(mt[3], 10);
    const hh = parseInt(mt[4], 10), mm = parseInt(mt[5], 10), ss = parseInt(mt[6], 10);
    if (mt[7] === "Z") return { ms: Date.UTC(y, m, d, hh, mm, ss), allDay: false };
    const tzM = /TZID=([^;:]+)/i.exec(p);
    if (tzM) {
      const tz = tzM[1].replace(/"/g, "");
      if (Object.prototype.hasOwnProperty.call(TZ_OFFSETS, tz)) {
        return { ms: Date.UTC(y, m, d, hh, mm, ss) - TZ_OFFSETS[tz] * 60000, allDay: false };
      }
    }
    return { ms: makeKstMs(y, m, d, hh, mm, ss), allDay: false };
  }

  function parseDurationMs(dur) {
    if (!dur) return 0;
    const m = /^(-?)P(?:(\d+)W)?(?:(\d+)D)?(?:T(?:(\d+)H)?(?:(\d+)M)?(?:(\d+)S)?)?$/.exec(dur.trim());
    if (!m) return 0;
    const sign = m[1] === "-" ? -1 : 1;
    const w = parseInt(m[2] || "0", 10), d = parseInt(m[3] || "0", 10);
    const h = parseInt(m[4] || "0", 10), mi = parseInt(m[5] || "0", 10), s = parseInt(m[6] || "0", 10);
    return sign * (((w * 7 + d) * 24 + h) * 3600 + mi * 60 + s) * 1000;
  }

  function parseRawVEvents(icsText) {
    if (!icsText) return [];
    const lines = icsText.replace(/\r?\n[ \t]/g, "").split(/\r?\n/);
    const out = [];
    let cur = null, depth = 0;
    for (let i = 0; i < lines.length; i++) {
      const l = lines[i];
      if (l === "BEGIN:VEVENT") { cur = { ex: [] }; continue; }
      if (l === "END:VEVENT") { if (cur) out.push(cur); cur = null; continue; }
      if (!cur) continue;
      if (l.indexOf("BEGIN:") === 0) { depth++; continue; }
      if (l.indexOf("END:") === 0) { depth--; continue; }
      if (depth > 0) continue;
      const idx = l.indexOf(":");
      if (idx < 0) continue;
      const left = l.slice(0, idx), val = l.slice(idx + 1);
      const semi = left.indexOf(";");
      const name = (semi >= 0 ? left.slice(0, semi) : left).toUpperCase();
      const par = semi >= 0 ? left.slice(semi) : "";
      if (name === "SUMMARY") cur.s = unescIcs(val);
      else if (name === "DTSTART") { cur.ds = val; cur.dsp = par; }
      else if (name === "DTEND") { cur.de = val; cur.dep = par; }
      else if (name === "DURATION") cur.du = val;
      else if (name === "RRULE") cur.r = val;
      else if (name === "EXDATE") val.split(",").forEach(function (x) { const pd = parseIcsDate(x, par); if (pd) cur.ex.push(pd.ms); });
      else if (name === "RECURRENCE-ID") { const pd = parseIcsDate(val, par); if (pd) cur.rid = pd.ms; }
      else if (name === "UID") cur.u = val.trim();
      else if (name === "STATUS") cur.st = val.trim().toUpperCase();
      else if (name === "X-GCAL-REC") cur.xRec = (val.trim() === "1");
    }
    return out;
  }

  function parseHolidays(icsText) {
    const hol = {};
    parseRawVEvents(icsText).forEach(function (e) {
      if (!e.ds || !e.s) return;
      const hs = /^(\d{8})/.exec(e.ds.trim());
      if (!hs) return;
      const hn = e.s.trim();
      if (!hn) return;
      const sPd = parseIcsDate(hs[1], "VALUE=DATE");
      const eM = e.de ? /^(\d{8})/.exec(e.de.trim()) : null;
      const ePd = eM ? parseIcsDate(eM[1], "VALUE=DATE") : { ms: sPd.ms + DAY_MS };
      let cur = sPd.ms, guard = 0;
      while (cur < ePd.ms && guard < 31) {
        const k = kstDateKeyFromMs(cur);
        if (!hol[k]) hol[k] = [];
        if (hol[k].indexOf(hn) < 0) hol[k].push(hn);
        cur += DAY_MS; guard++;
      }
    });
    return hol;
  }

  function parseLocalIsoKst(str) {
    const m = /^(\d{4})-(\d{2})-(\d{2})(?:T(\d{2}):(\d{2})(?::(\d{2}))?)?/.exec(String(str || ""));
    if (!m) return null;
    return makeKstMs(parseInt(m[1], 10), parseInt(m[2], 10) - 1, parseInt(m[3], 10), parseInt(m[4] || "0", 10), parseInt(m[5] || "0", 10), parseInt(m[6] || "0", 10));
  }

  function safeParseJsonArray(str) {
    if (!str || !str.trim()) return [];
    try {
      const p = JSON.parse(str);
      if (Array.isArray(p)) return p;
      if (p && typeof p === "object") return [p];
    } catch (e) {}
    return [];
  }
  function safeParseJsonObj(str) {
    if (!str || !str.trim()) return null;
    try { return JSON.parse(str); } catch (e) { return null; }
  }

  function parseBirthdays(jsonStr) {
    const map = {};
    safeParseJsonArray(jsonStr).forEach(function (item) {
      if (!item || !item.start) return;
      const sMs = parseLocalIsoKst(item.start);
      if (sMs === null) return;
      const eMs = item.end ? parseLocalIsoKst(item.end) : (sMs + DAY_MS);
      const dk = kstDateKeyFromMs(sMs);
      if (!map[dk]) map[dk] = [];
      map[dk].push({
        sMs: sMs, eMs: eMs !== null ? eMs : (sMs + DAY_MS), allDay: true,
        title: item.title || "생일", uid: "", rec: false, readOnly: true, isBirthday: true,
        oIso: kstIsoDateTimeFromMs(sMs), optimistic: false
      });
    });
    return map;
  }

  function expandEventsForRange(rawEvents, rStartMs, rEndMs, pendingArr, deletedArr, optAdds, optDels) {
    const over = {}, feedUids = {};
    rawEvents.forEach(function (e) {
      if (e.u) feedUids[e.u] = true;
      if (e.rid != null && e.u) over[e.u + "|" + kstCompactFromMs(e.rid)] = true;
    });
    const wdMap = { SU: 0, MO: 1, TU: 2, WE: 3, TH: 4, FR: 5, SA: 6 };
    const evs = [];
    for (let i = 0; i < rawEvents.length; i++) {
      const e = rawEvents[i];
      if (!e.ds || e.st === "CANCELLED") continue;
      const pd = parseIcsDate(e.ds, e.dsp);
      if (!pd) continue;
      const stMs = pd.ms, ad = pd.allDay;
      let enMs = stMs;
      if (e.de) { const pe = parseIcsDate(e.de, e.dep); if (pe) enMs = pe.ms; }
      else if (e.du) enMs = stMs + parseDurationMs(e.du);
      else if (ad) enMs = stMs + DAY_MS;
      const dur = Math.max(0, enMs - stMs);
      const title = e.s || "(제목 없음)";
      const starts = [];
      if (e.r && e.rid == null) {
        const rule = {};
        e.r.split(";").forEach(function (kv) {
          const idx = kv.indexOf("=");
          if (idx > 0) rule[kv.slice(0, idx).toUpperCase()] = kv.slice(idx + 1);
        });
        const iv = Math.max(1, parseInt(rule.INTERVAL || "1", 10) || 1);
        const cnt = parseInt(rule.COUNT || "0", 10) || 0;
        let untilMs = null;
        if (rule.UNTIL) {
          const up = parseIcsDate(rule.UNTIL, "");
          if (up) untilMs = /^\d{8}$/.test(rule.UNTIL.trim()) ? (up.ms + DAY_MS - 1000) : up.ms;
        }
        const stParts = kstParts(stMs);
        let n = 0, k = 0, done = false;
        while (!done && k < 3000) {
          let cands = [];
          if (rule.FREQ === "DAILY") cands = [stMs + k * iv * DAY_MS];
          else if (rule.FREQ === "WEEKLY") {
            const ws = stMs - stParts.dow * DAY_MS + 7 * k * iv * DAY_MS;
            if (rule.BYDAY) {
              rule.BYDAY.split(",").forEach(function (tok) {
                const code = tok.replace(/^[+-]?\d+/, "").toUpperCase();
                if (Object.prototype.hasOwnProperty.call(wdMap, code)) cands.push(ws + wdMap[code] * DAY_MS);
              });
              cands.sort(function (a, b) { return a - b; });
            } else cands = [stMs + 7 * k * iv * DAY_MS];
          } else if (rule.FREQ === "MONTHLY") { const cm = addMonthsKst(stMs, k * iv); if (cm !== null) cands = [cm]; }
          else if (rule.FREQ === "YEARLY") { const cy = addYearsKst(stMs, k * iv); if (cy !== null) cands = [cy]; }
          else { cands = [stMs]; done = true; }
          for (let j = 0; j < cands.length; j++) {
            const c = cands[j];
            if (c < stMs) continue;
            if (untilMs !== null && c > untilMs) { done = true; break; }
            n++;
            if (cnt > 0 && n > cnt) { done = true; break; }
            if (c >= rEndMs) { done = true; break; }
            starts.push(c);
          }
          if (cands.length > 0 && cands[0] >= rEndMs) done = true;
          k++;
        }
      } else starts.push(stMs);
      const exSet = {};
      e.ex.forEach(function (xm) { exSet[xm] = true; });
      for (let j = 0; j < starts.length; j++) {
        const sMs = starts[j];
        if (exSet[sMs]) continue;
        if (e.rid == null && e.u && over[e.u + "|" + kstCompactFromMs(sMs)]) continue;
        const fMs = sMs + dur;
        if (fMs <= rStartMs && sMs < rStartMs) continue;
        if (sMs >= rEndMs) continue;
        const oMs = e.rid != null ? e.rid : sMs;
        evs.push({ sMs: sMs, eMs: fMs, allDay: ad, title: title, uid: e.u || "", rec: !!(e.r || e.rid != null || e.xRec), oIso: kstIsoDateTimeFromMs(oMs), optimistic: false });
      }
    }
    const nowSec = Math.floor(Date.now() / 1000);
    pendingArr.forEach(function (p) {
      if (!p || (p.uid && feedUids[p.uid])) return;
      if (p.added && nowSec - p.added > 86400) return;
      const sMs = parseLocalIsoKst(p.s), eMs = parseLocalIsoKst(p.e);
      if (sMs === null) return;
      evs.push({ sMs: sMs, eMs: eMs !== null ? eMs : (p.a ? sMs + DAY_MS : sMs + 3600000), allDay: !!p.a, title: p.t || "(제목 없음)", uid: p.uid || "", rec: false, oIso: kstIsoDateTimeFromMs(sMs), optimistic: false });
    });
    optAdds.forEach(function (p) {
      if (p.expiresAt < Date.now()) return;
      evs.push({ sMs: p.sMs, eMs: p.eMs, allDay: p.allDay, title: p.title, uid: p.uid, rec: false, oIso: kstIsoDateTimeFromMs(p.sMs), optimistic: true });
    });
    const delKeys = {};
    deletedArr.forEach(function (x) {
      if (!x || (x.added && nowSec - x.added > 86400)) return;
      delKeys[x.uid + "|" + x.o] = true;
      if (!x.rec) delKeys[x.uid + "|*"] = true;
    });
    Object.keys(optDels).forEach(function (k) {
      if (optDels[k] > Date.now()) delKeys[k] = true;
      else delete optDels[k];
    });
    return evs.filter(function (v) { return !(v.uid && (delKeys[v.uid + "|" + v.oIso] || delKeys[v.uid + "|*"])); });
  }

  // Unified App State
  const todayKst = kstNowParts();
  let layoutMode = "A"; // "A" | "B"
  let activeTab = "calendar"; // "calendar" | "tasks" (Mode A)
  let sideOpen = true; // Mode B
  let sidePanelWidth = 280;
  let compactWidth = 540;
  let anchorRight = true;
  let isExpanded = false;
  let animLock = false;
  let animFallbackTimer = null;
  let activeAnimSeq = 0;

  // Calendar State
  let viewYear = todayKst.y;
  let viewMonth = todayKst.m;
  let rawEvents = [];
  let holidays = {};
  let birthdaysByDay = {};
  let pendingArr = [];
  let deletedArr = [];
  let feedMtime = "";
  let optimisticAdds = [];
  let optimisticDeletes = {};
  let activePopover = null;
  let addPopTab = "ev"; // "ev" | "tk"
  let selectedDateIso = "";
  let selectedEvent = null;
  let selectedTask = null;
  let titleComposing = false;
  let timeComposing = false;
  let badgeTimer = null;
  let opInFlight = false;
  let lastCalAutoRefreshAt = 0;

  // Tasks State
  let tHeader = { ListTitle: "내 할 일 목록", ListIndex: "0", lists: [] };
  let tItems = [];
  let tIdmap = {};
  let showDone = true;
  let tAddOpen = false;
  let tComposing = false;
  let tEditId = null;
  let tEditComposing = false;
  let localSeq = Math.floor(Date.now() % 1000000);
  let toggleGen = 0;
  let lastSessionKey = "";
  let protectUntil = {};
  let deletedSuppress = {};
  let pendingAdds = {};
  let completingSet = {};
  let doneWhenCache = {};
  let deferredOps = [];
  let pendingSnack = null; // { kind: 'info'|'error'|'done'|'delete', id, item, sent, timer }
  let emptyAnimPlayed = null;
  let wasAddingEmpty = false;
  let lastFailStatus = "";
  let lastTasksAutoRefreshAt = 0;

  function isLocalId(id) { return typeof id === "string" && id.indexOf("local:") === 0; }
  function resolveTargetId(id) { return (isLocalId(id) && tIdmap[id] && tIdmap[id] !== "-") ? tIdmap[id] : id; }

  // Snackbar (shared for info + undoable Tasks actions)
  function hideSnack() {
    snackEl.classList.add("hidden");
    snackUndo.classList.add("hidden");
  }

  function showInfoSnack(text, ms, isError) {
    if (pendingSnack && (pendingSnack.kind === "done" || pendingSnack.kind === "delete")) {
      commitPendingSnack();
    } else if (pendingSnack && pendingSnack.timer) {
      clearTimeout(pendingSnack.timer);
    }
    snackText.textContent = text;
    snackUndo.classList.add("hidden");
    snackEl.classList.remove("hidden");
    const timer = setTimeout(function () {
      pendingSnack = null;
      hideSnack();
    }, ms || (isError ? 4000 : 2400));
    pendingSnack = { kind: isError ? "error" : "info", id: "", item: null, sent: true, timer: timer };
  }

  function showUndoSnack(kind, text, item) {
    if (pendingSnack && pendingSnack.timer) clearTimeout(pendingSnack.timer);
    snackText.textContent = text;
    snackUndo.classList.remove("hidden");
    snackEl.classList.remove("hidden");
    const timer = setTimeout(commitPendingSnack, 7000);
    pendingSnack = { kind: kind, id: item.id, item: item, sent: false, timer: timer };
  }

  function commitPendingSnack() {
    if (!pendingSnack) return;
    const p = pendingSnack;
    pendingSnack = null;
    if (p.timer) clearTimeout(p.timer);
    hideSnack();
    if (p.kind === "info" || p.kind === "error") return;

    if (p.kind === "delete" && !p.sent) {
      p.sent = true;
      const tid = resolveTargetId(p.id);
      if (isLocalId(tid)) {
        deletedSuppress[tid] = Date.now() + 15000;
        delete pendingAdds[tid];
        postHost({ type: "tasksCancelAdd", localKey: tid });
        deferredOps.push({ localKey: tid, kind: "delete" });
      } else {
        deletedSuppress[tid] = Date.now() + 10000;
        postHost({ type: "tasksQueue", payload: "delete|" + tid });
      }
    } else if (p.kind === "done" && !p.sent) {
      if (completingSet[p.id]) {
        clearTimeout(completingSet[p.id]);
        delete completingSet[p.id];
      }
      const it = tItems.find(function (x) { return x.id === p.id; });
      if (it) {
        it.completing = false;
        it.done = true;
        const dw = formatDoneWhenToday();
        it.doneWhen = dw;
        doneWhenCache[it.id] = dw;
      }
      const tid = resolveTargetId(p.id);
      toggleGen += 1;
      if (tid && !isLocalId(tid)) {
        postHost({ type: "tasksQueue", payload: "toggle|" + tid + "|1|" + toggleGen });
      } else if (isLocalId(tid)) {
        deferredOps.push({ localKey: tid, kind: "toggle", done: true, gen: toggleGen });
      }
      p.sent = true;
      renderAll();
    }
  }

  snackUndo.addEventListener("click", function () {
    if (!pendingSnack || pendingSnack.kind === "info" || pendingSnack.kind === "error") return;
    const p = pendingSnack;
    pendingSnack = null;
    if (p.timer) clearTimeout(p.timer);
    hideSnack();

    if (p.kind === "delete") {
      delete deletedSuppress[p.id];
      tItems.unshift(p.item);
      protectUntil[p.id] = Date.now() + 5000;
      renderAll();
    } else if (p.kind === "done") {
      if (completingSet[p.id]) {
        clearTimeout(completingSet[p.id]);
        delete completingSet[p.id];
      }
      const it = tItems.find(function (x) { return x.id === p.id; });
      if (it) {
        it.completing = false;
        it.done = false;
        it.doneWhen = "";
        delete doneWhenCache[it.id];
        protectUntil[p.id] = Date.now() + 8000;
      }
      if (p.sent) {
        const tid = resolveTargetId(p.id);
        toggleGen += 1;
        if (tid && !isLocalId(tid)) {
          postHost({ type: "tasksQueue", payload: "toggle|" + tid + "|0|" + toggleGen });
        } else if (isLocalId(tid)) {
          deferredOps.push({ localKey: tid, kind: "toggle", done: false, gen: toggleGen });
        }
      }
      renderAll();
    }
  });

  function setStatusBadge(text, isError, clearMs) {
    if (badgeTimer) { clearTimeout(badgeTimer); badgeTimer = null; }
    if (!text) {
      statusBadge.textContent = "";
      statusBadge.classList.add("hidden");
      statusBadge.classList.remove("error");
      return;
    }
    statusBadge.textContent = text;
    statusBadge.classList.remove("hidden");
    statusBadge.classList.toggle("error", !!isError);
    if (clearMs) {
      badgeTimer = setTimeout(function () { statusBadge.classList.add("hidden"); }, clearMs);
    }
  }

  function syncShellMetrics(cW, sW, aRight) {
    compactWidth = Math.max(360, cW || compactWidth || 540);
    sidePanelWidth = Math.max(240, Math.min(420, sW || sidePanelWidth || 280));
    anchorRight = (typeof aRight === "boolean") ? aRight : anchorRight;
    const mainW = Math.max(300, compactWidth - 18);
    const innerSideW = Math.max(232, sidePanelWidth - 8);
    widgetShell.style.setProperty("--compact-w", compactWidth + "px");
    widgetShell.style.setProperty("--expanded-w", (compactWidth + sidePanelWidth) + "px");
    widgetShell.style.setProperty("--main-col-w", mainW + "px");
    widgetShell.style.setProperty("--side-w", innerSideW + "px");
    widgetShell.classList.toggle("anchor-left", !anchorRight);
    tasksSidePanel.style.flex = "0 0 " + innerSideW + "px";
    tasksSidePanel.style.width = innerSideW + "px";
  }

  function syncHeaderButtons() {
    const isB = (layoutMode === "B");
    const wantSide = (isB && sideOpen);
    layoutToggleBtn.classList.toggle("active", isB);
    layoutToggleBtn.dataset.tip = isEn()
      ? (isB ? "Switch to tabs" : "Tasks side-by-side")
      : (isB ? "탭으로 전환" : "할 일 나란히 보기");
    if (isB) {
      segCal.classList.toggle("active", !wantSide);
      segTasks.classList.toggle("active", wantSide);
    } else {
      segCal.classList.toggle("active", activeTab === "calendar");
      segTasks.classList.toggle("active", activeTab === "tasks");
    }
  }

  function applyLayoutUi() {
    if (animLock) return;
    const isB = (layoutMode === "B");
    const wantSide = (isB && sideOpen);
    isExpanded = wantSide;

    syncShellMetrics(compactWidth, sidePanelWidth, anchorRight);
    syncHeaderButtons();
    widgetShell.classList.toggle("expanded", isExpanded);

    if (isExpanded) {
      calHeaderControls.classList.remove("hidden");
      tasksHeaderControls.classList.add("hidden");
      calendarPane.classList.remove("hidden");
      tasksFullPane.classList.add("hidden");
      mainCard.classList.remove("tasks-mode");
      tasksSidePanel.classList.remove("hidden");
      if (tasksViewRoot.parentNode !== tasksSideMount) tasksSideMount.appendChild(tasksViewRoot);
      tasksViewRoot.classList.remove("hidden");
    } else {
      tasksSidePanel.classList.add("hidden");
      if (!isB && activeTab === "tasks") {
        calHeaderControls.classList.add("hidden");
        tasksHeaderControls.classList.remove("hidden");
        calendarPane.classList.add("hidden");
        tasksFullPane.classList.remove("hidden");
        mainCard.classList.add("tasks-mode");
        if (tasksViewRoot.parentNode !== tasksFullPane) tasksFullPane.appendChild(tasksViewRoot);
        tasksViewRoot.classList.remove("hidden");
      } else {
        calHeaderControls.classList.remove("hidden");
        tasksHeaderControls.classList.add("hidden");
        calendarPane.classList.remove("hidden");
        tasksFullPane.classList.add("hidden");
        tasksViewRoot.classList.add("hidden");
        mainCard.classList.remove("tasks-mode");
      }
    }
  }

  function finishLayoutAnim(seq, targetExp) {
    if (seq !== activeAnimSeq) return;
    if (animFallbackTimer) { clearTimeout(animFallbackTimer); animFallbackTimer = null; }
    widgetShell.classList.remove("animating");
    animLock = false;
    isExpanded = targetExp;
    if (!targetExp) {
      applyLayoutUi();
      renderCalendar();
    }
    requestAnimationFrame(function () {
      if (seq === activeAnimSeq) {
        postHost({ type: "animSettled", seq: seq, expanded: targetExp });
      }
    });
  }

  function handleAnimateLayout(msg) {
    const seq = msg.seq || 0;
    activeAnimSeq = seq;
    if (animFallbackTimer) { clearTimeout(animFallbackTimer); animFallbackTimer = null; }

    layoutMode = msg.layoutMode || (msg.expanded ? "B" : "A");
    sideOpen = (typeof msg.sideOpen === "boolean") ? msg.sideOpen : !!msg.expanded;
    if (typeof msg.compactW === "number") compactWidth = msg.compactW;
    if (typeof msg.sidePanelW === "number") sidePanelWidth = msg.sidePanelW;
    if (typeof msg.anchorRight === "boolean") anchorRight = msg.anchorRight;

    const targetExp = !!msg.expanded;
    isExpanded = targetExp;
    animLock = true;
    syncShellMetrics(compactWidth, sidePanelWidth, anchorRight);
    syncHeaderButtons();

    if (targetExp) {
      // Mount side panel while still clipped outside the compact shell (0px visible change)
      calHeaderControls.classList.remove("hidden");
      tasksHeaderControls.classList.add("hidden");
      calendarPane.classList.remove("hidden");
      tasksFullPane.classList.add("hidden");
      mainCard.classList.remove("tasks-mode");
      tasksSidePanel.classList.remove("hidden");
      if (tasksViewRoot.parentNode !== tasksSideMount) tasksSideMount.appendChild(tasksViewRoot);
      tasksViewRoot.classList.remove("hidden");
      renderTasks();
      renderCalendar();

      // Let Chromium paint the mounted side panel offscreen inside the clip before starting width transition
      requestAnimationFrame(function () {
        if (seq !== activeAnimSeq || !animLock || !isExpanded) return;
        widgetShell.classList.add("animating");
        widgetShell.classList.add("expanded");
      });
    } else {
      // Keep side panel visible as the shell slides shut across it
      void widgetShell.offsetWidth;
      widgetShell.classList.add("animating");
      widgetShell.classList.remove("expanded");
    }

    animFallbackTimer = setTimeout(function () {
      finishLayoutAnim(seq, targetExp);
    }, 280);
  }

  widgetShell.addEventListener("transitionend", function (e) {
    if (e.target === widgetShell && e.propertyName === "width" && animLock) {
      finishLayoutAnim(activeAnimSeq, isExpanded);
    }
  });

  function renderAll() {
    applyLayoutUi();
    renderCalendar();
    renderTasks();
  }

  // Popovers
  function positionPopover(pop, anchorRect) {
    pop.classList.remove("hidden");
    const sr = widgetShell.getBoundingClientRect();
    const pw = pop.offsetWidth || 280;
    const ph = pop.offsetHeight || 190;
    const vw = sr.width;
    const vh = sr.height;
    let left = anchorRect ? (anchorRect.left - sr.left) : Math.round((vw - pw) / 2);
    let top = anchorRect ? ((anchorRect.bottom - sr.top) + 4) : Math.round((vh - ph) / 2);
    if (left + pw > vw - 8) left = vw - pw - 8;
    if (left < 8) left = 8;
    if (top + ph > vh - 8) top = anchorRect ? ((anchorRect.top - sr.top) - ph - 4) : vh - ph - 8;
    if (top < 44) top = 44;
    pop.style.left = Math.round(left) + "px";
    pop.style.top = Math.round(top) + "px";
  }

  function closePopovers() {
    backdrop.classList.add("hidden");
    addPopover.classList.add("hidden");
    eventPopover.classList.add("hidden");
    dayPopover.classList.add("hidden");
    helpPopover.classList.add("hidden");
    activePopover = null;
    selectedEvent = null;
    selectedTask = null;
  }

  function syncAddPopTab() {
    addTabEv.classList.toggle("active", addPopTab === "ev");
    addTabTk.classList.toggle("active", addPopTab === "tk");
    if (addPopTab === "ev") {
      addTitleInput.placeholder = isEn() ? "Add title" : "제목 추가";
      addTimeInput.classList.remove("hidden");
      addTaskDueHint.classList.add("hidden");
    } else {
      addTitleInput.placeholder = isEn() ? "Task title" : "할 일 제목";
      addTimeInput.classList.add("hidden");
      addTaskDueHint.textContent = isEn()
        ? ("Due date: " + formatIsoKo(selectedDateIso))
        : ("마감일이 " + formatIsoKo(selectedDateIso) + "로 설정돼요.");
      addTaskDueHint.classList.remove("hidden");
    }
  }

  function openAddPopover(iso, y, m, d, anchorRect) {
    closePopovers();
    moreMenu.classList.add("hidden");
    listMenu.classList.add("hidden");
    selectedDateIso = iso;
    addPopTab = "ev";
    addDateBadge.textContent = formatDateKo(y, m, d);
    addTitleInput.value = "";
    addTimeInput.value = "";
    syncAddPopTab();
    backdrop.classList.remove("hidden");
    activePopover = "add";
    positionPopover(addPopover, anchorRect);
    requestAnimationFrame(function () { addTitleInput.focus(); });
  }

  function formatEventTimeLine(ev) {
    const sp = kstParts(ev.sMs);
    const baseDate = formatDateKo(sp.y, sp.m, sp.d);
    if (ev.allDay) {
      const days = Math.round((ev.eMs - ev.sMs) / DAY_MS);
      const allDayLbl = isEn() ? "All day" : "종일";
      if (days > 1) {
        const ep = kstParts(ev.eMs - DAY_MS);
        return baseDate + " ~ " + formatDateKo(ep.y, ep.m, ep.d) + " · " + allDayLbl;
      }
      return baseDate + " · " + allDayLbl;
    }
    const ep = kstParts(ev.eMs);
    const stStr = pad2(sp.hh) + ":" + pad2(sp.mm);
    const enStr = pad2(ep.hh) + ":" + pad2(ep.mm);
    if (sp.y === ep.y && sp.m === ep.m && sp.d === ep.d) return baseDate + " · " + stStr + " – " + enStr;
    return baseDate + " " + stStr + " – " + formatDateKo(ep.y, ep.m, ep.d) + " " + enStr;
  }

  function openEventPopover(ev, anchorRect) {
    closePopovers();
    moreMenu.classList.add("hidden");
    selectedEvent = ev;
    selectedTask = null;
    evTitle.textContent = ev.title;
    evTimeLine.textContent = formatEventTimeLine(ev);
    evRecBadge.classList.toggle("hidden", !ev.rec);
    evToggleTaskBtn.classList.add("hidden");
    evDeleteBtn.classList.toggle("hidden", !ev.uid || ev.optimistic || !!ev.readOnly);
    evDot.style.background = ev.isBirthday ? "#33B679" : "";
    backdrop.classList.remove("hidden");
    activePopover = "event";
    positionPopover(eventPopover, anchorRect);
  }

  function openTaskPopover(task, anchorRect) {
    closePopovers();
    moreMenu.classList.add("hidden");
    const live = tItems.find(function (x) { return x.id === task.id; }) || task;
    const isDone = !!(live.done || live.completing);
    selectedTask = live;
    selectedEvent = null;
    evTitle.textContent = live.title;
    evTimeLine.textContent = (live.dueIso ? formatIsoKo(live.dueIso) : (isEn() ? "Task" : "할 일")) + (isDone ? (isEn() ? " · Completed" : " · 완료됨") : "");
    evRecBadge.classList.add("hidden");
    evDeleteBtn.classList.remove("hidden");
    evToggleTaskBtn.textContent = isEn() ? (isDone ? "Mark incomplete" : "Mark complete") : (isDone ? "미완료로" : "완료 처리");
    evToggleTaskBtn.classList.remove("hidden");
    evDot.style.background = isDone ? "#9AA0A6" : "#4285F4";
    backdrop.classList.remove("hidden");
    activePopover = "event";
    positionPopover(eventPopover, anchorRect);
  }

  function openDayPopover(iso, y, m, d, holList, bdayList, dayEvs, dayTasks, anchorRect) {
    closePopovers();
    moreMenu.classList.add("hidden");
    selectedDateIso = iso;
    dayPopTitle.textContent = formatDateKo(y, m, d);
    dayPopList.innerHTML = "";
    (holList || []).forEach(function (hn) {
      const hEl = document.createElement("div");
      hEl.className = "day-pop-hol";
      hEl.textContent = hn;
      dayPopList.appendChild(hEl);
    });
    (bdayList || []).forEach(function (bv) {
      const btn = document.createElement("button");
      btn.type = "button";
      btn.className = "day-pop-bday";
      btn.textContent = bv.title;
      btn.addEventListener("click", function () { openEventPopover(bv, btn.getBoundingClientRect()); });
      dayPopList.appendChild(btn);
    });
    dayEvs.forEach(function (ev) {
      const btn = document.createElement("button");
      btn.type = "button";
      btn.className = "day-pop-item";
      const sp = kstParts(ev.sMs);
      const isStartDay = dateKey(sp.y, sp.m, sp.d) === dateKey(y, m, d);
      const prefix = (!ev.allDay && isStartDay) ? (pad2(sp.hh) + ":" + pad2(sp.mm) + " ") : "";
      btn.textContent = prefix + ev.title;
      btn.addEventListener("click", function () { openEventPopover(ev, btn.getBoundingClientRect()); });
      dayPopList.appendChild(btn);
    });
    (dayTasks || []).forEach(function (tk) {
      const tkDone = !!(tk.done || tk.completing);
      const btn = document.createElement("button");
      btn.type = "button";
      btn.className = "day-pop-task" + (tkDone ? " done" : "");
      const chk = document.createElement("span");
      chk.className = "task-mini-chk" + (tkDone ? " checked" : "");
      if (tkDone) chk.textContent = "✓";
      chk.addEventListener("click", function (e) {
        e.stopPropagation();
        toggleTask(tk.id);
        closePopovers();
      });
      const lbl = document.createElement("span");
      lbl.className = "task-pill-txt";
      lbl.textContent = tk.title;
      btn.appendChild(chk);
      btn.appendChild(lbl);
      btn.addEventListener("click", function () { openTaskPopover(tk, btn.getBoundingClientRect()); });
      dayPopList.appendChild(btn);
    });
    dayAddBtn.onclick = function () {
      openAddPopover(iso, y, m, d, dayPopover.getBoundingClientRect());
    };
    backdrop.classList.remove("hidden");
    activePopover = "day";
    positionPopover(dayPopover, anchorRect);
  }

  function openHelpPopover() {
    closePopovers();
    moreMenu.classList.add("hidden");
    helpSyncMeta.textContent = feedMtime
      ? ((isEn() ? "Last synced " : "최근 동기화 ") + feedMtime)
      : (isEn() ? "Waiting for cache" : "캐시 대기 중");
    backdrop.classList.remove("hidden");
    activePopover = "help";
    positionPopover(helpPopover, null);
  }

  function parseUserTime(dateStr, rawTime) {
    const t = (rawTime || "").trim().replace(/\s+/g, "").replace(/~/g, "-");
    const dM = /^(\d{4})-(\d{2})-(\d{2})$/.exec(dateStr);
    if (!dM) return null;
    const baseMs = makeKstMs(parseInt(dM[1], 10), parseInt(dM[2], 10) - 1, parseInt(dM[3], 10), 0, 0, 0);
    if (!t) return { sMs: baseMs, eMs: baseMs + DAY_MS, allDay: true };
    const parsePart = function (tok) {
      const pm = /^(\d{1,2}):?(\d{2})?$/.exec(tok);
      if (!pm) return null;
      const hh = parseInt(pm[1], 10), mm = parseInt(pm[2] || "0", 10);
      if (hh > 23 || mm > 59) return null;
      return baseMs + (hh * 60 + mm) * 60000;
    };
    const parts = t.split("-");
    const sMs = parsePart(parts[0]);
    if (sMs === null) return null;
    let eMs = parts.length > 1 && parts[1] ? parsePart(parts[1]) : (sMs + 3600000);
    if (eMs === null) return null;
    if (eMs <= sMs) eMs += DAY_MS;
    return { sMs: sMs, eMs: eMs, allDay: false };
  }

  function submitAddFromPopover() {
    const title = (addTitleInput.value || "").trim();
    if (!title) {
      addTitleInput.focus();
      showInfoSnack(isEn() ? "Please enter a title" : "제목을 입력해 주세요", 2000);
      return;
    }

    if (addPopTab === "tk") {
      const dueIso = selectedDateIso;
      closePopovers();
      addTaskInternal(title, dueIso, false);
      showInfoSnack(isEn() ? "Task added" : "할 일이 추가됐어요", 2000);
      return;
    }

    const time = (addTimeInput.value || "").trim();
    const parsed = parseUserTime(selectedDateIso, time);
    if (!parsed) {
      addTimeInput.focus();
      showInfoSnack(isEn() ? "Invalid time (e.g. 14:00 or 14:00-15:30)" : "시간 형식 확인 (예: 14:00 또는 14:00-15:30)", 2500);
      return;
    }
    optimisticAdds.push({
      uid: "opt:" + Date.now() + ":" + Math.floor(Math.random() * 10000),
      sMs: parsed.sMs, eMs: parsed.eMs, allDay: parsed.allDay, title: title, expiresAt: Date.now() + 35000
    });
    const d = selectedDateIso;
    closePopovers();
    setStatusBadge(isEn() ? "Saving…" : "저장 중…", false);
    opInFlight = true;
    renderCalendar();
    postHost({ type: "add", date: d, time: time, title: title });
  }

  function submitDeleteFromPopover() {
    if (selectedTask) {
      const tid = selectedTask.id;
      closePopovers();
      deleteTask(tid);
      return;
    }
    if (!selectedEvent || !selectedEvent.uid) return;
    const ev = selectedEvent;
    const delKey = ev.rec ? (ev.uid + "|" + ev.oIso) : (ev.uid + "|*");
    optimisticDeletes[delKey] = Date.now() + 35000;
    closePopovers();
    setStatusBadge(isEn() ? "Deleting…" : "삭제 중…", false);
    opInFlight = true;
    renderCalendar();
    postHost({ type: "delete", uid: ev.uid, start: ev.oIso, all: ev.allDay ? "1" : "0", rec: ev.rec ? "1" : "0" });
  }

  // Render Calendar Grid (includes due-dated Google Tasks chips)
  function renderCalendar() {
    monthTitle.textContent = isEn() ? (MONTHS_LONG_EN[viewMonth] + " " + viewYear) : (viewYear + "년 " + (viewMonth + 1) + "월");
    if (calWeekdays) {
      let wdHtml = "";
      for (let wc = 0; wc < 7; wc++) {
        const cls = "wd-cell" + (wc === 0 ? " sun" : (wc === 6 ? " sat" : ""));
        wdHtml += '<div class="' + cls + '">' + weekdayName(wc) + '</div>';
      }
      calWeekdays.innerHTML = wdHtml;
    }
    const firstDow = new Date(Date.UTC(viewYear, viewMonth, 1)).getUTCDay();
    const daysInMonth = new Date(Date.UTC(viewYear, viewMonth + 1, 0)).getUTCDate();
    const naturalRows = Math.ceil((firstDow + daysInMonth) / 7);
    const nRows = (gridMode === "fixed6") ? 6 : naturalRows;
    calGrid.style.setProperty("--rows", String(nRows));
    calGrid.classList.toggle("rows-6", nRows >= 6);

    const gridStartMs = makeKstMs(viewYear, viewMonth, 1 - firstDow, 0, 0, 0);
    const gridEndMs = gridStartMs + nRows * 7 * DAY_MS;

    const events = expandEventsForRange(rawEvents, gridStartMs, gridEndMs, pendingArr, deletedArr, optimisticAdds, optimisticDeletes);
    const byDay = {};
    events.forEach(function (ev) {
      const sp = kstParts(ev.sMs);
      let dMs = makeKstMs(sp.y, sp.m, sp.d, 0, 0, 0);
      const lastRefMs = ev.allDay ? (ev.eMs - DAY_MS) : (ev.eMs > ev.sMs ? ev.eMs - 1000 : ev.sMs);
      const ep = kstParts(lastRefMs);
      let lastMs = makeKstMs(ep.y, ep.m, ep.d, 0, 0, 0);
      if (lastMs < dMs) lastMs = dMs;
      let guard = 0;
      while (dMs <= lastMs && guard < 62) {
        if (dMs >= gridStartMs && dMs < gridEndMs) {
          const dk = kstDateKeyFromMs(dMs);
          if (!byDay[dk]) byDay[dk] = [];
          byDay[dk].push(ev);
        }
        dMs += DAY_MS; guard++;
      }
    });
    Object.keys(byDay).forEach(function (dk) {
      byDay[dk].sort(function (a, b) {
        if (a.allDay !== b.allDay) return a.allDay ? -1 : 1;
        return a.sMs - b.sMs;
      });
    });

    const tasksByDay = {};
    tItems.forEach(function (tk) {
      if (!tk || !tk.dueIso) return;
      if (pendingSnack && pendingSnack.kind === "delete" && pendingSnack.id === tk.id) return;
      const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(tk.dueIso);
      if (!m) return;
      const dk = m[1] + m[2] + m[3];
      if (!tasksByDay[dk]) tasksByDay[dk] = [];
      tasksByDay[dk].push(tk);
    });

    const gridH = calGrid.clientHeight || 360;
    const cellH = gridH / nRows;
    const todayKey = dateKey(todayKst.y, todayKst.m, todayKst.d);

    calGrid.innerHTML = "";
    const frag = document.createDocumentFragment();

    for (let i = 0; i < nRows * 7; i++) {
      const colIdx = i % 7;
      const rowIdx = Math.floor(i / 7);
      const dMs = gridStartMs + i * DAY_MS;
      const p = kstParts(dMs);
      const inMonth = (p.m === viewMonth && p.y === viewYear);
      const dk = dateKey(p.y, p.m, p.d);
      const iso = isoDate(p.y, p.m, p.d);
      const holList = holidays[dk] || [];
      const bdayList = birthdaysByDay[dk] || [];
      const dayEvs = byDay[dk] || [];
      const dayTasks = tasksByDay[dk] || [];

      const cell = document.createElement("div");
      const hideOutCell = (gridMode === "only" && !inMonth);
      cell.className = "day-cell"
        + (inMonth ? "" : " out-month")
        + (hideOutCell ? " empty-out" : "")
        + (colIdx !== 6 ? " has-right" : "")
        + (rowIdx < nRows - 1 ? " has-bottom" : "");
      if (hideOutCell) {
        frag.appendChild(cell);
        continue;
      }
      cell.dataset.date = iso;

      const numWrap = document.createElement("div");
      numWrap.className = "day-num-wrap";
      const num = document.createElement("span");
      num.className = "day-num" + (p.d !== 1 ? " is-num" : "");
      if (dk === todayKey) num.classList.add("today");
      num.textContent = (p.d === 1) ? (isEn() ? (MONTHS_SHORT_EN[p.m] + " 1") : ((p.m + 1) + "월 1일")) : String(p.d);
      numWrap.appendChild(num);
      cell.appendChild(numWrap);

      const evCol = document.createElement("div");
      evCol.className = "events-col";

      holList.forEach(function (hn) {
        const hp = document.createElement("div");
        hp.className = "hol-pill";
        hp.textContent = hn;
        hp.dataset.tip = hn;
        evCol.appendChild(hp);
      });

      bdayList.forEach(function (bv) {
        const bp = document.createElement("button");
        bp.type = "button";
        bp.className = "bday-pill";
        bp.textContent = bv.title;
        bp.dataset.tip = bv.title;
        bp.addEventListener("click", function (e) { e.stopPropagation(); openEventPopover(bv, bp.getBoundingClientRect()); });
        evCol.appendChild(bp);
      });

      const combined = [];
      dayEvs.forEach(function (ev) { combined.push({ type: "ev", data: ev }); });
      dayTasks.forEach(function (tk) { combined.push({ type: "task", data: tk }); });

      const isSix = (nRows >= 6);
      const slotH = isSix ? 19 : 21;
      const baseHdr = isSix ? 25 : 30;
      const headerUsed = baseHdr + (holList.length + bdayList.length) * slotH;
      const maxSlots = Math.max(0, Math.floor((cellH - headerUsed - 2) / slotH));
      const showCount = combined.length > maxSlots ? Math.max(0, maxSlots - 1) : combined.length;

      for (let k = 0; k < showCount; k++) {
        const entry = combined[k];
        if (entry.type === "ev") {
          const ev = entry.data;
          const sp = kstParts(ev.sMs);
          const isStartDay = dateKey(sp.y, sp.m, sp.d) === dk;
          const endRef = kstParts(ev.eMs > ev.sMs ? ev.eMs - 1000 : ev.sMs);
          const isMultiDay = !ev.allDay && (dateKey(endRef.y, endRef.m, endRef.d) !== dateKey(sp.y, sp.m, sp.d));
          const isSolid = ev.allDay || isMultiDay;
          const tmStr = (!ev.allDay && isStartDay) ? (pad2(sp.hh) + ":" + pad2(sp.mm)) : "";

          const pill = document.createElement("button");
          pill.type = "button";
          pill.className = "ev-pill " + (isSolid ? "allday" : "timed") + (ev.optimistic ? " optimistic" : "");
          if (isSolid) {
            pill.textContent = (tmStr ? (tmStr + " ") : "") + ev.title;
          } else {
            const dot = document.createElement("span");
            dot.className = "ev-pill-dot";
            pill.appendChild(dot);
            if (tmStr) {
              const tSpan = document.createElement("span");
              tSpan.className = "ev-time";
              tSpan.textContent = tmStr;
              pill.appendChild(tSpan);
            }
            const titleSpan = document.createElement("span");
            titleSpan.className = "ev-title-txt";
            titleSpan.textContent = ev.title;
            pill.appendChild(titleSpan);
          }
          pill.dataset.tip = (tmStr ? tmStr + " " : "") + ev.title;
          pill.addEventListener("click", function (e) { e.stopPropagation(); openEventPopover(ev, pill.getBoundingClientRect()); });
          pill.addEventListener("contextmenu", function (e) { e.preventDefault(); e.stopPropagation(); openEventPopover(ev, pill.getBoundingClientRect()); });
          evCol.appendChild(pill);
        } else {
          const tk = entry.data;
          const tkDone = !!(tk.done || tk.completing);
          const pill = document.createElement("button");
          pill.type = "button";
          pill.className = "task-pill" + (tkDone ? " done" : "");

          const chk = document.createElement("span");
          chk.className = "task-mini-chk" + (tkDone ? " checked" : "");
          if (tkDone) chk.textContent = "✓";
          chk.addEventListener("click", function (e) {
            e.stopPropagation();
            toggleTask(tk.id);
          });

          const lbl = document.createElement("span");
          lbl.className = "task-pill-txt";
          lbl.textContent = tk.title;

          pill.appendChild(chk);
          pill.appendChild(lbl);
          pill.dataset.tip = (tkDone ? (isEn() ? "[Done] " : "[완료] ") : (isEn() ? "[Task] " : "[할 일] ")) + tk.title;
          pill.addEventListener("click", function (e) { e.stopPropagation(); openTaskPopover(tk, pill.getBoundingClientRect()); });
          evCol.appendChild(pill);
        }
      }

      if (combined.length > showCount) {
        const mb = document.createElement("button");
        mb.type = "button";
        mb.className = "more-link";
        mb.textContent = "+" + (combined.length - showCount) + (isEn() ? " more" : "개");
        mb.addEventListener("click", function (e) {
          e.stopPropagation();
          openDayPopover(iso, p.y, p.m, p.d, holList, bdayList, dayEvs, dayTasks, mb.getBoundingClientRect());
        });
        evCol.appendChild(mb);
      }

      cell.appendChild(evCol);
      cell.addEventListener("click", function () { openAddPopover(iso, p.y, p.m, p.d, cell.getBoundingClientRect()); });
      frag.appendChild(cell);
    }

    calGrid.appendChild(frag);
  }

  // Tasks logic (merged cleanly from TasksForm)
  function flushDeferredOps() {
    if (deferredOps.length === 0) return;
    const remain = [];
    deferredOps.forEach(function (op) {
      const mapped = tIdmap[op.localKey];
      if (mapped && mapped !== "-") {
        if (op.kind === "toggle") postHost({ type: "tasksQueue", payload: "toggle|" + mapped + "|" + (op.done ? "1" : "0") + "|" + op.gen });
        else if (op.kind === "delete") {
          deletedSuppress[mapped] = Date.now() + 10000;
          postHost({ type: "tasksQueue", payload: "delete|" + mapped });
        } else if (op.kind === "rename") postHost({ type: "tasksQueue", payload: "rename|" + mapped + "|" + op.title });
      } else if (mapped !== "-") remain.push(op);
    });
    deferredOps = remain;
  }

  function applyTasksPayload(tp) {
    if (!tp) return;
    if (typeof tp.showDone === "boolean" && tItems.length === 0) showDone = tp.showDone;
    if (tp.header) {
      tHeader = tp.header;
      const t = formatListTitle(tHeader.ListTitle);
      listTitleEl.textContent = t;
      sideListTitleEl.textContent = t;
      renderListMenu();
    }
    if (tp.idmap) {
      tIdmap = tp.idmap;
      tItems.forEach(function (it) {
        if (isLocalId(it.id) && tIdmap[it.id] && tIdmap[it.id] !== "-") {
          const oldId = it.id, realId = tIdmap[oldId];
          it.id = realId;
          if (protectUntil[oldId]) { protectUntil[realId] = protectUntil[oldId]; delete protectUntil[oldId]; }
          if (completingSet[oldId]) { completingSet[realId] = completingSet[oldId]; delete completingSet[oldId]; }
          if (doneWhenCache[oldId]) { doneWhenCache[realId] = doneWhenCache[oldId]; delete doneWhenCache[oldId]; }
          if (pendingSnack && pendingSnack.id === oldId) { pendingSnack.id = realId; if (pendingSnack.item) pendingSnack.item.id = realId; }
          if (lastSessionKey === oldId) lastSessionKey = realId;
          delete pendingAdds[oldId];
        }
      });
      Object.keys(pendingAdds).forEach(function (lk) {
        if (tIdmap[lk] && tIdmap[lk] !== "-") delete pendingAdds[lk];
      });
      flushDeferredOps();
    }

    const now = Date.now();
    Object.keys(protectUntil).forEach(function (k) { if (protectUntil[k] < now) delete protectUntil[k]; });
    Object.keys(deletedSuppress).forEach(function (k) { if (deletedSuppress[k] < now) delete deletedSuppress[k]; });

    const serverItems = Array.isArray(tp.items) ? tp.items : [];
    const byId = {};
    tItems.forEach(function (it) { byId[it.id] = it; });
    const next = [];

    tItems.forEach(function (it) {
      if (isLocalId(it.id) && pendingAdds[it.id] && !deletedSuppress[it.id]) {
        const mapped = tIdmap[it.id];
        if (!mapped || mapped === "-") next.push(it);
      }
    });

    serverItems.forEach(function (si) {
      if (deletedSuppress[si.id]) return;
      if (pendingSnack && pendingSnack.kind === "delete" && pendingSnack.id === si.id) return;
      if (si.done && si.doneWhen) doneWhenCache[si.id] = si.doneWhen;
      else if (!si.done && !protectUntil[si.id]) delete doneWhenCache[si.id];

      const localPrev = byId[si.id];
      if (localPrev && (protectUntil[si.id] || completingSet[si.id])) {
        const isDone = localPrev.done;
        const dw = isDone ? (si.doneWhen || localPrev.doneWhen || doneWhenCache[si.id] || formatDoneWhenToday()) : "";
        next.push(Object.assign({}, si, { done: isDone, doneWhen: dw, title: localPrev.title, completing: !!completingSet[si.id] }));
      } else {
        next.push(Object.assign({}, si, { doneWhen: si.done ? (si.doneWhen || doneWhenCache[si.id] || "") : "", completing: false }));
      }
    });

    tItems = next;
    renderAll();

    if (tp.status && tp.status.indexOf("apply|") === 0) {
      lastFailStatus = "";
      lastTasksAutoRefreshAt = Date.now();
    } else if (tp.status && tp.status.indexOf("fail|") === 0 && tp.status !== lastFailStatus) {
      lastFailStatus = tp.status;
      const mapMsg = {
        "fail|add|": "할 일 추가 동기화 실패",
        "fail|refresh|": "할 일 새로고침 실패",
        "fail|clear|": "완료 삭제 실패",
        "fail|list|": "목록 전환 실패"
      };
      showInfoSnack(mapMsg[tp.status] || "할 일 동기화 오류", 3500, true);
    }
  }

  function renderListMenu() {
    const lists = tHeader.lists || [];
    listMenu.innerHTML = "";
    const multi = lists.length >= 2;
    listCaret.classList.toggle("hidden", !multi);
    sideListCaret.classList.toggle("hidden", !multi);
    listBtn.style.pointerEvents = multi ? "" : "none";
    sideListBtn.style.pointerEvents = multi ? "" : "none";
    if (!multi) return;

    const curIdx = String(tHeader.ListIndex || "0");
    lists.forEach(function (entry) {
      const btn = document.createElement("button");
      btn.type = "button";
      btn.className = "menu-item" + (String(entry.index) === curIdx ? " active" : "");
      btn.textContent = formatListTitle(entry.name);
      btn.addEventListener("click", function () {
        listMenu.classList.add("hidden");
        if (String(entry.index) !== curIdx) {
          const lt = formatListTitle(entry.name);
          listTitleEl.textContent = lt;
          sideListTitleEl.textContent = lt;
          postHost({ type: "tasksQueue", payload: "list|" + entry.index });
        }
      });
      listMenu.appendChild(btn);
    });
  }

  function createTaskRowEl(it) {
    const row = document.createElement("div");
    row.className = "task-row" + (it.done ? " done" : "") + (it.completing ? " completing" : "");
    row.dataset.id = it.id;

    const chkBtn = document.createElement("button");
    chkBtn.type = "button";
    chkBtn.className = "chk-btn";
    chkBtn.dataset.tip = isEn() ? (it.done ? "Mark incomplete" : "Mark complete") : (it.done ? "미완료로 표시" : "완료로 표시");
    chkBtn.innerHTML = it.done
      ? '<svg class="chk-svg chk-done-svg" viewBox="0 0 24 24" width="20" height="20"><path fill="#0B57D0" d="M9 16.17L4.83 12l-1.42 1.41L9 19 21 7l-1.41-1.41z"/></svg>'
      : '<svg class="chk-svg chk-open-svg" viewBox="0 0 24 24" width="20" height="20"><circle class="chk-ring" cx="12" cy="12" r="8.2" fill="none" stroke="#444746" stroke-width="1.8"/><path class="chk-hover-mark" fill="#0B57D0" d="M9 16.17L4.83 12l-1.42 1.41L9 19 21 7l-1.41-1.41z"/></svg>';

    chkBtn.addEventListener("click", function (e) { e.stopPropagation(); toggleTask(it.id); });

    if (it.completing && chkBtn.firstElementChild) {
      chkBtn.firstElementChild.style.opacity = "0";
      const pop = document.createElement("span");
      pop.className = "chk-pop";
      chkBtn.appendChild(pop);
    }

    const body = document.createElement("div");
    body.className = "task-body";

    if (tEditId === it.id) {
      const inp = document.createElement("input");
      inp.type = "text";
      inp.className = "edit-input";
      inp.value = it.title;
      inp.autocomplete = "off";
      inp.spellcheck = false;
      inp.addEventListener("compositionstart", function () { tEditComposing = true; });
      inp.addEventListener("compositionend", function () { tEditComposing = false; });
      inp.addEventListener("keydown", function (e) {
        if (e.key === "Enter" && !tEditComposing && e.keyCode !== 229) { e.preventDefault(); commitEdit(it.id, inp.value); }
        else if (e.key === "Escape") { e.preventDefault(); tEditId = null; renderTasks(); }
      });
      inp.addEventListener("blur", function () { if (tEditId === it.id) commitEdit(it.id, inp.value); });
      body.appendChild(inp);
      requestAnimationFrame(function () { inp.focus(); inp.setSelectionRange(inp.value.length, inp.value.length); });
    } else {
      const titleEl = document.createElement("div");
      titleEl.className = "task-title";
      titleEl.textContent = it.title;
      titleEl.addEventListener("click", function () {
        if (tAddOpen) closeAdd(true);
        tEditId = it.id;
        renderTasks();
      });
      body.appendChild(titleEl);
    }

    if (it.notes) {
      const notesEl = document.createElement("div");
      notesEl.className = "task-notes";
      notesEl.textContent = it.notes;
      body.appendChild(notesEl);
    }
    if (it.due || it.dueIso) {
      const chip = document.createElement("div");
      chip.className = "due-chip" + (it.overdue ? " overdue" : "");
      chip.innerHTML = '<svg viewBox="0 0 24 24" width="13" height="13" fill="currentColor" aria-hidden="true"><path d="M11.99 2C6.47 2 2 6.48 2 12s4.47 10 9.99 10C17.52 22 22 17.52 22 12S17.52 2 11.99 2zM12 20c-4.42 0-8-3.58-8-8s3.58-8 8-8 8 3.58 8 8-3.58 8-8 8zm.5-13H11v6l5.25 3.15.75-1.23-4.5-2.67z"/></svg>';
      const txt = document.createElement("span");
      txt.textContent = it.dueIso ? formatDueShort(it.dueIso) : it.due;
      chip.appendChild(txt);
      body.appendChild(chip);
    }
    if (it.done && (it.doneIso || it.doneWhen)) {
      const whenEl = document.createElement("div");
      whenEl.className = "task-when";
      whenEl.textContent = it.doneIso ? formatDoneFromIso(it.doneIso) : it.doneWhen;
      body.appendChild(whenEl);
    }

    const delBtn = document.createElement("button");
    delBtn.type = "button";
    delBtn.className = "del-btn";
    delBtn.dataset.tip = isEn() ? "Delete" : "삭제";
    const delImg = document.createElement("img");
    delImg.src = "assets/icons/trash.svg";
    delImg.alt = "";
    delBtn.appendChild(delImg);
    delBtn.addEventListener("click", function (e) { e.stopPropagation(); deleteTask(it.id); });

    row.appendChild(chkBtn);
    row.appendChild(body);
    row.appendChild(delBtn);
    return row;
  }

  function renderTasks() {
    const openItems = tItems.filter(function (it) { return !it.done; });
    const doneItems = tItems.filter(function (it) { return it.done; });
    sideCountBadge.textContent = String(openItems.length);

    tOpenList.innerHTML = "";
    openItems.forEach(function (it) { tOpenList.appendChild(createTaskRowEl(it)); });

    tDoneList.innerHTML = "";
    doneItems.forEach(function (it) { tDoneList.appendChild(createTaskRowEl(it)); });

    if (openItems.length === 0 && !tAddOpen) {
      const mode = doneItems.length > 0 ? "alldone" : "empty";
      tEmptyState.classList.remove("hidden");
      if (mode === "alldone") {
        tEmptyImg.src = "assets/icons/all-tasks-done.svg";
        tEmptyTitle.textContent = isEn() ? "All tasks complete" : "모든 할 일 완료";
        tEmptySub.textContent = isEn() ? "Nice work!" : "훌륭합니다.";
      } else {
        tEmptyImg.src = "assets/icons/empty-tasks.svg";
        tEmptyTitle.textContent = isEn() ? "No tasks yet" : "아직 할 일이 없음";
        tEmptySub.innerHTML = isEn()
          ? "Add your to-dos and keep track of<br />them across Google Workspace."
          : "할 일을 추가하고 Google Workspace<br />에서 할 일을 추적하세요.";
      }
      emptyAnimPlayed = mode;
      wasAddingEmpty = false;
    } else {
      tEmptyState.classList.add("hidden");
      if (!tAddOpen) { emptyAnimPlayed = null; wasAddingEmpty = false; }
    }

    if (doneItems.length > 0) {
      tDoneSection.classList.remove("hidden");
      tDoneLabel.textContent = isEn() ? ("Completed (" + doneItems.length + ")") : ("완료됨(" + doneItems.length + "개)");
      tDoneHeader.setAttribute("aria-expanded", showDone ? "true" : "false");
      tDoneArrowPath.setAttribute("d", showDone ? "M7 10l5 5 5-5z" : "M10 17l5-5-5-5v10z");
      tDoneWrap.classList.toggle("collapsed", !showDone);
    } else {
      tDoneSection.classList.add("hidden");
    }
  }

  function openAdd() {
    listMenu.classList.add("hidden");
    if (tEditId) { tEditId = null; }
    const openCount = tItems.filter(function (it) { return !it.done; }).length;
    wasAddingEmpty = (openCount === 0);
    tAddOpen = true;
    lastSessionKey = "";
    tEmptyState.classList.add("hidden");
    tAddRow.classList.add("open");
    tAddRow.setAttribute("aria-hidden", "false");
    tAddInput.value = "";
    tAddDue.value = "";
    tAddDue.classList.remove("has-date");
    tAddInput.focus();
  }

  function closeAdd(saveIfNonEmpty) {
    if (!tAddOpen) return;
    const val = (tAddInput.value || "").trim();
    if (saveIfNonEmpty && val) {
      addTaskInternal(val, tAddDue.value || "", false);
    }
    tAddOpen = false;
    tAddRow.classList.remove("open");
    tAddRow.setAttribute("aria-hidden", "true");
    tAddInput.value = "";
    tAddDue.value = "";
    tAddDue.classList.remove("has-date");
    tAddInput.blur();
    lastSessionKey = "";
    renderAll();
  }

  function addTaskInternal(rawTitle, dueIso, keepSession) {
    const title = (rawTitle || "").trim();
    if (!title) return;
    commitPendingSnack();
    localSeq += 1;
    const key = "local:" + localSeq;
    const cleanDue = (dueIso && /^\d{4}-\d{2}-\d{2}$/.test(dueIso)) ? dueIso : "";
    const todayIso = isoDate(todayKst.y, todayKst.m, todayKst.d);
    const newItem = {
      id: key, title: title, notes: "",
      due: cleanDue ? formatDueShort(cleanDue) : "",
      dueIso: cleanDue,
      overdue: !!(cleanDue && cleanDue < todayIso),
      done: false, doneWhen: "", completing: false
    };
    pendingAdds[key] = newItem;

    let insertAt = 0, prevKey = "";
    if (keepSession && !cleanDue && lastSessionKey) {
      for (let i = 0; i < tItems.length; i++) {
        if (tItems[i].id === lastSessionKey && !tItems[i].done) { insertAt = i + 1; prevKey = lastSessionKey; break; }
      }
    }
    tItems.splice(insertAt, 0, newItem);
    lastSessionKey = keepSession ? key : "";
    protectUntil[key] = Date.now() + 10000;

    if (cleanDue) {
      postHost({ type: "tasksQueue", payload: "adddue|" + key + "|" + cleanDue + "|" + title });
    } else {
      const qKey = prevKey ? (key + ">" + prevKey) : key;
      postHost({ type: "tasksQueue", payload: "add|" + qKey + "|" + title });
    }
    renderAll();
  }

  function commitEdit(id, raw) {
    const it = tItems.find(function (x) { return x.id === id; });
    tEditId = null;
    const title = (raw || "").trim();
    if (!it || !title || title === it.title) { renderTasks(); return; }
    it.title = title;
    protectUntil[id] = Date.now() + 8000;
    const targetId = resolveTargetId(id);
    if (isLocalId(targetId)) deferredOps.push({ localKey: targetId, kind: "rename", title: title });
    else postHost({ type: "tasksQueue", payload: "rename|" + targetId + "|" + title });
    renderAll();
  }

  function toggleTask(id) {
    commitPendingSnack();
    const it = tItems.find(function (x) { return x.id === id; });
    if (!it) return;
    if (!it.done) {
      it.completing = true;
      completingSet[id] = true;
      protectUntil[id] = Date.now() + 8000;
      showUndoSnack("done", isEn() ? "Task completed" : "할 일 1개가 완료됨", it);
      renderAll();
      completingSet[id] = setTimeout(function () {
        const curId = resolveTargetId(it.id);
        if (!completingSet[curId] && !completingSet[id] && !completingSet[it.id]) return;
        delete completingSet[curId];
        delete completingSet[id];
        delete completingSet[it.id];
        const live = tItems.find(function (x) { return x.id === curId || x.id === id || x.id === it.id; }) || it;
        live.completing = false;
        live.done = true;
        const dw = formatDoneWhenToday();
        live.doneWhen = dw;
        doneWhenCache[live.id] = dw;
        protectUntil[live.id] = Date.now() + 8000;
        const targetId = resolveTargetId(live.id);
        toggleGen += 1;
        if (targetId && !isLocalId(targetId)) postHost({ type: "tasksQueue", payload: "toggle|" + targetId + "|1|" + toggleGen });
        else if (isLocalId(targetId)) deferredOps.push({ localKey: targetId, kind: "toggle", done: true, gen: toggleGen });
        if (pendingSnack && (pendingSnack.id === live.id || pendingSnack.id === curId || pendingSnack.id === id)) pendingSnack.sent = true;
        renderAll();
      }, 396);
    } else {
      it.done = false;
      it.doneWhen = "";
      delete doneWhenCache[it.id];
      protectUntil[it.id] = Date.now() + 8000;
      const targetId = resolveTargetId(id);
      toggleGen += 1;
      if (targetId && !isLocalId(targetId)) postHost({ type: "tasksQueue", payload: "toggle|" + targetId + "|0|" + toggleGen });
      else if (isLocalId(targetId)) deferredOps.push({ localKey: targetId, kind: "toggle", done: false, gen: toggleGen });
      renderAll();
    }
  }

  function deleteTask(id) {
    commitPendingSnack();
    const idx = tItems.findIndex(function (x) { return x.id === id; });
    if (idx < 0) return;
    const removed = tItems[idx];
    tItems.splice(idx, 1);
    showUndoSnack("delete", isEn() ? "Task deleted" : "할 일 1개가 삭제됨", removed);
    renderAll();
  }

  function toggleListMenuFrom(btnEl) {
    if (listMenu.classList.contains("hidden")) {
      const sr = widgetShell.getBoundingClientRect();
      const r = btnEl.getBoundingClientRect();
      listMenu.style.left = Math.max(8, Math.round(r.left - sr.left)) + "px";
      listMenu.style.top = Math.round((r.bottom - sr.top) + 4) + "px";
      listMenu.classList.remove("hidden");
      moreMenu.classList.add("hidden");
    } else {
      listMenu.classList.add("hidden");
    }
  }

  // Controls & Events
  function shiftMonth(delta) {
    closePopovers();
    const d = new Date(Date.UTC(viewYear, viewMonth + delta, 1));
    viewYear = d.getUTCFullYear();
    viewMonth = d.getUTCMonth();
    renderCalendar();
  }
  function goToday() {
    closePopovers();
    const now = kstNowParts();
    viewYear = now.y;
    viewMonth = now.m;
    renderCalendar();
  }

  function requestCalRefresh(isAuto, minGapMs) {
    if (isAuto) {
      if (activePopover || opInFlight) return;
      const gap = typeof minGapMs === "number" ? minGapMs : 28000;
      if (Date.now() - lastCalAutoRefreshAt < gap) return;
      lastCalAutoRefreshAt = Date.now();
      postHost({ type: "autoRefresh" });
    } else {
      lastCalAutoRefreshAt = Date.now();
      opInFlight = true;
      postHost({ type: "refresh" });
    }
  }

  function requestTasksSilentRefresh(minGapMs) {
    if (tAddOpen || tEditId || pendingSnack) return;
    if (Object.keys(completingSet).length > 0 || Object.keys(pendingAdds).length > 0 || deferredOps.length > 0) return;
    if (Date.now() - lastTasksAutoRefreshAt < minGapMs) return;
    lastTasksAutoRefreshAt = Date.now();
    postHost({ type: "tasksAutoRefresh" });
  }

  todayBtn.addEventListener("click", goToday);
  prevBtn.addEventListener("click", function () { shiftMonth(-1); });
  nextBtn.addEventListener("click", function () { shiftMonth(1); });

  layoutToggleBtn.addEventListener("click", function () {
    closePopovers();
    const nextMode = (layoutMode === "A") ? "B" : "A";
    layoutMode = nextMode;
    if (nextMode === "B") sideOpen = true;
    syncHeaderButtons();
    postHost({ type: "setLayoutMode", mode: nextMode, sideOpen: true });
  });

  segCal.addEventListener("click", function () {
    closePopovers();
    if (layoutMode === "A") {
      activeTab = "calendar";
      applyLayoutUi();
      renderCalendar();
      postHost({ type: "setActiveTab", tab: "calendar" });
    } else {
      sideOpen = false;
      syncHeaderButtons();
      postHost({ type: "setSideOpen", open: false });
    }
  });

  segTasks.addEventListener("click", function () {
    closePopovers();
    if (layoutMode === "A") {
      activeTab = "tasks";
      applyLayoutUi();
      postHost({ type: "setActiveTab", tab: "tasks" });
    } else {
      sideOpen = !sideOpen;
      syncHeaderButtons();
      postHost({ type: "setSideOpen", open: sideOpen });
    }
  });

  sideCloseBtn.addEventListener("click", function () {
    sideOpen = false;
    syncHeaderButtons();
    postHost({ type: "setSideOpen", open: false });
  });

  listBtn.addEventListener("click", function (e) { e.stopPropagation(); toggleListMenuFrom(listBtn); });
  sideListBtn.addEventListener("click", function (e) { e.stopPropagation(); toggleListMenuFrom(sideListBtn); });
  if (sideDragArea) sideDragArea.addEventListener("mousedown", function (e) { if (e.button === 0) postHost({ type: "drag" }); });

  moreBtn.addEventListener("click", function (e) {
    e.stopPropagation();
    listMenu.classList.add("hidden");
    moreMenu.classList.toggle("hidden");
  });
  menuClearDone.addEventListener("click", function () {
    moreMenu.classList.add("hidden");
    commitPendingSnack();
    tItems = tItems.filter(function (it) { return !it.done; });
    postHost({ type: "tasksQueue", payload: "clear" });
    renderAll();
  });
  menuRefresh.addEventListener("click", function () {
    moreMenu.classList.add("hidden");
    requestCalRefresh(false);
    lastTasksAutoRefreshAt = Date.now();
    postHost({ type: "tasksQueue", payload: "refresh" });
  });
  menuLang.addEventListener("click", function () {
    moreMenu.classList.add("hidden");
    postHost({ type: "setLang", lang: isEn() ? "ko" : "en" });
  });
  menuTopMost.addEventListener("click", function () { moreMenu.classList.add("hidden"); postHost({ type: "toggleTopMost" }); });
  if (menuAutoStart) menuAutoStart.addEventListener("click", function () { moreMenu.classList.add("hidden"); postHost({ type: "toggleAutoStart" }); });
  if (menuGridBtns && menuGridBtns.length) {
    menuGridBtns.forEach(function (btn) {
      btn.addEventListener("click", function (e) {
        e.stopPropagation();
        const m = btn.getAttribute("data-grid") || "auto";
        gridMode = m;
        menuGridBtns.forEach(function (b) { b.classList.toggle("active", b.getAttribute("data-grid") === m); });
        renderCalendar();
        postHost({ type: "setGridMode", mode: m });
      });
    });
  }
  menuSquareSize.addEventListener("click", function () { moreMenu.classList.add("hidden"); postHost({ type: "squareSize" }); });
  function renderAuthOverlay() {
    if (!authOverlay) return;
    const en = isEn();
    const st = authState || {};
    authTitle.textContent = en ? "Connect Google Account" : "Google 계정 연결";
    authStep1Title.textContent = en ? "OAuth 2.0 Client JSON" : "OAuth 2.0 클라이언트 JSON";
    authPickBtn.textContent = st.hasClient
      ? (en ? "Change JSON" : "JSON 변경")
      : (en ? "Select JSON" : "JSON 선택");
    authGuideSummary.textContent = en ? "How to get your OAuth JSON" : "키 파일 발급 방법 보기";
    authStep2Title.textContent = en ? "Single Sign-In (Calendar + Tasks)" : "단일 로그인 (Calendar + Tasks)";
    authStep2Desc.textContent = en
      ? "Sign in once in your browser to sync Calendar, Tasks, and Birthdays."
      : "브라우저에서 한 번만 로그인하면 캘린더·할 일·생일이 모두 연동돼요.";
    authCancelLoginBtn.textContent = en ? "Cancel" : "취소";
    authDisconnectBtn.textContent = en ? "Disconnect unified login" : "통합 연결 해제";
    authDoneBtn.textContent = en ? "Close" : "닫기";

    const links = authGuideSteps ? authGuideSteps.querySelectorAll("a[data-ext]") : [];
    const koLabels = [
      "1. 프로젝트 ↗",
      "2. Calendar API ↗",
      "3. Tasks API ↗",
      "4. 동의 화면 ↗",
      "5. OAuth JSON ↗"
    ];
    const enLabels = [
      "1. Project ↗",
      "2. Calendar API ↗",
      "3. Tasks API ↗",
      "4. Consent ↗",
      "5. OAuth JSON ↗"
    ];
    for (let i = 0; i < links.length; i++) {
      links[i].textContent = en ? enLabels[i] : koLabels[i];
    }
    const hints = authGuideSteps ? authGuideSteps.querySelectorAll(".auth-step-hint") : [];
    const koHints = [
      "새 프로젝트 생성",
      "둘 다 <strong>사용</strong> 클릭",
      "<strong>외부</strong> → <strong>앱 게시(프로덕션)</strong> (7일 만료 방지)",
      "<strong>데스크톱 앱</strong> 생성 → JSON 저장 후 위 버튼 선택"
    ];
    const enHints = [
      "Create a new project",
      "Click <strong>Enable</strong> on both",
      "<strong>External</strong> → <strong>Publish app</strong> (no 7-day expiry)",
      "Create <strong>Desktop app</strong> → save JSON &amp; select above"
    ];
    for (let i = 0; i < hints.length; i++) {
      hints[i].innerHTML = en ? enHints[i] : koHints[i];
    }
    if (authGuideNoteText) {
      authGuideNoteText.textContent = en
        ? "On unverified warning, click Advanced → Go to app"
        : "로그인 경고 시 ‘고급 → 이동’ 클릭";
    }
    if (authGuideReadmeLink) {
      authGuideReadmeLink.textContent = en ? "Full Guide ↗" : "상세 가이드 ↗";
      authGuideReadmeLink.setAttribute(
        "data-ext",
        en
          ? "https://github.com/daivdkim/google-calendar-widget/blob/main/README.md#initial-configuration"
          : "https://github.com/daivdkim/google-calendar-widget/blob/main/README.ko.md#초기-설정-initial-configuration"
      );
    }

    authStatusPill.className = "auth-pill " + (st.mode || "none");
    if (st.mode === "unified") {
      authStatusPill.textContent = en ? "✓ Unified OAuth 2.0 connected (Calendar + Tasks)" : "✓ 통합 OAuth 2.0 연결됨 (Calendar + Tasks)";
    } else if (st.mode === "legacy") {
      authStatusPill.textContent = en ? "Using legacy manual setup · Click below to unify" : "기존 수동 설정 사용 중 · 아래 버튼으로 통합 전환 가능";
    } else {
      authStatusPill.textContent = en ? "Not connected yet" : "아직 연결되지 않았어요";
    }

    if (st.hasClient) {
      authClientMeta.textContent = en
        ? ("Detected: data/" + (st.clientSource || "oauth_client.json"))
        : ("감지됨: data/" + (st.clientSource || "oauth_client.json"));
    } else {
      authClientMeta.textContent = en ? "No OAuth JSON selected yet" : "선택된 파일 없음";
    }

    const busy = !!st.loginInProgress;
    authLoginBtn.disabled = !st.hasClient || busy;
    authLoginBtn.textContent = busy
      ? (en ? "Waiting for browser login..." : "브라우저 로그인 대기 중...")
      : (st.mode === "unified"
          ? (en ? "Reconnect Google Account" : "Google 계정 다시 로그인")
          : (en ? "Sign in with Google" : "Google 계정으로 로그인"));
    authCancelLoginBtn.classList.toggle("hidden", !busy);
    authDisconnectBtn.classList.toggle("hidden", st.mode !== "unified");

    const canClose = (st.mode !== "none");
    authCloseBtn.classList.toggle("hidden", !canClose);
    authDoneBtn.classList.toggle("hidden", !canClose);
  }

  function showAuthMsg(text, kind) {
    if (!authStatusMsg) return;
    if (!text) { authStatusMsg.className = "auth-msg hidden"; authStatusMsg.textContent = ""; return; }
    authStatusMsg.className = "auth-msg" + (kind ? (" " + kind) : "");
    authStatusMsg.textContent = text;
  }

  function setAuthGuideOpen(open) {
    if (!authGuideToggle || !authGuidePanel) return;
    authGuideToggle.classList.toggle("open", !!open);
    authGuideToggle.setAttribute("aria-expanded", open ? "true" : "false");
    authGuidePanel.classList.toggle("open", !!open);
    authGuidePanel.setAttribute("aria-hidden", open ? "false" : "true");
  }

  function openAuthOverlay(clearMsg) {
    if (!authOverlay) return;
    moreMenu.classList.add("hidden");
    if (clearMsg) {
      showAuthMsg("", "");
      setAuthGuideOpen(false);
    }
    renderAuthOverlay();
    authOverlay.classList.remove("hidden");
  }

  function closeAuthOverlay() {
    if (!authOverlay) return;
    if (authState.mode === "none") return;
    authOverlay.classList.add("hidden");
  }

  function renderUpdateUI() {
    const en = isEn();
    const u = updateState || {};
    const showPill = !!(u.hasUpdate && !u.skipped && u.latestVersion);
    if (updatePill) {
      updatePill.classList.toggle("hidden", !showPill);
      updatePill.title = en ? ("Update available: v" + u.latestVersion) : ("새 버전 v" + u.latestVersion + " 업데이트 가능");
    }
    if (updatePillVer && u.latestVersion) {
      updatePillVer.textContent = "v" + u.latestVersion;
    }
    if (menuCheckUpdate) {
      const base = en ? "Check for Updates" : "업데이트 확인";
      menuCheckUpdate.textContent = u.hasUpdate && u.latestVersion ? (base + " (v" + u.latestVersion + ")") : base;
    }
    if (updTitle) updTitle.textContent = en ? "Update Available" : "새 버전이 있어요";
    if (updVerPill) updVerPill.textContent = "v" + (u.currentVersion || "") + " → v" + (u.latestVersion || "");
    if (updNotesTitle) updNotesTitle.textContent = en ? "What's new" : "주요 변경 사항";
    if (updNotesList) {
      updNotesList.innerHTML = "";
      const arr = Array.isArray(u.notes) && u.notes.length > 0
        ? u.notes
        : [en ? "Bug fixes and improvements." : "버그 수정 및 사용성 개선"];
      for (let i = 0; i < arr.length; i++) {
        const li = document.createElement("li");
        li.textContent = String(arr[i]);
        updNotesList.appendChild(li);
      }
    }
    if (updOpenBtn) updOpenBtn.textContent = en ? "Open Release Page ↗" : "다운로드 페이지 열기 ↗";
    if (updHint) {
      updHint.textContent = en
        ? "Run setup.exe to update in place — settings and login stay intact."
        : "setup.exe를 실행해 덮어 설치하면 설정·로그인이 그대로 유지돼요.";
    }
    if (updSkipBtn) updSkipBtn.textContent = en ? "Skip this version" : "이 버전 건너뛰기";
    if (updLaterBtn) updLaterBtn.textContent = en ? "Later" : "나중에";
  }

  function openUpdateOverlay() {
    if (!updateOverlay) return;
    moreMenu.classList.add("hidden");
    renderUpdateUI();
    updateOverlay.classList.remove("hidden");
  }

  function closeUpdateOverlay() {
    if (!updateOverlay) return;
    updateOverlay.classList.add("hidden");
  }

  function applyUpdateState(upd) {
    if (!upd) return;
    updateState = upd;
    renderUpdateUI();
    const en = isEn();
    if (upd.manual) {
      if (!upd.ok) {
        showInfoSnack(en ? "Could not check for updates" : "업데이트를 확인하지 못했어요", 3000, true);
      } else if (upd.hasUpdate) {
        openUpdateOverlay();
      } else {
        showInfoSnack(en ? ("You're up to date (v" + upd.currentVersion + ")") : ("이미 최신 버전이에요 (v" + upd.currentVersion + ")"), 2600);
      }
    }
  }

  if (menuAuthSetup) menuAuthSetup.addEventListener("click", function () { openAuthOverlay(true); });
  if (menuCheckUpdate) menuCheckUpdate.addEventListener("click", function () {
    moreMenu.classList.add("hidden");
    postHost({ type: "checkUpdate" });
  });
  if (updatePill) updatePill.addEventListener("click", openUpdateOverlay);
  if (updCloseBtn) updCloseBtn.addEventListener("click", closeUpdateOverlay);
  if (updLaterBtn) updLaterBtn.addEventListener("click", closeUpdateOverlay);
  if (updateOverlay) updateOverlay.addEventListener("click", function (e) {
    if (e.target === updateOverlay) closeUpdateOverlay();
  });
  if (updOpenBtn) updOpenBtn.addEventListener("click", function () {
    const url = (updateState && updateState.releaseUrl) || "https://github.com/daivdkim/google-calendar-widget/releases";
    postHost({ type: "openExternalUrl", url: url });
    closeUpdateOverlay();
  });
  if (updSkipBtn) updSkipBtn.addEventListener("click", function () {
    const ver = (updateState && updateState.latestVersion) || "";
    postHost({ type: "skipUpdateVersion", version: ver });
    closeUpdateOverlay();
    showInfoSnack(isEn() ? ("Skipped v" + ver + " until next release") : ("v" + ver + " 알림을 건너뛰었어요"), 2600);
  });
  menuHelp.addEventListener("click", openHelpPopover);
  menuExit.addEventListener("click", function () { moreMenu.classList.add("hidden"); postHost({ type: "exit" }); });

  if (authCloseBtn) authCloseBtn.addEventListener("click", closeAuthOverlay);
  if (authDoneBtn) authDoneBtn.addEventListener("click", closeAuthOverlay);
  if (authPickBtn) authPickBtn.addEventListener("click", function () { postHost({ type: "pickOAuthClient" }); });
  if (authGuideToggle) authGuideToggle.addEventListener("click", function () {
    const isOpen = authGuidePanel && authGuidePanel.classList.contains("open");
    setAuthGuideOpen(!isOpen);
  });
  if (authLoginBtn) authLoginBtn.addEventListener("click", function () {
    showAuthMsg(isEn() ? "Browser opened. Complete sign-in to finish." : "브라우저가 열렸어요. Google 로그인을 완료해 주세요.", "");
    postHost({ type: "startOAuthLogin" });
  });
  if (authCancelLoginBtn) authCancelLoginBtn.addEventListener("click", function () { postHost({ type: "cancelOAuthLogin" }); });
  if (authDisconnectBtn) authDisconnectBtn.addEventListener("click", function () { postHost({ type: "disconnectOAuth" }); });
  if (authGuidePanel) {
    authGuidePanel.addEventListener("click", function (e) {
      const a = e.target.closest("a[data-ext]");
      if (!a) return;
      e.preventDefault();
      postHost({ type: "openExternalUrl", url: a.getAttribute("data-ext") });
    });
  }

  // Tasks inline add controls
  tAddBtn.addEventListener("click", function () { if (tAddOpen) tAddInput.focus(); else openAdd(); });
  tAddDue.addEventListener("change", function () { tAddDue.classList.toggle("has-date", !!tAddDue.value); });
  tAddInput.addEventListener("compositionstart", function () { tComposing = true; });
  tAddInput.addEventListener("compositionend", function () { tComposing = false; });
  tAddInput.addEventListener("keydown", function (e) {
    if (e.key === "Enter" && !tComposing && e.keyCode !== 229) {
      e.preventDefault();
      const val = (tAddInput.value || "").trim();
      if (!val) { closeAdd(false); return; }
      const dueVal = tAddDue.value || "";
      addTaskInternal(val, dueVal, true);
      tAddInput.value = "";
      tAddDue.value = "";
      tAddDue.classList.remove("has-date");
      tAddInput.focus();
    } else if (e.key === "Escape") {
      e.preventDefault();
      closeAdd(false);
    }
  });

  tDoneHeader.addEventListener("click", function () {
    showDone = !showDone;
    postHost({ type: "tasksSaveConfig", showDone: showDone });
    tDoneHeader.setAttribute("aria-expanded", showDone ? "true" : "false");
    tDoneArrowPath.setAttribute("d", showDone ? "M7 10l5 5 5-5z" : "M10 17l5-5-5-5v10z");
    tDoneWrap.classList.toggle("collapsed", !showDone);
  });

  // Popover controls
  backdrop.addEventListener("click", closePopovers);
  addCloseX.addEventListener("click", closePopovers);
  addCancelBtn.addEventListener("click", closePopovers);
  addSaveBtn.addEventListener("click", submitAddFromPopover);
  addTabEv.addEventListener("click", function () { addPopTab = "ev"; syncAddPopTab(); addTitleInput.focus(); });
  addTabTk.addEventListener("click", function () { addPopTab = "tk"; syncAddPopTab(); addTitleInput.focus(); });
  evCloseX.addEventListener("click", closePopovers);
  evCloseBtn.addEventListener("click", closePopovers);
  evDeleteBtn.addEventListener("click", submitDeleteFromPopover);
  evToggleTaskBtn.addEventListener("click", function () {
    if (!selectedTask) return;
    const tid = selectedTask.id;
    closePopovers();
    toggleTask(tid);
  });
  dayCloseX.addEventListener("click", closePopovers);
  helpCloseX.addEventListener("click", closePopovers);
  helpCloseBtn.addEventListener("click", closePopovers);

  addTitleInput.addEventListener("compositionstart", function () { titleComposing = true; });
  addTitleInput.addEventListener("compositionend", function () { titleComposing = false; });
  addTitleInput.addEventListener("keydown", function (e) {
    if (e.key === "Enter" && !titleComposing && e.keyCode !== 229) {
      e.preventDefault();
      if (addPopTab === "tk") submitAddFromPopover();
      else addTimeInput.focus();
    } else if (e.key === "Escape") { e.preventDefault(); closePopovers(); }
  });

  addTimeInput.addEventListener("compositionstart", function () { timeComposing = true; });
  addTimeInput.addEventListener("compositionend", function () { timeComposing = false; });
  addTimeInput.addEventListener("keydown", function (e) {
    if (e.key === "Enter" && !timeComposing && e.keyCode !== 229) { e.preventDefault(); submitAddFromPopover(); }
    else if (e.key === "Escape") { e.preventDefault(); closePopovers(); }
  });

  document.addEventListener("mousedown", function (e) {
    if (!moreMenu.classList.contains("hidden") && !moreMenu.contains(e.target) && !moreBtn.contains(e.target)) {
      moreMenu.classList.add("hidden");
    }
    if (!listMenu.classList.contains("hidden") && !listMenu.contains(e.target) && !listBtn.contains(e.target) && !sideListBtn.contains(e.target)) {
      listMenu.classList.add("hidden");
    }
    if (tAddOpen && !tAddRow.contains(e.target) && !tAddBtn.contains(e.target)) {
      closeAdd(true);
    }
  });

  document.addEventListener("keydown", function (e) {
    if (e.key === "Escape") {
      moreMenu.classList.add("hidden");
      listMenu.classList.add("hidden");
      closeUpdateOverlay();
      closePopovers();
      return;
    }
    const tag = e.target && e.target.tagName ? e.target.tagName.toUpperCase() : "";
    if (tag === "INPUT" || tag === "TEXTAREA" || activePopover) return;
    if (layoutMode === "A" && activeTab === "tasks") return;
    if (e.key === "ArrowLeft") shiftMonth(-1);
    else if (e.key === "ArrowRight") shiftMonth(1);
    else if (e.key === "t" || e.key === "T") goToday();
  });

  dragArea.addEventListener("mousedown", function (e) { if (e.button === 0) postHost({ type: "drag" }); });
  if (resizeLeft) resizeLeft.addEventListener("mousedown", function (e) { if (e.button === 0) postHost({ type: "resize", edge: "left" }); });
  resizeRight.addEventListener("mousedown", function (e) { if (e.button === 0) postHost({ type: "resize", edge: "right" }); });
  resizeBottom.addEventListener("mousedown", function (e) { if (e.button === 0) postHost({ type: "resize", edge: "bottom" }); });
  if (resizeCornerBL) resizeCornerBL.addEventListener("mousedown", function (e) { if (e.button === 0) postHost({ type: "resize", edge: "bl" }); });
  resizeCorner.addEventListener("mousedown", function (e) { if (e.button === 0) postHost({ type: "resize", edge: "br" }); });

  if (typeof ResizeObserver !== "undefined") {
    let rzTimer = null;
    const ro = new ResizeObserver(function () {
      if (rzTimer) clearTimeout(rzTimer);
      rzTimer = setTimeout(renderCalendar, 40);
    });
    ro.observe(calGrid);
  }

  // Host state sync
  function applyHostState(msg) {
    if (msg.config) {
      if (typeof msg.config.topMost === "boolean") menuTopMostCheck.textContent = msg.config.topMost ? "✓" : "";
      if (typeof msg.config.autoStart === "boolean" && menuAutoStartCheck) menuAutoStartCheck.textContent = msg.config.autoStart ? "✓" : "";
      if (msg.config.gridMode === "only" || msg.config.gridMode === "fixed6" || msg.config.gridMode === "auto") {
        gridMode = msg.config.gridMode;
      }
      if (msg.config.layoutMode === "A" || msg.config.layoutMode === "B") layoutMode = msg.config.layoutMode;
      if (msg.config.activeTab === "calendar" || msg.config.activeTab === "tasks") activeTab = msg.config.activeTab;
      if (typeof msg.config.sideOpen === "boolean") sideOpen = msg.config.sideOpen;
      if (typeof msg.config.sidePanelWidth === "number") sidePanelWidth = msg.config.sidePanelWidth;
      if (typeof msg.config.compactWidth === "number") compactWidth = msg.config.compactWidth;
      if (typeof msg.config.anchorRight === "boolean") anchorRight = msg.config.anchorRight;
      if (msg.config.lang === "en" || msg.config.lang === "ko") lang = msg.config.lang;
      if (typeof msg.config.showDone === "boolean" && tItems.length === 0) showDone = msg.config.showDone;
    }
    applyI18n();
    if (typeof msg.feedIcs === "string") rawEvents = parseRawVEvents(msg.feedIcs);
    if (typeof msg.holidaysIcs === "string") holidays = parseHolidays(msg.holidaysIcs);
    if (typeof msg.birthdaysJson === "string") birthdaysByDay = parseBirthdays(msg.birthdaysJson);
    pendingArr = safeParseJsonArray(msg.pendingJson);
    deletedArr = safeParseJsonArray(msg.deletedJson);
    feedMtime = msg.feedMtime || feedMtime;

    if (pendingArr.length > 0 && optimisticAdds.length > 0) {
      optimisticAdds = optimisticAdds.filter(function (oa) {
        return !pendingArr.some(function (p) { return p.t === oa.title; });
      });
    }
    if (msg.auth) {
      authState = msg.auth;
      renderAuthOverlay();
      if (authState.mode === "none" && !autoAuthPrompted) {
        autoAuthPrompted = true;
        openAuthOverlay(true);
      }
    }
    if (msg.update) {
      applyUpdateState(Object.assign({}, msg.update, { manual: false }));
    }
    if (msg.tasks) applyTasksPayload(msg.tasks);
    else renderAll();
  }

  function applyOpDone(msg) {
    opInFlight = false;
    lastCalAutoRefreshAt = Date.now();
    const st = safeParseJsonObj(msg.statusJson);
    const label = st && st.msg ? String(st.msg) : "";
    if (msg.op === "add") {
      optimisticAdds = [];
      renderCalendar();
      if (label.indexOf("실패") === 0 || !msg.ok) {
        setStatusBadge(isEn() ? "Save failed" : (label || "저장 실패"), true, 5000);
        showInfoSnack(isEn() ? "Failed to save event" : (label || "일정 저장 실패"), 3500, true);
      } else {
        setStatusBadge("", false);
        showInfoSnack(isEn() ? "Event saved" : (label || "일정이 저장됨"), 2400);
      }
    } else if (msg.op === "delete") {
      if (label.indexOf("실패") === 0 || !msg.ok) {
        optimisticDeletes = {};
        renderCalendar();
        setStatusBadge(isEn() ? "Delete failed" : (label || "삭제 실패"), true, 5000);
        showInfoSnack(isEn() ? "Failed to delete event" : (label || "일정 삭제 실패"), 3500, true);
      } else {
        setStatusBadge("", false);
        showInfoSnack(isEn() ? "Event deleted" : (label || "일정이 삭제됨"), 2400);
      }
    } else if (msg.op === "refresh") {
      if (!msg.ok) setStatusBadge(isEn() ? "Refresh failed" : "새로고침 실패", true, 4000);
      else setStatusBadge("", false);
    }
  }

  setInterval(function () {
    requestCalRefresh(true, 28000);
    requestTasksSilentRefresh(28000);
  }, 30000);
  document.addEventListener("mouseenter", function () {
    requestCalRefresh(true, 10000);
    requestTasksSilentRefresh(10000);
  });
  window.addEventListener("focus", function () {
    requestCalRefresh(true, 10000);
    requestTasksSilentRefresh(10000);
  });

  let resizeRenderTimer = null;
  window.addEventListener("resize", function () {
    if (animLock) return;
    const iw = window.innerWidth || 0;
    if (iw >= sidePanelWidth + 360) {
      const nextCompact = iw - sidePanelWidth;
      if (nextCompact !== compactWidth) {
        compactWidth = nextCompact;
        syncShellMetrics(compactWidth, sidePanelWidth, anchorRight);
      }
    }
    if (resizeRenderTimer) clearTimeout(resizeRenderTimer);
    resizeRenderTimer = setTimeout(function () {
      resizeRenderTimer = null;
      if (layoutMode === "B" || activeTab === "calendar") renderCalendar();
    }, 40);
  });

  if (wv) {
    wv.addEventListener("message", function (e) {
      const msg = e.data;
      if (!msg) return;
      if (msg.type === "state") applyHostState(msg);
      else if (msg.type === "animateLayout") handleAnimateLayout(msg);
      else if (msg.type === "tasksState") applyTasksPayload(msg.tasks);
      else if (msg.type === "opDone") applyOpDone(msg);
      else if (msg.type === "openAuthSetup") {
        if (msg.auth) authState = msg.auth;
        openAuthOverlay(true);
      }
      else if (msg.type === "updateState") {
        applyUpdateState(msg.update);
      }
      else if (msg.type === "authResult") {
        if (msg.auth) authState = msg.auth;
        renderAuthOverlay();
        if (msg.action === "loginStarted") {
          showAuthMsg(isEn() ? "Browser opened. Complete sign-in to finish." : "브라우저가 열렸어요. Google 로그인을 완료해 주세요.", "");
        } else if (msg.action === "login" && msg.ok) {
          showAuthMsg(msg.message || (isEn() ? "Connected!" : "연결 완료!"), "ok");
          showInfoSnack(msg.message || (isEn() ? "Google account connected" : "Google 계정 연결 완료"), 2800);
          setTimeout(function () { if (authState.mode === "unified") closeAuthOverlay(); }, 900);
        } else if (msg.message) {
          showAuthMsg(msg.message, msg.ok ? "ok" : "err");
        }
      }
    });
    postHost({ type: "ready" });
  } else {
    renderAll();
  }
})();
