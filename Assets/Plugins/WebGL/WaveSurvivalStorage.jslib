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
      var host = document.fullscreenElement || document.webkitFullscreenElement || document.body;
      var isMobile = ('ontouchstart' in window) || (navigator.maxTouchPoints > 0) ||
        /Android|iPhone|iPad|iPod|Mobile/i.test(navigator.userAgent || '');

      function notifyUnity(val) {
        try {
          if (typeof SendMessage === 'function') {
            SendMessage(goName, methodName, val);
            return;
          }
        } catch (e) {}
        try {
          if (window.unityInstance && window.unityInstance.SendMessage) {
            window.unityInstance.SendMessage(goName, methodName, val);
          }
        } catch (e) {}
      }

      function stopAll(el) {
        var evs = ['keydown', 'keyup', 'keypress', 'input', 'beforeinput', 'compositionstart', 'compositionupdate', 'compositionend', 'touchstart', 'touchend', 'pointerdown', 'mousedown'];
        for (var i = 0; i < evs.length; i++) {
          el.addEventListener(evs[i], function (e) { e.stopPropagation(); }, false);
        }
      }

      if (isMobile) {
        // Mobile-safe top-aligned modal: never auto-closes on blur/keyboard resize,
        // 16px+ font prevents iOS Safari zoom, native tap on <input> opens IME reliably.
        var backdrop = document.createElement('div');
        backdrop.id = 'ws-nick-inline';
        backdrop.style.cssText =
          'position:fixed;inset:0;z-index:2147483647;background:rgba(8,6,12,0.82);' +
          'display:flex;align-items:flex-start;justify-content:center;padding:12vh 16px 16px;' +
          'box-sizing:border-box;font-family:system-ui,-apple-system,sans-serif;touch-action:manipulation;';

        var card = document.createElement('div');
        card.style.cssText =
          'width:min(360px,92vw);background:#18141c;border:1.5px solid #8a734a;border-radius:10px;' +
          'padding:16px;box-sizing:border-box;box-shadow:0 12px 32px rgba(0,0,0,0.65);color:#f4efe6;';

        var title = document.createElement('div');
        title.textContent = '닉네임 입력';
        title.style.cssText = 'font-size:16px;font-weight:700;margin-bottom:10px;text-align:center;color:#f3dfa2;';

        var input = document.createElement('input');
        input.type = 'text';
        input.maxLength = 30;
        input.value = cur;
        input.placeholder = '여기를 눌러 닉네임 입력';
        input.autocomplete = 'off';
        input.spellcheck = false;
        input.setAttribute('autocapitalize', 'off');
        input.setAttribute('enterkeyhint', 'done');
        input.style.cssText =
          'width:100%;height:44px;box-sizing:border-box;font-size:16px;text-align:center;' +
          'background:#0f0c12;color:#ffffff;border:1.5px solid #6b5a3e;border-radius:6px;' +
          'padding:0 12px;margin:0 0 12px 0;outline:none;touch-action:manipulation;';

        var btnRow = document.createElement('div');
        btnRow.style.cssText = 'display:flex;gap:10px;';

        var cancelBtn = document.createElement('button');
        cancelBtn.type = 'button';
        cancelBtn.textContent = '취소';
        cancelBtn.style.cssText =
          'flex:1;height:42px;font-size:15px;font-weight:600;border-radius:6px;cursor:pointer;' +
          'background:#2a2430;color:#d6cfc2;border:1px solid #52475c;touch-action:manipulation;';

        var okBtn = document.createElement('button');
        okBtn.type = 'button';
        okBtn.textContent = '확인';
        okBtn.style.cssText =
          'flex:1.4;height:42px;font-size:15px;font-weight:700;border-radius:6px;cursor:pointer;' +
          'background:#b88b3b;color:#141016;border:1px solid #e0be72;touch-action:manipulation;';

        var done = false;
        function finishMobile(commit) {
          if (done) return;
          done = true;
          var val = commit ? (input.value || '') : '__CANCEL__';
          if (backdrop.parentNode) backdrop.parentNode.removeChild(backdrop);
          if (canvas && canvas.focus) { try { canvas.focus(); } catch (e) {} }
          notifyUnity(val);
        }

        stopAll(card);
        input.addEventListener('keydown', function (e) {
          e.stopPropagation();
          if (e.key === 'Enter' && !e.isComposing) { e.preventDefault(); finishMobile(true); }
          else if (e.key === 'Escape') { e.preventDefault(); finishMobile(false); }
        });
        okBtn.addEventListener('click', function (e) { e.preventDefault(); e.stopPropagation(); finishMobile(true); });
        cancelBtn.addEventListener('click', function (e) { e.preventDefault(); e.stopPropagation(); finishMobile(false); });
        backdrop.addEventListener('click', function (e) {
          if (e.target === backdrop) { e.stopPropagation(); finishMobile(false); }
        });

        btnRow.appendChild(cancelBtn);
        btnRow.appendChild(okBtn);
        card.appendChild(title);
        card.appendChild(input);
        card.appendChild(btnRow);
        backdrop.appendChild(card);
        host.appendChild(backdrop);

        try {
          input.focus();
          input.setSelectionRange(input.value.length, input.value.length);
        } catch (e) {}
        return;
      }

      // Desktop WebGL: seamless in-place HTML input overlay.
      var rect = canvas ? canvas.getBoundingClientRect() : { left: 0, top: 0, width: window.innerWidth, height: window.innerHeight };
      var left = rect.left + rect.width * xNorm;
      var top = rect.top + rect.height * yTopNorm;
      var width = Math.max(120, rect.width * wNorm);
      var height = Math.max(28, rect.height * hNorm);
      var fontSize = Math.max(14, Math.min(26, Math.round(height * 0.48)));

      var dInput = document.createElement('input');
      dInput.id = 'ws-nick-inline';
      dInput.type = 'text';
      dInput.maxLength = 30;
      dInput.value = cur;
      dInput.placeholder = '닉네임 입력 (최대 30자)';
      dInput.autocomplete = 'off';
      dInput.spellcheck = false;
      dInput.style.cssText =
        'position:fixed;z-index:2147483647;box-sizing:border-box;text-align:center;' +
        'left:' + left + 'px;top:' + top + 'px;width:' + width + 'px;height:' + height + 'px;' +
        'font-size:' + fontSize + 'px;font-family:system-ui,-apple-system,sans-serif;' +
        'background:#161318;color:#f4efe6;border:1px solid #6b5a3e;border-radius:2px;' +
        'padding:0 10px;margin:0;outline:none;';

      var dDone = false;
      function finishDesktop(commit) {
        if (dDone) return;
        dDone = true;
        var val = commit ? (dInput.value || '') : '__CANCEL__';
        if (dInput.parentNode) dInput.parentNode.removeChild(dInput);
        if (canvas && canvas.focus) { try { canvas.focus(); } catch (e) {} }
        notifyUnity(val);
      }

      stopAll(dInput);
      dInput.addEventListener('keydown', function (e) {
        e.stopPropagation();
        if (e.key === 'Enter' && !e.isComposing) { e.preventDefault(); finishDesktop(true); }
        else if (e.key === 'Escape') { e.preventDefault(); finishDesktop(false); }
      });
      dInput.addEventListener('blur', function () { finishDesktop(true); });

      host.appendChild(dInput);
      try {
        dInput.focus();
        dInput.setSelectionRange(dInput.value.length, dInput.value.length);
      } catch (e) {}
    } catch (e) {
      // Fallback ignored safely.
    }
  }
});
