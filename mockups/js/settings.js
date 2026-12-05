// Interacción simulada de la sección Library: no accede al disco.
(() => {
  const list = document.getElementById("folders");
  const count = document.getElementById("folder-count");
  const refresh = document.getElementById("refresh");
  const status = document.getElementById("scan-status");
  const samples = [String.raw`D:\FLAC`, String.raw`E:\Vinyl rips`, String.raw`C:\Users\Public\Music`];

  const updateCount = () => {
    const total = list.children.length;
    count.textContent = total === 0 ? "No folders added" : `${total} folder${total > 1 ? "s" : ""}`;
  };

  document.getElementById("add-folder").onclick = () => {
    const used = [...list.querySelectorAll(".path")].map(p => p.textContent);
    const path = samples.find(s => !used.includes(s));
    if (!path) return;
    const row = document.getElementById("folder-row").content.cloneNode(true);
    row.querySelector(".path").textContent = path;
    list.append(row);
    updateCount();
  };

  list.onclick = e => {
    const remove = e.target.closest(".remove");
    if (!remove) return;
    remove.closest(".expander-item").remove();
    updateCount();
  };

  refresh.onclick = () => {
    refresh.disabled = true;
    status.innerHTML = '<span class="progress-ring"></span>Scanning folders…';
    setTimeout(() => {
      refresh.disabled = false;
      status.textContent = "Last updated: just now";
    }, 2000);
  };

  updateCount();
})();
