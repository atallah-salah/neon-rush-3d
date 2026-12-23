/* Neon Rush network glue: thin command/event layer over Photon Realtime JS.
   Shared by WebGL (jslib bridge polls NRNet.drain()) and Android (WebView; events go to NRHost.post). */
(function () {
  var LBC = Photon.LoadBalancing.LoadBalancingClient;
  var N = window.NRNet = { out: [], c: null, pendingJoin: null, name: "", lastMaster: -1, syncN: 0 };
  function now() { try { return N.c && N.c.isJoinedToRoom() ? N.c.getServerTimeMs() : 0; } catch (e) { return 0; } }
  function emit(o) { o.t = now(); if (window.NRHost) window.NRHost.post(JSON.stringify(o)); else N.out.push(o); }
  N.emit = emit;
  N.drain = function () { var o = N.out; N.out = []; return JSON.stringify({ t: now(), list: o }); };

  function roomInfo() {
    var c = N.c, r = c.myRoom(), acts = c.myRoomActorsArray(), a = [];
    for (var i = 0; i < acts.length; i++) {
      var x = acts[i];
      if (!x || x.actorNr <= 0) continue;
      a.push({ nr: x.actorNr, n: String(x.getCustomPropertyOrElse("n", x.name || ("P" + x.actorNr))), r: !!x.getCustomPropertyOrElse("r", false), k: Number(x.getCustomPropertyOrElse("k", 0)) || 0 });
    }
    a.sort(function (p, q) { return p.nr - q.nr; });
    return { e: "room", name: r.name, me: c.myActor().actorNr, master: c.myRoomMasterActorNr(), open: r.isOpen !== false,
             vis: r.isVisible !== false, cfg: String(r.getCustomPropertyOrElse("cfg", "")), actors: a };
  }
  function pushRoom() { if (N.c && N.c.isJoinedToRoom()) emit(roomInfo()); }

  function make(appId, ver) {
    var c = new LBC(Photon.ConnectionProtocol.Wss, appId, ver);
    c.setLogLevel(Photon.LogLevel.WARN);
    c.setNameServerAddress("wss://ns.photonengine.io:443"); // 443: passes most firewalls
    c.onStateChange = function (s) {
      N.lastState = LBC.StateToName(s); emit({ e: "state", s: N.lastState });
      if ((s === LBC.State.JoinedLobby || s === LBC.State.ConnectedToMaster) && N.pendingJoin) { var j = N.pendingJoin; N.pendingJoin = null; j(); }
      if (s === LBC.State.Joined) { try { c.syncServerTime(); } catch (e) {} pushRoom(); }
    };
    c.onError = function (code, msg) { emit({ e: "err", code: code, msg: String(msg) }); };
    c.onOperationResponse = function (err, msg, code) { if (err) emit({ e: "operr", code: err, op: code, msg: String(msg) }); };
    c.onActorJoin = function () { pushRoom(); };
    c.onActorLeave = function (a, cleanup) { emit({ e: "leave", nr: a.actorNr }); pushRoom(); };
    c.onActorPropertiesChange = function () { pushRoom(); };
    c.onMyRoomPropertiesChange = function () { pushRoom(); };
    c.onEvent = function (code, data, actorNr) { emit({ e: "ev", c: code, a: actorNr || 0, d: typeof data === "string" ? data : JSON.stringify(data) }); };
    var tick = setInterval(function () {
      if (!N.c || !N.c.isJoinedToRoom()) return;
      if (++N.syncN % 12 === 0) { try { N.c.syncServerTime(); } catch (e) {} } // re-sync the server clock every 3 s
      else if (N.syncN % 4 === 0) { try { N.c.updateRtt(); } catch (e) {} } // v6.1: fresh ping every second
      if (N.syncN % 4 === 2) { try { emit({ e: "rtt", rtt: N.c.getRtt() | 0 }); } catch (e) {} } // v6.1: ping for the HUD
      var m = N.c.myRoomMasterActorNr(); if (m !== N.lastMaster) { N.lastMaster = m; pushRoom(); }
    }, 250);
    return c;
  }

  function whenMaster(fn) {
    var c = N.c;
    if (c.isJoinedToRoom()) { c.leaveRoom(); N.pendingJoin = fn; return; }
    if (c.isConnectedToMaster()) fn(); else N.pendingJoin = fn;
  }
  function me(name, k) { N.name = name; var a = N.c.myActor(); a.setName(name); a.setCustomProperty("n", name); a.setCustomProperty("r", false); if (k) a.setCustomProperty("k", k | 0); } // k: car skin (v6.0)

  N.cmd = function (json) {
    var o = typeof json === "string" ? JSON.parse(json) : json, c = N.c;
    try {
      switch (o.op) {
        case "connect":
          if (!c) { c = N.c = make(o.appId, o.ver); }
          if (!N.started || (!c.isConnectedToMaster() && !c.isJoinedToRoom() && N.lastState === "Disconnected")) { N.started = true; c.connectToRegionMaster(o.region || "eu"); }
          break;
        case "quick":
          whenMaster(function () { me(o.name, o.k); c.joinRandomOrCreateRoom({ expectedCustomRoomProperties: { q: "1" } }, o.code,
            { maxPlayers: 4, isVisible: true, customGameProperties: { q: "1", cfg: "" }, propsListedInLobby: ["q"], emptyRoomLiveTime: 0 }); });
          break;
        case "create":
          whenMaster(function () { me(o.name, o.k); c.createRoom(o.code, { maxPlayers: 4, isVisible: false, customGameProperties: { q: "0", cfg: "" } }); });
          break;
        case "join":
          whenMaster(function () { me(o.name, o.k); c.joinRoom(o.code); });
          break;
        case "leave": if (c && c.isJoinedToRoom()) c.leaveRoom(); emit({ e: "left" }); break;
        case "cfg": c.myRoom().setCustomProperty("cfg", o.v); break;
        case "open": c.myRoom().setIsOpen(!!o.v); if (o.vis !== undefined) c.myRoom().setIsVisible(!!o.vis); break;
        case "me": if (o.n !== undefined) { c.myActor().setName(o.n); c.myActor().setCustomProperty("n", o.n); } if (o.r !== undefined) c.myActor().setCustomProperty("r", !!o.r); break;
        case "send": c.raiseEvent(o.c, o.d, { sendReliable: !!o.rel }); break;
        case "disconnect": if (c) c.disconnect(); break;
      }
    } catch (e) { emit({ e: "err", code: -1, msg: "cmd " + o.op + ": " + e }); }
  };
  emit({ e: "ready" });
})();
