// 웹 빌드: 아이디 입력칸 (유니티 입력칸은 웹에서 한글 조합이 안 돼서, 진짜 HTML 입력칸을 그 자리에 겹쳐 띄운다)
mergeInto(LibraryManager.library, {
  NameInput_Open: function (goPtr, valuePtr, placeholderPtr, x, y, w, h, maxLen) {
    var go = UTF8ToString(goPtr), val = UTF8ToString(valuePtr), ph = UTF8ToString(placeholderPtr);
    var canvas = Module.canvas || document.querySelector("canvas");
    var send = function (m, v) {
      try { if (typeof SendMessage === "function") SendMessage(go, m, v); else Module.SendMessage(go, m, v); } catch (e) { console.warn(e); }
    };
    var el = document.getElementById("s07-name");
    if (!el) {
      el = document.createElement("input");
      el.id = "s07-name"; el.type = "text"; el.autocomplete = "off"; el.spellcheck = false;
      document.body.appendChild(el);
      el.addEventListener("keydown", function (e) {
        e.stopPropagation();
        if (e.isComposing || e.keyCode === 229) return;          // 한글 조합 중 Enter 는 글자 확정용
        if (e.key === "Enter") { e.preventDefault(); el.__send("OnWebNameSubmit", el.value); }
        else if (e.key === "Escape") { e.preventDefault(); el.__send("OnWebNameCancel", el.value); }
      });
      el.addEventListener("keyup", function (e) { e.stopPropagation(); });
      el.addEventListener("input", function () { el.__send("OnWebNameChanged", el.value); });
      el.addEventListener("blur", function () { if (el.style.display !== "none") el.__send("OnWebNameBlur", el.value); });
    }
    el.__send = send;
    el.maxLength = maxLen; el.value = val; el.placeholder = ph;
    var r = canvas.getBoundingClientRect();
    var px = r.height * h;
    var s = el.style;
    s.position = "fixed"; s.zIndex = "1000"; s.boxSizing = "border-box"; s.margin = "0";
    s.left = (r.left + x * r.width) + "px";
    s.top = (r.top + (1 - y - h) * r.height) + "px";
    s.width = (w * r.width) + "px"; s.height = px + "px";
    s.padding = "0 " + Math.round(px * 0.3) + "px";
    s.fontSize = Math.round(px * 0.45) + "px";
    s.fontFamily = "'Galmuri11', 'Apple SD Gothic Neo', 'Malgun Gothic', monospace";
    s.color = "#ffffff"; s.background = "#0e0e1e"; s.border = Math.max(2, Math.round(px * 0.05)) + "px solid #b48cf0";
    s.borderRadius = "0"; s.outline = "none";
    s.display = "block";
    setTimeout(function () { el.focus(); el.setSelectionRange(el.value.length, el.value.length); }, 0);
  },
  NameInput_Close: function () {
    var el = document.getElementById("s07-name");
    if (el) { el.style.display = "none"; el.blur(); }
    var canvas = Module.canvas || document.querySelector("canvas");
    if (canvas) canvas.focus();
  }
});
