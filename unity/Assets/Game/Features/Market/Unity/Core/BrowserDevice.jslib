mergeInto(LibraryManager.library, {
  // 1 when the page runs in a standalone VR headset's browser (PICO, Meta Quest, Wolvic), else 0.
  MarketBrowserIsHeadset: function () {
    var ua = (typeof navigator !== "undefined" && navigator.userAgent) || "";
    return /PicoBrowser|Pico Neo|PICO|OculusBrowser|Quest|Wolvic| VR /i.test(ua) ? 1 : 0;
  }
});
