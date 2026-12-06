// 웹 빌드: 어떤 웹 템플릿이든(유니티 기본 템플릿 포함) 게임 화면을 창 크기에 맞춰 16:9로 꽉 채운다.
// 기본 템플릿은 캔버스를 1920x1080 픽셀로 고정해서, 그보다 작은 화면(노트북, itch.io 전체 화면)에서 가장자리가 잘렸다.
mergeInto(LibraryManager.library, {
  FitCanvas16x9: function () {
    var canvas = Module.canvas || document.querySelector("canvas");
    if (!canvas || canvas.__fit169) return;
    canvas.__fit169 = true;
    var html = document.documentElement, body = document.body;
    html.style.margin = body.style.margin = "0";
    html.style.padding = body.style.padding = "0";
    html.style.width = body.style.width = "100%";
    html.style.height = body.style.height = "100%";
    html.style.overflow = body.style.overflow = "hidden";
    body.style.background = "#000";
    // 기본 템플릿의 가운데 정렬 상자(transform)와 아래쪽 바를 풀어 준다
    var box = canvas.parentElement;
    if (box && box !== body) {
      var s = box.style;
      s.position = "fixed"; s.left = "0"; s.top = "0"; s.right = "0"; s.bottom = "0";
      s.width = "100%"; s.height = "100%"; s.transform = "none"; s.margin = "0"; s.background = "#000";
    }
    var footer = document.getElementById("unity-footer"); if (footer) footer.style.display = "none";
    function fit() {
      var w = window.innerWidth, h = window.innerHeight;
      var cw = w, ch = w * 9 / 16;
      if (ch > h) { ch = h; cw = h * 16 / 9; }
      cw = Math.floor(cw); ch = Math.floor(ch);
      var cs = canvas.style;
      cs.position = "absolute"; cs.display = "block";
      cs.width = cw + "px"; cs.height = ch + "px";
      cs.left = Math.floor((w - cw) / 2) + "px"; cs.top = Math.floor((h - ch) / 2) + "px";
      cs.margin = "0"; cs.transform = "none";
    }
    window.addEventListener("resize", fit);
    document.addEventListener("fullscreenchange", fit);
    document.addEventListener("webkitfullscreenchange", fit);
    fit();
  }
});
