(function () {
    "use strict";
    var sidebar = document.getElementById("sidebar");
    var toggle = document.getElementById("toggle");
    var frame = document.getElementById("main");
    var currentDate = document.getElementById("current-date");
    var userMenu = document.getElementById("user-menu");
    function updateDate() {
        var now = new Date();
        var date = now.getFullYear() + "-" + String(now.getMonth() + 1).padStart(2, "0") + "-" + String(now.getDate()).padStart(2, "0");
        currentDate.textContent = date;
        currentDate.dateTime = date;
    }
    updateDate();
    window.setInterval(updateDate, 30000);
    document.addEventListener("click", function (event) {
        if (!userMenu.contains(event.target)) userMenu.open = false;
    });
    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape" && userMenu.open) {
            userMenu.open = false;
            userMenu.querySelector("summary").focus();
        }
    });
    window.addEventListener("blur", function () { userMenu.open = false; });
    var links = Array.from(sidebar.querySelectorAll("a[target=main]"));
    var groups = Array.from(sidebar.querySelectorAll("details"));
    var key = "xhs.menu." + location.pathname + location.search + userMenu.querySelector("summary").textContent.trim();
    function save() {
        try {
            sessionStorage.setItem(key, JSON.stringify(groups.filter(g => g.open).map(g => g.dataset.id)));
        } catch (e) { /* Storage may be disabled. */ }
    }
    var opened;
    try { opened = JSON.parse(sessionStorage.getItem(key)); } catch (e) {}
    groups.forEach(function (group, index) {
        group.open = Array.isArray(opened) ? opened.includes(group.dataset.id) : index === 0;
        group.addEventListener("toggle", save);
    });
    function select(link) {
        links.forEach(a => a.removeAttribute("aria-current"));
        groups.forEach(g => g.classList.remove("active"));
        if (!link) return;
        link.setAttribute("aria-current", "page");
        groups.filter(g => g.contains(link)).forEach(function (g) {
            g.open = true;
            g.classList.add("active");
        });
    }
    links.forEach(a => a.addEventListener("click", function (event) {
        if (!event.ctrlKey && !event.metaKey && !event.shiftKey) select(a);
    }));
    frame.addEventListener("load", function () {
        var url;
        try { url = frame.contentWindow.location.href; } catch (e) { return; }
        if (url !== "about:blank") select(links.find(a => a.href === url));
    });
    toggle.addEventListener("click", function () {
        sidebar.hidden = !sidebar.hidden;
        toggle.setAttribute("aria-expanded", String(!sidebar.hidden));
        toggle.title = sidebar.hidden ? "展开菜单" : "收起菜单";
        toggle.textContent = sidebar.hidden ? "›" : "‹";
    });
}());
