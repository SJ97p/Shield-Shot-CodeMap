const essays = [{
  id: "reaction",
  axis: "reaction",
  title: "5 전장이 반응한다",
  lead: "같은 라운드를 다시 해도, 눈앞의 지형을 보고 어디에 쏠지 새로 생각하게 만들고 싶었습니다. 전장이 화살에 반응하면, 이번에 고른 속성을 쓰는 방법도 달라집니다.",
  graph: `flowchart LR
    terrain["ArenaTerrainPainter"] --> grid["ElementFieldGrid"]
    augment["투사체 행동·증강 주입 시스템"] -->|"고른 속성으로 칠함"| grid
    grid -->|"바람 칸이 다음 화살을 가속"| augment
    grid --> resolver["ElementReactionResolver"]
    grid --> effects["ElementFieldEffectSystem"] --> status["StatusEffectController"]
    grid --> visuals["ElementFieldVisualController"]`,
  sections: [
    {
      heading: "전장을 보고 쏠 곳을 고릅니다",
      paragraphs: ["판이 열릴 때마다 지형과 물웅덩이의 배치가 달라집니다. 웨이브마다 증강을 골라 화살에 속성을 더하면, 그 화살이 지나간 자리에 속성이 남습니다. 판이 열릴 때 만난 지형은 어떤 속성을 어디에 쓸지 판단하는 재료가 됩니다."],
      code: [{
        path: "GameplayCore/Field/ArenaTerrainPainter.cs",
        focus: "GenerateThemeTerrain",
        node: "ArenaTerrainPainter",
        note: "이번 판의 지형을 만들기 시작하는 곳입니다.",
      }],
    },
    {
      heading: "풀에서는 불이 번지고 사막에서는 열풍이 일어납니다",
      paragraphs: ["불 화살이 풀을 지나가면 불이 주변으로 더 넓게 번집니다. 사막에서는 바람이 지형과 만나 열풍을 일으키고, 주변에 화염 지대가 생깁니다. 그래서 전장에 보이는 풀과 사막은 어느 쪽으로 화살을 보낼지 판단하는 단서가 됩니다."],
      code: [{
        path: "GameplayCore/Field/ElementFieldGrid.cs",
        focus: "PaintReactionSpread",
        node: "ElementFieldGrid",
        note: "번지는 효과가 닿을 주변 칸을 살펴봅니다.",
      }, {
        path: "GameplayCore/Field/ElementFieldGrid.cs",
        focus: "TickOngoingHotWindFire",
        node: "ElementFieldGrid",
        note: "열풍이 남아 있는 동안 화염을 다시 갱신할 때인지 확인합니다.",
      }],
    },
    {
      heading: "이어진 물웅덩이 전체가 얼어붙습니다",
      paragraphs: ["얼음 화살이 물에 닿으면 서로 이어진 웅덩이 전체가 얼어붙습니다. 가까이에 있어도 물길이 끊긴 다른 웅덩이는 그대로 남습니다. 얼어붙은 곳에 들어간 몬스터는 움직임이 느려집니다."],
      code: [{
        path: "GameplayCore/Field/ElementFieldGrid.cs",
        focus: "FreezeConnectedWaterTerrain",
        node: "ElementFieldGrid",
        note: "처음 닿은 물 칸에서 동결 탐색을 시작합니다.",
      }, {
        path: "GameplayCore/Field/ElementFieldEffectSystem.cs",
        focus: "TryFindFrozenTerrainCell",
        node: "ElementFieldEffectSystem",
        note: "몬스터가 밟은 얼음 지형을 찾아 감속에 쓸 상태를 읽습니다.",
      }],
    },
    {
      heading: "앞서 쏜 화살이 다음 화살을 빠르게 합니다",
      paragraphs: ["바람 화살이 지나간 자리에는 바람 칸이 남습니다. 다음 화살이 그 칸을 지나면 속도가 빨라집니다. 앞서 쏜 화살이 전장을 바꾸고, 바뀐 전장이 다시 다음 화살의 움직임을 바꿉니다."],
      code: [{
        path: "GameplayCore/Weapon/Modifier/Behavior/FieldPaintMovementBehavior.cs",
        focus: "UpdateMovement",
        node: "augment",
        note: "화살이 이동할 때 지나가는 위치에 속성을 남깁니다.",
      }, {
        path: "GameplayCore/Weapon/Modifier/Behavior/FieldPaintMovementBehavior.cs",
        focus: "WindFieldProjectileBoostBehavior",
        node: "augment",
        note: "바람 칸을 지나는 화살의 가속 지속 시간과 속도 배율을 준비합니다.",
      }],
    },
    {
      heading: "전장의 변화가 몬스터와 화면에 드러납니다",
      paragraphs: ["몬스터는 밟은 칸의 속성에 따라 상태이상에 걸립니다. 불 칸에서는 화상, 번개 칸에서는 감전, 독 칸에서는 독으로 계속 피해를 입고, 얼음 칸에서는 느려지거나 얼어붙습니다. 전장에 어떤 속성이 남았는지는 화면에도 표시됩니다. 여러 갈래로 나뉜 화살이 속성을 남겨 화면 곳곳을 반응으로 채우는 순간을 만들고 싶었습니다."],
      code: [{
        path: "GameplayCore/Field/ElementFieldEffectSystem.cs",
        focus: "TryFindBestEffectCell",
        node: "ElementFieldEffectSystem",
        note: "몬스터에게 영향을 줄 칸을 찾습니다.",
      }, {
        path: "GameplayCore/Field/ElementFieldVisualController.cs",
        focus: "HandleCellChanged",
        node: "ElementFieldVisualController",
        note: "칸의 속성이 달라질 때 전장에 보이는 표시를 바꿉니다.",
      }],
    },
  ],
  caseId: "grid-cell",
}];

let currentEssayId = null;

function hideEssay() {
  if (!currentEssayId) return;
  currentEssayId = null;
  const article = document.getElementById("essay");
  article.hidden = true;
  article.replaceChildren();
  els.layout.classList.remove("essay-mode");
  renderTree();
}

function selectEssay(id, options = {}) {
  const essay = essays.find((item) => item.id === id);
  if (!essay || id === currentEssayId) return;

  setAppView("code", { updateHash: false });
  currentEssayId = id;
  els.layout.classList.add("essay-mode");
  const article = document.getElementById("essay");
  article.hidden = false;
  if (options.updateHash !== false) history.replaceState(null, "", `#essay=${encodeURIComponent(id)}`);
  renderTree();
  renderEssay(article, essay);
  article.parentElement.scrollTop = 0;
  window.scrollTo(0, 0);
}

function renderEssay(article, essay) {
  const sections = essay.sections.map((section) => `
    <section class="essay-section">
      <div class="essay-story">
        <h3>${escapeHtml(section.heading)}</h3>
        ${section.paragraphs.map((paragraph) => `<p>${escapeHtml(paragraph)}</p>`).join("")}
      </div>
      ${section.code.length ? `<div class="essay-code-list">${section.code.map((code) => `
        <div class="essay-code">
          <p>${escapeHtml(code.note)}</p>
          <code class="essay-code-path">${escapeHtml(code.path)}</code>
          <pre><code>코드를 불러오는 중입니다.</code></pre>
          <button type="button" class="text-link-button">코드 구역에서 열기</button>
        </div>`).join("")}</div>` : ""}
    </section>`).join("");

  article.innerHTML = `
    <header class="essay-header">
      <h2 id="essay-title">${escapeHtml(essay.title)}</h2>
      <p>${escapeHtml(essay.lead)}</p>
    </header>
    <section class="essay-graph" aria-labelledby="essay-graph-title">
      <h3 id="essay-graph-title">이 이야기를 맡은 코드</h3>
      <div class="essay-graph-diagram"></div>
    </section>
    ${sections}
    <footer class="essay-links">
      <button type="button" class="text-link-button" data-essay-case>관련 사례 읽기</button>
      <a class="text-link-button" href="#map=${encodeURIComponent(essay.axis)}">시스템 지도에서 보기</a>
    </footer>`;

  article.querySelector("[data-essay-case]").addEventListener("click", () => selectCase(essay.caseId));
  renderEssayGraph(article.querySelector(".essay-graph-diagram"), essay.graph);
  const cards = article.querySelectorAll(".essay-code");
  essay.sections.flatMap((section) => section.code).forEach((code, index) => {
    const card = cards[index];
    card.querySelector("button").addEventListener("click", () => selectNode(code.node));
    renderEssayExcerpt(card.querySelector("pre code"), code);
  });
}

async function renderEssayExcerpt(preview, code) {
  const lines = (await getSource(code.path)).split(/\r?\n/);
  const line = findLine(lines, code.focus);
  if (!line) {
    preview.textContent = "코드 발췌를 불러오지 못했습니다.";
    return;
  }
  preview.innerHTML = lines.slice(line - 1, line + 17).map(highlight).join("\n");
}

async function renderEssayGraph(container, graph) {
  const targets = new Map(Object.entries(nodes).map(([id, node]) => [node.title, id]));
  container.textContent = graph;
  try {
    await mermaid.run({ nodes: [container] });
    container.querySelectorAll("g.node").forEach((group) => {
      const label = group.querySelector(".nodeLabel")?.textContent.trim();
      const id = targets.get(label);
      if (!id) return;
      group.classList.add("graph-clickable");
      group.setAttribute("role", "link");
      group.setAttribute("tabindex", "0");
      group.setAttribute("aria-label", label);
      group.addEventListener("click", () => selectNode(id));
      group.addEventListener("keydown", (event) => {
        if (event.key === "Enter") selectNode(id);
      });
    });
  } catch {
    container.innerHTML = [...graph.matchAll(/\["([^"]+)"\]/g)].map(([, label]) => {
      const id = targets.get(label);
      return id
        ? `<button type="button" class="text-link-button" data-essay-node="${escapeHtml(id)}">${escapeHtml(label)}</button>`
        : `<span>${escapeHtml(label)}</span>`;
    }).join("");
    container.classList.add("essay-graph-fallback");
    container.querySelectorAll("[data-essay-node]").forEach((button) => {
      button.addEventListener("click", () => selectNode(button.dataset.essayNode));
    });
  }
}
