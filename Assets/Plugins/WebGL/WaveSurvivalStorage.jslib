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
  }
});
