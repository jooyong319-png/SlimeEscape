mergeInto(LibraryManager.library, {
  SlimeTouchControls: function () {
    return /iPhone|iPad|iPod|Android/i.test(navigator.userAgent) ||
        window.matchMedia("(pointer: coarse)").matches ? 1 : 0;
  }
});
