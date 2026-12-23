// 지도의 자리와 선을 계산한다. 화면을 모르고 숫자와 SVG 글만 돌려준다.
(function (root) {
  const ROUND = 10;

  // o: 칸 w·h, 사이 gapX·gapY, 여백 top·bottom·left, 돌아가는 길의 거리 laneTop·laneBottom·laneSide(없으면 lane)
  function boxes(cells, o) {
    const map = {};
    for (const c of cells) {
      map[c.id] = { id: c.id, col: c.col, row: c.row, x: (o.left || 0) + (c.col - 1) * (o.w + o.gapX), y: o.top + (c.row - 1) * (o.h + o.gapY), w: o.w, h: o.h };
    }
    return map;
  }

  function rounded(points) {
    let d = `M${points[0][0]} ${points[0][1]}`;
    for (let i = 1; i < points.length - 1; i += 1) {
      const [p, c, n] = [points[i - 1], points[i], points[i + 1]];
      const a = Math.min(ROUND, Math.hypot(c[0] - p[0], c[1] - p[1]) / 2);
      const b = Math.min(ROUND, Math.hypot(n[0] - c[0], n[1] - c[1]) / 2);
      const back = [Math.sign(c[0] - p[0]) * a, Math.sign(c[1] - p[1]) * a];
      const ahead = [Math.sign(n[0] - c[0]) * b, Math.sign(n[1] - c[1]) * b];
      d += `L${c[0] - back[0]} ${c[1] - back[1]}Q${c[0]} ${c[1]} ${c[0] + ahead[0]} ${c[1] + ahead[1]}`;
    }
    const last = points[points.length - 1];
    return `${d}L${last[0]} ${last[1]}`;
  }

  // 화살촉이 칸 테두리에 닿도록 끝을 조금 당긴다.
  const TIP = 3;
  // 구역이 칸보다 넓은 폭. 위쪽에는 구역 이름이 들어간다
  const GROW = 14;
  const HEAD = 32;

  // 연결마다 { link, d, chip: { x, y, ax, ay, max } }. 비스듬한 선은 chip.line에 두 끝을 담는다. ax·ay는 칩의 기준점(0 왼쪽·위, 0.5 가운데, 1 오른쪽·아래)
  function edges(links, box, o) {
    const rows = Math.max(...Object.values(box).map((b) => b.row));
    const has = (from, to) => links.some((l) => l.from === from && l.to === to);
    const far = (l) => box[l.from].row === box[l.to].row && Math.abs(box[l.from].col - box[l.to].col) > 1;

    // 바깥 차선: 가까운 사이일수록 안쪽
    const lanes = new Map();
    for (const row of [1, rows]) {
      links.filter((l) => far(l) && box[l.from].row === row)
        .sort((a, b) => Math.abs(box[a.from].col - box[a.to].col) - Math.abs(box[b.from].col - box[b.to].col))
        .forEach((l, i) => lanes.set(l, i));
    }
    const touches = (id, side, lane) => [...lanes].some(([l, i]) => i < lane && (l.from === id || l.to === id) && Math.sign(box[l.from === id ? l.to : l.from].col - box[id].col) === side);

    // 두 줄 넘게 떨어진 칸은 바깥 옆길로 돌아간다
    const tall = links.filter((l) => o.laneSide && Math.abs(box[l.from].row - box[l.to].row) > 1);
    const sideOf = (l) => (box[l.from].x > Math.min(...Object.values(box).map((b) => b.x)) ? 1 : -1);
    const reach = (l) => Math.abs(box[l.from].row - box[l.to].row);
    const sideLane = (l) => tall.filter((t) => sideOf(t) === sideOf(l)).sort((a, b) => reach(a) - reach(b)).indexOf(l);

    return links.map((link) => {
      const a = box[link.from];
      const b = box[link.to];
      const dx = b.col - a.col;
      const dy = b.row - a.row;
      const both = has(link.to, link.from);
      const max = o.chip;

      if (tall.includes(link)) {
        const side = sideOf(link);
        const wall = side > 0 ? Math.max(...Object.values(box).map((c) => c.x + c.w)) : Math.min(...Object.values(box).map((c) => c.x));
        const x = wall + side * o.laneSide[Math.min(sideLane(link), o.laneSide.length - 1)];
        const up = Math.sign(dy);
        const y1 = a.y + a.h / 2 + up * 10;
        const edgeOf = (c) => (side > 0 ? c.x + c.w : c.x);
        if (dx === 0) {
          const y2 = b.y + b.h / 2 - up * 26;
          return { link, d: rounded([[edgeOf(a), y1], [x, y1], [x, y2], [edgeOf(b) + side * TIP, y2]]), chip: { x: x + side * 9, y: (up > 0 ? a.y + a.h : a.y - o.gapY) + 6, ax: side > 0 ? 1 : 0, ay: 0, max, over: true } };
        }
        const gap = up < 0 ? b.y + b.h + 24 : b.y - 24;
        const x2 = b.x + b.w * (side > 0 ? 0.75 : 0.25);
        return { link, d: rounded([[edgeOf(a), y1], [x, y1], [x, gap], [x2, gap], [x2, up < 0 ? b.y + b.h + TIP : b.y - TIP]]), chip: { x: (x2 + (side > 0 ? b.x + b.w + o.gapX : b.x - o.gapX)) / 2, y: gap, ax: 0.5, ay: 0.5, max } };
      }

      if (dy === 0 && Math.abs(dx) === 1) {
        const upper = dx > 0;
        const y = a.y + a.h / 2 + (both ? (upper ? -9 : 9) : 0);
        const x1 = dx > 0 ? a.x + a.w : a.x;
        const x2 = dx > 0 ? b.x - TIP : b.x + b.w + TIP;
        const below = both && !upper;
        return { link, d: `M${x1} ${y}L${x2} ${y}`, chip: { x: (x1 + x2) / 2, y: y + (below ? 1 : -1) * 6, ax: 0.5, ay: below ? 0 : 1, max: Math.min(max, o.gapX - 10) } };
      }

      if (dx === 0 && Math.abs(dy) === 1) {
        const x = a.x + a.w / 2 + (both ? (dy > 0 ? 12 : -12) : 0);
        const y1 = dy > 0 ? a.y + a.h : a.y;
        const y2 = dy > 0 ? b.y - TIP : b.y + b.h + TIP;
        const left = both && dy < 0;
        return { link, d: `M${x} ${y1}L${x} ${y2}`, chip: { x: x + (left ? -7 : 7), y: (y1 + y2) / 2, ax: left ? 1 : 0, ay: 0.5, max: Math.max(max - 14, a.w / 2 - 8) } };
      }

      if (Math.abs(dx) === 1 && Math.abs(dy) === 1) {
        const p = [dx > 0 ? a.x + a.w : a.x, dy > 0 ? a.y + a.h : a.y];
        const q = [dx > 0 ? b.x : b.x + b.w, dy > 0 ? b.y : b.y + b.h];
        // 둥근 모서리 안쪽에서 시작해 칸과 떨어져 보이지 않게 한다
        const inset = both ? 9 : 3;
        p[0] -= Math.sign(dx) * inset; p[1] -= Math.sign(dy) * inset;
        q[0] += Math.sign(dx) * 1; q[1] += Math.sign(dy) * 1;
        const len = Math.hypot(q[0] - p[0], q[1] - p[1]);
        const off = both ? 5 : 0;
        const nx = (-(q[1] - p[1]) / len) * off;
        const ny = ((q[0] - p[0]) / len) * off;
        const s = [p[0] + nx, p[1] + ny];
        const e = [q[0] + nx, q[1] + ny];
        const at = both ? 0.3 : 0.5;
        return { link, d: `M${s[0]} ${s[1]}L${e[0]} ${e[1]}`, chip: { x: s[0] + (e[0] - s[0]) * at, y: s[1] + (e[1] - s[1]) * at, ax: 0.5, ay: 0.5, max, line: [...s, ...e] } };
      }

      if (dy === 0) {
        const lane = lanes.get(link) || 0;
        const top = a.row === 1 && rows > 1;
        const depths = (top ? o.laneTop : o.laneBottom) || o.lane;
        const depth = depths[Math.min(lane, depths.length - 1)];
        const edge = top ? a.y : a.y + a.h;
        const y = top ? edge - depth : edge + depth;
        const port = (c, side) => {
          const base = side > 0 ? c.x + c.w * 0.7 : c.x + c.w * 0.3;
          return base - (touches(c.id, side, lane) ? side * 16 : 0);
        };
        const x1 = port(a, Math.sign(dx));
        const x2 = port(b, -Math.sign(dx));
        return { link, d: rounded([[x1, edge], [x1, y], [x2, y], [x2, top ? edge - TIP : edge + TIP]]), chip: { x: (x1 + x2) / 2, y, ax: 0.5, ay: 0.5, max: 220 } };
      }

      // 빈 칸을 지나 먼 줄로 돌아가는 길
      const y = a.y + a.h / 2;
      const x = b.x + b.w / 2;
      const x1 = dx > 0 ? a.x + a.w : a.x;
      return { link, d: rounded([[x1, y], [x, y], [x, dy < 0 ? b.y + b.h + TIP : b.y - TIP]]), chip: { x: (x1 + x) / 2, y, ax: 0.5, ay: 0.5, max: 220 } };
    });
  }

  // 구역: 칸을 키운 사각형과 이웃 사이를 메우는 사각형을 같은 색으로 겹친다.
  function zone(ids, box) {
    const list = ids.map((id) => box[id]).filter(Boolean);
    const at = (c, r) => list.find((b) => b.col === c && b.row === r);
    const rects = [];
    for (const b of list) {
      rects.push([b.x - GROW, b.y - HEAD, b.w + GROW * 2, b.h + HEAD + GROW, 18]);
      const right = at(b.col + 1, b.row);
      const down = at(b.col, b.row + 1);
      if (right) rects.push([b.x + b.w - 20, b.y - HEAD, right.x - b.x - b.w + 40, b.h + HEAD + GROW, 0]);
      if (down) rects.push([b.x - GROW, b.y + b.h - 20, b.w + GROW * 2, down.y - b.y - b.h + 40, 0]);
      if (right && down && at(b.col + 1, b.row + 1)) rects.push([b.x + b.w - 20, b.y + b.h - 20, right.x - b.x - b.w + 40, down.y - b.y - b.h + 40, 0]);
    }
    const first = [...list].sort((m, n) => m.row - n.row || m.col - n.col)[0];
    return { rects, label: { x: first.x + 2, y: first.y - 27 } };
  }

  root.AtlasMap = { boxes, edges, zone };
}(typeof window === "undefined" ? globalThis : window));
