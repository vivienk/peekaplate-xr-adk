// Immersive VR through the browser's WebXR Device API (PICO Browser, Meta Quest Browser, Wolvic and desktop VR browsers).
// While a session runs, the game's main loop is driven by the session's frames; each frame the viewer, its eyes and the
// controllers are copied into a float block the game reads, and the game hands back one finished picture per eye.
// Poses arrive converted to Unity's left-handed axes: position (x, y, -z), rotation (-x, -y, z, w).
var MarketWebXr = {
  $MkXr: {
    support: -1,
    state: 0,
    session: null,
    layer: null,
    ref: null,
    floor: 0,
    fps: 0,
    frame: null,
    pose: null,
    data: null,
    resets: 0,
    pending: null,
    run: null,
    token: 0,
    hooked: false,
    selecting: null,
    readFb: null,
    mode: 0,
    checked: false,
    prog: null,
    vao: null,

    hook: function () {
      if (MkXr.hooked) return;
      MkXr.hooked = true;
      // Unity's main loop asks Browser.requestAnimationFrame for its next frame; during a session the session's own
      // frames run it, so the eye poses and the layer's framebuffer are valid while the game draws.
      Browser.requestAnimationFrame = function (func) {
        var token = ++MkXr.token;
        MkXr.pending = func;
        var run = function (time, frame) {
          if (MkXr.token !== token || MkXr.pending !== func) return;
          MkXr.pending = null;
          if (frame) MkXr.onFrame(frame); else { MkXr.frame = null; MkXr.pose = null; MkXr.data[0] = 0; }
          try { func(time); } finally { MkXr.frame = null; }
        };
        MkXr.run = run;
        if (MkXr.session && MkXr.state === 2) MkXr.session.requestAnimationFrame(run);
        else if (typeof requestAnimationFrame === "function") requestAnimationFrame(run);
        else setTimeout(run, 1000 / 60);
      };
    },

    toUnity: function (d, o, p, q) {
      d[o] = p.x; d[o + 1] = p.y; d[o + 2] = -p.z;
      d[o + 3] = -q.x; d[o + 4] = -q.y; d[o + 5] = q.z; d[o + 6] = q.w;
    },

    onFrame: function (frame) {
      var d = MkXr.data;
      MkXr.frame = frame;
      var s = frame.session;
      var pose = MkXr.ref ? frame.getViewerPose(MkXr.ref) : null;
      MkXr.pose = pose;
      for (var i = 0; i < d.length; i++) d[i] = 0;
      d[11] = MkXr.resets;
      d[12] = s.visibilityState === "hidden" ? 2 : s.visibilityState === "visible-blurred" ? 1 : 0;
      d[13] = MkXr.floor;
      d[14] = MkXr.fps;
      if (!pose) return;
      var layer = MkXr.layer;
      d[0] = 1;
      d[2] = layer.framebufferWidth;
      d[3] = layer.framebufferHeight;
      MkXr.toUnity(d, 4, pose.transform.position, pose.transform.orientation);
      var n = 0;
      for (var v = 0; v < pose.views.length && n < 2; v++) {
        var view = pose.views[v];
        var slot = view.eye === "right" ? 1 : view.eye === "left" ? 0 : n;
        var o = 16 + slot * 28;
        var m = view.projectionMatrix;
        for (var k = 0; k < 16; k++) d[o + k] = m[k];
        MkXr.toUnity(d, o + 16, view.transform.position, view.transform.orientation);
        var vp = layer.getViewport(view);
        d[o + 23] = vp.x; d[o + 24] = vp.y; d[o + 25] = vp.width; d[o + 26] = vp.height;
        d[o + 27] = 1;
        n++;
      }
      d[1] = n;
      var sources = s.inputSources;
      for (var j = 0; j < sources.length; j++) {
        var src = sources[j];
        if (src.targetRayMode !== "tracked-pointer") continue;
        var hand = src.handedness === "left" ? 0 : 1;
        var h = 72 + hand * 24;
        if (d[h] === 1) continue;
        var ray = frame.getPose(src.targetRaySpace, MkXr.ref);
        if (!ray) continue;
        d[h] = 1;
        MkXr.toUnity(d, h + 1, ray.transform.position, ray.transform.orientation);
        var grip = src.gripSpace ? frame.getPose(src.gripSpace, MkXr.ref) : null;
        if (grip) MkXr.toUnity(d, h + 8, grip.transform.position, grip.transform.orientation);
        else MkXr.toUnity(d, h + 8, ray.transform.position, ray.transform.orientation);
        var held = MkXr.selecting && MkXr.selecting[src.handedness] ? 1 : 0;
        var gp = src.gamepad;
        if (gp) {
          var b = gp.buttons, a = gp.axes;
          d[h + 15] = Math.max(held, b.length > 0 ? b[0].value || (b[0].pressed ? 1 : 0) : 0);
          d[h + 16] = b.length > 1 ? b[1].value || (b[1].pressed ? 1 : 0) : 0;
          var sx = a.length >= 4 ? a[2] : a.length >= 2 ? a[0] : 0;
          var sy = a.length >= 4 ? a[3] : a.length >= 2 ? a[1] : 0;
          d[h + 17] = sx || 0;
          d[h + 18] = -(sy || 0);
          d[h + 19] = b.length > 4 && b[4].pressed ? 1 : 0;
          d[h + 20] = b.length > 5 && b[5].pressed ? 1 : 0;
          d[h + 21] = b.length > 3 && b[3].pressed ? 1 : 0;
        } else d[h + 15] = held;
        d[h + 22] = grip ? 1 : 0;
      }
    },

    fail: function (why) {
      console.warn("[Peekaplate] Immersive VR is not available here: " + why);
      if (MkXr.session) { try { MkXr.session.end(); } catch (e) {} }
      MkXr.cleanup();
      MkXr.state = 3;
    },

    cleanup: function () {
      var wasRunning = MkXr.state === 2;
      MkXr.session = null;
      MkXr.layer = null;
      MkXr.ref = null;
      MkXr.frame = null;
      MkXr.pose = null;
      MkXr.state = 0;
      if (MkXr.data) MkXr.data[0] = 0;
      // A frame the ended session never delivers is run by the window instead.
      if (wasRunning && MkXr.pending && MkXr.run) requestAnimationFrame(MkXr.run);
    },

    // A fallback copy for browsers that refuse a framebuffer blit into the session's layer: a full-screen triangle.
    draw: function (gl, tex, vp) {
      if (!MkXr.prog) {
        var vs = gl.createShader(gl.VERTEX_SHADER);
        gl.shaderSource(vs, "#version 300 es\nout vec2 uv;void main(){vec2 p=vec2(float((gl_VertexID<<1)&2),float(gl_VertexID&2));uv=p;gl_Position=vec4(p*2.0-1.0,0.0,1.0);}");
        gl.compileShader(vs);
        var fs = gl.createShader(gl.FRAGMENT_SHADER);
        gl.shaderSource(fs, "#version 300 es\nprecision mediump float;in vec2 uv;uniform sampler2D t;out vec4 o;void main(){o=texture(t,uv);}");
        gl.compileShader(fs);
        var p = gl.createProgram();
        gl.attachShader(p, vs); gl.attachShader(p, fs);
        gl.linkProgram(p);
        MkXr.prog = p;
        MkXr.vao = gl.createVertexArray();
      }
      var prog = gl.getParameter(gl.CURRENT_PROGRAM);
      var vao = gl.getParameter(gl.VERTEX_ARRAY_BINDING);
      var unit = gl.getParameter(gl.ACTIVE_TEXTURE);
      gl.activeTexture(gl.TEXTURE0);
      var bound = gl.getParameter(gl.TEXTURE_BINDING_2D);
      var sampler = gl.getParameter(gl.SAMPLER_BINDING);
      var view = gl.getParameter(gl.VIEWPORT);
      var caps = [gl.BLEND, gl.DEPTH_TEST, gl.CULL_FACE, gl.STENCIL_TEST, gl.SCISSOR_TEST];
      var on = caps.map(function (c) { return gl.isEnabled(c); });
      caps.forEach(function (c) { gl.disable(c); });
      gl.useProgram(MkXr.prog);
      gl.bindVertexArray(MkXr.vao);
      gl.bindTexture(gl.TEXTURE_2D, tex);
      gl.bindSampler(0, null);
      gl.uniform1i(gl.getUniformLocation(MkXr.prog, "t"), 0);
      gl.viewport(vp.x, vp.y, vp.width, vp.height);
      gl.drawArrays(gl.TRIANGLES, 0, 3);
      gl.viewport(view[0], view[1], view[2], view[3]);
      caps.forEach(function (c, i) { if (on[i]) gl.enable(c); });
      gl.bindSampler(0, sampler);
      gl.bindTexture(gl.TEXTURE_2D, bound);
      gl.activeTexture(unit);
      gl.bindVertexArray(vao);
      gl.useProgram(prog);
    }
  },

  MkXrInit__deps: ["$MkXr", "$Browser"],
  MkXrInit: function () {
    if (!MkXr.data) MkXr.data = new Float32Array(128);
    MkXr.hook();
    if (MkXr.checked) return;
    MkXr.checked = true;
    var xr = typeof navigator !== "undefined" ? navigator.xr : null;
    if (!xr || !xr.isSessionSupported || typeof XRWebGLLayer === "undefined") { MkXr.support = 0; return; }
    // In a frame that is not allowed to use XR, the check rejects or answers false: the game stays in its window.
    try {
      xr.isSessionSupported("immersive-vr").then(function (ok) { MkXr.support = ok ? 1 : 0; }, function () { MkXr.support = 0; });
    } catch (e) { MkXr.support = 0; }
  },

  MkXrSupport__deps: ["$MkXr"],
  MkXrSupport: function () { return MkXr.support; },

  MkXrState__deps: ["$MkXr"],
  MkXrState: function () {
    var s = MkXr.state;
    if (s === 3) MkXr.state = 0;
    return s;
  },

  MkXrEnter__deps: ["$MkXr", "emscripten_set_main_loop_timing"],
  MkXrEnter: function () {
    if (MkXr.state === 1 || MkXr.state === 2) return;
    var xr = typeof navigator !== "undefined" ? navigator.xr : null;
    if (!xr || MkXr.support !== 1) { MkXr.state = 3; return; }
    MkXr.state = 1;
    var gl = GLctx;
    xr.requestSession("immersive-vr", { optionalFeatures: ["local-floor"] }).then(function (s) {
      MkXr.session = s;
      MkXr.selecting = { left: false, right: false, none: false };
      s.addEventListener("end", function () { if (MkXr.session === s) MkXr.cleanup(); });
      s.addEventListener("selectstart", function (e) { MkXr.selecting[e.inputSource.handedness] = true; });
      s.addEventListener("selectend", function (e) { MkXr.selecting[e.inputSource.handedness] = false; });
      var ready = gl.makeXRCompatible ? gl.makeXRCompatible() : Promise.resolve();
      return ready.then(function () {
        var layer = new XRWebGLLayer(s, gl, { antialias: false, depth: false, alpha: false, framebufferScaleFactor: 1.0 });
        try { layer.fixedFoveation = 0.5; } catch (e) {}
        MkXr.layer = layer;
        s.updateRenderState({ baseLayer: layer, depthNear: 0.04, depthFar: 160 });
        return s.requestReferenceSpace("local-floor").then(function (r) { MkXr.floor = 1; return r; }, function () {
          MkXr.floor = 0;
          return s.requestReferenceSpace("local");
        });
      }).then(function (ref) {
        if (MkXr.session !== s) return;
        MkXr.ref = ref;
        if (ref.addEventListener) ref.addEventListener("reset", function () { MkXr.resets++; });
        // A steady 72 Hz where the headset offers it (PICO and Quest standalone), else the headset's own rate.
        MkXr.fps = 0;
        if (s.supportedFrameRates && s.updateTargetFrameRate) {
          var rates = Array.prototype.slice.call(s.supportedFrameRates);
          var want = rates.indexOf(72) >= 0 ? 72 : rates.indexOf(90) >= 0 ? 90 : 0;
          if (want) { MkXr.fps = want; s.updateTargetFrameRate(want).catch(function () {}); }
        }
        MkXr.state = 2;
        _emscripten_set_main_loop_timing(1, 1);
        if (MkXr.pending && MkXr.run) s.requestAnimationFrame(MkXr.run);
      });
    }).catch(function (e) { MkXr.fail(e && e.message ? e.message : e); });
  },

  MkXrExit__deps: ["$MkXr"],
  MkXrExit: function () {
    if (MkXr.session) { try { MkXr.session.end(); } catch (e) { MkXr.cleanup(); } }
  },

  MkXrRead__deps: ["$MkXr"],
  MkXrRead: function (ptr, len) {
    if (!MkXr.data) return 0;
    var n = Math.min(len, MkXr.data.length);
    HEAPF32.set(MkXr.data.subarray(0, n), ptr >> 2);
    return MkXr.frame && MkXr.pose ? 1 : 0;
  },

  MkXrSubmit__deps: ["$MkXr"],
  MkXrSubmit: function (left, right, w, h) {
    if (!MkXr.frame || !MkXr.pose || !MkXr.layer) return 0;
    var gl = GLctx;
    var layer = MkXr.layer;
    var read = gl.getParameter(gl.READ_FRAMEBUFFER_BINDING);
    var drawFb = gl.getParameter(gl.DRAW_FRAMEBUFFER_BINDING);
    var scissor = gl.isEnabled(gl.SCISSOR_TEST);
    var mask = gl.getParameter(gl.COLOR_WRITEMASK);
    if (scissor) gl.disable(gl.SCISSOR_TEST);
    gl.colorMask(true, true, true, true);
    if (!MkXr.readFb) MkXr.readFb = gl.createFramebuffer();
    var views = MkXr.pose.views;
    for (var i = 0; i < views.length && i < 2; i++) {
      var view = views[i];
      var tex = GL.textures[view.eye === "right" ? right : left];
      if (!tex) continue;
      var vp = layer.getViewport(view);
      gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, layer.framebuffer);
      if (MkXr.mode === 0) {
        gl.bindFramebuffer(gl.READ_FRAMEBUFFER, MkXr.readFb);
        gl.framebufferTexture2D(gl.READ_FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, tex, 0);
        gl.blitFramebuffer(0, 0, w, h, vp.x, vp.y, vp.x + vp.width, vp.y + vp.height, gl.COLOR_BUFFER_BIT, gl.LINEAR);
        if (!MkXr.blitChecked) {
          MkXr.blitChecked = true;
          if (gl.getError() !== gl.NO_ERROR) { MkXr.mode = 1; i--; continue; }
        }
      } else {
        gl.bindFramebuffer(gl.FRAMEBUFFER, layer.framebuffer);
        MkXr.draw(gl, tex, vp);
      }
    }
    gl.bindFramebuffer(gl.READ_FRAMEBUFFER, read);
    gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, drawFb);
    gl.colorMask(mask[0], mask[1], mask[2], mask[3]);
    if (scissor) gl.enable(gl.SCISSOR_TEST);
    return 1;
  },

  MkXrPulse__deps: ["$MkXr"],
  MkXrPulse: function (hand, strength, ms) {
    var s = MkXr.session;
    if (!s) return;
    var want = hand === 0 ? "left" : "right";
    for (var i = 0; i < s.inputSources.length; i++) {
      var src = s.inputSources[i];
      if (src.handedness !== want || !src.gamepad) continue;
      var gp = src.gamepad;
      try {
        if (gp.hapticActuators && gp.hapticActuators.length) gp.hapticActuators[0].pulse(strength, ms);
        else if (gp.vibrationActuator) gp.vibrationActuator.playEffect("dual-rumble", { duration: ms, strongMagnitude: strength, weakMagnitude: strength });
      } catch (e) {}
    }
  }
};

mergeInto(LibraryManager.library, MarketWebXr);
