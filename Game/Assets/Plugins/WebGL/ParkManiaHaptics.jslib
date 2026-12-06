mergeInto(LibraryManager.library, {
  ParkManiaVibrate: function (ms) {
    try {
      if (navigator.vibrate) {
        navigator.vibrate(ms | 0);
      }
    } catch (e) {}
  },

  ParkManiaRumble: function (onMs, offMs, repeats) {
    try {
      if (!navigator.vibrate) {
        return;
      }

      var on = onMs | 0;
      var off = offMs | 0;
      var n = repeats | 0;
      if (on < 1) on = 1;
      if (off < 1) off = 1;
      if (n < 1) n = 1;
      if (n > 80) n = 80;

      var pattern = [];
      for (var i = 0; i < n; i++) {
        pattern.push(on, off);
      }

      navigator.vibrate(pattern);
    } catch (e) {}
  },

  ParkManiaVibrateStop: function () {
    try {
      if (navigator.vibrate) {
        navigator.vibrate(0);
      }
    } catch (e) {}
  }
});
