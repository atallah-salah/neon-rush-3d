mergeInto(LibraryManager.library, {
  NR3D_Net_Load: function (baseUrl) {
    var base = UTF8ToString(baseUrl);
    if (window.NRNetLoading) return;
    window.NRNetLoading = true;
    function add(src, next) {
      var s = document.createElement("script");
      s.src = src;
      s.onload = next;
      s.onerror = function () { window.NRNetLoadError = src; };
      document.head.appendChild(s);
    }
    add(base + "/nrnet/photon-realtime.js", function () {
      add(base + "/nrnet/nrnet-glue.js", function () {});
    });
  },
  NR3D_Net_Ready: function () {
    return window.NRNet ? 1 : (window.NRNetLoadError ? -1 : 0);
  },
  NR3D_Net_Pending: function () {
    return window.NRNet && window.NRNet.out ? window.NRNet.out.length : 0;
  },
  NR3D_Net_Call: function (json) {
    if (window.NRNet) window.NRNet.cmd(UTF8ToString(json));
  },
  NR3D_Net_Poll: function () {
    var s = window.NRNet ? window.NRNet.drain() : '{"t":0,"list":[]}';
    var n = lengthBytesUTF8(s) + 1;
    var p = _malloc(n);
    stringToUTF8(s, p, n);
    return p;
  },
  NR3D_CopyText: function (txt) {
    var t = UTF8ToString(txt);
    try { if (navigator.clipboard) navigator.clipboard.writeText(t); } catch (e) {}
  }
});
