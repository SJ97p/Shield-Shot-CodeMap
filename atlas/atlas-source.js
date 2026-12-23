// 코드 읽기: 파일 불러오기, 선언 찾기, 색 입히기, 주소 풀기. 화면은 다루지 않는다.
(function (root) {
  const esc = (v) => String(v).replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
  const escRe = (v) => String(v).replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
  const cache = new Map();

  // 불러온 글을 돌려준다. 실패하면 null이고, 다음에 다시 시도할 수 있게 기억하지 않는다.
  async function load(base, path) {
    const url = base + path;
    if (cache.has(url)) return cache.get(url);
    try {
      const response = await fetch(url);
      if (!response.ok) return null;
      const text = (await response.text()).replace(/\r\n/g, "\n");
      cache.set(url, text);
      return text;
    } catch (error) {
      return null;
    }
  }

  // "+Fire(int a)" → "Fire"
  function memberName(sig) {
    return String(sig).replace(/^[+\-#~]/, "").replace(/\(.*$/, "").trim().split(/\s+/).pop();
  }

  // 이름을 선언한 행. 부르는 곳과 주석은 건너뛴다. C#과 TypeScript를 함께 본다.
  function declaration(lines, name) {
    const n = escRe(name);
    const tests = [
      new RegExp(`\\b(class|struct|interface|enum|record|type)\\s+${n}\\b`),
      new RegExp(`\\b(function\\*?|const|let)\\s+${n}\\b`),
      new RegExp(`\\bevent\\s+[\\w<>.,\\s]+\\s${n}\\b`),
      new RegExp(`^((public|private|protected|static|async|get|set)\\s+)*${n}\\s*(<[^>]*>)?\\(.*\\)\\s*(:.+)?\\{$`),
      new RegExp(`^(\\[[^\\]]*\\]\\s*)*([\\w<>\\[\\],.?]+\\s+)+_?${n}\\s*(<[^>]*>)?\\s*(\\(|\\{|=>|;|=(?!=))`),
    ];
    return lines.findIndex((line) => {
      const t = line.trim();
      if (!t || /^(\/\/|\*|\/\*)/.test(t)) return false;
      if (/^(return|if|else|var|await|new|throw|yield|case|using|import|foreach|for|while|switch)\b/.test(t)) return false;
      return tests.some((test) => test.test(t));
    });
  }

  function lineOf(text, name) {
    if (!name) return 0;
    const lines = text.split("\n");
    // CSS 선택자처럼 낱말이 아닌 이름은 글자 그대로 찾는다
    if (/^\W/.test(name)) return lines.findIndex((line) => line.includes(name)) + 1;
    const at = declaration(lines, name);
    if (at >= 0) return at + 1;
    const word = new RegExp(`\\b_?${escRe(name)}\\b`);
    return lines.findIndex((line) => word.test(line)) + 1;
  }

  const words = "public|private|protected|internal|static|readonly|override|virtual|abstract|sealed|partial|class|struct|interface|enum|record|void|bool|int|float|string|var|return|if|else|for|foreach|while|switch|case|default|break|continue|new|using|namespace|async|await|yield|ref|out|in|is|as|null|true|false|this|base|get|set|event|where|throw|try|catch|finally|const|let|function|export|import|from|type|extends|implements|typeof|undefined|number|boolean|of";
  const token = new RegExp(`(\\/\\*[\\s\\S]*?\\*\\/|\\/\\/[^\\n]*)|([$@]*"(?:\\\\.|[^"\\\\\\n])*"|'(?:\\\\.|[^'\\\\\\n])*'|\`(?:\\\\.|[^\`\\\\])*\`)|\\b(${words})\\b`, "g");

  // 전체를 한 번에 훑어야 여러 줄 주석과 글자 안의 //를 구별한다. 줄마다 태그를 닫아 행으로 나눈다.
  function paint(text) {
    let out = "";
    let last = 0;
    const span = (kind, body) => esc(body).split("\n").map((part) => (part ? `<span class="${kind}">${part}</span>` : "")).join("\n");
    text.replace(token, (all, comment, string, word, at) => {
      out += esc(text.slice(last, at)) + span(comment ? "com" : string ? "str" : "kw", all);
      last = at + all.length;
      return all;
    });
    return (out + esc(text.slice(last))).split("\n");
  }

  // 주소 → { stage, part, section, code } | { end } | { home, code }. 예전 주소도 여기서 새 자리로 바꾼다.
  function resolve(hash, atlas, nodes, old) {
    const holds = (p, id) => p.code.includes(id) || Boolean(p.flow && p.flow.boxes.some((b) => b.node === id));
    let h = "";
    try { h = decodeURIComponent(String(hash || "").replace(/^#/, "")); } catch (error) { return { home: true }; }
    const legacy = old || {};
    const stage = (id) => atlas.stages.find((s) => s.id === id);
    const place = (value) => {
      const [stageId, partId] = String(value || "").split("/");
      const found = stage(stageId);
      if (!found) return null;
      return { stage: stageId, part: found.parts.some((p) => p.id === partId) ? partId : "" };
    };
    const own = (map, key) => (map && Object.prototype.hasOwnProperty.call(map, key) ? map[key] : undefined);
    const known = (id) => (own(nodes, id) ? id : own(legacy.nodes, id));
    // 코드만 가리키는 주소는 그 코드를 가진 첫 칸을 함께 연다
    const codeAt = (raw) => {
      const id = known(raw);
      if (!id || !own(nodes, id)) return { home: true, code: "map" };
      const order = atlas.tour.map(stage).filter(Boolean);
      for (const has of [(p) => p.code.includes(id), (p) => holds(p, id)]) {
        const found = order.find((s) => s.parts.some(has));
        if (found) return { stage: found.id, part: found.parts.find(has).id, code: id };
      }
      return { home: true, code: id };
    };
    if (h.startsWith("essay=")) h = `case=${legacy.essay || ""}`;
    if (h.startsWith("case=")) {
      const found = atlas.stages.find((s) => (s.cases || []).includes(h.slice(5)));
      return found ? { stage: found.id, part: "", section: "choices" } : { home: true };
    }
    if (h === "end") return { end: true };
    if (h === "code") return { home: true, code: "map" };
    if (h.startsWith("code=")) return codeAt(h.slice(5));
    if (h.startsWith("stage=")) {
      const [where, code] = h.slice(6).split("&code=");
      const at = place(where);
      if (!at) return { home: true };
      if (code === "map") return { ...at, code };
      if (code === "flow") { const p = stage(at.stage).parts.find((x) => x.id === at.part); return p && p.flow ? { ...at, code } : at; }
      return code && own(nodes, known(code)) ? { ...at, code: known(code) } : at;
    }
    if (h.startsWith("map=")) {
      const [first, second] = h.slice(4).split("/");
      if (first === "base") return { home: true, section: "base" };
      return place(own(legacy.map, second) || own(legacy.map, first) || first) || { home: true };
    }
    return { home: true };
  }

  root.AtlasSource = { load, memberName, declaration, lineOf, paint, resolve };
}(typeof window === "undefined" ? globalThis : window));
