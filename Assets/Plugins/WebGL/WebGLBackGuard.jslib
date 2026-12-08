mergeInto(LibraryManager.library, {
  WS_InstallBackGuard: function () {
    if (window.__wsBackGuardInstalled) return;
    window.__wsBackGuardInstalled = true;
    window.__wsBackGuardActive = false;

    try {
      if (window.history && window.history.pushState) {
        window.history.pushState({ wsGuard: 1 }, '', window.location.href);
      }
    } catch (e) {}

    window.addEventListener('popstate', function () {
      if (!window.__wsBackGuardActive) return;
      try {
        window.history.pushState({ wsGuard: 1 }, '', window.location.href);
      } catch (e) {}
      try {
        if (typeof SendMessage === 'function') {
          SendMessage('WebGLBackGuard', 'OnBrowserBackPressed', '');
        }
      } catch (e) {}
    });

    window.addEventListener('beforeunload', function (e) {
      if (!window.__wsBackGuardActive) return;
      e.preventDefault();
      e.returnValue = '';
      return '';
    });
  },

  WS_SetBackGuardActive: function (active) {
    window.__wsBackGuardActive = !!active;
  }
});
