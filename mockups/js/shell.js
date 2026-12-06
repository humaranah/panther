// Inyecta barra de título, NavigationView y PlayerControl alrededor de <main class="content">.
// Uso: <body data-page="library">. Parámetros: ?theme=dark|light
(() => {
  const theme = new URLSearchParams(location.search).get("theme")
    ?? (matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light");
  document.documentElement.dataset.theme = theme;

  const page = document.body.dataset.page;
  const icon = code => `<i class="icon">&#x${code};</i>`;
  const link = (id, glyph, label, extra = "") =>
    `<a class="nav-item ${extra} ${page === id ? "selected" : ""}" href="${id}.html?theme=${theme}">${icon(glyph)}${label}</a>`;
  const main = document.querySelector("main");

  main.insertAdjacentHTML("beforebegin", `
    <header class="titlebar">
      <img src="../../source/Panther.App.Windows/Assets/Square44x44Logo.scale-200.png" alt="">
      <span>Panther</span>
      <div class="caption-buttons">
        <span>${icon("F1A3")}</span><span>${icon("F133")}</span><span>${icon("E6D3")}</span>
      </div>
    </header>
    <nav class="navview">
      <button class="nav-item menu-button" aria-label="Menú">☰</button>
      ${link("now-playing", "EE8D", "Now Playing")}
      ${link("library", "EB38", "Library")}
      <div class="submenu">${["Songs", "Albums", "Artists", "Genres"]
        .map(s => `<a class="nav-item" href="library.html?theme=${theme}&section=${s.toLowerCase()}">${s}</a>`).join("")}</div>
      ${link("playlists", "EB7A", "Playlists")}
      ${link("settings", "F00F", "Settings", "settings")}
    </nav>`);

  main.insertAdjacentHTML("afterend", `
    <footer class="player">
      <div class="seek">
        <span class="caption">1:24</span>
        <input type="range" class="slider" value="35" style="--value:35%" aria-label="Posición">
        <span class="caption">4:02</span>
      </div>
      <div class="bar">
        <div class="track">
          <div class="art">${icon("EC90")}</div>
          <div><div class="strong">Midnight Prowl</div><div class="caption">The Night Cats</div></div>
        </div>
        <div class="transport">
          <button class="button" title="Shuffle" data-toggle="shuffle">${icon("E14B")}</button>
          <button class="button" title="Previous">${icon("EED7")}</button>
          <button class="button play" title="Play" data-toggle="play">${icon("EE8C")}</button>
          <button class="button" title="Next">${icon("ECAC")}</button>
          <button class="button" title="Repeat" data-toggle="repeat">${icon("E135")}</button>
        </div>
        <div class="volume">
          ${icon("F109")}
          <input type="range" class="slider" value="70" style="--value:70%" aria-label="Volumen">
        </div>
      </div>
    </footer>`);

  // Toggles: cada clic pasa al siguiente estado; el primero es el apagado.
  // El estado se guarda para que sobreviva al cambiar de pantalla.
  const toggles = {
    // El icono y el título muestran la acción disponible, no el estado actual.
    play: [
      { id: "paused", glyph: "EE8C", title: "Play" },
      { id: "playing", glyph: "ED5A", title: "Pause" }
    ],
    shuffle: [
      { id: "off", glyph: "E14B", title: "Shuffle: off" },
      { id: "on", glyph: "E14B", title: "Shuffle: on" }
    ],
    repeat: [
      { id: "disabled", glyph: "E135", title: "Repeat: off" },
      { id: "all", glyph: "E135", title: "Repeat: all" },
      { id: "single", glyph: "E133", title: "Repeat: single" }
    ]
  };
  document.querySelectorAll("[data-toggle]").forEach(button => {
    const states = toggles[button.dataset.toggle];
    const key = `panther.${button.dataset.toggle}`;
    let index = 0;
    try { index = Math.max(0, states.findIndex(s => s.id === sessionStorage.getItem(key))); } catch {}
    const render = () => {
      const state = states[index];
      button.innerHTML = icon(state.glyph);
      button.title = state.title;
      button.setAttribute("aria-label", state.title);
      // Play/Pause no es un ToggleButton: cambia el icono sin marcarse como activo.
      if (button.dataset.toggle !== "play") button.setAttribute("aria-pressed", index > 0);
    };
    button.onclick = () => {
      index = (index + 1) % states.length;
      render();
      try { sessionStorage.setItem(key, states[index].id); } catch {}
    };
    render();
  });

  const nav = document.querySelector(".navview");
  nav.querySelector(".menu-button").onclick = () => nav.classList.toggle("open");
  document.addEventListener("input", e => {
    if (e.target.matches(".slider")) e.target.style.setProperty("--value", e.target.value + "%");
  });
})();
