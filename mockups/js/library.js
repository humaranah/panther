// Tabs de Library. La sección activa va en ?section=, que también usa el menú compacto.
(() => {
  const tabs = [...document.querySelectorAll(".tab")];
  const select = id => {
    tabs.forEach(tab => {
      const selected = tab.dataset.section === id;
      tab.classList.toggle("selected", selected);
      tab.setAttribute("aria-selected", selected);
      document.getElementById(tab.dataset.section).hidden = !selected;
    });
  };

  tabs.forEach(tab => tab.onclick = () => {
    select(tab.dataset.section);
    const url = new URL(location.href);
    url.searchParams.set("section", tab.dataset.section);
    history.replaceState(null, "", url);
  });

  const requested = new URLSearchParams(location.search).get("section");
  select(tabs.some(tab => tab.dataset.section === requested) ? requested : "songs");
})();
