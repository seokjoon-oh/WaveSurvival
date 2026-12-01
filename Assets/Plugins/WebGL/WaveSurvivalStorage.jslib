mergeInto(LibraryManager.library, {
  WS_StorageGet: function (keyPtr) {
    var val = '';
    try {
      var k = 'WaveSurvival_seokjoon_' + UTF8ToString(keyPtr);
      var found = window.localStorage.getItem(k);
      if (found !== null && found !== undefined) val = String(found);
    } catch (e) {
      val = '';
    }
    var bufferSize = lengthBytesUTF8(val) + 1;
    var buffer = _malloc(bufferSize);
    stringToUTF8(val, buffer, bufferSize);
    return buffer;
  },

  WS_StorageSet: function (keyPtr, valPtr) {
    try {
      var k = 'WaveSurvival_seokjoon_' + UTF8ToString(keyPtr);
      var v = UTF8ToString(valPtr);
      window.localStorage.setItem(k, v);
    } catch (e) {
      // Ignore storage quota or private-browsing SecurityError safely.
    }
  },

  WS_PromptText: function (msgPtr, defaultPtr) {
    var out = '__CANCEL__';
    try {
      var msg = UTF8ToString(msgPtr);
      var def = UTF8ToString(defaultPtr);
      var res = window.prompt(msg, def);
      if (res !== null && res !== undefined) out = String(res);
    } catch (e) {
      out = '__CANCEL__';
    }
    var bufferSize = lengthBytesUTF8(out) + 1;
    var buffer = _malloc(bufferSize);
    stringToUTF8(out, buffer, bufferSize);
    return buffer;
  },

  WS_OpenNicknameModal: function (goNamePtr, methodNamePtr, currentPtr, xNorm, yTopNorm, wNorm, hNorm) {
    try {
      var goName = UTF8ToString(goNamePtr);
      var methodName = UTF8ToString(methodNamePtr);
      var cur = UTF8ToString(currentPtr) || '';
      var existing = document.getElementById('ws-nick-inline');
      if (existing && existing.parentNode) existing.parentNode.removeChild(existing);

      var canvas = document.getElementById('unity-canvas') || document.querySelector('canvas');
      var rect = canvas ? canvas.getBoundingClientRect() : { left: 0, top: 0, width: window.innerWidth, height: window.innerHeight };
      var host = document.fullscreenElement || document.webkitFullscreenElement || document.body;

      var left = rect.left + rect.width * xNorm;
      var top = rect.top + rect.height * yTopNorm;
      var width = Math.max(120, rect.width * wNorm);
      var height = Math.max(28, rect.height * hNorm);
      var fontSize = Math.max(14, Math.min(26, Math.round(height * 0.48)));

      var input = document.createElement('input');
      input.id = 'ws-nick-inline';
      input.type = 'text';
      input.maxLength = 30;
      input.value = cur;
      input.placeholder = '닉네임 입력 (최대 30자)';
      input.autocomplete = 'off';
      input.spellcheck = false;
      input.style.cssText =
        'position:fixed;z-index:2147483647;box-sizing:border-box;text-align:center;' +
        'left:' + left + 'px;top:' + top + 'px;width:' + width + 'px;height:' + height + 'px;' +
        'font-size:' + fontSize + 'px;font-family:system-ui,-apple-system,sans-serif;' +
        'background:#1a1518;color:#ffffff;border:2px solid #ffd27d;border-radius:3px;' +
        'padding:0 10px;margin:0;outline:none;';

      var done = false;
      function finish(commit) {
        if (done) return;
        done = true;
        var val = commit ? (input.value || '') : '__CANCEL__';
        if (input.parentNode) input.parentNode.removeChild(input);
        if (canvas && canvas.focus) { try { canvas.focus(); } catch (e) {} }
        if (window.unityInstance && window.unityInstance.SendMessage) {
          window.unityInstance.SendMessage(goName, methodName, val);
        }
      }

      input.addEventListener('keydown', function (e) {
        e.stopPropagation();
        if (e.key === 'Enter' && !e.isComposing) { e.preventDefault(); finish(true); }
        else if (e.key === 'Escape') { e.preventDefault(); finish(false); }
      });
      input.addEventListener('keyup', function (e) { e.stopPropagation(); });
      input.addEventListener('keypress', function (e) { e.stopPropagation(); });
      input.addEventListener('blur', function () { finish(true); });

      host.appendChild(input);
      setTimeout(function () {
        input.focus();
        input.setSelectionRange(input.value.length, input.value.length);
      }, 15);
    } catch (e) {
      // Fallback ignored safely.
    }
  }
});
