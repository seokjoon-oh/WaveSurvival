mergeInto(LibraryManager.library, {
  WS_IsMobileBrowser: function () {
    var ua = navigator.userAgent || '';
    // Evaluate desktop OS first: emulated touch is not a phone.
    if (/Windows NT|CrOS/i.test(ua)) return 0;
    if (/Android|iPhone|iPad|iPod/i.test(ua)) return 1;
    // iPadOS can use a desktop-style Macintosh user agent.
    if (/Macintosh/i.test(ua) && navigator.maxTouchPoints > 1) return 1;
    if (navigator.userAgentData && navigator.userAgentData.mobile === true) return 1;
    return 0;
  }
});
