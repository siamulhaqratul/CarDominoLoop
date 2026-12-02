mergeInto(LibraryManager.library, {
  RegisterBeforeUnloadWebGL: function () {
    if (typeof window === "undefined" || window.__unityExtBeforeUnloadRegistered) {
      return;
    }
    window.__unityExtBeforeUnloadRegistered = true;
    window.addEventListener("beforeunload", function () {
      try {
        if (typeof window.unityInstance !== "undefined" && window.unityInstance && window.unityInstance.SendMessage) {
          window.unityInstance.SendMessage("SaveDataWriteOnDevice", "OnRefresh");
        }
      } catch (e) {}
    });
  }
});
