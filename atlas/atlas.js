// 지도 한 장이 페이지다. 칸을 고르면 지도는 위에 띠로 남고 그 아래에 내용이 열린다.
(function () {
  const atlas = window.ATLAS;
  const nodes = window.ATLAS_NODES;
  const media = window.ATLAS_MEDIA;
  const series = window.ATLAS_SERIES;
  const old = window.ATLAS_OLD || {};
  const flows = window.ATLAS_FLOWS || {};
  const Map2 = window.AtlasMap;
  const Source = window.AtlasSource;

  const byId = Object.fromEntries(atlas.stages.map((s) => [s.id, s]));
  const order = atlas.tour.map((id) => byId[id]);
  // 칸마다 클래스 관계 그림을 붙인다. 그림에만 나오는 코드도 그 칸에서 열린다
  for (const s of atlas.stages) for (const p of s.parts) p.flow = flows[`${s.id}/${p.id}`];
  atlas.base.flow = flows.base;
  const holds = (p, id) => p.code.includes(id) || Boolean(p.flow && (id === "flow" || p.flow.boxes.some((b) => b.node === id)));
  const OWNER = { mine: "직접 구현", both: "함께 구현", team: "팀원 구현" };
  const COMPACT = 720;
  const MEDIUM = 1100;
  const solo = atlas.stages.every((s) => s.owner === atlas.stages[0].owner);
  const params = new URLSearchParams(location.search);
  const shot = params.get("shot") === "map";
  const still = window.matchMedia("(prefers-reduced-motion: reduce)");

  const $ = (id) => document.getElementById(id);
  const esc = (v) => String(v).replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
  // 긴 이름은 대문자로 시작하는 낱말 사이에서만 줄을 바꾼다
  const words = (v) => esc(v).replace(/([a-z0-9])([A-Z])/g, "$1<wbr>$2");
  const tag = (owner) => `<span class="own own-${owner}"><i aria-hidden="true"></i>${OWNER[owner]}</span>`;
  const compact = () => !shot && window.innerWidth < COMPACT;
  const medium = () => !shot && window.innerWidth < MEDIUM;

  // at은 코드를 연 칸이다. 지도에서 코드 구성만 연 채로 다른 칸의 코드를 볼 때 stage와 다르다.
  const state = { stage: "", end: false, code: "", part: "", at: "" };
  const seen = new Set();
  let wasSize = "";
  const sizeName = () => (compact() ? "compact" : medium() ? "medium" : "wide");

  /* ---------- 주소 ---------- */

  function hashOf(s) {
    const where = byId[s.at] ? s.at : s.stage;
    if (where) return `#stage=${where}${s.code && s.part ? `/${s.part}` : ""}${s.code ? `&code=${encodeURIComponent(s.code)}` : ""}`;
    if (s.code) return s.code === "map" ? "#code" : `#code=${encodeURIComponent(s.code)}`;
    return s.end ? "#end" : "";
  }

  function go(next, options = {}) {
    const to = { stage: "", end: false, code: "", part: "", at: "", ...next };
    if (!options.silent) {
      if (!options.replace) remember();
      const url = location.pathname + location.search + hashOf(to);
      if (options.replace) history.replaceState(null, "", url);
      else history.pushState({ inside: true }, "", url);
    }
    apply(to, options);
  }

  // 떠나기 전에 읽던 자리와 펼친 상태를 방문 기록에 남겨 뒤로 왔을 때 되돌린다
  function remember() {
    history.replaceState({ ...history.state, y: window.scrollY, more: Boolean(document.querySelector('[data-more][aria-expanded="true"]')) }, "");
  }

  function recall(memory) {
    const more = document.querySelector("[data-more]");
    if (memory.more && more) more.click();
    window.scrollTo(0, memory.y);
  }

  function apply(to, options = {}) {
    const before = state.stage;
    const closing = Boolean(state.code) && !to.code;
    const moved = to.stage !== state.stage || Boolean(to.end) !== state.end;
    Object.assign(state, { stage: to.stage || "", end: Boolean(to.end), code: to.code || "", part: to.part || "", at: to.at || "" });
    if (moved || options.first) {
      if (state.stage) seen.add(state.stage);
      render({ before, ...options });
    }
    if (moved && options.memory && Number.isFinite(options.memory.y)) recall(options.memory);
    else if (to.section && (moved || options.first || !closing)) scrollToSection(to.section);
    syncDrawer();
  }

  const readHash = () => Source.resolve(location.hash, atlas, nodes, old);
  window.addEventListener("popstate", (event) => apply(readHash(), { silent: true, memory: event.state }));

  /* ---------- 틀 ---------- */

  function frame() {
    document.body.classList.toggle("shot", shot);
    document.body.classList.toggle("is-solo", solo);
    document.documentElement.style.setProperty("--accent", atlas.accent);
    $("works").innerHTML = series.map((w) => (w.id === atlas.id
      ? `<a class="work is-now" aria-current="page" href="${location.pathname}">${esc(w.title)}</a>`
      : `<a class="work" href="${w.url}">${esc(w.title)}</a>`)).join("");
    $("works").querySelector(".is-now").addEventListener("click", (event) => { event.preventDefault(); go({}); });
    $("links").innerHTML = links();
    $("head").innerHTML = `
      <div class="head-text">
        <h1>${esc(atlas.title)}</h1>
        <p class="line">${esc(atlas.line)}</p>
        <dl class="facts">${atlas.facts.map((f) => `<div><dt>${esc(f.k)}</dt><dd>${esc(f.v)}</dd></div>`).join("")}</dl>
        <nav class="head-links" aria-label="바깥 링크">${links()}</nav>
      </div>
      <img class="hero" src="atlas/hero.jpg" width="960" height="540" alt="${esc(atlas.hero.alt)}">`;
    $("map-head").innerHTML = `<h2>${esc(atlas.mapName)}</h2>${solo ? "" : legend()}
      <button type="button" class="link all" data-all aria-pressed="false">큰 흐름만 보기</button>`;
    $("start").innerHTML = `<p class="lead">${esc(atlas.lead)}</p>
      <button type="button" class="${atlas.jump ? "minor" : "primary"}" data-stage="${order[0].id}">처음부터 보기${atlas.jump ? "" : " →"}</button>
      ${atlas.jump ? `<button type="button" class="primary jump" data-stage="${atlas.jump.stage}">${esc(atlas.jump.label)} →</button>` : ""}`;
    $("base").innerHTML = base();
    document.body.insertAdjacentHTML("beforeend", `<svg class="sr" width="0" height="0" aria-hidden="true">${heads()}</svg>`);
  }

  function legend() {
    const owners = ["mine", "both", "team"].filter((o) => [...atlas.stages, ...atlas.stages.flatMap((s) => s.parts)].some((x) => x.owner === o));
    return `<p class="legend">${owners.map(tag).join("")}${atlas.note ? `<span class="note">${esc(atlas.note)}</span>` : ""}</p>`;
  }

  const links = () => atlas.links.map((l) => `<a href="${esc(l.url)}" target="_blank" rel="noopener noreferrer">${esc(l.label)}</a>`).join("");

  function base() {
    const b = atlas.base;
    return `<p><strong>${esc(b.title)}</strong><span>${esc(b.does)}</span></p>${tag(b.owner)}
      <button type="button" class="minor" data-code="${b.flow ? "flow" : esc(b.code[0])}" data-at="base" aria-label="${esc(b.title)} 코드 흐름 보기">코드 흐름 보기</button>`;
  }

  /* ---------- 지도 ---------- */

  // 중간 폭에서는 네 칸짜리 줄을 두 칸씩 접어 순서대로 꺾어 내려간다
  const folded = () => medium() && atlas.grid.cols === 4;
  const places = () => (folded() ? order.map((s, i) => ({ id: s.id, row: Math.floor(i / 2) + 1, col: Math.floor(i / 2) % 2 ? 2 - (i % 2) : 1 + (i % 2) })) : atlas.stages);

  function sizes(width) {
    const lanes = { laneTop: [42, 56], laneBottom: [26, 40], laneSide: [26, 38] };
    const fit = (cols, gapX, rest) => ({ ...lanes, gapX, w: Math.floor((width - (rest.left || 0) * 2 - gapX * (cols - 1)) / cols), ...rest });
    if (folded()) return fit(2, 124, { left: 44, h: 88, gapY: 78, top: 32, bottom: 16, chip: 200 });
    if (atlas.grid.cols === 4) return fit(4, width < 1160 ? 96 : 112, { h: 92, gapY: 84, top: 62, bottom: 46, chip: 150 });
    return fit(3, medium() ? 92 : 160, { h: 86, gapY: 52, top: 32, bottom: 16, chip: 150 });
  }

  function cell(s) {
    return `<button type="button" class="cell is-${s.owner}" id="cell-${s.id}" data-stage="${s.id}">
      <strong><b class="num">${s.n}</b> ${esc(s.title)}</strong>
      <span class="short">${esc(s.short)}</span>${solo ? "" : `<span class="sr">${OWNER[s.owner]}</span>`}
    </button>`;
  }

  function drawMap() {
    const map = $("map");
    if (!map.querySelector(".cell")) map.innerHTML = `<svg class="wires" aria-hidden="true"></svg><div class="cells">${order.map(cell).join("")}</div><div class="chips" aria-hidden="true"></div>`;
    const width = map.clientWidth;
    const o = sizes(width);
    const box = Map2.boxes(places(), o);
    const rows = Math.max(...Object.values(box).map((b) => b.row));
    const height = o.top + o.bottom + rows * o.h + (rows - 1) * o.gapY;
    map.style.height = `${height}px`;
    for (const s of atlas.stages) {
      const b = box[s.id];
      Object.assign($(`cell-${s.id}`).style, { left: `${b.x}px`, top: `${b.y}px`, width: `${b.w}px`, height: `${b.h}px` });
      $(`cell-${s.id}`).classList.toggle("is-seen", seen.has(s.id));
    }
    // 큰 흐름의 값부터 자리를 잡고 큰 흐름의 선을 위에 그린다
    const wires = Map2.edges(atlas.links2, box, o).sort((a, b) => Boolean(b.link.main) - Boolean(a.link.main));
    const zones = atlas.zones.map((z) => ({ ...Map2.zone(z.stages, box), title: z.title }));
    const ends = (l) => `data-from="${l.from}" data-to="${l.to}"`;
    const svg = map.querySelector(".wires");
    svg.setAttribute("viewBox", `0 0 ${width} ${height}`);
    svg.innerHTML = `${zones.map((z) => z.rects.map(([x, y, w, h, r]) => `<rect class="zone" x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}"/>`).join("")).join("")}
      ${[...wires].reverse().map(({ link, d }) => `<path class="wire ${link.main ? "main" : "side"}" ${ends(link)} d="${d}"/>`).join("")}`;
    const named = wires.filter(({ link }) => link.short);
    const chips = map.querySelector(".chips");
    chips.innerHTML = named.map(({ link, chip }) => chipOf(link.short, chip, `${link.main ? " is-main" : " is-side"}`, ends(link))).join("")
      + zones.map((z) => `<span class="zone-name" style="left:${z.label.x}px;top:${z.label.y}px">${esc(z.title)}</span>`).join("");
    settle(chips, named, box, width);
  }

  // 칸에 올리거나 초점을 두면 그 칸에 오가는 값만 드러낸다
  function spotlight(map, id) {
    map.classList.toggle("is-spot", Boolean(id));
    map.querySelectorAll("[data-from]").forEach((el) => el.classList.toggle("on", Boolean(id) && (el.dataset.from === id || el.dataset.to === id)));
  }
  for (const [name, on] of [["pointerover", 1], ["pointerleave", 0], ["focusin", 1], ["focusout", 0]]) {
    $("map").addEventListener(name, (event) => {
      const c = on && event.target.closest(".cell");
      spotlight($("map"), c ? c.dataset.stage : "");
    });
    for (const [home, id] of [["sheet", "diagram"], ["drawer", "flow"]]) {
      $(home).addEventListener(name, (event) => {
        const c = on && event.target.closest(".diagram .part");
        if ($(id)) spotlight($(id), c ? c.dataset.id : "");
      });
    }
  }

  const heads = () => `<defs>${["main", "side", "on"].map((k) => `<marker id="tip-${k}" viewBox="0 0 8 8" refX="7" refY="4" markerWidth="${k === "main" ? 11 : 9}" markerHeight="${k === "main" ? 11 : 9}" markerUnits="userSpaceOnUse" orient="auto"><path class="tip-${k}" d="M0 0L8 4L0 8Z"/></marker>`).join("")}</defs>`;

  const chipOf = (text, c, kind = "", ends = "") => `<span class="chip${kind}${c.over || (c.ax === 0.5 && c.ay === 0.5) ? " is-over" : ""}" ${ends} style="left:${c.x}px;top:${c.y}px;max-width:${c.max}px;transform:translate(${-c.ax * 100}%,${-c.ay * 100}%)">${esc(text)}</span>`;

  // 값 이름이 칸이나 다른 값과 겹치면 선을 따라 옮기거나 선의 반대쪽에 놓는다
  function settle(root, wires, box, width) {
    const els = [...root.querySelectorAll(".chip")];
    const cells = Object.values(box).map((b) => [b.x, b.y, b.x + b.w, b.y + b.h]);
    const placed = [];
    const hit = (a, b) => a[0] < b[2] - 1 && a[2] > b[0] + 1 && a[1] < b[3] - 1 && a[3] > b[1] + 1;
    const order2 = wires.map((w, i) => ({ chip: w.chip, main: w.link.main, el: els[i] })).sort((a, b) => Boolean(b.main) - Boolean(a.main) || Boolean(a.chip.line) - Boolean(b.chip.line));
    for (const { chip, el } of order2) {
      const [w, h] = [el.offsetWidth, el.offsetHeight];
      const area = (c) => [c.x - w * c.ax, c.y - h * c.ay, c.x + w * (1 - c.ax), c.y + h * (1 - c.ay)];
      const tries = [chip];
      if (chip.line) {
        const [x1, y1, x2, y2] = chip.line;
        for (const t of [0.4, 0.6, 0.3, 0.7, 0.2, 0.8]) tries.push({ ...chip, x: x1 + (x2 - x1) * t, y: y1 + (y2 - y1) * t });
      } else if (chip.ay === 0.5 && chip.ax !== 0.5) tries.push({ ...chip, ax: 1 - chip.ax, x: chip.x + (chip.ax ? 14 : -14) });
      const fits = (c) => { const a = area(c); return a[0] >= -8 && a[2] <= width + 8 && !cells.some((b) => hit(a, b)) && !placed.some((b) => hit(a, b)); };
      const best = tries.find(fits) || chip;
      if (best !== chip) {
        el.style.left = `${best.x}px`;
        el.style.top = `${best.y}px`;
        el.style.transform = `translate(${-best.ax * 100}%,${-best.ay * 100}%)`;
      }
      placed.push(area(best));
    }
  }

  /* ---------- 칸의 내용 ---------- */

  const near = (s, step) => order[order.indexOf(s) + step];

  function nextButton(s) {
    const n = near(s, 1);
    return n ? `<button type="button" class="primary next" data-stage="${n.id}">다음&ensp;${n.n} ${esc(n.title)} →</button>` : '<button type="button" class="primary next" data-end>마치기 →</button>';
  }

  function picture(item, small) {
    const m = media[item.media];
    if (!m) return "";
    const size = `width="${m.w}" height="${m.h}"`;
    if (small) return `<img src="${m.poster}" alt="" ${size} style="aspect-ratio:${m.w / m.h};object-fit:cover;object-position:${m.at || "50%"} 50%">`;
    const auto = still.matches ? "" : " autoplay";
    const body = m.video
      ? `<video src="${m.video}" poster="${m.poster}" ${size} muted loop playsinline preload="metadata"${auto} aria-label="${esc(item.mediaCaption)}"></video><button type="button" class="hold${still.matches ? " is-paused" : ""}" data-hold>${still.matches ? "▶ 재생" : "멈춤"}</button>`
      : `<img src="${m.poster}" ${size} alt="${esc(item.mediaCaption)}">`;
    return `<div class="picture" style="--ratio:${m.w / m.h}${m.at ? `;--at:${m.at}` : ""}">${body}</div><figcaption>${esc(item.mediaCaption)}</figcaption>`;
  }

  function figure(s) {
    if (!s.media) return "";
    const all = [{ media: s.media, mediaCaption: s.mediaCaption }, ...(s.moreMedia || [])];
    // 세로 그림이 여럿이면 나란히 놓고, 가로 그림은 하나씩 바꿔 본다
    if (all.length > 1 && all.every((m) => media[m.media].w < media[m.media].h) && !compact()) {
      return `<div class="figure is-row">${all.map((m) => `<figure class="figure-main">${picture(m)}</figure>`).join("")}</div>`;
    }
    const thumbs = all.length > 1 ? `<div class="thumbs">${all.map((m, i) => `<button type="button" data-shot="${i}" aria-pressed="${i === 0}" aria-label="${esc(m.mediaCaption)}">${picture(m, true)}</button>`).join("")}</div>` : "";
    return `<figure class="figure" data-figure="${s.id}"><div class="figure-main">${picture(all[0])}</div>${thumbs}</figure>`;
  }

  function partA(s) {
    return `<div class="sheet-a${s.media ? "" : " no-figure"}">
      <div class="say">
        <h2 id="sheet-title" tabindex="-1"><span class="count">${s.n}</span> ${esc(s.title)}</h2>
        <p class="fun">${esc(s.fun)}</p>
        <p class="label">화면에서는</p>
        <p class="play">${esc(s.play)}</p>
        ${compact() ? "" : jumps(s)}
      </div>${figure(s)}</div>`;
  }

  function values(s) {
    const row = (l, out) => {
      const o = byId[out ? l.to : l.from];
      return `<li><button type="button" data-stage="${o.id}"><b>${esc(l.value)}</b><span>${out ? "→" : "←"} ${o.n} ${esc(o.title)}</span></button></li>`;
    };
    const real = atlas.links2.filter((l) => l.value);
    const into = real.filter((l) => l.to === s.id);
    const out = real.filter((l) => l.from === s.id);
    const list = (title, items, dir) => (items.length ? `<div><h4>${title}</h4><ul>${items.map((l) => row(l, dir)).join("")}</ul></div>` : "");
    return `<div class="values">${list("들어오는 값", into, false)}${list("나가는 값", out, true)}</div>`;
  }

  const handoff = (s) => `<div class="handoff"><p>${esc(s.handoff)}</p>${nextButton(s)}</div>`;

  function partBody(p) {
    return `<span class="part-top"><strong>${esc(p.title)}</strong>${solo ? "" : `<span class="sr">${OWNER[p.owner]}</span>`}</span>
      ${p.does ? `<span class="does">${esc(p.does)}</span>` : ""}
      ${p.owner === "both" && p.by ? `<span class="by">${esc(p.by)}</span>` : ""}`;
  }
  const codeButton = (p) => (p.code.length ? `<button type="button" class="link see" data-code="${p.flow ? "flow" : esc(p.code[0])}" data-part="${p.id}" aria-label="${esc(p.title)} 코드 흐름 보기">코드 흐름 보기</button>` : "");

  function diagram(s) {
    const title = (id) => s.parts.find((x) => x.id === id).title;
    if (medium()) {
      return `<ul class="part-list">${s.parts.map((p) => {
        const out = s.flows.filter((f) => f.from === p.id);
        return `<li class="part is-${p.owner}">${partBody(p)}${out.length ? `<ul class="part-out">${out.map((f) => `<li>→ <b>${esc(title(f.to))}</b>: ${esc(f.value)}</li>`).join("")}</ul>` : ""}${codeButton(p)}</li>`;
      }).join("")}</ul>`;
    }
    return `<div class="diagram" id="diagram"><svg class="wires" aria-hidden="true"></svg>${s.parts.map((p) => `<div class="part is-${p.owner}" data-id="${p.id}">${partBody(p)}${codeButton(p)}</div>`).join("")}<div class="chips" aria-hidden="true"></div><ul class="sr">${s.flows.map((f) => `<li>${esc(title(f.from))}에서 ${esc(title(f.to))}: ${esc(f.value)}</li>`).join("")}</ul></div>`;
  }

  // 글 길이에 맞춰 칸 높이를 정한 뒤 선을 긋는다
  function drawDiagram() {
    const el = $("diagram");
    const s = byId[state.stage];
    if (!el || !s) return;
    const cols = s.grid.cols;
    const unit = cols === 4 ? { w: 208, gapX: 122 } : { w: 290, gapX: 163 };
    const k = Math.min(1, el.parentElement.clientWidth / (cols === 4 ? 1198 : 1200));
    lay(el, s.parts, s.flows.map((f) => ({ ...f, what: f.value })), cols, { w: Math.floor(unit.w * k), gapX: Math.floor(unit.gapX * k), top: 2, bottom: 2 });
  }

  // items: 자리(col·row)가 있는 칸, links: from·to·what
  function lay(el, items, links, cols, size) {
    const rows = Math.max(...items.map((p) => p.row));
    const o = { gapY: 72, lane: [20], left: 2, chip: size.gapX - 10, ...size };
    const parts = [...el.querySelectorAll(".part")];
    parts.forEach((p) => { p.style.width = `${o.w}px`; p.style.height = "auto"; });
    o.h = Math.max(104, ...parts.map((p) => p.offsetHeight));
    const box = Map2.boxes(items, o);
    parts.forEach((p) => {
      const b = box[p.dataset.id];
      Object.assign(p.style, { left: `${b.x}px`, top: `${b.y}px`, height: `${b.h}px` });
    });
    const width = cols * o.w + (cols - 1) * o.gapX + 4;
    const height = o.top + o.bottom + rows * o.h + (rows - 1) * o.gapY;
    Object.assign(el.style, { width: `${width}px`, height: `${height}px` });
    const wires = Map2.edges(links, box, o);
    const svg = el.querySelector(".wires");
    svg.setAttribute("viewBox", `0 0 ${width} ${height}`);
    svg.innerHTML = wires.map(({ link, d }) => `<path class="wire main" data-from="${link.from}" data-to="${link.to}" d="${d}"/>`).join("");
    el.querySelector(".chips").innerHTML = wires.map(({ link, chip }) => chipOf(link.what, chip, " is-main", `data-from="${link.from}" data-to="${link.to}"`)).join("");
    settle(el.querySelector(".chips"), wires, box, width);
  }

  function partB(s) {
    return `<div class="sheet-b">
      <section id="s-story"><h3>규칙과 구현</h3><div class="story">${s.story.map((x) => `<div class="tale"><h4>${esc(x.h)}</h4><p>${esc(x.p)}</p></div>`).join("")}</div></section>
      ${s.choices.length ? `<section id="s-choices"><h3>문제와 판단</h3><div>${s.choices.map((c) => `<dl class="choice"><div><dt>문제</dt><dd>${esc(c.problem)}</dd></div><div><dt>판단</dt><dd>${esc(c.judgment)}</dd></div><div><dt>해결</dt><dd>${esc(c.solution)}</dd></div></dl>`).join("")}</div></section>` : ""}
      ${s.limit ? `<section id="s-limit"><h3>남은 한계</h3><p class="limit">${esc(s.limit)}</p></section>` : ""}
      <section id="s-values"><h3>오가는 값</h3>${values(s)}</section>
      <section id="s-parts" class="is-full"><div class="map-head"><h3>안에서 하는 일</h3>${solo ? "" : legend()}</div>${diagram(s)}</section>
      </div>`;
  }

  function ending() {
    const others = series.filter((w) => w.id !== atlas.id);
    return `<div class="ending"><h2 id="sheet-title" tabindex="-1" class="sr">마지막</h2><p class="fun">${esc(atlas.ending)}</p>
      <div class="other-works">${others.map((w) => `<a href="${w.url}"><span class="map-name">${esc(w.mapName)}</span><strong>${esc(w.title)}</strong><span>${esc(w.desc)}</span></a>`).join("")}</div>
      <p class="ending-back"><button type="button" class="minor" data-home>지도로 돌아가기</button><button type="button" class="minor" data-stage="${order[0].id}">${order[0].n} ${esc(order[0].title)}부터 다시</button></p></div>`;
  }

  // 칸을 연 뒤에는 지도가 순서 한 줄로 접힌다
  function bar(s) {
    const prev = s ? near(s, -1) : order[order.length - 1];
    const next = s && near(s, 1);
    return `<div class="bar-in wrap"><button type="button" class="minor" data-home>← 지도</button>
      <ol class="strip">${order.map((x) => `<li class="${s && Math.abs(order.indexOf(x) - order.indexOf(s)) < 2 ? "is-near" : ""}"><button type="button" data-stage="${x.id}" ${x === s ? 'aria-current="step"' : ""} title="${esc(x.title)}"><b class="badge is-${x.owner}">${x.n}</b><span>${esc(x.title)}</span></button></li>`).join("")}</ol>
      <button type="button" class="minor step" aria-label="이전 칸" ${prev ? `data-stage="${prev.id}"` : "disabled"}>‹</button><button type="button" class="minor step" aria-label="${next ? "다음 칸" : "마치기"}" ${next ? `data-stage="${next.id}"` : s ? "data-end" : "disabled"}>${next ? "다음 ›" : "마치기 ›"}</button></div>`;
  }

  function jumps(s) {
    const list = [["story", "규칙과 구현"], s.choices.length && ["choices", "문제와 판단"], ["values", "오가는 값"], ["parts", "안에서 하는 일"]].filter(Boolean);
    return `<nav class="jumps" aria-label="이 칸의 내용">${list.map(([id, t]) => `<button type="button" class="minor" data-jump="${id}">${t}</button>`).join("")}</nav>`;
  }

  /* ---------- 휴대폰: 세로 지도 ---------- */

  function cards() {
    const zoneOf = (id) => (atlas.zones.find((z) => z.stages.includes(id)) || {}).title || "";
    const zoned = (i) => { const z = zoneOf(order[i].id); return i && zoneOf(order[i - 1].id) === z ? "" : `<li class="card-zone">${esc(z)}</li>`; };
    const items = order.map((s, i) => {
      const on = s.id === state.stage;
      const link = order[i + 1] && atlas.links2.find((l) => l.from === s.id && l.to === order[i + 1].id);
      return `${zoned(i)}<li class="card${on ? " is-on" : ""}${seen.has(s.id) ? " is-seen" : ""}" id="card-${s.id}">
        <button type="button" class="card-head" data-toggle="${s.id}" aria-expanded="${on}">
          <span class="cell-top"><b class="badge is-${s.owner}">${s.n}</b><strong>${esc(s.title)}</strong>${solo ? "" : `<span class="sr">${OWNER[s.owner]}</span>`}</span>
          ${on ? "" : `<span class="short">${esc(s.short)}</span>`}
        </button>
        ${on ? `${partA(s).replace(' id="sheet-title" tabindex="-1"', " hidden")}<button type="button" class="minor more" data-more aria-expanded="false">자세히</button><div class="more-body" hidden>${partB(s)}</div>${handoff(s)}` : ""}
      </li>${order[i + 1] ? `<li class="joint" aria-hidden="true">${link && link.short ? `<span class="chip">${esc(link.short)}</span>` : ""}</li>` : ""}`;
    });
    $("cards").innerHTML = `${items.join("")}<li class="card base-card">${base()}</li><li class="card end-card" id="card-end">${ending().replace(' id="sheet-title" tabindex="-1"', "")}</li>`;
  }

  function compactBar() {
    const s = byId[state.stage];
    $("bar").innerHTML = s ? `<button type="button" class="minor" data-home>← 지도</button><span class="count">${s.n} / ${order.length}</span><span class="bar-name">${esc(s.title)}</span>` : "";
    $("bar").hidden = !s;
  }

  /* ---------- 그리기 ---------- */

  function render(options = {}) {
    const small = compact();
    const s = byId[state.stage];
    const open = Boolean(s || state.end);
    wasSize = sizeName();
    document.body.classList.toggle("is-compact", small);
    document.body.classList.toggle("is-medium", medium() && !small);
    document.body.classList.toggle("is-open", open && !small);
    document.title = s ? `${s.title} · ${atlas.title}` : `${atlas.title} · ${atlas.mapName}`;
    if (small) {
      $("sheet").hidden = true;
      cards();
      compactBar();
      if (!options.keep) {
        if (s) place($(`card-${s.id}`));
        else if (state.end) place($("card-end"));
        else if (options.before) place($(`card-${options.before}`));
      }
    } else {
      $("cards").innerHTML = "";
      if (!open) drawMap();
      $("bar").hidden = !open;
      $("sheet").hidden = !open;
      if (open) {
        $("bar").innerHTML = bar(s);
        $("sheet").innerHTML = s ? partA(s) + partB(s) + handoff(s) : ending();
        $("sheet").classList.remove("is-in");
        void $("sheet").offsetWidth;
        $("sheet").classList.add("is-in");
        if (s) drawDiagram();
      } else {
        $("bar").innerHTML = "";
        $("sheet").innerHTML = "";
      }
      if (!options.keep) window.scrollTo(0, 0);
    }
    if (!options.first && !options.keep) {
      $("live").textContent = s ? `${s.n} ${s.title}` : state.end ? "마지막" : atlas.mapName;
      const focus = small ? (s && $(`card-${s.id}`).querySelector(".card-head")) || (options.before && $(`card-${options.before}`).querySelector(".card-head"))
        : open ? $("sheet-title") : options.before ? $(`cell-${options.before}`) : null;
      if (focus) focus.focus({ preventScroll: true });
    }
  }

  function place(el) {
    const top = el.getBoundingClientRect().top + window.scrollY - (state.stage ? 60 : 12);
    window.scrollTo(0, Math.max(0, top));
  }

  function scrollToSection(id) {
    const more = document.querySelector("[data-more]");
    if (more && more.getAttribute("aria-expanded") === "false") more.click();
    const el = $(`s-${id}`) || (id === "base" && $("base"));
    if (el) el.scrollIntoView({ behavior: still.matches ? "auto" : "smooth", block: "start" });
  }

  /* ---------- 코드 창 ---------- */

  const drawer = $("drawer");
  let drawn = "";

  function homeOf(id) {
    const ground = { stage: null, part: { ...atlas.base, path: "" } };
    if (state.at === "base" && holds(atlas.base, id)) return ground;
    const at = (s) => { const p = s && (s.parts.find((x) => x.code.includes(id)) || s.parts.find((x) => holds(x, id))); return p ? { stage: s, part: p } : null; };
    const here = byId[state.at] || byId[state.stage];
    const wanted = here && here.parts.find((p) => p.id === state.part && holds(p, id));
    if (wanted) return { stage: here, part: wanted };
    return at(here) || order.map(at).find(Boolean) || ground;
  }

  function syncDrawer() {
    if (!state.code) {
      if (drawer.open) drawer.close();
      return;
    }
    const key = `${state.at || state.stage}|${state.part}|${state.code}`;
    if (key !== drawn || !drawer.open) {
      drawn = key;
      if (state.code === "map") codeMap();
      else codeNode(state.code);
    }
    if (!drawer.open) drawer.showModal();
    drawFlow();
    if (state.code !== "map" && $("detail") && $("detail").innerHTML) $("detail").scrollIntoView({ block: "start" });
  }

  function closeDrawer() {
    if (!state.code) return;
    if (history.state && history.state.drawer) history.back();
    else go({ stage: state.stage, end: state.end }, { replace: true });
  }

  function openCode(id, part, at) {
    const to = { stage: state.stage, end: state.end, code: id, part: part || "", at: at || (id === "map" ? "" : state.at) };
    const url = location.pathname + location.search + hashOf(to);
    if (drawer.open) history.replaceState(history.state, "", url);
    else remember();
    if (!drawer.open) history.pushState({ inside: true, drawer: true }, "", url);
    apply(to);
  }

  const drawerHead = (crumbs, sub) => `<header class="drawer-head"><div><p class="crumbs">${crumbs}</p>${sub ? `<p class="by">${sub}</p>` : ""}</div><button type="button" class="minor" data-close>닫기</button></header>`;

  function codeMap() {
    const c = atlas.code;
    const m = c.media && media[c.media];
    const list = (p, at) => `<li><b>${p.flow ? `<button type="button" class="link" data-code="flow" data-part="${p.id || ""}" data-at="${at}">${esc(p.title)}</button>` : esc(p.title)}</b><span>${p.code.filter((id) => !nodes[id].g).map((id) => `<button type="button" class="link" data-code="${esc(id)}" data-part="${p.id || ""}" data-at="${at}">${esc(nodes[id].t)}</button>`).join("")}</span></li>`;
    drawer.innerHTML = `${drawerHead("코드 구성", "")}<div class="drawer-body code-map">
      <p class="fun">${esc(c.line)}</p>
      <ol class="layers">${c.layers.map((l) => `<li><code>${esc(l.name)}</code><span>${esc(l.does)}</span></li>`).join("")}</ol>
      <h3>지키는 약속</h3><dl class="promises">${c.back.map((b) => `<div><dt>${esc(b.what)}</dt><dd>${esc(b.how)}</dd></div>`).join("")}</dl>
      ${m ? `<figure><a href="${m.poster}" target="_blank" rel="noopener"><img src="${m.poster}" width="${m.w}" height="${m.h}" alt="${esc(c.mediaCaption)}" loading="lazy"></a><figcaption>${esc(c.mediaCaption)}</figcaption></figure>` : ""}
      <h3>전체 코드</h3>${order.filter((s) => s.parts.some((p) => p.code.length)).map((s) => `<section class="code-stage"><h4>${s.n} ${esc(s.title)}</h4><ul>${s.parts.filter((p) => p.code.length).map((p) => list(p, s.id)).join("")}</ul></section>`).join("")}
      <section class="code-stage"><h4>바탕</h4><ul>${list(atlas.base, "base")}</ul></section></div>`;
    drawer.dataset.place = "";
    drawer.setAttribute("aria-label", "코드 구성");
  }

  // 코드 창의 첫 화면은 관계 그림이다. 상자를 누르면 그 코드가 아래에 열린다
  function codeNode(id) {
    const { stage, part } = homeOf(id);
    const crumbs = `${stage ? `${stage.n} ${esc(stage.title)}` : "바탕"} › ${esc(part.title)}`;
    const place = `${stage ? stage.id : "base"}/${part.id || ""}`;
    if (drawer.dataset.place !== place || !$("detail") || !drawer.open) {
      const rule = part.code.map((x) => nodes[x]).find((n) => n.g && n.r);
      drawer.innerHTML = `${drawerHead(crumbs, [!solo && OWNER[part.owner], part.owner === "both" && part.by && esc(part.by)].filter(Boolean).join(" · "))}
        <div class="drawer-body">
          <p class="fun">${esc(part.does)}</p>
          ${rule ? `<p class="flow-line">${esc(rule.r)}</p>` : ""}<p class="flow-line">${esc(part.flow.line)}</p>
          ${flowView(part)}
          <p class="flow-foot"><span>상자를 누르면 그 코드가 아래에 열립니다.</span><button type="button" class="link" data-code="map">전체 코드 구성</button></p>
          <section id="detail"></section>
        </div>`;
      drawer.dataset.place = place;
      drawer.setAttribute("aria-label", crumbs);
    }
    drawer.querySelectorAll("[data-box]").forEach((b) => b.setAttribute("aria-pressed", String(b.dataset.code === id)));
    detail(id, part);
  }

  // 다른 칸에서 온 상자의 주인 칸
  function ownerOf(b) {
    const [stageId, partId] = b.in.split("/");
    return stageId === "base" ? atlas.base : byId[stageId].parts.find((p) => p.id === partId);
  }

  function flowView(part) {
    const { boxes, uses } = part.flow;
    const name = (id) => boxes.find((b) => b.id === id).name;
    const at = part.id ? "" : ' data-at="base"';
    const body = (b) => `${b.in ? `<span class="from">${b.in === "base" ? "바탕" : esc(ownerOf(b).title)}</span>` : ""}<strong>${words(b.name)}</strong>
      <span class="does">${esc(b.does)}</span>${b.has ? `<span class="has"><b>가진 것</b> ${esc(b.has)}</span>` : ""}`;
    const box = (b, more = "") => `<button type="button" class="part${b.in ? " is-near" : ""}" data-box data-id="${b.id}" data-code="${esc(b.node)}" data-part="${part.id || ""}"${at} aria-pressed="false">${body(b)}${more}</button>`;
    if (compact()) {
      return `<ul class="part-list flow-list">${boxes.map((b) => {
        const out = uses.filter((u) => u.from === b.id);
        return `<li>${box(b, out.length ? `<span class="part-out">${out.map((u) => `<span>→ <b>${words(name(u.to))}</b> ${esc(u.what)}</span>`).join("")}</span>` : "")}</li>`;
      }).join("")}</ul>`;
    }
    return `<div class="flow-hold"><div class="diagram" id="flow"><svg class="wires" aria-hidden="true"></svg>${boxes.map((b) => box(b)).join("")}<div class="chips" aria-hidden="true"></div><ul class="sr">${uses.map((u) => `<li>${esc(name(u.from))}에서 ${esc(name(u.to))}: ${esc(u.what)}</li>`).join("")}</ul></div></div>`;
  }

  function drawFlow() {
    const el = $("flow");
    if (!el || !drawer.open) return;
    const { part } = homeOf(state.code);
    const { boxes, uses } = part.flow;
    const cols = Math.max(...boxes.map((b) => b.col));
    const rows = Math.max(...boxes.map((b) => b.row));
    const full = el.parentElement.clientWidth - 32;
    const gapX = Math.min(150, Math.floor(full * 0.13));
    const spot = (id) => boxes.find((b) => b.id === id);
    const round = (row) => uses.some((u) => spot(u.from).row === row && spot(u.to).row === row && Math.abs(spot(u.from).col - spot(u.to).col) > 1);
    lay(el, boxes, uses, cols, { w: Math.min(290, Math.floor((full - gapX * 2) / 3)), gapX, gapY: 64, top: rows > 1 && round(1) ? 34 : 2, bottom: round(rows) ? 34 : 2 });
  }

  function detail(id, part) {
    const n = nodes[id];
    if (!n || n.g) { $("detail").innerHTML = ""; return; }
    const b = part.flow.boxes.find((x) => x.node === id);
    const [stageId, partId = ""] = b && b.in ? b.in.split("/") : [];
    const home = stageId && ownerOf(b);
    const boxed = part.flow.boxes.filter((x) => x.node !== id).map((x) => x.file);
    const files = n.f.map((f, i) => [f[0], i]).filter(([p, i]) => i === 0 || !boxed.includes(p));
    $("detail").innerHTML = `<div class="detail-head"><h3 class="node-name">${words(n.t)}</h3><button type="button" class="link" data-up>그림으로</button></div>
      <p class="node-sum">${esc(n.s)}</p>
      ${home ? `<p class="node-home">「${esc(home.title)}」에 속한 코드입니다${solo ? "" : ` · ${OWNER[home.owner]}`}${home.flow ? ` <button type="button" class="link" data-code="flow" data-part="${partId}" data-at="${stageId}">그 칸의 그림 보기</button>` : ""}</p>` : ""}
      ${n.r || n.d ? `<dl class="node-why">${n.r ? `<div><dt>지키려던 규칙</dt><dd>${esc(n.r)}</dd></div>` : ""}${n.d ? `<div><dt>만든 방식</dt><dd>${esc(n.d)}</dd></div>` : ""}</dl>` : ""}
      ${n.m.length ? `<h4>이름과 하는 일</h4><ul class="members">${n.m.map(([sig, desc]) => `<li><button type="button" class="link" data-member="${esc(Source.memberName(sig))}"><code>${esc(sig)}</code></button><span>${esc(desc)}</span></li>`).join("")}</ul>` : ""}
      <div class="file-tabs">${files.length > 1 ? files.map(([p, i]) => `<button type="button" data-file="${i}" aria-pressed="${i === 0}">${esc(p.split("/").pop())}</button>`).join("") : `<b>${esc(files[0][0].split("/").pop())}</b>`}<a id="file-link" target="_blank" rel="noopener noreferrer">GitHub에서 보기</a></div>
      <div class="source" id="source" tabindex="0" aria-label="코드"></div>`;
    // 같은 파일도 칸마다 맡은 자리가 다르면 그 자리부터 보여 준다
    openFile(id, 0, (b && b.at) || n.f[0][1] || n.t);
  }

  let ticket = 0;
  async function openFile(id, index, name) {
    const mine = ++ticket;
    const [path] = nodes[id].f[index];
    const box = $("source");
    drawer.querySelectorAll("[data-file]").forEach((b) => b.setAttribute("aria-pressed", String(Number(b.dataset.file) === index)));
    $("file-link").href = atlas.sources.repo + path;
    if (box.dataset.path !== path) {
      box.dataset.path = "";
      box.innerHTML = '<p class="wait">코드를 불러오는 중입니다.</p>';
      const text = await Source.load(atlas.sources.base, path);
      if (mine !== ticket || !box.isConnected) return;
      if (text === null) {
        box.innerHTML = '<p class="wait">코드를 불러오지 못했습니다. 위의 「GitHub에서 보기」로 열 수 있습니다.</p>';
        return;
      }
      box.dataset.path = path;
      box.innerHTML = Source.paint(text).map((line, i) => `<div data-l="${i + 1}"><i>${i + 1}</i><code>${line || " "}</code></div>`).join("");
    }
    const at = Source.lineOf(await Source.load(atlas.sources.base, path) || "", name);
    box.querySelectorAll(".hit").forEach((x) => x.classList.remove("hit"));
    const row = at && box.querySelector(`[data-l="${at}"]`);
    if (row) {
      row.classList.add("hit");
      box.scrollTop = row.offsetTop - 60;
    } else box.scrollTop = 0;
  }

  async function toMember(name) {
    const id = state.code;
    const files = nodes[id].f;
    let pick = 0;
    for (let i = 0; i < files.length; i += 1) {
      const text = await Source.load(atlas.sources.base, files[i][0]);
      if (text && Source.declaration(text.split("\n"), name) >= 0) { pick = i; break; }
    }
    if (state.code !== id) return;
    await openFile(id, pick, name);
    $("source").scrollIntoView({ block: "nearest", behavior: still.matches ? "auto" : "smooth" });
  }

  drawer.addEventListener("cancel", (event) => { event.preventDefault(); closeDrawer(); });
  drawer.addEventListener("click", (event) => { if (event.target === drawer) closeDrawer(); });

  /* ---------- 누르기 ---------- */

  document.addEventListener("click", (event) => {
    const b = event.target.closest("button, [data-home]");
    if (!b || b.disabled) return;
    const d = b.dataset;
    if ("close" in d) closeDrawer();
    else if ("code" in d) openCode(d.code, d.part, d.at);
    else if ("up" in d) drawer.querySelector(".drawer-body").scrollTo({ top: 0, behavior: still.matches ? "auto" : "smooth" });
    else if ("member" in d) toMember(d.member);
    else if ("file" in d) openFile(state.code, Number(d.file), nodes[state.code].f[Number(d.file)][1] || nodes[state.code].t);
    else if ("home" in d) go({});
    else if ("end" in d) go({ end: true });
    else if ("toggle" in d) go(d.toggle === state.stage ? {} : { stage: d.toggle });
    else if ("stage" in d) go({ stage: d.stage });
    else if ("jump" in d) scrollToSection(d.jump);
    else if ("more" in d) {
      const open = b.getAttribute("aria-expanded") !== "true";
      b.setAttribute("aria-expanded", String(open));
      b.textContent = open ? "접기" : "자세히";
      b.nextElementSibling.hidden = !open;
    } else if ("hold" in d) {
      const v = b.parentElement.querySelector("video");
      if (v.paused) v.play().catch(() => {}); else v.pause();
      b.classList.toggle("is-paused", v.paused);
      b.textContent = v.paused ? "▶ 재생" : "멈춤";
    } else if ("shot" in d) {
      const s = byId[state.stage];
      const all = [{ media: s.media, mediaCaption: s.mediaCaption }, ...(s.moreMedia || [])];
      const fig = b.closest(".figure");
      fig.querySelector(".figure-main").innerHTML = picture(all[Number(d.shot)]);
      fig.querySelectorAll("[data-shot]").forEach((x) => x.setAttribute("aria-pressed", String(x === b)));
    } else if ("all" in d) {
      const all = $("map").classList.toggle("is-all");
      b.setAttribute("aria-pressed", String(!all));
      b.textContent = all ? "큰 흐름만 보기" : "값 모두 보기";
    } else if ("theme" in d) flipTheme();
  });

  document.addEventListener("keydown", (event) => {
    if (drawer.open || event.altKey || event.ctrlKey || event.metaKey || compact()) return;
    if (!state.stage && !state.end) return;
    if (event.key === "Escape") go({});
    if (event.key === "ArrowRight" && state.stage) { const n = near(byId[state.stage], 1); go(n ? { stage: n.id } : { end: true }); }
    if (event.key === "ArrowLeft") { const p = state.end ? order[order.length - 1] : near(byId[state.stage], -1); if (p) go({ stage: p.id }); }
  });

  const isDark = () => (document.documentElement.dataset.theme || (window.matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light")) === "dark";
  const themeLabel = () => { $("theme").textContent = isDark() ? "밝게" : "어둡게"; };
  function flipTheme() {
    document.documentElement.dataset.theme = isDark() ? "light" : "dark";
    try { localStorage.setItem("atlas-theme", document.documentElement.dataset.theme); } catch (error) { /* 저장이 막혀 있으면 이번에만 바꾼다 */ }
    themeLabel();
  }

  // 스크롤바가 생기거나 글꼴이 바뀌어 지도 폭만 달라질 때도 선을 다시 맞춘다
  const widths = {};
  if ("ResizeObserver" in window) {
    const watch = new ResizeObserver((entries) => {
      if (compact() || sizeName() !== wasSize) return;
      for (const { target } of entries) {
        if (!target.clientWidth || widths[target.id] === target.clientWidth) continue;
        widths[target.id] = target.clientWidth;
        if (target.id === "map") drawMap();
        else drawDiagram();
      }
    });
    watch.observe($("map"));
    watch.observe($("sheet"));
  }

  let timer = 0;
  window.addEventListener("resize", () => {
    clearTimeout(timer);
    timer = setTimeout(() => {
      if (sizeName() !== wasSize) {
        render({ keep: true, first: true });
        if (state.code) { drawer.dataset.place = ""; drawn = ""; syncDrawer(); }
      } else drawFlow();
    }, 80);
  });

  if ("scrollRestoration" in history) history.scrollRestoration = "manual";
  if (shot) document.documentElement.dataset.theme = "light";
  frame();
  themeLabel();
  apply(readHash(), { first: true });
  document.body.classList.add("is-ready");
  if (document.fonts && document.fonts.ready) document.fonts.ready.then(() => { drawDiagram(); drawFlow(); });
}());
